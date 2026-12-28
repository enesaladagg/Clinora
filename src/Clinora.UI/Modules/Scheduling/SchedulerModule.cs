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
using DevExpress.XtraLayout.Utils;
using DevExpress.XtraScheduler;
using AppointmentStatus = Clinora.Entities.Enums.AppointmentStatus;
using AppointmentType = Clinora.Entities.Enums.AppointmentType;

namespace Clinora.UI.Modules.Scheduling;

/// <summary>
/// Calendar of the clinic for the front desk and of the own appointments for a doctor.
/// Every change goes through the conflict checks.
/// </summary>
public partial class SchedulerModule : BaseModuleControl, ICreatesRecords
{
    private const string IdField = "ClinicId";

    private readonly IAppointmentService _appointments;
    private readonly IDoctorService _doctors;
    private readonly IDepartmentService _departments;
    private readonly ITreatmentService _treatments;
    private readonly IUserSessionContext _session;
    private readonly IDialogFactory _dialogs;
    private Dictionary<Guid, AppointmentDto> _loaded = [];
    private IReadOnlyList<DoctorDto> _doctorList = [];
    private Dictionary<Guid, int> _departmentColors = [];
    private bool _ready;

    public SchedulerModule(
        IAppointmentService appointments,
        IDoctorService doctors,
        IDepartmentService departments,
        ITreatmentService treatments,
        IUserSessionContext session,
        IDialogFactory dialogs,
        ExceptionPresenter presenter)
    {
        _appointments = appointments;
        _doctors = doctors;
        _departments = departments;
        _treatments = treatments;
        _session = session;
        _dialogs = dialogs;
        InitializeComponent();
        Attach(presenter);
        ConfigureScheduler();
        AppointmentStatus[] shown =
            [AppointmentStatus.Scheduled, AppointmentStatus.Confirmed, AppointmentStatus.CheckedIn, AppointmentStatus.Completed, AppointmentStatus.NoShow];
        labelHint.Show(shown.Select(s => (Captions.Of(s), StatusTones.Mark(s))).ToList());

        btnNew.Click += (_, _) => CreateNew();
        btnDay.Click += (_, _) => SwitchView(SchedulerViewType.Day);
        btnWeek.Click += (_, _) => SwitchView(SchedulerViewType.WorkWeek);
        btnMonth.Click += (_, _) => SwitchView(SchedulerViewType.Month);
        btnRefresh.Click += (_, _) => Reload();
        listDoctors.ItemCheck += (_, _) => ReloadIfReady();
        itemListDoctors.TextLocation = DevExpress.Utils.Locations.Top;
        if (!WholeClinic)
        {
            ShowOwnCalendarOnly();
        }
    }

    /// <summary>The front desk books for every doctor; a doctor books from the examination instead.</summary>
    private bool WholeClinic => _session.Has(Permission.ManageAppointments);

