using Clinora.Entities.Clinical;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.People;

namespace Clinora.DataAccess.Seed;

/// <summary>
/// Imaging examinations that fit the diagnosis of a seeded record. Nothing is random here, so the rest of
/// the demo data stays what it was. The pictures are drawings marked as such, never pictures of a person.
/// </summary>
internal sealed class SeedImaging(DateTime now)
{
    private const string Radiologist = "Uzm. Dr. Nermin Aksoy";
    private const string Facility = "Örnek Görüntüleme Merkezi";

    /// <summary>The picture taken before a therapy plan is written.</summary>
    public void BeforeTherapy(ClinicalRecord record, Patient patient, DateTime startedAt)
    {
        // A pacemaker rules out the usual magnetic resonance examination.
        var modality = patient.HasPacemaker ? ImagingModality.XRay : ImagingModality.Mri;
        Add(record, patient, startedAt, isOpen: false, new Case(
            modality, "Bel omurgası", ImagingSide.None, "Üç haftadır süren bel ağrısında disk hastalığı var mı?",
            modality == ImagingModality.Mri ? "Kontrastsız; sagittal ve aksiyel T1, T2 ağırlıklı kesitler." : "Ön-arka ve yan grafi.",
            "L4-L5 aralığında disk yüksekliği hafif azalmıştır. Omurga dizilimi doğaldır. Kemik yapılarda kırık izlenmemiştir.",
            "L4-L5 düzeyinde hafif disk dejenerasyonu. Klinik bulgularla birlikte değerlendirilmesi önerilir.",
            "bel-omurgasi.png"));
    }

    public void OrderFor(ClinicalRecord record, Patient patient, DateTime orderedAt, bool isOpen)
    {
        var @case = record.DiagnosisCode switch
        {
            "M17.1" => new Case(
                ImagingModality.XRay, "Diz", ImagingSide.Right, "Merdiven inerken artan sağ diz ağrısında kireçlenme var mı?",
                "Ayakta ön-arka ve yan grafi.",
                "İç eklem aralığı hafif daralmıştır. Tibia platosunda küçük osteofitler vardır. Kırık izlenmemiştir.",
                "Hafif diz osteoartriti ile uyumlu görünüm.", "diz.png"),
            "S93.4" => new Case(
                ImagingModality.XRay, "Ayak bileği", ImagingSide.Left, "Spor yaralanması sonrası kırık var mı?",
                "Ön-arka, yan ve mortis grafileri.",
                "Kemik bütünlüğü korunmuştur. Eklem aralığı doğaldır. Dış malleol çevresinde yumuşak doku şişliği vardır.",
                "Kırık izlenmedi. Yumuşak doku şişliği.", "ayak-bilegi.png"),
            "K21.9" => new Case(
                ImagingModality.Ultrasound, "Üst karın", ImagingSide.None, "Yemek sonrası yanmada safra kesesi taşı var mı?",
                "Aç karnına, konveks prob ile.",
                "Karaciğer boyutu ve yapısı doğaldır. Safra kesesinde taş izlenmemiştir. Safra yolları geniş değildir.",
                "Üst karın ultrasonunda patolojik bulgu saptanmadı.", null),
            _ => null,
        };
        if (@case is not null)
        {
            Add(record, patient, orderedAt, isOpen, @case);
        }
    }

    /// <summary>The report of an open visit is still on its way.</summary>
    private void Add(ClinicalRecord record, Patient patient, DateTime orderedAt, bool isOpen, Case @case)
    {
        var order = record.OrderImaging(
            new ImagingRequest(@case.Modality, @case.BodyPart, @case.Side, @case.Question, MayBePregnant: false, RiskReason: null),
            patient, orderedAt);
        order.CreatedAt = orderedAt;
        var reportedAt = orderedAt.AddHours(3);
        if (isOpen || reportedAt > now)
        {
            return;
        }

        order.Report(
            new ImagingReport(
                ClinicTime.DateOf(reportedAt), Facility, Radiologist, @case.Technique, @case.Findings, @case.Conclusion),
            reportedAt);
        if (@case.Picture is not null)
        {
            order.AddImage(@case.Picture, Read(@case.Picture)).CreatedAt = reportedAt;
        }
    }

    private static byte[] Read(string name)
    {
        using var stream = typeof(SeedImaging).Assembly.GetManifestResourceStream($"Seed.{name}")
            ?? throw new InvalidOperationException($"Seed picture {name} is missing.");
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }

    private sealed record Case(
        ImagingModality Modality, string BodyPart, ImagingSide Side, string Question, string Technique, string Findings,
        string Conclusion, string? Picture);
}
