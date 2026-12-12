using Clinora.Business.Dtos;
using Clinora.Business.Security;
using Clinora.Business.Services;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;
using Clinora.UI.Common;
using Clinora.UI.Modules.Treatments;
using DevExpress.Utils.Menu;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraScheduler;
using AppointmentStatus = Clinora.Entities.Enums.AppointmentStatus;
using AppointmentType = Clinora.Entities.Enums.AppointmentType;

namespace Clinora.UI.Modules.Scheduling;

/// <summary>Calendar of all appointments. Every change goes through the conflict checks.</summary>
public partial class SchedulerModule : BaseModuleControl, ICreatesRecords
{
    private const string IdField = "ClinicId";

    private readonly IAppointmentService _appointments;
    private readonly IDoctorService _doctors;
    private readonly ITreatmentService _treatments;
    private readonly IUserSessionContext _session;
    private readonly IDialogFactory _dialogs;
    private Dictionary<Guid, AppointmentDto> _loaded = [];
    private IReadOnlyList<DoctorDto> _doctorList = [];
    private bool _ready;

    public SchedulerModule(
        IAppointmentService appointments,
        IDoctorService doctors,
        ITreatmentService treatments,
        IUserSessionContext session,
        IDialogFactory dialogs,
        ExceptionPresenter presenter)
    {
        _appointments = appointments;
        _doctors = doctors;
        _treatments = treatments;
        _session = session;
        _dialogs = dialogs;
        InitializeComponent();
        Attach(presenter);
        ConfigureScheduler();

        btnNew.Click += (_, _) => CreateNew();
        btnDay.Click += (_, _) => SwitchView(SchedulerViewType.Day);
        btnWeek.Click += (_, _) => SwitchView(SchedulerViewType.WorkWeek);
        btnMonth.Click += (_, _) => SwitchView(SchedulerViewType.Month);
        btnRefresh.Click += (_, _) => Reload();
        listDoctors.ItemCheck += (_, _) => ReloadIfReady();
        itemListDoctors.TextLocation = DevExpress.Utils.Locations.Top;
    }

    private void ConfigureScheduler()
    {
        var mappings = dataStorage.Appointments.Mappings;
        mappings.Start = nameof(CalendarItem.Start);
        mappings.End = nameof(CalendarItem.End);
        mappings.Subject = nameof(CalendarItem.Subject);
        mappings.Description = nameof(CalendarItem.Description);
        mappings.ResourceId = nameof(CalendarItem.DoctorId);
        dataStorage.Appointments.CustomFieldMappings.Add(
            new AppointmentCustomFieldMapping(IdField, nameof(CalendarItem.Id)));
        dataStorage.Resources.Mappings.Id = nameof(CalendarResource.Id);
        dataStorage.Resources.Mappings.Caption = nameof(CalendarResource.Caption);

        // Built-in editing paths that would bypass the business rules are switched off.
        var options = schedulerControl.OptionsCustomization;
        options.AllowAppointmentDelete = UsedAppointmentType.None;
        options.AllowAppointmentCopy = UsedAppointmentType.None;
        options.AllowInplaceEditor = UsedAppointmentType.None;

        schedulerControl.Start = DateTime.Today;
        schedulerControl.DayView.WorkTime = new WorkTimeInterval(TimeSpan.FromHours(9), TimeSpan.FromHours(17));
        schedulerControl.WorkWeekView.WorkTime = schedulerControl.DayView.WorkTime;
        // The views come without a time column; without it no slot can be read off the screen.
        foreach (var view in new[] { schedulerControl.DayView, schedulerControl.WorkWeekView })
        {
            if (view.TimeRulers.Count == 0)
            {
                view.TimeRulers.Add(new TimeRuler());
            }
        }

        schedulerControl.DayView.TopRowTime = TimeSpan.FromHours(9);
        schedulerControl.WorkWeekView.TopRowTime = TimeSpan.FromHours(9);

        schedulerControl.EditAppointmentFormShowing += OnEditFormShowing;
        schedulerControl.AppointmentDrop += (_, e) =>
        {
            e.Allow = false;
            SaveMove(e.EditedAppointment);
        };
        schedulerControl.AppointmentResized += (_, e) =>
        {
            e.Allow = false;
            SaveMove(e.EditedAppointment);
        };
        schedulerControl.PopupMenuShowing += OnMenuShowing;
        schedulerControl.AppointmentViewInfoCustomizing += OnAppointmentPainting;
        schedulerControl.VisibleIntervalChanged += (_, _) => ReloadIfReady();
    }

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        if (!_ready)
        {
            _doctorList = await _doctors.ListAsync(cancellationToken);
            var own = _session.Current?.DoctorId;
            foreach (var doctor in _doctorList)
            {
                // A doctor starts with the own calendar, everyone else sees all.
                listDoctors.Items.Add(
                    doctor.Id, doctor.DisplayName, own is null || own == doctor.Id ? CheckState.Checked : CheckState.Unchecked, true);
            }

            // The work week has no weekend: on a Saturday or Sunday the day itself is shown, so today's
            // appointments are not hidden behind last week.
            SwitchView(DateTime.Today.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday
                ? SchedulerViewType.Day
                : SchedulerViewType.WorkWeek);
            schedulerControl.Start = DateTime.Today;
            _ready = true;
        }

