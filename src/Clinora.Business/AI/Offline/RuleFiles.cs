using System.Text.Json;
using System.Text.Json.Serialization;
using Clinora.Business.AI.Contracts;
using Clinora.Entities.Enums;

namespace Clinora.Business.AI.Offline;

internal sealed record AllergyRule(
    string Allergen, DrugClass? DrugClass, string? Ingredient, RiskSeverity Severity,
    string Explanation, string Recommendation);

internal sealed record ConditionRule(
    IReadOnlyList<string> IcdPrefixes, DrugClass? DrugClass, string? Ingredient, RiskSeverity Severity,
    string Explanation, string Recommendation);

internal sealed record InteractionRule(
    DrugClass First, DrugClass Second, RiskSeverity Severity, string Explanation, string Recommendation);

internal sealed record ProcedureRule(
    IReadOnlyList<string> Keywords, bool? RequiresPacemaker, DrugClass? RequiresDrugClass, RiskSeverity Severity,
    string Explanation, string Recommendation);

internal sealed record RiskRuleSet(
    IReadOnlyList<AllergyRule> AllergyRules,
    IReadOnlyList<ConditionRule> ConditionRules,
    IReadOnlyList<InteractionRule> InteractionRules,
    IReadOnlyList<ProcedureRule> ProcedureRules);

internal sealed record SymptomRule(
    IReadOnlyList<string> Terms, string Label, string Assessment, IReadOnlyList<RecommendedTest> Tests);

internal sealed record SymptomLexicon(IReadOnlyList<string> Negations, IReadOnlyList<SymptomRule> Symptoms);

internal sealed record CareAdvice(IReadOnlyList<string> Instructions, IReadOnlyList<string> WarningSigns);

internal sealed record DepartmentAdvice(
    string Keyword, IReadOnlyList<string> Instructions, IReadOnlyList<string> WarningSigns);

internal sealed record DrugClassAdvice(
    DrugClass DrugClass, IReadOnlyList<string> Instructions, IReadOnlyList<string> WarningSigns);

internal sealed record PostCareTemplates(
    CareAdvice General,
    IReadOnlyList<DepartmentAdvice> Departments,
    IReadOnlyList<DrugClassAdvice> DrugClasses,
    IReadOnlyList<FollowUpStep> FollowUp);

/// <summary>Rule data compiled into the assembly.</summary>
internal static class RuleFiles
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public static RiskRuleSet Risk { get; } = Load<RiskRuleSet>("risk-rules.json");

    public static SymptomLexicon Symptoms { get; } = Load<SymptomLexicon>("symptoms.json");

    public static PostCareTemplates PostCare { get; } = Load<PostCareTemplates>("post-care.json");

    private static T Load<T>(string fileName)
    {
        var assembly = typeof(RuleFiles).Assembly;
        var name = $"Clinora.Business.AI.Rules.{fileName}";
        using var stream = assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Embedded rule file missing: {name}");
        return JsonSerializer.Deserialize<T>(stream, Options)
            ?? throw new InvalidOperationException($"Embedded rule file is empty: {name}");
    }
}
