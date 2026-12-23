using Clinora.Business.Common;
using Clinora.Business.Security;
using Clinora.DataAccess.UnitOfWork;
using Clinora.Entities.Clinical;
using Clinora.Entities.Enums;
using Clinora.Entities.Json;
using Clinora.Entities.People;
using Clinora.Entities.Scheduling;

namespace Clinora.Business.Services;

public sealed record AiReportDto(
    Guid Id,
    DateTime CreatedAt,
    AiAnalysisType AnalysisType,
    AiProviderKind Provider,
    string ModelId,
    int LatencyMs,
    string? FallbackTrail,
    RiskSeverity? HighestSeverity,
    DateTime? ReviewedAt,
    AnamnesisPayload? Anamnesis,
    RiskPayload? Risk,
    PostCarePayload? PostCare,
    PatientSummaryPayload? Summary,
    bool CanReview);

/// <summary>A patient in the report history picker, with what the signed-in user should know first.</summary>
public sealed record AiPatientOption(
    Guid Id,
    string FullName,
    string ProtocolNumber,
    bool IsMine,
    int ReportCount,
    int UnreviewedCount,
    DateTime? LastReportAt,
    RiskSeverity? HighestSeverity)
{
    public string Mine => IsMine ? "★ Hastam" : string.Empty;

    public string Records => ReportCount == 0
        ? "—"
        : UnreviewedCount == 0 ? $"{ReportCount} rapor" : $"{ReportCount} rapor · {UnreviewedCount} onaysız";
}

/// <summary>Analyses waiting for the signed-in doctor. The patient is the one to look at first.</summary>
public sealed record AiPendingSummary(int Count, int HighRiskCount, Guid? PatientId);

public interface IAiReportService
{
    /// <summary>Unreviewed analyses of the doctor's own records and patients.</summary>
    Task<AiPendingSummary> GetPendingAsync(CancellationToken cancellationToken = default);

    /// <summary>Own patients first, then those with the most recent analyses.</summary>
    Task<IReadOnlyList<AiPatientOption>> ListPatientsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AiReportDto>> ListAsync(Guid patientId, CancellationToken cancellationToken = default);

    Task MarkReviewedAsync(Guid reportId, CancellationToken cancellationToken = default);
}

internal sealed class AiReportService : IAiReportService
{
    private const int MaxPatients = 500;

    private readonly IUnitOfWorkFactory _unitOfWork;
    private readonly IUserSessionContext _session;
    private readonly TimeProvider _timeProvider;
    private readonly AuditService _audit;

    public AiReportService(IUnitOfWorkFactory unitOfWork, IUserSessionContext session, TimeProvider timeProvider, AuditService audit)
    {
        _unitOfWork = unitOfWork;
        _session = session;
        _timeProvider = timeProvider;
        _audit = audit;
    }

    public async Task<AiPendingSummary> GetPendingAsync(CancellationToken cancellationToken = default)
    {
        var session = _session.Demand(Permission.UseAi);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var patients = await OwnPatientIdsAsync(work, session.DoctorId, cancellationToken);
        var records = (await work.ClinicalRecords.ListAsync(r => r.DoctorId == session.DoctorId, cancellationToken))
            .Select(r => r.Id)
            .ToHashSet();

        // A report of a record belongs to its doctor; one without a record to the patient's doctors.
        // A summary only repeats the record and is prepared on its own, so it asks for no decision.
        // The demo data's example reports are not answers anyone has to approve.
        var pending = (await work.Repository<AiAnalysisReport>().ListAsync(
                r => r.ReviewedAt == null && r.ModelId != AiAnalysisReport.SampleModelId
                    && r.AnalysisType != AiAnalysisType.Summary, cancellationToken))
            .Where(r => r.TreatmentId is { } record ? records.Contains(record) : patients.Contains(r.PatientId))
            .OrderByDescending(r => r.HighestSeverity)
            .ThenByDescending(r => r.CreatedAt)
            .ToList();

        return new AiPendingSummary(
            pending.Count,
            pending.Count(r => r.HighestSeverity >= RiskSeverity.High),
            pending.FirstOrDefault()?.PatientId);
    }