    private void ShowOwnCalendarOnly()
    {
        itemBtnNew.Visibility = LayoutVisibility.Never;
        itemListDoctors.Visibility = LayoutVisibility.Never;
        itemDateNavigator.OptionsTableLayoutItem.RowIndex = 0;
        itemDateNavigator.OptionsTableLayoutItem.RowSpan = 2;
        schedulerControl.OptionsCustomization.AllowAppointmentCreate = UsedAppointmentType.None;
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

        dataStorage.Resources.Mappings.Color = nameof(CalendarResource.Back);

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

        foreach (var view in new DayView[] { schedulerControl.DayView, schedulerControl.WorkWeekView })
        {
            view.ShowAllDayArea = false;
            view.AppointmentDisplayOptions.StatusDisplayType = AppointmentStatusDisplayType.Never;
            view.AppointmentDisplayOptions.StartTimeVisibility = AppointmentTimeVisibility.Never;
            view.AppointmentDisplayOptions.EndTimeVisibility = AppointmentTimeVisibility.Never;
            // Drawn at the real time: rounded to half hours, 10:30-11:15 and 11:15-12:00 would look like a double booking.
            view.AppointmentDisplayOptions.SnapToCellsMode = AppointmentSnapToCellsMode.Never;
        }

        // Rows of a quarter of an hour: the shortest visit is still tall enough for the name of the patient.
        schedulerControl.DayView.TimeScale = TimeSpan.FromMinutes(15);
        schedulerControl.WorkWeekView.TimeScale = TimeSpan.FromMinutes(15);
        schedulerControl.DayView.ShowDayHeaders = false;
        schedulerControl.ResourceNavigator.Visibility = ResourceNavigatorVisibility.Never;
        schedulerControl.OptionsView.ResourceHeaders.Height = LogicalToDeviceUnits(46);
        schedulerControl.CustomDrawAppointmentBackground += OnDrawAppointment;
        schedulerControl.CustomDrawResourceHeader += OnDrawResource;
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
        schedulerControl.InitAppointmentDisplayText += OnAppointmentText;
        schedulerControl.VisibleIntervalChanged += (_, _) => ReloadIfReady();
    }

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        if (!_ready)
        {
            var own = _session.Current?.DoctorId;
            _doctorList = (await _doctors.ListAsync(cancellationToken)).Where(d => WholeClinic || d.Id == own).ToList();
            _departmentColors = (await _departments.ListAsync(cancellationToken)).ToDictionary(d => d.Id, d => d.ColorArgb);
            foreach (var doctor in _doctorList)
            {
                listDoctors.Items.Add(doctor.Id, doctor.DisplayName, CheckState.Checked, true);
            }

            // The work week has no weekend: on a Saturday or Sunday the day itself is shown, so today's
            // appointments are not hidden behind last week.
            // Side by side doctors are only readable in the day view, so the front desk starts there.
            SwitchView(WholeClinic || DateTime.Today.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday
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
            .Select(d => new CalendarResource(d))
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
        ClinoraTheme.Choose(
            view switch { SchedulerViewType.Day => btnDay, SchedulerViewType.Month => btnMonth, _ => btnWeek },
            btnDay, btnWeek, btnMonth);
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
        if (existing is null && !WholeClinic)
        {
            return;
        }

        OpenEditor(existing is not null
            ? new AppointmentDraft(existing, null, null)
            : new AppointmentDraft(
                null, e.Appointment.ResourceId as Guid? ?? CurrentDoctor(), e.Appointment.Start));
    }

    public void CreateNew()
    {
        if (WholeClinic)
        {
            OpenEditor(new AppointmentDraft(null, CurrentDoctor(), null));
        }
    }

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
            if (WholeClinic)
            {
                e.Menu.Items.Add(new DXMenuItem("Yeni randevu", (_, _) => OpenEditor(new AppointmentDraft(
                    null, schedulerControl.SelectedResource.Id as Guid? ?? CurrentDoctor(),
                    schedulerControl.SelectedInterval.Start))));
            }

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
                _session.Current?.DoctorId == appointment.DoctorId && !future && appointment.Status != AppointmentStatus.NoShow,
                () => OpenConsultation(appointment.Id));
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

