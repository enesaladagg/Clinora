using Clinora.Business.Dtos;
using Clinora.Business.Security;
using Clinora.Business.Services;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Scheduling;

/// <summary>
/// What the appointment dialog starts with. Times are clinic local. A referral sends the patient of an
/// examination to another doctor.
/// </summary>
public sealed record AppointmentDraft(
    AppointmentDto? Existing, Guid? DoctorId, DateTime? Start, Guid? PatientId = null, AppointmentType? Type = null,
    bool Referral = false);

public partial class AppointmentEditForm : BaseEditForm
{
    private readonly IAppointmentService _appointments;
    private readonly IDoctorService _doctors;
    private readonly IDepartmentService _departments;
    private readonly IUserSessionContext _session;
    private readonly AppointmentDraft _draft;
    private readonly Dictionary<Guid, int> _durations = [];
    private IReadOnlyList<TimeSlot> _slots = [];
    private CancellationTokenSource? _advice;
    private bool _ready;
    private readonly PatientPicker _picker;

    public AppointmentEditForm(
        IAppointmentService appointments,
        IPatientService patients,
        IDoctorService doctors,
        IDepartmentService departments,
        IUserSessionContext session,
        ExceptionPresenter presenter,
        AppointmentDraft draft)
    {
        _appointments = appointments;
        _doctors = doctors;
        _departments = departments;
        _session = session;
        _draft = draft;
        InitializeComponent();
        MarkRequired(searchPatient, lookDoctor, dateDay, timeStart, spinMinutes, lookType);
        Attach(presenter);
        _picker = new PatientPicker(searchPatient, searchPatientView, patients, showNationalId: true);
        FormClosed += (_, _) => _picker.Dispose();

        Prompts.UseHourMinute(timeStart);
        labelConflicts.Appearance.ForeColor = DevExpress.LookAndFeel.DXSkinColors.ForeColors.Critical;
        labelConflicts.Appearance.Options.UseForeColor = true;
        btnSave.Click += OnSave;
        btnCancel.DialogResult = DialogResult.Cancel;
        CancelButton = btnCancel;
        AcceptButton = btnSave;
        lookDoctor.EditValueChanged += OnDoctorChanged;
        dateDay.EditValueChanged += (_, _) => _ = RefreshAdviceAsync();
        timeStart.EditValueChanged += (_, _) => _ = RefreshAdviceAsync();
        spinMinutes.EditValueChanged += (_, _) => _ = RefreshAdviceAsync();
        searchPatient.EditValueChanged += (_, _) => _ = RefreshAdviceAsync();
        listSlots.SelectedIndexChanged += OnSlotPicked;
    }

    protected override string HeaderHint => _draft.Referral
        ? "Hekimin yalnızca boş saatleri görünür"
        : "Çakışma ve çalışma saati siz seçerken denetlenir";

    protected override string SavedText => _draft.Referral ? "Yönlendirme randevusu verildi" : "Randevu kaydedildi";

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        await _picker.LoadAsync(cancellationToken);
        await _picker.EnsureAsync(_draft.Existing?.PatientId ?? _draft.PatientId, cancellationToken);

        var departments = (await _departments.ListAsync(cancellationToken)).ToDictionary(d => d.Id);
        var doctors = await _doctors.ListAsync(cancellationToken);
        foreach (var doctor in doctors)
        {
            _durations[doctor.Id] = departments[doctor.DepartmentId].DefaultAppointmentMinutes;
        }

        // A doctor books only for the patient of the examination: with themselves, or as a referral with a colleague.
        var restricted = !_session.Has(Permission.ManageAppointments);
        var own = _session.Current?.DoctorId;
        searchPatient.ReadOnly = restricted;
        lookDoctor.ReadOnly = restricted && !_draft.Referral;
        var byName = StringComparer.Create(TurkishText.Culture, ignoreCase: true);
        Captions.Bind(lookDoctor, _draft.Referral
            ? doctors.Where(d => d.Id != own)
                .OrderBy(d => d.DepartmentName, byName).ThenBy(d => d.FullName, byName)
                .Select(d => new Option(d.Id, $"{d.DepartmentName} · {d.DisplayName}")).ToList()
            : doctors.Where(d => !restricted || d.Id == own).Select(d => new Option(d.Id, d.DisplayName)).ToList());

        var existing = _draft.Existing;
        var start = existing is not null
            ? ClinicTime.ToLocal(existing.StartAt)
            : _draft.Start ?? DateTime.Today.AddDays(1).AddHours(9);
        searchPatient.EditValue = existing?.PatientId ?? _draft.PatientId;
        lookDoctor.EditValue = existing?.DoctorId ?? _draft.DoctorId;
        // Sessions are planned from their therapy plan, so the type cannot be picked or changed here.
        var isSession = existing?.Type == AppointmentType.TherapySession;
        Captions.Bind(lookType, Captions.OptionsOf<AppointmentType>()
            .Where(o => isSession || !Equals(o.Value, AppointmentType.TherapySession))
            .ToList());
        lookType.ReadOnly = isSession;
        lookType.EditValue = existing?.Type ?? _draft.Type ?? AppointmentType.Consultation;
        memoReason.Text = _draft.Referral ? $"Yönlendiren: {_session.Current?.DisplayName}" : existing?.Reason;
        dateDay.EditValue = start.Date;
        timeStart.EditValue = start;
        spinMinutes.EditValue = existing is not null
            ? (int)(existing.EndAt - existing.StartAt).TotalMinutes
            : DurationOfSelectedDoctor();
        Text = _draft.Referral ? "Başka Hekime Yönlendir" : existing is null ? "Yeni Randevu" : "Randevu Düzenle";

