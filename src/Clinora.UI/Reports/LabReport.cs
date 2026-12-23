using Clinora.Business.Dtos;
using Clinora.Entities.Clinical;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.UI.Common;
using Clinora.UI.Modules.Treatments;

namespace Clinora.UI.Reports;

/// <summary>The results of one laboratory order, grouped by panel, with their reference limits.</summary>
internal sealed class LabReport : ClinicReport
{
    public LabReport(LabReportDto report)
        : base(
            report.IsComplete ? "Tetkik Sonucu" : "Tetkik Ön Raporu",
            report.Document.ProtocolNumber,
            ClinicTime.ToLocal(report.ResultedAt))
    {
        AddFacts(
        [
            .. Facts.Of(report.Document),
            ("İstem tarihi", Moment(report.Order.OrderedAt)),
            ("Sonuç tarihi", Moment(report.ResultedAt)),
        ]);
        foreach (var panel in report.Order.Results.GroupBy(r => LabTestCatalog.Find(r.TestCode).Panel))
        {
            var lines = panel.Select(l => new LabRow(l)).ToList();
            AddHeading(panel.Key);
            AddTable(
                [("Tetkik", 230), ("Sonuç", 110), ("Birim", 110), ("Referans aralığı", 157), ("Durum", 120)],
                lines.Select(l => new[]
                {
                    l.TestName, l.Value is { } value ? LabRow.Number(value) : "—", l.Unit, l.Range,
                    l.Flag is { } flag ? Captions.Of(flag) : "Bekleniyor",
                }),
                Enumerable.Range(0, lines.Count).Where(i => lines[i].IsAbnormal).ToHashSet());
        }

        if (!string.IsNullOrWhiteSpace(report.Order.Notes))
        {
            AddHeading("İstem notu");
            AddText(report.Order.Notes);
        }

        if (!report.IsComplete)
        {
            AddText("Bazı sonuçlar henüz gelmedi; bu rapor eksiktir.", Tone.Danger.Fore);
        }

        AddSignature(report.Document.DoctorName, report.Document.DiplomaNumber);
    }

    protected override string Disclaimer => "Eğitim amaçlı örnek çıktıdır; resmî laboratuvar raporu yerine geçmez.";

    private static string Moment(DateTime utc)
        => ClinicTime.ToLocal(utc).ToString("dd.MM.yyyy HH:mm", TurkishText.Culture);
}
