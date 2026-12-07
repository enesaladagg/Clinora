using Clinora.Business.AI.Contracts;
using Clinora.Business.AI.Offline;
using Clinora.Entities.Enums;

namespace Clinora.Business.AI.Providers;

/// <summary>Tier 3: deterministic rules without any network access.</summary>
internal sealed class OfflineClinicalFallbackProvider : IClinicalAiProvider
{
    public AiProviderKind Kind => AiProviderKind.Offline;

    public string ModelId => "offline-rules-v1";

    public bool IsConfigured => true;

    public TimeSpan Timeout => System.Threading.Timeout.InfiniteTimeSpan;

    public Task<AnamnesisResult> ParseNoteAsync(ClinicalNoteRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(AnamnesisParser.Parse(request.RawNote));
    }

    public Task<ProviderRiskResult> AssessRiskAsync(RiskCheckRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var result = RiskRuleEngine.Evaluate(request);
        return Task.FromResult(new ProviderRiskResult(
            result.Summary,
            result.Findings
                .Select(f => new ProviderRiskFinding(
                    f.Severity, f.Category, f.Subject, f.ConflictsWith, f.Explanation, f.Recommendation))
                .ToList()));
    }

    public Task<PostCareResult> GeneratePostCareAsync(
        PostCareRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(PostCareComposer.Compose(request));
    }

    public Task<PatientSummaryResult> SummarizeAsync(
        PatientSummaryRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(SummaryComposer.Compose(request));
    }
}
