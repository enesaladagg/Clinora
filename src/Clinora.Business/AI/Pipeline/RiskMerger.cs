using Clinora.Business.AI.Contracts;
using Clinora.Business.AI.Offline;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;

namespace Clinora.Business.AI.Pipeline;

/// <summary>
/// Combines the rule engine with a model answer. The model can add findings or raise a severity,
/// but can never remove or lower what the rules found.
/// </summary>
internal static class RiskMerger
{
    public static RiskAssessmentResult Merge(RiskAssessmentResult rules, ProviderRiskResult ai)
    {
        var findings = rules.Findings.ToList();

        foreach (var candidate in ai.Findings)
        {
            var index = findings.FindIndex(f => f.Category == candidate.Category
                && Similar(f.Subject, candidate.Subject)
                && Similar(f.ConflictsWith, candidate.ConflictsWith));

            if (index >= 0)
            {
                if (candidate.Severity > findings[index].Severity)
                {
                    findings[index] = findings[index] with { Severity = candidate.Severity };
                }
            }
            else
            {
                findings.Add(new RiskFinding(
                    candidate.Severity, candidate.Category, candidate.Subject, candidate.ConflictsWith,
                    candidate.Explanation, candidate.Recommendation, FindingSource.Ai));
            }
        }

        var ordered = findings.OrderByDescending(f => f.Severity).ToList();
        // The rule summary also names the drugs no rule could check; that warning must survive.
        var summary = ordered.Count == 0
            ? rules.Summary
            : $"{rules.Summary} AI notu: {ai.Summary}";

        return new RiskAssessmentResult(ordered.Count == 0 ? null : ordered[0].Severity, ordered, summary);
    }

    private static bool Similar(string first, string second)
    {
        var left = TurkishText.NormalizeForSearch(first);
        var right = TurkishText.NormalizeForSearch(second);
        return left.Contains(right, StringComparison.Ordinal) || right.Contains(left, StringComparison.Ordinal);
    }
}