        e.ViewInfo.Appearance.BackColor = StatusTones.Of(appointment.Status)?.Back ?? e.ViewInfo.Appearance.BackColor;
    }

    /// <summary>
    /// With all doctors side by side a column is too narrow for a full name: a cut "Fatma De" becomes
    /// "Fatma D.". The colour already tells the status, so the second line keeps only the type.
    /// </summary>
    private void OnAppointmentText(object sender, AppointmentDisplayTextEventArgs e)
    {
        if (schedulerControl.ActiveViewType != SchedulerViewType.Day || dataStorage.Resources.Count <= RoomyColumns
            || Find(e.Appointment) is not { } appointment)
        {
            return;
        }

        e.Description = Captions.Of(appointment.Type);
        if (e.Appointment.Duration < TimeSpan.FromMinutes(30))
        {
            e.Text = BriefName(appointment.PatientName);
        }
    }

    private const int RoomyColumns = 4;

    private static string BriefName(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length < 2 ? name : $"{parts[0]} {parts[^1][0]}.";
    }

    private static DateTime ToUtc(DateTime local)
        => ClinicTime.ToUtc(DateOnly.FromDateTime(local), TimeOnly.FromDateTime(local));

    /// <summary>A bar in the status colour on the left edge; the soft fill alone is too quiet on a busy day.</summary>
    private void OnDrawAppointment(object sender, CustomDrawObjectEventArgs e)
    {
        if (e.ObjectInfo is not DevExpress.XtraScheduler.Drawing.AppointmentViewInfo info || Find(info.Appointment) is not { } appointment
            || StatusTones.Of(appointment.Status) is not { } tone)
        {
            return;
        }

        var box = Rectangle.Inflate(e.Bounds, -1, -1);
        BadgePainter.Fill(e.Cache, box, LogicalToDeviceUnits(5), tone.Back, info.Selected ? tone.Fore : null);
        e.Cache.FillRectangle(StatusTones.Mark(appointment.Status), new Rectangle(box.X, box.Y + LogicalToDeviceUnits(3), LogicalToDeviceUnits(3), Math.Max(1, box.Height - LogicalToDeviceUnits(6))));
        e.Handled = true;
    }

    /// <summary>Doctor name with the colour chosen for the department on the department card.</summary>
    private void OnDrawResource(object sender, CustomDrawObjectEventArgs e)
    {
        if (e.ObjectInfo is not DevExpress.XtraScheduler.Drawing.ResourceHeader header
            || _doctorList.FirstOrDefault(d => d.Id == header.Resource.Id as Guid?) is not { } doctor)
        {
            return;
        }

        e.Cache.FillRectangle(ClinoraTheme.Surface, e.Bounds);
        var line = LogicalToDeviceUnits(3);
        var color = ClinoraTheme.DepartmentColor(_departmentColors.GetValueOrDefault(doctor.DepartmentId, ClinoraTheme.Primary.ToArgb()));
        e.Cache.FillRectangle(color, new Rectangle(e.Bounds.X, e.Bounds.Bottom - line, e.Bounds.Width - 1, line));
        using var format = new StringFormat(StringFormatFlags.NoWrap)
        {
            Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter,
        };
        var half = (e.Bounds.Height - line) / 2;
        e.Cache.DrawString(ShortName(doctor.DisplayName), ClinoraTheme.MetaStrong, e.Cache.GetSolidBrush(ClinoraTheme.Ink),
            new Rectangle(e.Bounds.X, e.Bounds.Y + LogicalToDeviceUnits(2), e.Bounds.Width, half), format);
        e.Cache.DrawString(doctor.DepartmentName, ClinoraTheme.Meta, e.Cache.GetSolidBrush(ClinoraTheme.Muted),
            new Rectangle(e.Bounds.X, e.Bounds.Y + half, e.Bounds.Width, half), format);
        e.Handled = true;
    }

    /// <summary>The name without the academic title, which would push it out of a narrow column.</summary>
    private static string ShortName(string name)
        => string.Join(' ', name.Split(' ').Where(w => !w.EndsWith('.')));

    private sealed class CalendarResource(DoctorDto doctor)
    {
        public Guid Id { get; } = doctor.Id;

        public string Caption { get; } = doctor.DisplayName;

        // Every column stays white; colour is reserved for the status of an appointment.
        public int Back { get; } = Color.White.ToArgb();
    }

    private sealed class CalendarItem(AppointmentDto source)
    {
        public Guid Id { get; } = source.Id;

        public Guid DoctorId { get; set; } = source.DoctorId;

        public DateTime Start { get; set; } = ClinicTime.ToLocal(source.StartAt);

        public DateTime End { get; set; } = ClinicTime.ToLocal(source.EndAt);

        public string Subject { get; set; } = source.PatientName;

        public string Description { get; set; } = $"{Captions.Of(source.Status)} · {Captions.Of(source.Type)}";
    }
}
