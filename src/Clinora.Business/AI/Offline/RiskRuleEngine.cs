using Clinora.Business.AI.Contracts;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;

namespace Clinora.Business.AI.Offline;

/// <summary>
/// Deterministic allergy, contraindication, interaction and duplicate checks. It always runs,
/// whatever the AI providers answer. The rules are demonstration level, not clinically validated.
/// </summary>
internal static class RiskRuleEngine
{
    public const string NothingFound =
        "Tanımlı kurallarda risk bulunamadı. Bu, tedavinin güvenli olduğu anlamına gelmez.";

    public static RiskAssessmentResult Evaluate(RiskCheckRequest request)
    {
        var findings = new List<RiskFinding>();
        var patient = request.Patient;
        var rules = RuleFiles.Risk;

        for (var index = 0; index < request.Drugs.Count; index++)
        {
            var drug = request.Drugs[index];
            CheckAllergies(drug, patient, rules, findings);
            CheckConditions(drug, patient, rules, findings);
            CheckAgainstCurrent(drug, patient, rules, findings);

            foreach (var other in request.Drugs.Skip(index + 1))
            {
                CheckPair(drug, other, rules, findings);
            }
        }

        CheckProcedures(request, rules, findings);

        var distinct = findings
            .Distinct()
            .OrderByDescending(f => f.Severity)
            .ThenBy(f => f.Subject, StringComparer.Ordinal)
            .ToList();

        return new RiskAssessmentResult(
            distinct.Count == 0 ? null : distinct[0].Severity,
            distinct,
            Summarize(distinct, patient));
    }

    private static string Summarize(List<RiskFinding> findings, PatientContext patient)
    {
        var summary = findings.Count == 0
            ? NothingFound
            : $"{findings.Count} risk bulundu. En yüksek: {findings[0].Subject} / {findings[0].ConflictsWith}.";

        var unclassified = patient.CurrentMedications.Where(m => m.DrugClass is null).Select(m => m.Name).ToList();
        return unclassified.Count == 0
            ? summary
            : $"{summary} Kurallarla denetlenemeyen ilaçlar: {string.Join(", ", unclassified)}.";
    }

    private static void CheckAllergies(
        ProposedDrug drug, PatientContext patient, RiskRuleSet rules, List<RiskFinding> findings)
    {
        foreach (var allergy in patient.Allergies)
        {
            foreach (var rule in rules.AllergyRules.Where(r =>
                         r.Allergen == allergy.Code && Matches(drug, r.DrugClass, r.Ingredient)))
            {
                findings.Add(Finding(
                    rule.Severity, RiskCategory.Allergy, drug.ActiveIngredient, $"{allergy.Name} alerjisi",
                    rule.Explanation, rule.Recommendation));
            }
        }
    }

    private static void CheckConditions(
        ProposedDrug drug, PatientContext patient, RiskRuleSet rules, List<RiskFinding> findings)
    {
        foreach (var condition in patient.ChronicConditions)
        {
            foreach (var rule in rules.ConditionRules.Where(r =>
                         r.IcdPrefixes.Any(p => condition.Icd10Code.StartsWith(p, StringComparison.Ordinal))
                         && Matches(drug, r.DrugClass, r.Ingredient)))
            {
                findings.Add(Finding(
                    rule.Severity, RiskCategory.Contraindication, drug.ActiveIngredient, condition.Name,
                    rule.Explanation, rule.Recommendation));
            }
        }
    }

    private static void CheckAgainstCurrent(
        ProposedDrug drug, PatientContext patient, RiskRuleSet rules, List<RiskFinding> findings)
    {
        foreach (var current in patient.CurrentMedications)
        {
            if (SharesIngredient(drug.ActiveIngredient, current.ActiveIngredient))
            {
                findings.Add(Duplicate(drug.ActiveIngredient, current.Name));
            }

            if (current.DrugClass is { } currentClass)
            {
                AddInteractions(drug.DrugClass, currentClass, drug.ActiveIngredient, current.Name, rules, findings);
            }
        }
    }

