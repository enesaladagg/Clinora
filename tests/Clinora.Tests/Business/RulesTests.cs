using Clinora.Business.AI.Contracts;
using Clinora.Business.AI.Offline;
using Clinora.Business.AI.Pipeline;
using Clinora.Business.AI.Safety;
using Clinora.Business.Dtos;
using Clinora.Business.Scheduling;
using Clinora.Business.Services;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Medical;
using Clinora.Entities.Organization;

namespace Clinora.Tests.Business;

public sealed class RulesTests
{
    private static readonly DateOnly Monday = new(2027, 3, 1);

    private static readonly DoctorWorkingHour[] Hours =
    [
        new() { DayOfWeek = DayOfWeek.Monday, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(11, 0) },
    ];

    private static PatientContext Patient(
        string? allergy = null, string? icd = null, DrugClass? current = null, bool pacemaker = false) => new(
        50,
        "Kadın",
        allergy is null ? [] : [new AllergyContext(allergy, "Alerji")],
        icd is null ? [] : [new ConditionContext(icd, "Hastalık")],
        current is null ? [] : [new MedicationContext("Mevcut ilaç", "Mevcut", current)],
        pacemaker);

    private static ProposedDrug Drug(string ingredient, DrugClass drugClass) => new(ingredient, ingredient, "X", drugClass);

    [Fact]
    public void Free_slots_skip_busy_intervals_and_the_past()
    {
        var nine = ClinicTime.ToUtc(Monday, new TimeOnly(9, 0));
        TimeSlot[] busy = [new(nine.AddMinutes(30), nine.AddMinutes(60))];

        var slots = SchedulingRules.FindFreeSlots(Hours, busy, Monday, 30, nine.AddMinutes(1));

        Assert.Equal([nine.AddMinutes(60), nine.AddMinutes(90)], slots.Select(s => s.StartAt));
    }

    [Fact]
    public void Working_hours_are_evaluated_in_clinic_local_time()
    {
        var nine = ClinicTime.ToUtc(Monday, new TimeOnly(9, 0));

        Assert.Equal(6, nine.Hour);
        Assert.True(SchedulingRules.IsWithinWorkingHours(Hours, nine, nine.AddHours(2)));
        Assert.False(SchedulingRules.IsWithinWorkingHours(Hours, nine.AddMinutes(-1), nine.AddHours(1)));
        Assert.False(SchedulingRules.IsWithinWorkingHours(Hours, nine.AddDays(1), nine.AddDays(1).AddHours(1)));
    }

    [Theory]
    [InlineData(AllergenCodes.Penicillin, null, null, "Amoksisilin", DrugClass.Penicillin, RiskSeverity.Critical)]
    [InlineData(null, "J45", null, "Propranolol", DrugClass.NonSelectiveBetaBlocker, RiskSeverity.High)]
    [InlineData(null, null, DrugClass.Anticoagulant, "İbuprofen", DrugClass.Nsaid, RiskSeverity.High)]
    [InlineData(null, null, DrugClass.Nitrate, "Sildenafil", DrugClass.Pde5Inhibitor, RiskSeverity.Critical)]
    [InlineData(AllergenCodes.Penicillin, null, null, "Sefuroksim", DrugClass.Cephalosporin, RiskSeverity.Moderate)]
    public void Rule_engine_detects_known_risks(
        string? allergy, string? icd, DrugClass? current, string ingredient, DrugClass drugClass, RiskSeverity expected)
    {
        var result = RiskRuleEngine.Evaluate(new RiskCheckRequest(
            Patient(allergy, icd, current), [Drug(ingredient, drugClass)], []));

        Assert.Equal(expected, result.OverallSeverity);
        Assert.All(result.Findings, f => Assert.Equal(FindingSource.RuleEngine, f.Source));
    }

    [Fact]
    public void Rule_engine_checks_pacemaker_procedures_and_duplicates_without_calling_anything_safe()
    {
        var procedure = RiskRuleEngine.Evaluate(new RiskCheckRequest(
            Patient(pacemaker: true), [], ["TENS ve sıcak uygulama"]));
        Assert.Equal(RiskSeverity.Critical, procedure.OverallSeverity);

        // Free wordings and every electrical entry of the pick list are caught as well; the rest is allowed.
        string[] electrical =
        [
            "TENS uygulaması", "TENS ve sıcak uygulama", "Elektrik stimülasyonu", "İnterferansiyel akım",
            "Kısa dalga diyatermi", "Manyetik alan tedavisi",
        ];
        foreach (var name in SessionProcedures.For(ExaminationSpecialty.Physiotherapy).Append("elektrik akımı"))
        {
            var expected = electrical.Contains(name) || name == "elektrik akımı" ? RiskSeverity.Critical : (RiskSeverity?)null;
            Assert.Equal(expected, RiskRuleEngine.Evaluate(
                new RiskCheckRequest(Patient(pacemaker: true), [], [name])).OverallSeverity);
        }

        // Keywords start words: "TENS" is not found inside "hipertansiyon", an X-ray is no surgery.
        Assert.Null(RiskRuleEngine.Evaluate(new RiskCheckRequest(
            Patient(pacemaker: true), [], ["Hipertensiyon eğitimi"])).OverallSeverity);
        Assert.Null(RiskRuleEngine.Evaluate(new RiskCheckRequest(
            Patient(current: DrugClass.Anticoagulant), [], ["Röntgen çekimi"])).OverallSeverity);
        Assert.Equal(RiskSeverity.High, RiskRuleEngine.Evaluate(new RiskCheckRequest(
            Patient(current: DrugClass.Anticoagulant), [], ["Diş çekimi"])).OverallSeverity);

        var duplicate = RiskRuleEngine.Evaluate(new RiskCheckRequest(
            Patient(),
            [Drug("Amoksisilin", DrugClass.Penicillin), Drug("Amoksisilin + Klavulanik asit", DrugClass.Penicillin)],
            []));
        Assert.Equal(RiskCategory.Duplicate, Assert.Single(duplicate.Findings).Category);

        var none = RiskRuleEngine.Evaluate(new RiskCheckRequest(
            Patient(), [Drug("Parasetamol", DrugClass.Analgesic)], []));
        Assert.Null(none.OverallSeverity);
        Assert.Equal(RiskRuleEngine.NothingFound, none.Summary);
    }

