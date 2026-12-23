using Clinora.Business.Dtos;
using Clinora.Business.Security;
using Clinora.Business.Services;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;
using Clinora.UI.Common;
using Clinora.UI.Modules.Treatments;
using DevExpress.XtraLayout.Utils;

namespace Clinora.UI.Modules.Scheduling;

/// <summary>
/// Today's appointments as one list: who is expected, who has arrived, and the shortcuts a front desk
/// or a doctor needs during the day. A doctor sees the own list, everyone else the whole clinic.
/// </summary>
public partial class TodayListControl : BaseModuleControl
{
    private readonly IAppointmentService _appointments;
    private readonly ITreatmentService _treatments;
    private readonly IUserSessionContext _session;
    private readonly IDialogFactory _dialogs;

    public TodayListControl(
        IAppointmentService appointments,
        ITreatmentService treatments,
        IUserSessionContext session,
        IDialogFactory dialogs,
        ExceptionPresenter presenter)
    {
        _appointments = appointments;
        _treatments = treatments;
        _session = session;
        _dialogs = dialogs;
        InitializeComponent();
        Attach(presenter);
        ListToolbar.Attach(layoutControl, gridView, "Bugünkü Randevular");
        GridHelpers.TranslateCells(gridView);
        gridView.Tag = "Bugün için randevu yok.";

        // Only a doctor opens records, and only own ones.
        itemBtnOpen.Visibility = session.Has(Permission.EditClinical) ? LayoutVisibility.Always : LayoutVisibility.Never;
        btnCheckIn.Click += (_, _) => CheckIn();
        btnNoShow.Click += (_, _) => MarkNoShow();
        btnOpen.Click += (_, _) => OpenRecord();
        btnRefresh.Click += (_, _) => Reload();
        gridView.DoubleClick += (_, _) => OpenRecord();
        gridView.FocusedRowObjectChanged += (_, _) => UpdateButtons();
        UpdateButtons();

        // Front desk and doctor work on the same list from different computers: it refreshes itself
        // while it is on screen, so an arrival shows up without pressing Refresh.
        _refresh.Tick += (_, _) =>
        {
            if (Visible && !IsBusy)
            {
                Reload();
            }
        };
        _refresh.Start();
        Disposed += (_, _) => _refresh.Dispose();
    }

    private readonly System.Windows.Forms.Timer _refresh = new() { Interval = 60_000 };

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(ClinicTime.ToLocal(DateTime.UtcNow));
        var from = ClinicTime.ToUtc(today, TimeOnly.MinValue);
        var own = _session.Current?.DoctorId;
        // A doctor's list holds only their own appointments; the doctor column would repeat their name.
        colDoctorName.Visible = own is null;
        var list = await _appointments.GetCalendarAsync(
            from, from.AddDays(1), own is { } doctor ? [doctor] : null, cancellationToken);

        var rows = list
            .Where(a => a.Status != AppointmentStatus.Cancelled)
            .OrderBy(a => a.StartAt)
            .Select(a => new TodayRow(a))
            .ToList();
        // The selected appointment stays selected across refreshes.
        var selected = SelectedAppointment?.Id;
        gridControl.DataSource = rows;
        var row = rows.FindIndex(r => r.Appointment.Id == selected);
        var opening = row < 0;
        if (opening)
        {
            // The next open visit is what the desk looks for first, not the finished ones of the morning.
            row = rows.FindIndex(r => r.Status is AppointmentStatus.Scheduled or AppointmentStatus.Confirmed or AppointmentStatus.CheckedIn);
        }

        if (row >= 0)
        {
            gridView.FocusedRowHandle = gridView.GetRowHandle(row);
            if (opening)
            {
                gridView.TopRowIndex = Math.Max(0, gridView.GetVisibleIndex(gridView.FocusedRowHandle) - 2);
            }
        }

        var waiting = rows.Count(r => r.Appointment.Status is AppointmentStatus.Scheduled or AppointmentStatus.Confirmed);
        var present = rows.Count(r => r.Appointment.Status == AppointmentStatus.CheckedIn);
        labelSummary.Text = $"{rows.Count} randevu   ·   {waiting} bekliyor   ·   {present} içeride";
        UpdateButtons();
    }

    private AppointmentDto? SelectedAppointment => gridView.Focused<TodayRow>()?.Appointment;

    private void UpdateButtons()
    {
        var current = SelectedAppointment;
        btnCheckIn.Enabled = current?.Status is AppointmentStatus.Scheduled or AppointmentStatus.Confirmed;
        // The same rule as in the calendar: only once the visit should have begun.
        btnNoShow.Enabled = btnCheckIn.Enabled && current!.StartAt <= DateTime.UtcNow;
        btnOpen.Enabled = current is { Status: not AppointmentStatus.NoShow }
            && _session.Current?.DoctorId == current.DoctorId;
    }

    private void CheckIn() => Change(_appointments.CheckInAsync);

    private void MarkNoShow()
    {
        if (SelectedAppointment is { } appointment
            && GridHelpers.Confirm(this, $"{appointment.PatientName} gelmedi olarak işaretlensin mi? Bu işlem geri alınamaz."))
        {
            Change(_appointments.MarkNoShowAsync);
        }
    }

    private void Change(Func<Guid, CancellationToken, Task> change)
    {
        if (SelectedAppointment is { } appointment)
        {
            Execute(async cancellationToken =>
            {
                try
                {
                    await change(appointment.Id, cancellationToken);
                }
                finally
                {
                    // Also after a rejected change the list shows what the database holds.
                    await LoadDataAsync(cancellationToken);
                }
            });
        }
    }

    private void OpenRecord()
    {
        if (SelectedAppointment is not { } appointment || !btnOpen.Enabled)
        {
            return;
        }

        Execute(async cancellationToken =>
        {
            var id = appointment.Type == AppointmentType.TherapySession
                ? await _treatments.FindByAppointmentAsync(appointment.Id, cancellationToken)
                    ?? throw new DomainException("Bu randevuya bağlı bir tedavi planı bulunamadı.")
                : await _treatments.OpenConsultationAsync(appointment.Id, cancellationToken);

            // Posted so that the wait panel is gone before the dialog opens.
            BeginInvoke(() =>
            {
                using var form = _dialogs.Create<TreatmentForm>(new TreatmentTarget(id));
                form.ShowDialog(FindForm());
                Reload();
            });
        });
    }

    private sealed class TodayRow(AppointmentDto appointment)
    {
        public AppointmentDto Appointment { get; } = appointment;

        public string Time { get; } = ClinicTime.ToLocal(appointment.StartAt).ToString("HH:mm");

        public string PatientName => Appointment.PatientName;

        public string DoctorName => Appointment.DoctorName;

        public AppointmentType Type => Appointment.Type;

        public AppointmentStatus Status => Appointment.Status;

        public string? Reason => Appointment.Reason;
    }
}