    public async Task<IReadOnlyList<AiPatientOption>> ListPatientsAsync(CancellationToken cancellationToken = default)
    {
        var session = _session.Demand(Permission.ViewAiReports);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var patients = await work.Patients.SearchAsync(null, 0, MaxPatients, cancellationToken);
        var reports = (await work.Repository<AiAnalysisReport>().ListAsync(r => true, cancellationToken))
            .ToLookup(r => r.PatientId);
        var mine = await OwnPatientIdsAsync(work, session.DoctorId, cancellationToken);

        return patients
            .Select(p =>
            {
                var own = reports[p.Id].ToList();
                return new AiPatientOption(
                    p.Id, p.FullName, p.ProtocolNumber, mine.Contains(p.Id), own.Count,
                    own.Count(r => r.ReviewedAt is null && r.ModelId != AiAnalysisReport.SampleModelId),
                    own.Count == 0 ? null : own.Max(r => r.CreatedAt),
                    own.Max(r => r.HighestSeverity));
            })
            .OrderByDescending(p => p.IsMine)
            .ThenByDescending(p => p.LastReportAt)
            .ThenBy(p => p.FullName)
            .ToList();
    }

    public async Task<IReadOnlyList<AiReportDto>> ListAsync(
        Guid patientId, CancellationToken cancellationToken = default)
    {
        var session = _session.Demand(Permission.ViewAiReports);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var reports = await work.Repository<AiAnalysisReport>()
            .ListAsync(r => r.PatientId == patientId, cancellationToken);
        var ownRecords = (await work.ClinicalRecords.ListAsync(
                r => r.PatientId == patientId && r.DoctorId == session.DoctorId, cancellationToken))
            .Select(r => r.Id)
            .ToHashSet();
        var mayReview = _session.Has(Permission.UseAi);
        var isOwnPatient = (await OwnPatientIdsAsync(work, session.DoctorId, cancellationToken)).Contains(patientId);
        if (reports.Count > 0)
        {
            await _audit.ViewedAsync(nameof(Patient), patientId, cancellationToken);
        }

        return reports
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new AiReportDto(
                r.Id, r.CreatedAt, r.AnalysisType, r.Provider, r.ModelId, r.LatencyMs, r.FallbackTrail,
                r.HighestSeverity, r.ReviewedAt, r.AnamnesisPayload, r.RiskPayload, r.PostCarePayload,
                r.SummaryPayload,
                mayReview && r.ReviewedAt is null && r.ModelId != AiAnalysisReport.SampleModelId
                    && (r.TreatmentId is { } record ? ownRecords.Contains(record) : isOwnPatient)))
            .ToList();
    }

    public async Task MarkReviewedAsync(Guid reportId, CancellationToken cancellationToken = default)
    {
        var session = _session.Demand(Permission.UseAi);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var report = await work.Repository<AiAnalysisReport>().RequireAsync(reportId, cancellationToken);

        if (report.TreatmentId is { } treatmentId)
        {
            var record = await work.ClinicalRecords.RequireAsync(treatmentId, cancellationToken);
            TreatmentService.EnsureOwner(session, record.DoctorId);
        }
        else if (!(await OwnPatientIdsAsync(work, session.DoctorId, cancellationToken)).Contains(report.PatientId))
        {
            throw new AccessDeniedException();
        }

        report.MarkReviewed(session.UserId, _timeProvider.GetUtcNow().UtcDateTime);
        await work.CommitAsync(cancellationToken);
    }

    // A patient is a doctor's own once they share an examination or a live appointment.
    private static async Task<HashSet<Guid>> OwnPatientIdsAsync(
        IUnitOfWork work, Guid? doctorId, CancellationToken cancellationToken)
    {
        if (doctorId is not { } id)
        {
            return [];
        }

        var records = await work.ClinicalRecords.ListAsync(r => r.DoctorId == id, cancellationToken);
        var appointments = await work.Repository<Appointment>()
            .ListAsync(a => a.DoctorId == id && a.Status != AppointmentStatus.Cancelled, cancellationToken);

        return records.Select(r => r.PatientId).Concat(appointments.Select(a => a.PatientId)).ToHashSet();
    }
}