    [Fact]
    public void Model_output_can_add_or_raise_but_never_remove_rule_findings()
    {
        var rules = RiskRuleEngine.Evaluate(new RiskCheckRequest(
            Patient(icd: "J45"), [Drug("İbuprofen", DrugClass.Nsaid)], []));
        Assert.Equal(RiskSeverity.Moderate, rules.OverallSeverity);

        var silent = RiskMerger.Merge(rules, new ProviderRiskResult("Risk yok.", []));
        Assert.Equal(RiskSeverity.Moderate, silent.OverallSeverity);

        var lower = RiskMerger.Merge(rules, new ProviderRiskResult("x",
        [
            new(RiskSeverity.Low, RiskCategory.Contraindication, "İbuprofen", "Hastalık", "a", "b"),
        ]));
        Assert.Equal(RiskSeverity.Moderate, Assert.Single(lower.Findings).Severity);

        var added = RiskMerger.Merge(rules, new ProviderRiskResult("x",
        [
            new(RiskSeverity.Critical, RiskCategory.Allergy, "İbuprofen", "Başka", "a", "b"),
        ]));
        Assert.Equal(2, added.Findings.Count);
        Assert.Equal(RiskSeverity.Critical, added.OverallSeverity);
        Assert.Contains(added.Findings, f => f.Source == FindingSource.Ai);
    }

    [Fact]
    public void Merging_keeps_the_warning_about_drugs_no_rule_could_check()
    {
        var rules = new RiskAssessmentResult(null, [], "Bilinen risk bulunmadı. Kurallarla denetlenemeyen ilaçlar: X.");

        var merged = RiskMerger.Merge(rules, new ProviderRiskResult("Temiz.", []));

        Assert.Contains("denetlenemeyen", merged.Summary);
    }

    [Fact]
    public void Anamnesis_parser_respects_negation_and_reads_measurements()
    {
        var result = AnamnesisParser.Parse(
            "İki gündür öksürük ve boğaz ağrısı var, ateş yok. TA: 130/85, nabız 88, SpO2 %97.");

        Assert.Contains("Öksürük", result.ChiefComplaint, StringComparison.Ordinal);
        Assert.Contains("Boğaz ağrısı", result.ChiefComplaint, StringComparison.Ordinal);
        Assert.DoesNotContain("Ateş", result.ChiefComplaint, StringComparison.Ordinal);
        Assert.Equal(["Tansiyon 130/85 mmHg", "Nabız 88/dk", "SpO2 %97"], result.ObjectiveFindings);
        Assert.NotEmpty(result.RecommendedTests);
    }

    [Fact]
    public void Anamnesis_parser_keeps_decimal_temperatures_and_does_not_invent()
    {
        var fever = AnamnesisParser.Parse("Ateş 37,8 ölçüldü");
        Assert.Contains("Ateş 37,8 °C", fever.ObjectiveFindings);

        var unknown = AnamnesisParser.Parse("Rapor yenileme için geldi.");
        Assert.Equal(AnamnesisParser.Unassessed, unknown.PreliminaryAssessment);
        Assert.False(unknown.IsAssessed);
        Assert.True(AnamnesisParser.Parse("Boğaz ağrısı var").IsAssessed);
        Assert.Empty(unknown.RecommendedTests);
    }

    [Fact]
    public void Identifiers_are_masked_before_text_leaves_the_machine()
    {
        var masked = PatientDataMinimizer.Mask(
            "ALİ Çelik (10000300034, 0555 000 03 03, ali@example.com) alınan kalıntı. Ali'nin ağrısı var.",
            "Ali", "Çelik");

        Assert.DoesNotContain("10000300034", masked, StringComparison.Ordinal);
        Assert.DoesNotContain("0555", masked, StringComparison.Ordinal);
        Assert.DoesNotContain("@", masked, StringComparison.Ordinal);
        Assert.DoesNotContain("Çelik", masked, StringComparison.Ordinal);
        Assert.Contains("[hasta]'nin", masked, StringComparison.Ordinal);
        // Words that merely contain the name stay untouched.
        Assert.Contains("alınan kalıntı", masked, StringComparison.Ordinal);
    }
}
