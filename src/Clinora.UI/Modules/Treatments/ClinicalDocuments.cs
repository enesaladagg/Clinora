using System.IO;
using Clinora.Business.Dtos;
using Clinora.Entities.Common;
using Clinora.UI.Reports;
using DevExpress.XtraEditors;
using DevExpress.XtraReports.UI;

namespace Clinora.UI.Modules.Treatments;

/// <summary>Writes the printable documents of a clinical record as PDF.</summary>
internal static class ClinicalDocuments
{
    /// <summary>Null when the user gives up.</summary>
    public static string? AskPath(Control owner, string suggestedName)
    {
        using var dialog = new XtraSaveFileDialog
        {
            Filter = "PDF dosyası (*.pdf)|*.pdf",
            DefaultExt = "pdf",
            FileName = string.Join("_", suggestedName.Split(Path.GetInvalidFileNameChars())) + ".pdf",
        };
        return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.FileName : null;
    }

    public static Task WritePrescriptionAsync(TreatmentDetail detail, PrescriptionDto prescription, string path)
        => WriteAsync(() => new PrescriptionReport(detail, prescription), path);

    public static Task WriteEpicrisisAsync(TreatmentDetail detail, string text, string path)
        => WriteAsync(() => new EpicrisisReport(detail, text, ClinicTime.ToLocal(DateTime.UtcNow)), path);

    // The report is built and written on one background thread, so the window stays responsive.
    private static Task WriteAsync(Func<XtraReport> create, string path) => Task.Run(() =>
    {
        using var report = create();
        report.ExportOptions.Pdf.DocumentOptions.Title = report.DisplayName;
        report.ExportOptions.Pdf.DocumentOptions.Application = "Clinora";
        report.ExportToPdf(path);
    });
}
