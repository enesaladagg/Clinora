using Clinora.Business.AI.Contracts;
using Clinora.Entities.Enums;

namespace Clinora.Business.AI.Providers;

/// <summary>One interchangeable analysis strategy.</summary>
internal interface IClinicalAiProvider
{
    AiProviderKind Kind { get; }

    string ModelId { get; }

    /// <summary>False when the provider cannot be tried at all, for example without an API key.</summary>
    bool IsConfigured { get; }

    TimeSpan Timeout { get; }

    Task<AnamnesisResult> ParseNoteAsync(ClinicalNoteRequest request, CancellationToken cancellationToken);

    Task<ProviderRiskResult> AssessRiskAsync(RiskCheckRequest request, CancellationToken cancellationToken);

    Task<PostCareResult> GeneratePostCareAsync(PostCareRequest request, CancellationToken cancellationToken);

    Task<PatientSummaryResult> SummarizeAsync(PatientSummaryRequest request, CancellationToken cancellationToken);
}
