using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Json;
using Clinora.Entities.People;

namespace Clinora.Entities.Clinical;

/// <summary>Stored AI output. Exactly one payload is set, matching <see cref="AnalysisType"/>.</summary>
public sealed class AiAnalysisReport : BaseEntity
{
    private AiAnalysisReport()
    {
    }

    public Guid PatientId { get; private set; }

    public Patient? Patient { get; private set; }

    public Guid? TreatmentId { get; private set; }

    public ClinicalRecord? Treatment { get; private set; }

    public AiAnalysisType AnalysisType { get; private set; }

    public AiProviderKind Provider { get; private set; }

    /// <summary>Model name of the hand-written example reports in the demo data; they are not real answers.</summary>
    public const string SampleModelId = "ornek-veri";

    public string ModelId { get; private set; } = string.Empty;

    /// <summary>True for the demo data's examples, which no engine produced.</summary>
    public bool IsSample => ModelId == SampleModelId;

    public int LatencyMs { get; private set; }

    /// <summary>Which providers were skipped and why.</summary>
    public string? FallbackTrail { get; private set; }

    /// <summary>SHA-256 of the request; the raw input is not stored a second time.</summary>
    public string InputHash { get; private set; } = string.Empty;

    public RiskSeverity? HighestSeverity { get; private set; }

    public Guid? ReviewedBy { get; private set; }

    public DateTime? ReviewedAt { get; private set; }

    public AnamnesisPayload? AnamnesisPayload { get; private set; }

    public RiskPayload? RiskPayload { get; private set; }

    public PostCarePayload? PostCarePayload { get; private set; }

    public PatientSummaryPayload? SummaryPayload { get; private set; }

    public static AiAnalysisReport ForAnamnesis(AiReportSource source, AnamnesisPayload payload)
    {
        var report = Create(source, AiAnalysisType.Anamnesis);
        report.AnamnesisPayload = payload;
        return report;
    }

    public static AiAnalysisReport ForRisk(AiReportSource source, RiskPayload payload)
    {
        var report = Create(source, AiAnalysisType.RiskGuard);
        report.RiskPayload = payload;
        report.HighestSeverity = payload.OverallSeverity;
        return report;
    }

    public static AiAnalysisReport ForPostCare(AiReportSource source, PostCarePayload payload)
    {
        var report = Create(source, AiAnalysisType.PostCare);
        report.PostCarePayload = payload;
        return report;
    }

    public static AiAnalysisReport ForSummary(AiReportSource source, PatientSummaryPayload payload)
    {
        var report = Create(source, AiAnalysisType.Summary);
        report.SummaryPayload = payload;
        return report;
    }

    public void MarkReviewed(Guid userId, DateTime nowUtc)
    {
        ReviewedBy = userId;
        ReviewedAt = nowUtc;
    }

    private static AiAnalysisReport Create(AiReportSource source, AiAnalysisType type) => new()
    {
        AnalysisType = type,
        PatientId = source.PatientId,
        TreatmentId = source.TreatmentId,
        Provider = source.Provider,
        ModelId = source.ModelId,
        LatencyMs = source.LatencyMs,
        FallbackTrail = source.FallbackTrail,
        InputHash = source.InputHash,
    };
}

/// <summary>Origin metadata of an AI report.</summary>
public sealed record AiReportSource(
    Guid PatientId,
    Guid? TreatmentId,
    AiProviderKind Provider,
    string ModelId,
    int LatencyMs,
    string InputHash,
    string? FallbackTrail = null);
