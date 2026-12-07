using System.Text.RegularExpressions;
using Clinora.Business.AI.Contracts;
using Clinora.Entities.Common;

namespace Clinora.Business.AI.Offline;

/// <summary>Keyword based structuring of a Turkish clinical note. It never invents findings.</summary>
internal static partial class AnamnesisParser
{
    public const string Unassessed = "Otomatik değerlendirme yapılamadı, hekim değerlendirmesi gerekli.";

    public static AnamnesisResult Parse(string note)
    {
        var lexicon = RuleFiles.Symptoms;
        var matched = new List<SymptomRule>();

        // Negation is scoped to a clause: "ateş yok, öksürük var".
        foreach (var clause in ClauseSeparator().Split(note))
        {
            var text = $" {TurkishText.NormalizeForSearch(clause)} ";
            if (lexicon.Negations.Any(n => text.Contains($" {n} ", StringComparison.Ordinal)))
            {
                continue;
            }

            matched.AddRange(lexicon.Symptoms.Where(s =>
                !matched.Contains(s) && s.Terms.Any(t => text.Contains($" {t}", StringComparison.Ordinal))));
        }

        var findings = ExtractMeasurements(note);

        if (matched.Count == 0)
        {
            return new AnamnesisResult(Unassessed, findings, Unassessed, []);
        }

        var tests = matched.SelectMany(s => s.Tests).DistinctBy(t => t.Name).ToList();
        return new AnamnesisResult(
            string.Join(", ", matched.Select(s => s.Label)),
            findings,
            string.Join(" ", matched.Select(s => s.Assessment).Distinct()),
            tests);
    }

    private static List<string> ExtractMeasurements(string note)
    {
        var findings = new List<string>();
        var text = TurkishText.NormalizeForSearch(note);

        if (BloodPressure().Match(text) is { Success: true } pressure)
        {
            findings.Add($"Tansiyon {pressure.Groups[1].Value}/{pressure.Groups[2].Value} mmHg");
        }

        if (Pulse().Match(text) is { Success: true } pulse)
        {
            findings.Add($"Nabız {pulse.Groups[1].Value}/dk");
        }

        if (Temperature().Match(text) is { Success: true } temperature)
        {
            findings.Add($"Ateş {temperature.Groups[1].Value} °C");
        }

        if (Saturation().Match(text) is { Success: true } saturation)
        {
            findings.Add($"SpO2 %{saturation.Groups[1].Value}");
        }

        return findings;
    }

    // Commas and dots between digits belong to numbers such as "37,8".
    [GeneratedRegex(@"[;!?\n]|(?<!\d)[.,]|[.,](?!\d)|\s(?:ama|ancak|fakat)\s", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ClauseSeparator();

    [GeneratedRegex(@"(?:\bTA\b|TANSİYON)\D{0,10}(\d{2,3})\s*/\s*(\d{2,3})")]
    private static partial Regex BloodPressure();

    [GeneratedRegex(@"NABIZ\D{0,10}(\d{2,3})")]
    private static partial Regex Pulse();

    [GeneratedRegex(@"ATEŞ\D{0,10}((?:3[4-9]|4[0-2])(?:[.,]\d)?)")]
    private static partial Regex Temperature();

    [GeneratedRegex(@"(?:SPO2|SATÜRASYON)\D{0,6}(\d{2,3})")]
    private static partial Regex Saturation();
}
