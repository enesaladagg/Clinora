using Clinora.Business.Dtos;
using Clinora.Business.Services;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Scheduling;

/// <summary>What the appointment dialog starts with. Times are clinic local.</summary>
public sealed record AppointmentDraft(
    AppointmentDto? Existing, Guid? DoctorId, DateTime? Start, Guid? PatientId = null);

public partial class AppointmentEditForm : BaseEditForm
{
    private readonly IAppointmentService _appointments;
    private readonly IPatientService _patients;
    private readonly IDoctorService _doctors;
    private readonly IDepartmentService _departments;
    private readonly AppointmentDraft _draft;
    private readonly Dictionary<Guid, int> _durations = [];
    private IReadOnlyList<TimeSlot> _slots = [];
    private CancellationTokenSource? _advice;
    private bool _ready;

    public AppointmentEditForm(
        IAppointmentService appointments,
        IPatientService patients,
        IDoctorService doctors,
        IDepartmentService departments,
        ExceptionPresenter presenter,
        AppointmentDraft draft)
    {
        _appointments = appointments;
        _patients = patients;
        _doctors = doctors;
        _departments = departments;
        _draft = draft;
        InitializeComponent();
        Attach(presenter);

        Prompts.UseHourMinute(timeStart);
        labelConflicts.Appearance.ForeColor = DevExpress.LookAndFeel.DXSkinColors.ForeColors.Critical;
        labelConflicts.Appearance.Options.UseForeColor = true;
        btnSave.Click += OnSave;
        btnCancel.DialogResult = DialogResult.Cancel;
        CancelButton = btnCancel;
        lookDoctor.EditValueChanged += OnDoctorChanged;
        dateDay.EditValueChanged += (_, _) => _ = RefreshAdviceAsync();
        timeStart.EditValueChanged += (_, _) => _ = RefreshAdviceAsync();
        spinMinutes.EditValueChanged += (_, _) => _ = RefreshAdviceAsync();
        searchPatient.EditValueChanged += (_, _) => _ = RefreshAdviceAsync();
        listSlots.DoubleClick += OnSlotPicked;
    }

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        var patients = await _patients.SearchAsync(null, take: 500, cancellationToken: cancellationToken);
        searchPatient.Properties.DataSource = patients.ToList();
        searchPatient.Properties.ValueMember = nameof(PatientListItem.Id);
        searchPatient.Properties.DisplayMember = nameof(PatientListItem.FullName);
        searchPatientView.Columns.Clear();
        searchPatientView.Columns.AddVisible(nameof(PatientListItem.FullName), "Ad Soyad");
        searchPatientView.Columns.AddVisible(nameof(PatientListItem.ProtocolNumber), "Protokol");
        searchPatientView.Columns.AddVisible(nameof(PatientListItem.NationalId), "T.C. No");

        var departments = (await _departments.ListAsync(cancellationToken)).ToDictionary(d => d.Id);
        var doctors = await _doctors.ListAsync(cancellationToken);
        foreach (var doctor in doctors)
        {
            _durations[doctor.Id] = departments[doctor.DepartmentId].DefaultAppointmentMinutes;
        }

        Captions.Bind(lookDoctor, doctors.Select(d => new Option(d.Id, d.DisplayName)).ToList());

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
        lookType.EditValue = existing?.Type ?? AppointmentType.Consultation;
        memoReason.Text = existing?.Reason;
        dateDay.EditValue = start.Date;
        timeStart.EditValue = start;
        spinMinutes.EditValue = existing is not null
            ? (int)(existing.EndAt - existing.StartAt).TotalMinutes
            : DurationOfSelectedDoctor();
        Text = existing is null ? "Yeni Randevu" : "Randevu Düzenle";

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

            listSlots.Items.Clear();
            listSlots.Items.AddRange(_slots
                .Select(s => (object)ClinicTime.ToLocal(s.StartAt).ToString("HH:mm", TurkishText.Culture))
                .ToArray());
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

    private void OnSlotPicked(object? sender, EventArgs e)
    {
        var index = listSlots.SelectedIndex;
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