        var selected = listDoctors.Items.Cast<CheckedListBoxItem>()
            .Where(i => i.CheckState == CheckState.Checked)
            .Select(i => (Guid)i.Value)
            .ToList();

        var interval = schedulerControl.ActiveView.GetVisibleIntervals();
        var from = ToUtc(interval.Start);
        var appointments = selected.Count == 0
            ? []
            : await _appointments.GetCalendarAsync(from, ToUtc(interval.End), selected, cancellationToken);

        _loaded = appointments.ToDictionary(a => a.Id);
        dataStorage.Resources.DataSource = _doctorList
            .Where(d => selected.Contains(d.Id))
            .Select(d => new CalendarResource(d.Id, d.DisplayName))
            .ToList();
        dataStorage.Appointments.DataSource = appointments
            .Where(a => a.Status != AppointmentStatus.Cancelled)
            .Select(a => new CalendarItem(a))
            .ToList();
    }

    private void ReloadIfReady()
    {
        if (_ready)
        {
            Reload();
        }
    }

    private void SwitchView(SchedulerViewType view)
    {
        schedulerControl.ActiveViewType = view;
        schedulerControl.GroupType = view == SchedulerViewType.Day ? SchedulerGroupType.Resource : SchedulerGroupType.None;
        ReloadIfReady();
    }

    private Guid? CurrentDoctor() => _session.Current?.DoctorId;

    private AppointmentDto? Find(DevExpress.XtraScheduler.Appointment appointment)
        => appointment.CustomFields[IdField] is Guid id && _loaded.TryGetValue(id, out var found) ? found : null;

    private AppointmentDto? Selected()
        => schedulerControl.SelectedAppointments.Count > 0 ? Find(schedulerControl.SelectedAppointments[0]) : null;

    private void OnEditFormShowing(object sender, AppointmentFormEventArgs e)
    {
        e.Handled = true;
        var existing = Find(e.Appointment);
        OpenEditor(existing is not null
            ? new AppointmentDraft(existing, null, null)
            : new AppointmentDraft(
                null, e.Appointment.ResourceId as Guid? ?? CurrentDoctor(), e.Appointment.Start));
    }

    public void CreateNew() => OpenEditor(new AppointmentDraft(null, CurrentDoctor(), null));

    private void OpenEditor(AppointmentDraft draft)
    {
        using var form = _dialogs.Create<AppointmentEditForm>(draft);
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
        {
            Reload();
        }
    }

    /// <summary>Saves a drag or resize; a conflict is explained and the old position restored.</summary>
    private void SaveMove(DevExpress.XtraScheduler.Appointment edited)
    {
        if (Find(edited) is not { } current)
        {
            return;
        }

        var model = new AppointmentEditModel
        {
            Id = current.Id,
            PatientId = current.PatientId,
            DoctorId = edited.ResourceId as Guid? ?? current.DoctorId,
            StartAt = ToUtc(edited.Start),
            EndAt = ToUtc(edited.End),
            Type = current.Type,
            Reason = current.Reason,
            Version = current.Version,
        };
        Apply(token => _appointments.SaveAsync(model, token));
    }

    private void OnMenuShowing(object sender, PopupMenuShowingEventArgs e)
    {
        e.Menu.Items.Clear();
        if (e.Menu.Id != SchedulerMenuItemId.AppointmentMenu || Selected() is not { } appointment)
        {
            e.Menu.Items.Add(new DXMenuItem("Yeni randevu", (_, _) => OpenEditor(new AppointmentDraft(
                null, schedulerControl.SelectedResource.Id as Guid? ?? CurrentDoctor(),
                schedulerControl.SelectedInterval.Start))));
            return;
        }

        var open = appointment.Status is AppointmentStatus.Scheduled or AppointmentStatus.Confirmed;
        Add(e, "Düzenle", true, () => OpenEditor(new AppointmentDraft(appointment, null, null)));
        Add(e, "Onayla", appointment.Status == AppointmentStatus.Scheduled,
            () => Apply(t => _appointments.ConfirmAsync(appointment.Id, t)));
        var local = ClinicTime.ToLocal(appointment.StartAt);
        var future = local.Date > ClinicTime.ToLocal(DateTime.UtcNow).Date;
        Add(e, "Hasta geldi", open && !future, () => Apply(t => _appointments.CheckInAsync(appointment.Id, t)));
        Add(e, "Gelmedi", open && appointment.StartAt <= DateTime.UtcNow, () =>
        {
            if (GridHelpers.Confirm(this, "Hasta gelmedi olarak işaretlensin mi? Bu işlem geri alınamaz."))
            {
                Apply(t => _appointments.MarkNoShowAsync(appointment.Id, t));
            }
        });
        if (appointment.Type == AppointmentType.TherapySession)
        {
            Add(e, "Tedavi planını aç", _session.Has(Permission.ViewClinical), () => OpenPlan(appointment.Id));
        }
        else
        {
            Add(e, "Muayeneyi aç",
                _session.Current?.DoctorId == appointment.DoctorId && appointment.Status != AppointmentStatus.NoShow,
                () =>
                {
                    if (!future || GridHelpers.Confirm(
                            this, $"Bu randevu {local:dd.MM.yyyy HH:mm} tarihinde. Muayene şimdiden açılsın mı?"))
                    {
                        OpenConsultation(appointment.Id);
                    }
                });
        }
        Add(e, "İptal et", open || appointment.Status == AppointmentStatus.CheckedIn, () =>
        {
            if (Prompts.AskReason(FindForm(), "Randevu iptali") is { } reason)
            {
                Apply(t => _appointments.CancelAsync(appointment.Id, reason, t));
            }
        });
    }

    private static void Add(PopupMenuShowingEventArgs e, string caption, bool enabled, Action action)
        => e.Menu.Items.Add(new DXMenuItem(caption, (_, _) => action()) { Enabled = enabled });

    private void OpenConsultation(Guid appointmentId)
        => Execute(async cancellationToken =>
            ShowRecord(await _treatments.OpenConsultationAsync(appointmentId, cancellationToken)));

    private void OpenPlan(Guid appointmentId)
        => Execute(async cancellationToken =>
            ShowRecord(await _treatments.FindByAppointmentAsync(appointmentId, cancellationToken)
                ?? throw new DomainException("Bu randevuya bağlı bir tedavi planı bulunamadı.")));

    private void ShowRecord(Guid treatmentId)
    {
        // Posted so that the wait overlay is closed before the dialog opens.
        BeginInvoke(() =>
        {
            using var form = _dialogs.Create<TreatmentForm>(new TreatmentTarget(treatmentId));
            form.ShowDialog(FindForm());
            Reload();
        });
    }

    private void Apply(Func<CancellationToken, Task> change)
        => Execute(async cancellationToken =>
        {
            try
            {
                await change(cancellationToken);
            }
            finally
            {
                // The calendar always shows what the database holds, also after a rejected change.
                await LoadDataAsync(cancellationToken);
            }
        });

    private void OnAppointmentPainting(object sender, AppointmentViewInfoCustomizingEventArgs e)
    {
        if (Find(e.ViewInfo.Appointment) is not { } appointment)
        {
            return;
        }

        e.ViewInfo.Appearance.BackColor = StatusColors.Of(appointment.Status) ?? e.ViewInfo.Appearance.BackColor;
    }

    private static DateTime ToUtc(DateTime local)
        => ClinicTime.ToUtc(DateOnly.FromDateTime(local), TimeOnly.FromDateTime(local));

    private sealed record CalendarResource(Guid Id, string Caption);

    private sealed class CalendarItem(AppointmentDto source)
    {
        public Guid Id { get; } = source.Id;

        public Guid DoctorId { get; set; } = source.DoctorId;

        public DateTime Start { get; set; } = ClinicTime.ToLocal(source.StartAt);

        public DateTime End { get; set; } = ClinicTime.ToLocal(source.EndAt);

        public string Subject { get; set; } = $"{source.PatientName} ({Captions.Of(source.Status)})";

        public string Description { get; set; } = $"{Captions.Of(source.Type)} - {source.DoctorName}";
    }
}
