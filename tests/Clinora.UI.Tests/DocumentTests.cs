using System.Text;
using Clinora.Business.Dtos;
using Clinora.Entities.Enums;
using Clinora.UI.Modules.Treatments;
using Clinora.UI.Reports;
using DevExpress.XtraReports.UI;

namespace Clinora.UI.Tests;

/// <summary>The printed prescription and epicrisis: a real PDF file with the right content.</summary>
public sealed class DocumentTests
{
    private static readonly DateTime Moment = new(2026, 12, 14, 9, 30, 0, DateTimeKind.Utc);

    private static PrescriptionDto Prescription(int items = 2) => new(
        Guid.NewGuid(), "R-2026-000123", Moment, "Bol su için.", null,
        Enumerable.Range(1, items)
            .Select(i => new PrescriptionItemDto(Guid.NewGuid(), $"Örnek ilaç {i}", "1 tablet", "Günde 2 kez", 7, "Tok karnına"))
            .ToList());

    private static TreatmentDetail Detail(PrescriptionDto prescription) => new(
        Guid.NewGuid(), "Muayene", false, Guid.NewGuid(), "Şükrü Çığ", Guid.NewGuid(), "Uzm. Dr. Işıl Öz",
        TreatmentStatus.Completed, null, "Öksürük", "Not", "J45", "Astım", null, null, ExaminationSpecialty.General,
        null, null, null, 100, [], [], [prescription],
        new MedicalProfile([new AllergyInfo("Penisilin", AllergySeverity.Severe)], ["Astım"], [], false), 1,
        new RecordAbilities(true, false, false, new HashSet<TreatmentAction>()),
        new DocumentFacts("Şükrü Çığ", "P-000042", "10000000146", new DateOnly(1980, 2, 3), Gender.Male,
            "Uzm. Dr. Işıl Öz", "DPL-1", "Dahiliye", Moment, Moment.AddMinutes(20)));

    private static string TextOf(XtraReport report)
    {
        using (report)
        using (var stream = new MemoryStream())
        {
            report.ExportToText(stream, new DevExpress.XtraPrinting.TextExportOptions(" ", Encoding.UTF8));
            return Encoding.UTF8.GetString(stream.ToArray());
        }
    }

    [Fact]
    public async Task Both_documents_are_written_as_pdf_files()
    {
        var folder = Directory.CreateTempSubdirectory("clinora-pdf-").FullName;
        try
        {
            var prescription = Prescription();
            var detail = Detail(prescription);
            var first = Path.Combine(folder, "recete.pdf");
            var second = Path.Combine(folder, "epikriz.pdf");
            await ClinicalDocuments.WritePrescriptionAsync(detail, prescription, first);
            await ClinicalDocuments.WriteEpicrisisAsync(detail, "Hasta şifa ile taburcu edildi.", second);
            foreach (var file in new[] { first, second })
            {
                var bytes = await File.ReadAllBytesAsync(file, TestContext.Current.CancellationToken);
                Assert.True(bytes.Length > 2_000);
                Assert.Equal("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));
            }
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void A_prescription_names_the_patient_the_doctor_and_every_drug()
    {
        var prescription = Prescription(3);
        var text = TextOf(new PrescriptionReport(Detail(prescription), prescription));
        foreach (var expected in new[]
                 {
                     "R-2026-000123", "Şükrü Çığ", "Işıl Öz", "J45", "Örnek ilaç 1", "Örnek ilaç 2", "Örnek ilaç 3", "Günde 2 kez",
                 })
        {
            Assert.Contains(expected, text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void A_long_prescription_continues_on_another_page()
    {
        var prescription = Prescription(60);
        using var report = new PrescriptionReport(Detail(prescription), prescription);
        report.CreateDocument();
        Assert.True(report.Pages.Count > 1);
    }

    [Fact]
    public void An_epicrisis_carries_the_text_and_the_allergy_warning()
    {
        var text = TextOf(new EpicrisisReport(Detail(Prescription()), "Hasta şifa ile taburcu edildi.", Moment));
        Assert.Contains("Hasta şifa ile taburcu edildi.", text, StringComparison.Ordinal);
        Assert.Contains("Penisilin", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Open_record_prints_a_marked_draft_and_names_the_diagnosis_once()
    {
        var open = Detail(Prescription()) with { Status = TreatmentStatus.InProgress };
        using (var draft = new EpicrisisReport(open, "Tanı: J45 Astım", Moment))
        {
            Assert.Equal("TASLAK", draft.Watermark.Text);
        }

        var text = TextOf(new EpicrisisReport(open, "Tanı: J45 Astım", Moment));
        Assert.Contains("Epikriz Taslağı", text, StringComparison.Ordinal);
        Assert.Equal(2, text.Split("J45 Astım").Length);

        using var final = new EpicrisisReport(Detail(Prescription()), "Tanı: J45 Astım", Moment);
        Assert.NotEqual("TASLAK", final.Watermark.Text);
    }

    [Theory]
    [InlineData(null, "—")]
    [InlineData("Gemini: API anahtarı tanımlı değil; Groq: API anahtarı tanımlı değil", "Gemini ve Groq: bağlantı kurulmamış")]
    [InlineData("Gemini: HTTP 429 (Too Many Requests); Groq: ağ hatası", "Gemini: kullanım sınırı doldu · Groq: internete ulaşılamadı")]
    public void Fallback_trail_is_told_in_plain_words(string? trail, string expected)
        => Assert.Equal(expected, Clinora.UI.Modules.Ai.FallbackTexts.Readable(trail));
}
