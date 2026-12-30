using Clinora.Business.AI;
using Clinora.Business.AI.Contracts;
using Clinora.Business.AI.Offline;
using Clinora.Business.Common;
using Clinora.Business.Dtos;
using Clinora.Business.Scheduling;
using Clinora.Business.Security;
using Clinora.DataAccess.UnitOfWork;
using Clinora.Entities.Clinical;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;
using Clinora.Entities.People;
using Clinora.Entities.Scheduling;
using FluentValidation;

namespace Clinora.Business.Services;

public interface ITreatmentService
{
    /// <summary>The records of the signed-in doctor, newest first.</summary>
    Task<IReadOnlyList<TreatmentListItem>> ListAsync(
        TreatmentStatus? status = null, CancellationToken cancellationToken = default);

    Task<TreatmentDetail> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Checks the patient in and opens (or returns) the consultation of an appointment.</summary>
    Task<Guid> OpenConsultationAsync(Guid appointmentId, CancellationToken cancellationToken = default);

    /// <summary>Consultation of a patient who came without an appointment; an open one is reused.</summary>
    Task<Guid> OpenWalkInConsultationAsync(Guid patientId, CancellationToken cancellationToken = default);

    /// <summary>The therapy plan or consultation behind a calendar entry, if any.</summary>
    Task<Guid?> FindByAppointmentAsync(Guid appointmentId, CancellationToken cancellationToken = default);

    /// <summary>False for everyone but a doctor whose department treats in sessions.</summary>
    Task<bool> CanCreateTherapyPlanAsync(CancellationToken cancellationToken = default);

    Task<Guid> CreateTherapyPlanAsync(TherapyPlanModel model, CancellationToken cancellationToken = default);

    Task SaveClinicalDataAsync(ClinicalDataModel model, CancellationToken cancellationToken = default);

    Task StartAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Pauses a plan and releases the calendar slots of its future sessions.</summary>
    Task SuspendAsync(Guid id, string reason, CancellationToken cancellationToken = default);

    Task ResumeAsync(Guid id, CancellationToken cancellationToken = default);

    Task CompleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task CancelAsync(Guid id, string reason, CancellationToken cancellationToken = default);

    /// <summary>Contraindications of a planned procedure for the patient of the plan.</summary>
    Task<RiskAssessmentResult> CheckProcedureAsync(
        Guid treatmentId, string procedureName, CancellationToken cancellationToken = default);

    /// <summary>A critical contraindication is refused; a high one needs a written justification.</summary>
    Task<Guid> ScheduleSessionAsync(SessionScheduleModel model, CancellationToken cancellationToken = default);

    Task CompleteSessionAsync(
        Guid treatmentId, Guid sessionId, int? painScore, string? notes, CancellationToken cancellationToken = default);

    Task MarkSessionMissedAsync(Guid treatmentId, Guid sessionId, CancellationToken cancellationToken = default);

    Task CancelSessionAsync(
        Guid treatmentId, Guid sessionId, string reason, CancellationToken cancellationToken = default);

    /// <summary>Sets the number of sessions of a plan, for example to end it early.</summary>
    Task ChangeSessionCountAsync(Guid treatmentId, int count, CancellationToken cancellationToken = default);
}

internal sealed class TreatmentService : ITreatmentService
{
    private readonly IUnitOfWorkFactory _unitOfWork;
    private readonly IUserSessionContext _session;
    private readonly IValidator<ClinicalDataModel> _clinicalValidator;
    private readonly IValidator<TherapyPlanModel> _planValidator;
    private readonly IValidator<SessionScheduleModel> _sessionValidator;
    private readonly AppointmentConflictDetector _conflicts;
    private readonly TimeProvider _timeProvider;
    private readonly AuditService _audit;
    private readonly PatientContextFactory _contexts;

    public TreatmentService(
        IUnitOfWorkFactory unitOfWork,
        AuditService audit,
        IUserSessionContext session,
        IValidator<ClinicalDataModel> clinicalValidator,
        IValidator<TherapyPlanModel> planValidator,
        IValidator<SessionScheduleModel> sessionValidator,
        AppointmentConflictDetector conflicts,
        PatientContextFactory contexts,
        TimeProvider timeProvider)
    {
        _audit = audit;
        _contexts = contexts;
        _unitOfWork = unitOfWork;
        _session = session;
        _clinicalValidator = clinicalValidator;
        _planValidator = planValidator;
        _sessionValidator = sessionValidator;
        _conflicts = conflicts;
        _timeProvider = timeProvider;
    }