        _ready = true;
        await RefreshAdviceAsync();
    }

    private int DurationOfSelectedDoctor()
        => lookDoctor.EditValue is Guid id && _durations.TryGetValue(id, out var minutes) ? minutes : 20;

    private void OnDoctorChanged(object? sender, EventArgs e)
    {
        if (_ready && _draft.Existing is null)
        {
            spinMinutes.EditValue = DurationOfSelectedDoctor();
        }

        _ = RefreshAdviceAsync();
    }

    private AppointmentEditModel BuildModel()
    {
        var start = Prompts.ToUtc(dateDay.EditValue, timeStart.EditValue);
        var minutes = spinMinutes.EditValue is null ? 0 : Convert.ToInt32(spinMinutes.EditValue);
        return new AppointmentEditModel
        {
            Id = _draft.Existing?.Id,
            PatientId = searchPatient.EditValue as Guid? ?? Guid.Empty,
            DoctorId = lookDoctor.EditValue as Guid? ?? Guid.Empty,
            StartAt = start,
            EndAt = start.AddMinutes(minutes),
            Type = lookType.EditValue is AppointmentType type ? type : AppointmentType.Consultation,
            Reason = memoReason.Text,
            Version = _draft.Existing?.Version ?? 0,
        };
    }

    /// <summary>Updates free slots and conflict warnings while the user is choosing.</summary>
    private async Task RefreshAdviceAsync()
    {
        if (!_ready || lookDoctor.EditValue is not Guid doctorId || dateDay.EditValue is not DateTime day)
        {
            return;
        }

        // Only the answer to the latest choice is shown.
        var current = new CancellationTokenSource();
        var previous = Interlocked.Exchange(ref _advice, current);
        if (previous is not null)
        {
            await previous.CancelAsync();
            previous.Dispose();
        }

        try
        {
            var token = current.Token;
            _slots = await _appointments.FindFreeSlotsAsync(doctorId, DateOnly.FromDateTime(day), token);
            var model = BuildModel();
            var conflicts = model.PatientId == Guid.Empty || model.EndAt <= model.StartAt
                ? []
                : await _appointments.CheckAsync(model, token);

            ShowSlots(model.StartAt);
            labelConflicts.Text = conflicts.Count == 0 ? " " : string.Join("  ", conflicts.Select(c => c.Message));
        }
        catch (OperationCanceledException)
        {
            // Superseded by a newer choice.
        }
        catch (ObjectDisposedException)
        {
            // The dialog closed while the advice was being computed.
        }
        catch (Exception exception) when (exception is Clinora.Entities.Exceptions.DomainException
                                              or FluentValidation.ValidationException)
        {
            labelConflicts.Text = exception.Message;
        }
    }

    private bool _fillingSlots;

    /// <summary>Lists the free times and marks the one in the time box, so both always say the same.</summary>
    private void ShowSlots(DateTime startAt)
    {
        _fillingSlots = true;
        try
        {
            listSlots.Items.Clear();
            listSlots.Items.AddRange(_slots
                .Select(s => (object)ClinicTime.ToLocal(s.StartAt).ToString("HH:mm", TurkishText.Culture))
                .ToArray());
            listSlots.SelectedIndex = _slots.ToList().FindIndex(s => s.StartAt == startAt);
        }
        finally
        {
            _fillingSlots = false;
        }
    }

    private void OnSlotPicked(object? sender, EventArgs e)
    {
        var index = _fillingSlots ? -1 : listSlots.SelectedIndex;
        if (index >= 0 && index < _slots.Count)
        {
            timeStart.EditValue = ClinicTime.ToLocal(_slots[index].StartAt);
        }
    }

    private void OnSave(object? sender, EventArgs e)
    {
        var model = BuildModel();
        var fields = new Dictionary<string, Control>
        {
            [nameof(AppointmentEditModel.PatientId)] = searchPatient,
            [nameof(AppointmentEditModel.DoctorId)] = lookDoctor,
            [nameof(AppointmentEditModel.StartAt)] = timeStart,
            [nameof(AppointmentEditModel.EndAt)] = spinMinutes,
            [nameof(AppointmentEditModel.Type)] = lookType,
            [nameof(AppointmentEditModel.Reason)] = memoReason,
        };
        Save(errorProvider, fields, cancellationToken => _appointments.SaveAsync(model, cancellationToken));
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _ready = false;
        _advice?.Cancel();
        _advice?.Dispose();
        _advice = null;
        base.OnFormClosed(e);
    }
}
