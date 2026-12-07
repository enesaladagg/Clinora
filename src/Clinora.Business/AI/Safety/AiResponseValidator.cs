using Clinora.Business.AI.Contracts;
using Clinora.Business.AI.Pipeline;

namespace Clinora.Business.AI.Safety;

/// <summary>Model output is untrusted: sizes and required content are checked before use.</summary>
internal static class AiResponseValidator
{
    private const int MaxText = 2000;
    private const int MaxItems = 30;

    public static AnamnesisResult Validate(AnamnesisResult result)
    {
        Text(result.ChiefComplaint);
        Text(result.PreliminaryAssessment);
        List(result.ObjectiveFindings, Text);
        List(result.RecommendedTests, t =>
        {
            Text(t.Name);
            Text(t.Rationale);
            Require(Enum.IsDefined(t.Category));
        });
        return result;
    }

    public static ProviderRiskResult Validate(ProviderRiskResult result)
    {
        Text(result.Summary);
        List(result.Findings, f =>
        {
            Require(Enum.IsDefined(f.Severity) && Enum.IsDefined(f.Category));
            Text(f.Subject);
            Text(f.ConflictsWith);
            Text(f.Explanation);
            Text(f.Recommendation);
        });
        return result;
    }

    public static PostCareResult Validate(PostCareResult result)
    {
        Text(result.Summary);
        List(result.Instructions, Text);
        Require(result.Instructions.Count > 0);
        List(result.WarningSigns, Text);
        List(result.FollowUpTimeline, step =>
        {
            Require(step.DayOffset is >= 0 and <= 730);
            Text(step.Action);
        });
        return result;
    }

    public static PatientSummaryResult Validate(PatientSummaryResult result)
    {
        Text(result.Overview);
        List(result.Highlights, Text);
        List(result.FollowUps, Text);
        return result;
    }

    private static void Text(string? value) => Require(!string.IsNullOrWhiteSpace(value) && value.Length <= MaxText);

    private static void List<T>(IReadOnlyList<T>? items, Action<T> check)
    {
        Require(items is not null && items.Count <= MaxItems);
        foreach (var item in items!)
        {
            Require(item is not null);
            check(item);
        }
    }

    private static void Require(bool condition)
    {
        if (!condition)
        {
            throw new AiProviderException("Yanıt beklenen şemaya uymuyor.");
        }
    }
}