    private DateTime Now => _timeProvider.GetUtcNow().UtcDateTime;

    public async Task<IReadOnlyList<TreatmentListItem>> ListAsync(
        TreatmentStatus? status = null, CancellationToken cancellationToken = default)
    {
        var doctorId = _session.Demand(Permission.ViewClinical).DoctorId;
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var records = await work.ClinicalRecords.ListWithAsync(
            r => r.DoctorId == doctorId && (status == null || r.Status == status),
            cancellationToken,
            r => r.Patient,
            r => r.Doctor,
            r => ((MultiSessionTherapyPlan)r).Sessions);

        return records
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new TreatmentListItem(
                r.Id, r.RecordTypeName, r.PatientId, r.Patient!.FullName, r.Doctor!.DisplayName,
                r.Status, r.DiagnosisName, r.CreatedAt, r.GetProgressPercentage()))
            .ToList();
    }

    public async Task<TreatmentDetail> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ViewClinical);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var record = await work.ClinicalRecords.GetWithDetailsAsync(id, cancellationToken)
            ?? throw new EntityNotFoundException();
        var (patient, context) = await _contexts.CreateAsync(work, record.PatientId, cancellationToken);
        var profile = new MedicalProfile(
            patient.Allergies
                .OrderByDescending(a => a.Severity)
                .Select(a => new AllergyInfo(a.AllergenName, a.Severity))
                .ToList(),
            patient.ChronicConditions.Select(c => c.Name).ToList(),
            context.CurrentMedications.Select(m => m.Name).Distinct().ToList(),
            patient.HasPacemaker);
        var detail = Map(record, profile);
        await _audit.ViewedAsync(nameof(ClinicalRecord), record.Id, cancellationToken);
        return detail;
    }

    public async Task<Guid> OpenWalkInConsultationAsync(
        Guid patientId, CancellationToken cancellationToken = default)
    {
        var session = _session.Demand(Permission.EditClinical);
        var doctorId = session.DoctorId ?? throw new AccessDeniedException();
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        await work.Patients.RequireAsync(patientId, cancellationToken);

        // Only today's unfinished visit is continued; an old one left open must not absorb a new visit.
        var todayStart = ClinicTime.ToUtc(ClinicTime.Today(_timeProvider), TimeOnly.MinValue);
        var open = await work.ClinicalRecords.ListAsync(
            r => r is OutpatientConsultation && r.PatientId == patientId && r.DoctorId == doctorId
                && r.AppointmentId == null && r.Status == TreatmentStatus.InProgress
                && r.StartedAt >= todayStart,
            cancellationToken);
        if (open.Count > 0)
        {
            return open[0].Id;
        }

        var doctor = await work.Repository<Doctor>().RequireAsync(doctorId, cancellationToken);
        var consultation = new OutpatientConsultation
        {
            PatientId = patientId,
            DoctorId = doctorId,
            DepartmentId = doctor.DepartmentId,
        };
        consultation.Start(Now);
        work.ClinicalRecords.Add(consultation);

        await work.CommitAsync(cancellationToken);
        return consultation.Id;
    }

    public async Task<Guid?> FindByAppointmentAsync(
        Guid appointmentId, CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ViewClinical);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var sessions = await work.Repository<TreatmentSession>()
            .ListAsync(s => s.AppointmentId == appointmentId, cancellationToken);
        if (sessions.Count > 0)
        {
            return sessions[0].TreatmentId;
        }

        var records = await work.ClinicalRecords.ListAsync(
            r => r.AppointmentId == appointmentId, cancellationToken);
        return records.Count > 0 ? records[0].Id : null;
    }

    public async Task<Guid> OpenConsultationAsync(Guid appointmentId, CancellationToken cancellationToken = default)
    {
        var session = _session.Demand(Permission.EditClinical);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var appointment = await work.Appointments.RequireAsync(appointmentId, cancellationToken);
        EnsureOwner(session, appointment.DoctorId);

        if (appointment.Type == AppointmentType.TherapySession)
        {
            throw new DomainException("Tedavi seansı için muayene açılmaz; tedavi planını kullanın.");
        }

        var existing = await work.ClinicalRecords.ListAsync(r => r.AppointmentId == appointmentId, cancellationToken);
        if (existing.Count > 0)
        {
            return existing[0].Id;
        }

        if (appointment.CanReschedule)
        {
            // Opening the record also marks the arrival, so it follows the same rule as the front desk.
            AppointmentService.EnsureNotInFuture(appointment, _timeProvider);
            appointment.CheckIn();
        }
        else if (appointment.Status != AppointmentStatus.CheckedIn)
        {
            throw new DomainException("İptal edilmiş veya kapanmış randevu için muayene açılamaz.");
        }

        var doctor = await work.Repository<Doctor>().RequireAsync(appointment.DoctorId, cancellationToken);
        var consultation = new OutpatientConsultation
        {
            PatientId = appointment.PatientId,
            DoctorId = appointment.DoctorId,
            DepartmentId = doctor.DepartmentId,
            AppointmentId = appointment.Id,
        };
        consultation.Start(Now);
        work.ClinicalRecords.Add(consultation);

        await work.CommitAsync(cancellationToken);
        return consultation.Id;
    }

    public async Task<bool> CanCreateTherapyPlanAsync(CancellationToken cancellationToken = default)
    {
        if (!_session.Has(Permission.EditClinical) || _session.Current?.DoctorId is not { } doctorId)
        {
            return false;
        }

        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        return await work.Repository<Doctor>().AnyAsync(
            d => d.Id == doctorId && d.Department!.SupportsMultiSession, cancellationToken);
    }

    public async Task<Guid> CreateTherapyPlanAsync(
        TherapyPlanModel model, CancellationToken cancellationToken = default)
    {
        var session = _session.Demand(Permission.EditClinical);
        await _planValidator.ValidateAndThrowAsync(model, cancellationToken);

        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        await work.Patients.RequireAsync(model.PatientId, cancellationToken);
        var doctorId = session.DoctorId ?? throw new AccessDeniedException();
        var doctor = await work.Repository<Doctor>()
            .FindWithAsync(d => d.Id == doctorId, cancellationToken, d => d.Department)
            ?? throw new EntityNotFoundException();

        if (!doctor.Department!.SupportsMultiSession)
        {
            throw new DomainException($"{doctor.Department.Name} bölümünde seanslı tedavi planı açılamaz.");
        }

        var plan = new MultiSessionTherapyPlan
        {
            PatientId = model.PatientId,
            DoctorId = doctor.Id,
            DepartmentId = doctor.DepartmentId,
            PlannedSessionCount = model.PlannedSessionCount,
            TherapyGoal = model.TherapyGoal.Trim(),
            ChiefComplaint = PersonMapping.Blank(model.ChiefComplaint),
            DiagnosisCode = PersonMapping.Blank(model.DiagnosisCode),
            DiagnosisName = PersonMapping.Blank(model.DiagnosisName),
        };
        work.ClinicalRecords.Add(plan);

        await work.CommitAsync(cancellationToken);
        return plan.Id;
    }

    public async Task SaveClinicalDataAsync(ClinicalDataModel model, CancellationToken cancellationToken = default)
    {
        await _clinicalValidator.ValidateAndThrowAsync(model, cancellationToken);
        await ChangeAsync(model.TreatmentId, (work, record) =>
        {
            record.EnsureEditable();
            work.ClinicalRecords.SetExpectedVersion(record, model.Version);
            record.ChiefComplaint = PersonMapping.Blank(model.ChiefComplaint);
            record.ClinicalNotes = PersonMapping.Blank(model.ClinicalNotes);
            record.DiagnosisCode = PersonMapping.Blank(model.DiagnosisCode);
            record.DiagnosisName = PersonMapping.Blank(model.DiagnosisName);
            record.EpicrisisRtf = model.EpicrisisRtf;
            record.ExaminationFindings = model.Findings;
            if (record is OutpatientConsultation consultation)
            {
                consultation.FollowUpDate = model.FollowUpDate;
            }

            return Task.CompletedTask;
        }, cancellationToken);
    }

    public Task StartAsync(Guid id, CancellationToken cancellationToken = default)
        => ChangeAsync(id, (_, record) =>
        {
            record.Start(Now);
            return Task.CompletedTask;
        }, cancellationToken);

    public Task SuspendAsync(Guid id, string reason, CancellationToken cancellationToken = default)
        => ChangeAsync(id, async (work, record) =>
        {
            record.Suspend(reason);
            if (record is not MultiSessionTherapyPlan plan)
            {
                return;
            }

            foreach (var session in FutureSessions(plan))
            {
                await CancelAppointmentAsync(work, session.AppointmentId, "Tedavi planı askıya alındı.", cancellationToken);
                work.Repository<TreatmentSession>().Remove(session);
            }
        }, cancellationToken);

    public Task ResumeAsync(Guid id, CancellationToken cancellationToken = default)
        => ChangeAsync(id, (_, record) =>
        {
            record.Resume();
            return Task.CompletedTask;
        }, cancellationToken);

    public Task CompleteAsync(Guid id, CancellationToken cancellationToken = default)
        => ChangeAsync(id, async (work, record) =>
        {
            record.Complete(Now);
            if (record.AppointmentId is { } appointmentId)
            {
                var appointment = await work.Appointments.GetByIdAsync(appointmentId, cancellationToken);
                if (appointment?.Status == AppointmentStatus.CheckedIn)
                {
                    appointment.Complete();
                }
            }
        }, cancellationToken);

    public Task CancelAsync(Guid id, string reason, CancellationToken cancellationToken = default)
        => ChangeAsync(id, async (work, record) =>
        {
            if (record is MultiSessionTherapyPlan plan && !plan.IsClosed)
            {
                foreach (var session in plan.Sessions.Where(s => s.Status == SessionStatus.Planned).ToList())
                {
                    plan.CancelSession(session.Id, reason);
                    await CancelAppointmentAsync(work, session.AppointmentId, reason, cancellationToken);
                }
            }

            else if (record.AppointmentId is { } appointmentId)
            {
                // The visit ends with the consultation; otherwise the patient stays "inside" and the
                // appointment can neither be reopened nor closed.
                await CancelAppointmentAsync(
                    work, appointmentId, Shorten($"Muayene iptal edildi: {reason}"), cancellationToken);
            }

            record.Cancel(reason);
        }, cancellationToken);

    public async Task<RiskAssessmentResult> CheckProcedureAsync(
        Guid treatmentId, string procedureName, CancellationToken cancellationToken = default)
    {
        var session = _session.Demand(Permission.EditClinical);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var record = await work.ClinicalRecords.RequireAsync(treatmentId, cancellationToken);
        EnsureOwner(session, record.DoctorId);
        return await AssessProcedureAsync(work, record.PatientId, procedureName, cancellationToken);
    }

    private async Task<RiskAssessmentResult> AssessProcedureAsync(
        IUnitOfWork work, Guid patientId, string procedureName, CancellationToken cancellationToken)
    {
        var (_, context) = await _contexts.CreateAsync(work, patientId, cancellationToken);
        return RiskRuleEngine.Evaluate(new RiskCheckRequest(context, [], [procedureName]));
    }

    public async Task<Guid> ScheduleSessionAsync(
        SessionScheduleModel model, CancellationToken cancellationToken = default)
    {
        await _sessionValidator.ValidateAndThrowAsync(model, cancellationToken);

        var sessionId = Guid.Empty;
        await ChangeAsync(model.TreatmentId, async (work, record) =>
        {
            var plan = AsPlan(record);
            var doctor = await work.Repository<Doctor>()
                .FindWithAsync(d => d.Id == plan.DoctorId, cancellationToken, d => d.Department)
                ?? throw new EntityNotFoundException();
            var endAt = model.StartAt.AddMinutes(doctor.Department!.DefaultAppointmentMinutes);

            // Safety first: a busy hour must not hide that the procedure is dangerous for the patient.
            var risk = await AssessProcedureAsync(work, plan.PatientId, model.ProcedureName, cancellationToken);
            if (risk.OverallSeverity == RiskSeverity.Critical)
            {
                throw new DomainException(
                    $"Bu işlem hastaya uygulanamaz: {risk.Findings[0].ConflictsWith}. {risk.Findings[0].Explanation}");
            }

            string? reason = null;
            if (risk.RequiresAcknowledgement)
            {
                if (string.IsNullOrWhiteSpace(model.RiskAcknowledgementReason))
                {
                    throw new RiskAcknowledgementRequiredException(risk);
                }

                reason = model.RiskAcknowledgementReason.Trim();
                reason = reason[..Math.Min(reason.Length, 300)];
            }

            await _conflicts.EnsureBookableAsync(
                work, plan.DoctorId, plan.PatientId, model.StartAt, endAt, null, cancellationToken);

            // The appointment is seen by the front desk, so it carries only the procedure name;
            // the clinical reason stays with the session.
            var appointment = new Appointment(
                plan.PatientId, plan.DoctorId, model.StartAt, endAt, AppointmentType.TherapySession,
                model.ProcedureName.Trim());
            var session = plan.ScheduleSession(model.StartAt, model.ProcedureName.Trim(), appointment.Id, reason);
            work.Appointments.Add(appointment);
            sessionId = session.Id;
        }, cancellationToken);

        return sessionId;
    }

    private static DateTime? PlannedAt(MultiSessionTherapyPlan plan, Guid sessionId)
        => plan.Sessions.FirstOrDefault(s => s.Id == sessionId)?.PlannedAt;

    public Task CompleteSessionAsync(
        Guid treatmentId, Guid sessionId, int? painScore, string? notes, CancellationToken cancellationToken = default)
        => ChangeAsync(treatmentId, async (work, record) =>
        {
            var plan = AsPlan(record);
            if (PlannedAt(plan, sessionId) is { } day
                && DateOnly.FromDateTime(ClinicTime.ToLocal(day)) > ClinicTime.Today(_timeProvider))
            {
                throw new DomainException("İleri tarihli bir seans yapıldı olarak işaretlenemez; seans gününü bekleyin.");
            }

            plan.CompleteSession(sessionId, Now, painScore, PersonMapping.Blank(notes));

            var appointment = await FindAppointmentAsync(work, plan, sessionId, cancellationToken);
            if (appointment is not null)
            {
                if (appointment.CanReschedule)
                {
                    appointment.CheckIn();
                }

                if (appointment.Status == AppointmentStatus.CheckedIn)
                {
                    appointment.Complete();
                }
            }
        }, cancellationToken);

    public Task MarkSessionMissedAsync(
        Guid treatmentId, Guid sessionId, CancellationToken cancellationToken = default)
        => ChangeAsync(treatmentId, async (work, record) =>
        {
            var plan = AsPlan(record);
            // It cannot be undone, so it is only accepted once the time of the session has passed.
            if (PlannedAt(plan, sessionId) > Now)
            {
                throw new DomainException("Seans saati gelmeden gelmedi olarak işaretlenemez.");
            }

            plan.MarkSessionMissed(sessionId);

            var appointment = await FindAppointmentAsync(work, plan, sessionId, cancellationToken);
            if (appointment is { CanReschedule: true })
            {
                appointment.MarkNoShow();
            }
        }, cancellationToken);

    public Task CancelSessionAsync(
        Guid treatmentId, Guid sessionId, string reason, CancellationToken cancellationToken = default)
        => ChangeAsync(treatmentId, async (work, record) =>
        {
            var plan = AsPlan(record);
            plan.CancelSession(sessionId, reason);
            var appointmentId = plan.Sessions.First(s => s.Id == sessionId).AppointmentId;
            await CancelAppointmentAsync(work, appointmentId, reason, cancellationToken);
        }, cancellationToken);

    public Task ChangeSessionCountAsync(Guid treatmentId, int count, CancellationToken cancellationToken = default)
        => ChangeAsync(treatmentId, (_, record) =>
        {
            AsPlan(record).ChangePlannedSessionCount(count);
            return Task.CompletedTask;
        }, cancellationToken);

    /// <summary>Loads the record, checks ownership, applies the change and saves atomically.</summary>
    private async Task ChangeAsync(
        Guid id, Func<IUnitOfWork, ClinicalRecord, Task> change, CancellationToken cancellationToken)
    {
        var session = _session.Demand(Permission.EditClinical);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var record = await work.ClinicalRecords.GetWithDetailsAsync(id, cancellationToken)
            ?? throw new EntityNotFoundException();
        EnsureOwner(session, record.DoctorId);

        await change(work, record);
        await work.CommitAsync(cancellationToken);
    }

    internal static void EnsureOwner(UserSession session, Guid doctorId)
    {
        if (session.DoctorId != doctorId)
        {
            throw new AccessDeniedException("Yalnızca kendi hastalarınızın klinik kayıtlarını değiştirebilirsiniz.");
        }
    }

    private static MultiSessionTherapyPlan AsPlan(ClinicalRecord record)
        => record as MultiSessionTherapyPlan
            ?? throw new DomainException("Bu işlem yalnızca seanslı tedavi planlarında yapılabilir.");

    private List<TreatmentSession> FutureSessions(MultiSessionTherapyPlan plan)
        => plan.Sessions.Where(s => s.Status == SessionStatus.Planned && s.PlannedAt > Now).ToList();

    private static async Task<Appointment?> FindAppointmentAsync(
        IUnitOfWork work, MultiSessionTherapyPlan plan, Guid sessionId, CancellationToken cancellationToken)
    {
        var appointmentId = plan.Sessions.First(s => s.Id == sessionId).AppointmentId;
        return appointmentId is { } id ? await work.Appointments.GetByIdAsync(id, cancellationToken) : null;
    }

    private static string Shorten(string text) => text.Length <= 300 ? text : text[..300];

    private static async Task CancelAppointmentAsync(
        IUnitOfWork work, Guid? appointmentId, string reason, CancellationToken cancellationToken)
    {
        if (appointmentId is not { } id)
        {
            return;
        }

        var appointment = await work.Appointments.GetByIdAsync(id, cancellationToken);
        if (appointment is { CanReschedule: true } or { Status: AppointmentStatus.CheckedIn })
        {
            appointment.Cancel(reason);
        }
    }

    private static TreatmentDetail Map(ClinicalRecord record, MedicalProfile profile)
    {
        var plan = record as MultiSessionTherapyPlan;
        var sessions = plan?.Sessions
            .OrderBy(s => s.SequenceNo)
            .Select(s => new SessionDto(
                s.Id, s.SequenceNo, s.Status, s.PlannedAt, s.PerformedAt, s.ProcedureName, s.PainScore, s.Notes,
                s.RiskAcknowledgementReason))
            .ToList() ?? [];

        var prescriptions = record.Prescriptions
            .OrderByDescending(p => p.IssuedAt)
            .Select(p => new PrescriptionDto(
                p.Id, p.PrescriptionNumber, p.IssuedAt, p.Notes, p.RiskAcknowledgementReason,
                p.Items.Select(i => new PrescriptionItemDto(
                    i.MedicationId, i.Medication?.TradeName ?? string.Empty, i.Dose, i.Frequency,
                    i.DurationDays, i.Instructions)).ToList()))
            .ToList();

        return new TreatmentDetail(
            record.Id, record.RecordTypeName, plan is not null, record.PatientId, record.Patient!.DisplayName,
            record.DoctorId, record.Doctor!.DisplayName, record.Status, record.StatusReason, record.ChiefComplaint,
            record.ClinicalNotes, record.DiagnosisCode, record.DiagnosisName, record.EpicrisisRtf,
            record.ExaminationFindings, record.ExaminationFindings?.Specialty ?? SpecialtyOf(record.Department?.Code),
            (record as OutpatientConsultation)?.FollowUpDate, plan?.PlannedSessionCount,
            plan?.TherapyGoal, record.GetProgressPercentage(), record.GetProcessSteps(), sessions, prescriptions,
            profile, record.Version,
            new RecordAbilities(
                record.IsClosed, record.State.AllowsClinicalWork, record.State.AllowsScheduling,
                Enum.GetValues<TreatmentAction>().Where(record.CanPerform).ToHashSet()),
            FactsOf(record));
    }

    /// <summary>Needs the patient, the doctor and the department to be loaded.</summary>
    internal static DocumentFacts FactsOf(ClinicalRecord record) => new(
        record.Patient!.FullName, record.Patient.ProtocolNumber, record.Patient.NationalId, record.Patient.BirthDate,
        record.Patient.Gender, record.Doctor!.DisplayName, record.Doctor.DiplomaNumber,
        record.Department?.Name ?? string.Empty, record.StartedAt, record.CompletedAt);

    private static ExaminationSpecialty SpecialtyOf(string? departmentCode) => departmentCode switch
    {
        "KAR" => ExaminationSpecialty.Cardiology,
        "DIS" => ExaminationSpecialty.Dental,
        "FTR" => ExaminationSpecialty.Physiotherapy,
        "ORT" => ExaminationSpecialty.Orthopedics,
        _ => ExaminationSpecialty.General,
    };
}
