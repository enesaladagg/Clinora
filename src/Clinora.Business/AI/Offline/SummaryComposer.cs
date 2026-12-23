using Clinora.Business.AI.Contracts;

namespace Clinora.Business.AI.Offline;

/// <summary>Deterministic patient summary built only from what is recorded.</summary>
internal static class SummaryComposer
{
    public static PatientSummaryResult Compose(PatientSummaryRequest request)
    {
        var patient = request.Patient;
        var history = request.History.OrderByDescending(v => v.Date).ToList();

        var overview = $"{patient.Age} yaşında {(patient.Gender == "Kadın" ? "kadın" : "erkek")} hasta. ";
        overview += history.Count == 0
            ? "Klinikte daha önceki bir muayene kaydı yok."
            : $"Önceki {history.Count} kayıt var; sonuncusu {history[0].Date:dd.MM.yyyy} tarihinde " +
              $"{history[0].DepartmentName} bölümünde{Suffix(history[0].Diagnosis)}.";

        var highlights = new List<string>();
        highlights.AddRange(patient.Allergies.Select(a => $"Alerji: {a.Name}" + (a.Severity is null ? string.Empty : $" ({a.Severity})")));
        highlights.AddRange(patient.ChronicConditions.Select(c => $"Kronik hastalık: {c.Name}"));
        highlights.AddRange(patient.CurrentMedications.Select(m => $"Kullandığı ilaç: {m.Name}"));
        if (patient.HasPacemaker)
        {
            highlights.Add("Kalp pili var.");
        }

        highlights.AddRange(history
            .Where(v => v.Diagnosis.Length > 0)
            .GroupBy(v => v.Diagnosis)
            .Where(g => g.Count() > 1)
            .Select(g => $"Tekrarlayan tanı: {g.Key} ({g.Count()} kez)"));

        var followUps = history
            .Where(v => v.IsOpen)
            .Select(v => $"Açık kayıt: {v.DepartmentName} {v.RecordType}{Suffix(v.Progress ?? v.Diagnosis)}")
            .ToList();
        if (history.FirstOrDefault(v => v.Medications.Count > 0) is { } last)
        {
            followUps.Add($"Son reçetedeki ilaçların kullanımı sorulmalı: {string.Join(", ", last.Medications)}");
        }

        if (patient.Allergies.Count == 0)
        {
            followUps.Add("Kayıtlı alerji yok; hastaya sorularak doğrulanmalı.");
        }

        return new PatientSummaryResult(overview, highlights.Take(30).ToList(), followUps.Take(30).ToList());
    }

    private static string Suffix(string detail) => detail.Length == 0 ? string.Empty : $" ({detail})";
}
