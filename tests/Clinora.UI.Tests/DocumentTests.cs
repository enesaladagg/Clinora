using System.Text;
using Clinora.Business.Dtos;
using Clinora.Entities.Enums;
using Clinora.UI.Modules.Treatments;
using Clinora.UI.Reports;
using DevExpress.XtraReports.UI;

namespace Clinora.UI.Tests;

/// <summary>The printed prescription, epicrisis, laboratory and imaging report: a real PDF file with the right content.</summary>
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

    private static LabReportDto Laboratory(decimal? crp) => new(
        Detail(Prescription()).Document,
        new LabOrderDto(
            Guid.NewGuid(), Guid.NewGuid(), Moment, "Aç karnına alındı.",
            [Line("HGB", "Hemoglobin", 10.2m, 13.5m, 17.5m, LabFlag.Low), Line("CRP", "CRP", crp, null, 5, crp is null ? null : LabFlag.Normal)], 1),
        Moment.AddHours(2), crp is not null);

    private static LabResultDto Line(string code, string name, decimal? value, decimal? low, decimal? high, LabFlag? flag) => new(
        Guid.NewGuid(), Guid.NewGuid(), Moment, LabOrderStatus.Requested, code, name, "g/dL", value, low, high, flag, "", false, false);

    private static byte[] PictureFile(int width, int height)
    {
        using var bitmap = new Bitmap(width, height);
        using var stream = new MemoryStream();
        bitmap.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
        return stream.ToArray();
    }

    private static ImagingDetail Imaging(int pictures, string findings = "Eklem aralığı dar.") => new(
        new ImagingOrderDto(
            Guid.NewGuid(), Guid.NewGuid(), "Şükrü Çığ", "P-000042", Moment, ImagingModality.XRay, "Diz", ImagingSide.Right,
            "Kireçlenme var mı?", ImagingStatus.Reported, "Osteoartrit ile uyumlu.", pictures, "Uzm. Dr. Işıl Öz", true),
        Detail(Prescription()).Document, null, Moment.AddHours(3), new DateOnly(2026, 12, 14), "Örnek Merkez", "Dr. Nermin Aksoy",
        "Ön-arka ve yan grafi.", findings,
        Enumerable.Range(1, pictures).Select(i => new ImagingImageDto(Guid.NewGuid(), $"cekim-{i}.png", PictureFile(60, 90))).ToList(), 1);

    [Fact]
    public async Task The_documents_are_written_as_pdf_files()
    {
        var folder = Directory.CreateTempSubdirectory("clinora-pdf-").FullName;
        try
        {
            var prescription = Prescription();
            var detail = Detail(prescription);
            var first = Path.Combine(folder, "recete.pdf");
            var second = Path.Combine(folder, "epikriz.pdf");
            var third = Path.Combine(folder, "tetkik.pdf");
            await ClinicalDocuments.WritePrescriptionAsync(detail, prescription, first);
            await ClinicalDocuments.WriteEpicrisisAsync(detail, "Hasta şifa ile taburcu edildi.", second);
            await ClinicalDocuments.WriteLaboratoryAsync(Laboratory(3), third);
            var fourth = Path.Combine(folder, "goruntuleme.pdf");
            await ClinicalDocuments.WriteImagingAsync(Imaging(1), fourth);
            foreach (var file in new[] { first, second, third, fourth })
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
    public void A_laboratory_report_shows_values_limits_and_what_they_mean()
    {
        var text = TextOf(new LabReport(Laboratory(3)));
        foreach (var expected in new[]
                 {
                     "Tetkik Sonucu", "Şükrü Çığ", "Hemogram", "İltihap Göstergeleri", "10,2", "13,5 – 17,5", "Düşük", "en çok 5",
                     "Normal", "Aç karnına alındı.", "DPL-1",
                 })
        {
            Assert.Contains(expected, text, StringComparison.Ordinal);
        }

        Assert.DoesNotContain("10000000146", text, StringComparison.Ordinal);
        Assert.DoesNotContain("eksiktir", text, StringComparison.Ordinal);
    }

    [Fact]
    public void A_laboratory_report_with_missing_values_says_so()
    {
        var text = TextOf(new LabReport(Laboratory(null)));
        Assert.Contains("Tetkik Ön Raporu", text, StringComparison.Ordinal);
        Assert.Contains("Bekleniyor", text, StringComparison.Ordinal);
        Assert.Contains("eksiktir", text, StringComparison.Ordinal);
    }

    [Fact]
    public void An_imaging_report_follows_the_usual_order_and_names_its_author()
    {
        var text = TextOf(new ImagingResultReport(Imaging(1)));
        var last = -1;
        foreach (var expected in new[]
                 {
                     "Görüntüleme Raporu", "Diz (sağ)", "Klinik bilgi", "Kireçlenme var mı?", "Teknik", "Ön-arka ve yan grafi.", "Bulgular",
                     "Eklem aralığı dar.", "Sonuç", "Osteoartrit ile uyumlu.", "Çekim görüntüleri", "cekim-1.png",
                 })
        {
            var position = text.IndexOf(expected, last + 1, StringComparison.Ordinal);
            Assert.True(position > last, expected);
            last = position;
        }

        Assert.Contains("Dr. Nermin Aksoy", text, StringComparison.Ordinal);
        Assert.DoesNotContain("10000000146", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Risk gerekçesi", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    [InlineData(6, 2)]
    public void All_pictures_share_one_extra_page(int pictures, int pages)
    {
        using var report = new ImagingResultReport(Imaging(pictures));
        report.CreateDocument();
        Assert.Equal(pages, report.Pages.Count);
    }

    [Fact]
    public void A_large_picture_is_made_smaller_and_a_broken_one_is_refused()
    {
        using (var picture = ImagingPictures.Decode(PictureFile(400, 200), 100)!)
        {
            Assert.Equal(new Size(100, 50), picture.Size);
        }

        Assert.Null(ImagingPictures.Decode([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2], 100));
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
