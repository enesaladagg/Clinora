using Clinora.Business.Dtos;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.UI.Common;

namespace Clinora.UI.Reports;

/// <summary>Prescription as a printable document.</summary>
internal sealed class PrescriptionReport : ClinicReport
{
    public PrescriptionReport(TreatmentDetail detail, PrescriptionDto prescription)
        : base("Reçete", prescription.PrescriptionNumber, ClinicTime.ToLocal(prescription.IssuedAt))
    {
        AddFacts([.. Facts.Of(detail), ("Tanı", $"{detail.DiagnosisCode} {detail.DiagnosisName}".Trim())]);
        AddHeading("İlaçlar");
        AddTable(
            [("#", 34), ("İlaç", 215), ("Doz", 90), ("Sıklık", 110), ("Süre", 68), ("Talimat", 210)],
            prescription.Items.Select((item, i) => new[]
            {
                (i + 1).ToString(TurkishText.Culture), item.MedicationName, item.Dose, item.Frequency,
                $"{item.DurationDays} gün", item.Instructions ?? string.Empty,
            }));
        if (!string.IsNullOrWhiteSpace(prescription.Notes))
        {
            AddHeading("Hekim notu");
            AddText(prescription.Notes);
        }

        // A prescription written against a warning carries the doctor's reason, as the record does.
        if (!string.IsNullOrWhiteSpace(prescription.RiskAcknowledgementReason))
        {
            AddHeading("Risk gerekçesi");
            AddText(prescription.RiskAcknowledgementReason, Tone.Danger.Fore);
        }

        AddSignature(detail.Document.DoctorName, detail.Document.DiplomaNumber);
    }

    protected override string Disclaimer => "Eğitim amaçlı örnek çıktıdır; resmî e-reçete yerine geçmez.";
}

/// <summary>Discharge summary: who, what was found, what was given and the doctor's own text.</summary>
internal sealed class EpicrisisReport : ClinicReport
{
    public EpicrisisReport(TreatmentDetail detail, string epicrisisText, DateTime printedLocal)
        : base(IsDraft(detail) ? "Epikriz Taslağı" : "Epikriz", detail.RecordType, printedLocal)
    {
        if (IsDraft(detail))
        {
            MarkAsDraft();
        }

        AddFacts(
        [
            .. Facts.Of(detail),
            ("Başlangıç", Date(detail.Document.StartedAt)),
            ("Bitiş", detail.Document.CompletedAt is null ? Captions.Of(detail.Status) : Date(detail.Document.CompletedAt)),
        ]);

        var profile = detail.Profile;
        var warnings = new List<string>();
        if (profile.Allergies.Count > 0)
        {
            warnings.Add("Alerji: " + string.Join(", ", profile.Allergies.Select(a => $"{a.Name} ({Captions.Of(a.Severity)})")));
        }

        if (profile.ChronicConditions.Count > 0)
        {
            warnings.Add("Kronik hastalık: " + string.Join(", ", profile.ChronicConditions));
        }

        if (profile.HasPacemaker)
        {
            warnings.Add("Kalp pili var");
        }

        if (warnings.Count > 0)
        {
            AddHeading("Tıbbi uyarılar");
            AddText(string.Join(Environment.NewLine, warnings), Tone.Danger.Fore);
        }

        // The drafted text already names the diagnosis; printing it twice looks like two diagnoses.
        if (!string.IsNullOrWhiteSpace(detail.DiagnosisName)
            && !epicrisisText.Contains(detail.DiagnosisName, StringComparison.CurrentCultureIgnoreCase))
        {
            AddHeading("Tanı");
            AddText($"{detail.DiagnosisCode} {detail.DiagnosisName}".Trim());
        }

        AddHeading("Epikriz metni");
        // Plain text on purpose: the rich text control prints the evaluation notice across the words themselves.
        // The notice stays where the report prints it, below the page.
        AddText(epicrisisText);

        var medications = detail.Prescriptions.SelectMany(p => p.Items.Select(i => (p.PrescriptionNumber, Item: i))).ToList();
        if (medications.Count > 0)
        {
            AddHeading("Yazılan ilaçlar");
            AddTable(
                [("Reçete no", 130), ("İlaç", 247), ("Doz", 110), ("Sıklık", 150), ("Süre", 90)],
                medications.Select(m => new[]
                {
                    m.PrescriptionNumber, m.Item.MedicationName, m.Item.Dose, m.Item.Frequency, $"{m.Item.DurationDays} gün",
                }));
        }

        AddSignature(detail.Document.DoctorName, detail.Document.DiplomaNumber);
    }

    /// <summary>An open record can still change, so its paper must not pass for the final one.</summary>
    private static bool IsDraft(TreatmentDetail detail) => detail.Status != TreatmentStatus.Completed;

    private static string Date(DateTime? utc)
        => utc is { } at ? ClinicTime.ToLocal(at).ToString("dd.MM.yyyy", TurkishText.Culture) : "—";
}

internal static class Facts
{
    public static (string Name, string? Value)[] Of(TreatmentDetail detail) => Of(detail.Document);

    public static (string Name, string? Value)[] Of(DocumentFacts facts)
    {
        var id = facts.NationalId;
        return
        [
            ("Hasta", facts.PatientName),
            ("Hekim", facts.DoctorName),
            ("Protokol no", facts.ProtocolNumber),
            ("Bölüm", facts.DepartmentName),
            // Paper leaves the building, so the identity number is only recognisable, not readable.
            ("T.C. kimlik no", id.Length == 11 ? $"{id[..3]}••••••{id[^2..]}" : id),
            ("Doğum tarihi", $"{facts.BirthDate.ToString("dd.MM.yyyy", TurkishText.Culture)}  ·  {Captions.Of(facts.Gender)}"),
        ];
    }
}
