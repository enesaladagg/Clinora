using Clinora.Business.Dtos;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.UI.Common;
using Clinora.UI.Modules.Treatments;

namespace Clinora.UI.Reports;

/// <summary>An imaging report in the usual order: clinical question, technique, findings, conclusion, then the pictures.</summary>
internal sealed class ImagingResultReport : ClinicReport
{
    private const int PrintedSide = 1600;

    public ImagingResultReport(ImagingDetail detail)
        : base("Görüntüleme Raporu", detail.Document.ProtocolNumber, ClinicTime.ToLocal(detail.ReportedAt ?? detail.Order.OrderedAt))
    {
        AddFacts(
        [
            .. Facts.Of(detail.Document),
            ("Yöntem", Captions.Of(detail.Order.Modality)),
            ("Bölge", detail.Order.Side == ImagingSide.None
                ? detail.Order.BodyPart
                : $"{detail.Order.BodyPart} ({Captions.Of(detail.Order.Side).ToLower(TurkishText.Culture)})"),
            ("İstem tarihi", ClinicTime.ToLocal(detail.Order.OrderedAt).ToString("dd.MM.yyyy HH:mm", TurkishText.Culture)),
            ("Çekim tarihi", detail.PerformedOn?.ToString("dd.MM.yyyy", TurkishText.Culture)),
            ("Raporlayan", detail.ReportedBy),
            ("Çekim yeri", detail.Facility),
        ]);
        AddSection("Klinik bilgi", detail.Order.Question);
        AddSection("Risk gerekçesi", detail.RiskReason);
        AddSection("Teknik", detail.Technique);
        AddSection("Bulgular", detail.Findings);
        AddSection("Sonuç", detail.Order.Conclusion);
        AddSignature(detail.ReportedBy ?? string.Empty, diploma: null);
        AddPictures(
            "Çekim görüntüleri",
            detail.Images
                .Select(i => (i.FileName, Picture: ImagingPictures.Decode(i.Content, PrintedSide)))
                .Where(i => i.Picture is not null)
                .Select(i => (i.FileName, (Image)i.Picture!))
                .ToList());
    }

    protected override string Disclaimer => "Eğitim amaçlı örnek çıktıdır; resmî radyoloji raporu yerine geçmez.";

    private void AddSection(string title, string? text)
    {
        if (!string.IsNullOrWhiteSpace(text))
        {
            AddHeading(title);
            AddText(text);
        }
    }
}