    private static void CheckPair(
        ProposedDrug first, ProposedDrug second, RiskRuleSet rules, List<RiskFinding> findings)
    {
        if (SharesIngredient(first.ActiveIngredient, second.ActiveIngredient))
        {
            findings.Add(Duplicate(first.ActiveIngredient, second.TradeName));
        }

        AddInteractions(
            first.DrugClass, second.DrugClass, first.ActiveIngredient, second.ActiveIngredient, rules, findings);
    }

    private static void AddInteractions(
        DrugClass proposed, DrugClass other, string subject, string conflictsWith,
        RiskRuleSet rules, List<RiskFinding> findings)
    {
        foreach (var rule in rules.InteractionRules.Where(r =>
                     (r.First == proposed && r.Second == other) || (r.First == other && r.Second == proposed)))
        {
            findings.Add(Finding(
                rule.Severity, RiskCategory.Interaction, subject, conflictsWith,
                rule.Explanation, rule.Recommendation));
        }
    }

    private static void CheckProcedures(RiskCheckRequest request, RiskRuleSet rules, List<RiskFinding> findings)
    {
        var activeClasses = request.Patient.CurrentMedications
            .Where(m => m.DrugClass is not null)
            .Select(m => m.DrugClass!.Value)
            .Concat(request.Drugs.Select(d => d.DrugClass))
            .ToHashSet();

        foreach (var procedure in request.Procedures)
        {
            var words = TurkishText.NormalizeForSearch(procedure);
            foreach (var rule in rules.ProcedureRules.Where(r =>
                         r.Keywords.Any(k => StartsWord(words, k))))
            {
                if (rule.RequiresPacemaker == true && request.Patient.HasPacemaker)
                {
                    findings.Add(Finding(
                        rule.Severity, RiskCategory.Contraindication, procedure, "Kalp pili",
                        rule.Explanation, rule.Recommendation));
                }

                if (rule.RequiresDrugClass is { } required && activeClasses.Contains(required))
                {
                    findings.Add(Finding(
                        rule.Severity, RiskCategory.Contraindication, procedure, "Antikoagülan kullanımı",
                        rule.Explanation, rule.Recommendation));
                }
            }
        }
    }

    /// <summary>
    /// The keyword must begin a word ("ÇEKİMİ" matches "ÇEKİM"), so that it is not found inside
    /// another word ("HİPERTENSİYON" must not match "TENS").
    /// </summary>
    private static bool StartsWord(string text, string keyword)
    {
        for (var index = text.IndexOf(keyword, StringComparison.Ordinal);
             index >= 0;
             index = text.IndexOf(keyword, index + 1, StringComparison.Ordinal))
        {
            if (index == 0 || !char.IsLetterOrDigit(text[index - 1]))
            {
                return true;
            }
        }

        return false;
    }

    private static bool Matches(ProposedDrug drug, DrugClass? drugClass, string? ingredient)
        => (drugClass is not null && drug.DrugClass == drugClass)
            || (ingredient is not null && SharesIngredient(drug.ActiveIngredient, ingredient));

    /// <summary>Compares each component of combination products ("A + B").</summary>
    private static bool SharesIngredient(string first, string? second)
    {
        if (string.IsNullOrWhiteSpace(second))
        {
            return false;
        }

        var others = second.Split('+').Select(TurkishText.NormalizeForSearch).ToHashSet();
        return first.Split('+').Select(TurkishText.NormalizeForSearch).Any(others.Contains);
    }

    private static RiskFinding Duplicate(string subject, string conflictsWith) => Finding(
        RiskSeverity.High, RiskCategory.Duplicate, subject, conflictsWith,
        "Aynı etken madde iki kez kullanılacak; doz aşımı riski vardır.",
        "İlaçlardan birini çıkarın.");

    private static RiskFinding Finding(
        RiskSeverity severity, RiskCategory category, string subject, string conflictsWith,
        string explanation, string recommendation)
        => new(severity, category, subject, conflictsWith, explanation, recommendation, FindingSource.RuleEngine);
}
