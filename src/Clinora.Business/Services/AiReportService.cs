using Clinora.Business.Common;
using Clinora.Business.Security;
using Clinora.DataAccess.UnitOfWork;
using Clinora.Entities.Clinical;
using Clinora.Entities.Enums;
using Clinora.Entities.Json;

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
    PatientSummaryPayload? Summary);

public interface IAiReportService
{
    Task<IReadOnlyList<AiReportDto>> ListAsync(Guid patientId, CancellationToken cancellationToken = default);

    Task MarkReviewedAsync(Guid reportId, CancellationToken cancellationToken = default);
}

internal sealed class AiReportService : IAiReportService
{
    private readonly IUnitOfWorkFactory _unitOfWork;
    private readonly IUserSessionContext _session;
    private readonly TimeProvider _timeProvider;

    public AiReportService(IUnitOfWorkFactory unitOfWork, IUserSessionContext session, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _session = session;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<AiReportDto>> ListAsync(
        Guid patientId, CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ViewAiReports);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var reports = await work.Repository<AiAnalysisReport>()
            .ListAsync(r => r.PatientId == patientId, cancellationToken);

        return reports
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new AiReportDto(
                r.Id, r.CreatedAt, r.AnalysisType, r.Provider, r.ModelId, r.LatencyMs, r.FallbackTrail,
                r.HighestSeverity, r.ReviewedAt, r.AnamnesisPayload, r.RiskPayload, r.PostCarePayload,
                r.SummaryPayload))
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

        report.MarkReviewed(session.UserId, _timeProvider.GetUtcNow().UtcDateTime);
        await work.CommitAsync(cancellationToken);
    }
}
