using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using Clinora.Business.Dtos;
using Clinora.Entities.Common;
using Clinora.UI.Common;
using DevExpress.XtraEditors;
using DevExpress.XtraRichEdit;
using DevExpress.XtraRichEdit.API.Native;

namespace Clinora.UI.Modules.Treatments;

/// <summary>Printable PDF documents of a clinical record.</summary>
internal static class ClinicalDocuments
{
    /// <summary>Asks for a file name, writes the document and offers to open it.</summary>
    public static void SaveAs(Control owner, string suggestedName, Action<string> write)
    {
        using var dialog = new XtraSaveFileDialog
        {
            Filter = "PDF dosyası (*.pdf)|*.pdf",
            DefaultExt = "pdf",
            FileName = string.Join("_", suggestedName.Split(Path.GetInvalidFileNameChars())) + ".pdf",
        };
        if (dialog.ShowDialog(owner) != DialogResult.OK)
        {
            return;
        }

        try
        {
            write(dialog.FileName);
            if (GridHelpers.Confirm(owner, "PDF kaydedildi. Şimdi açılsın mı?"))
            {
                using var process = Process.Start(new ProcessStartInfo(dialog.FileName) { UseShellExecute = true });
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or Win32Exception)
        {
            // Typically the file is still open in a PDF reader.
            XtraMessageBox.Show(
                owner,
                $"PDF kaydedilemedi veya açılamadı. Dosya açıksa kapatıp tekrar deneyin.{Environment.NewLine}{exception.Message}",
                "Dosya hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    public static void WritePrescription(TreatmentDetail detail, PrescriptionDto prescription, string path)
    {
        using var server = new RichEditDocumentServer();
        var document = server.Document;

        Add(document, "Clinora Klinik", 18, bold: true, ParagraphAlignment.Center);
        Add(document, "REÇETE", 13, bold: true, ParagraphAlignment.Center);
        Add(document, string.Empty);
        Add(document, $"Reçete no: {prescription.PrescriptionNumber}");
        Add(document, $"Tarih: {ClinicTime.ToLocal(prescription.IssuedAt):dd.MM.yyyy HH:mm}");
        Add(document, $"Hasta: {detail.PatientName}");
        Add(document, $"Hekim: {detail.DoctorName}");
        if (!string.IsNullOrWhiteSpace(detail.DiagnosisName))
        {
            Add(document, $"Tanı: {detail.DiagnosisCode} {detail.DiagnosisName}");
        }

        Add(document, string.Empty);
        var number = 1;
        foreach (var item in prescription.Items)
        {
            Add(document, $"{number++}. {item.MedicationName}", bold: true);
            Add(document, $"     Doz: {item.Dose}     Sıklık: {item.Frequency}     Süre: {item.DurationDays} gün");
            if (!string.IsNullOrWhiteSpace(item.Instructions))
            {
                Add(document, $"     Talimat: {item.Instructions}");
            }
        }

        if (!string.IsNullOrWhiteSpace(prescription.Notes))
        {
            Add(document, string.Empty);
            Add(document, $"Not: {prescription.Notes}");
        }

        Add(document, string.Empty);
        Add(document, "Kaşe / İmza", alignment: ParagraphAlignment.Right);
        Add(document, string.Empty);
        Add(document, "Örnek çıktıdır; resmî e-reçete yerine geçmez.", 8);

        server.ExportToPdf(path);
    }

    private static void Add(
        Document document, string text, float size = 11, bool bold = false,
        ParagraphAlignment alignment = ParagraphAlignment.Left)
    {
        var range = document.AppendText(text + Environment.NewLine);

        var characters = document.BeginUpdateCharacters(range);
        characters.FontName = "Calibri";
        characters.FontSize = size;
        characters.Bold = bold;
        document.EndUpdateCharacters(characters);

        var paragraphs = document.BeginUpdateParagraphs(range);
        paragraphs.Alignment = alignment;
        document.EndUpdateParagraphs(paragraphs);
    }
}
