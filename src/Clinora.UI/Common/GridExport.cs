using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using Clinora.Entities.Common;
using DevExpress.Drawing;
using DevExpress.Drawing.Printing;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraPrinting;

namespace Clinora.UI.Common;

/// <summary>Writes a list, exactly as filtered on the screen, to PDF or Excel.</summary>
internal static class GridExport
{
    public static void ToPdf(GridView view, string title)
        => Save(view, title, "PDF dosyası (*.pdf)|*.pdf", ".pdf", path => WritePdf(view, title, path));

    internal static void WritePdf(GridView view, string title, string path)
    {
        view.OptionsPrint.AutoWidth = true;
        view.OptionsPrint.PrintDetails = false;
        view.OptionsPrint.UsePrintStyles = true;
        view.AppearancePrint.HeaderPanel.BackColor = ClinoraTheme.PrimaryTint;
        view.AppearancePrint.HeaderPanel.BorderColor = ClinoraTheme.Border;
        ClinoraTheme.Use(view.AppearancePrint.HeaderPanel, ClinoraTheme.MetaStrong, ClinoraTheme.Primary);
        view.AppearancePrint.HeaderPanel.Options.UseBackColor = true;
        view.AppearancePrint.HeaderPanel.Options.UseBorderColor = true;
        view.AppearancePrint.Lines.BackColor = ClinoraTheme.Border;
        view.AppearancePrint.Lines.Options.UseBackColor = true;
        ClinoraTheme.Use(view.AppearancePrint.Row, ClinoraTheme.Meta, ClinoraTheme.Text);
        using var system = new PrintingSystem();
        using var link = new PrintableComponentLink(system)
        {
            Component = view.GridControl,
            Landscape = true,
            PaperKind = DXPaperKind.A4,
            Margins = new DXMargins(50, 50, 50, 50),
        };
        using var mark = Branding.CreateMark(96);
        link.CreateReportHeaderArea += (_, e) =>
        {
            var width = e.Graph.ClientPageSize.Width;
            e.Graph.BackColor = Color.Transparent;
            e.Graph.BorderWidth = 0;
            e.Graph.DrawImage(mark, new RectangleF(0, 4, 42, 42), BorderSide.None, Color.Transparent);
            e.Graph.ForeColor = ClinoraTheme.Ink;
            e.Graph.Font = new DXFont("Segoe UI Semibold", 15F);
            e.Graph.DrawString(title, new RectangleF(52, 0, width - 52, 34));
            e.Graph.ForeColor = ClinoraTheme.Muted;
            e.Graph.Font = new DXFont("Segoe UI", 9F);
            e.Graph.DrawString(
                $"Clinora  ·  {DateTime.Now.ToString("d MMMM yyyy HH:mm", TurkishText.Culture)}  ·  {view.DataRowCount} kayıt",
                new RectangleF(52, 34, width - 52, 30));
        };
        link.PageHeaderFooter = new PageHeaderFooter(
            null,
            new PageFooterArea(["Clinora", string.Empty, "Sayfa [Page #] / [Pages #]"], new Font("Segoe UI", 8F), BrickAlignment.Center));
        link.CreateDocument();
        link.ExportToPdf(path);
    }

    public static void ToExcel(GridView view, string title)
        => Save(view, title, "Excel çalışma kitabı (*.xlsx)|*.xlsx", ".xlsx",
            path => view.ExportToXlsx(path, new XlsxExportOptionsEx { SheetName = title }));

    private static void Save(GridView view, string title, string filter, string extension, Action<string> write)
    {
        var owner = view.GridControl;
        using var dialog = new XtraSaveFileDialog
        {
            Filter = filter,
            DefaultExt = extension.TrimStart('.'),
            FileName = $"Clinora {title} {DateTime.Today:yyyy-MM-dd}{extension}",
        };
        if (dialog.ShowDialog(owner) != DialogResult.OK)
        {
            return;
        }

        try
        {
            write(dialog.FileName);
            Announce(owner, dialog.FileName);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Typically the file is still open in another program.
            Toast.Warn(owner, "Dosya kaydedilemedi", "Dosya açıksa kapatıp yeniden deneyin.");
        }
    }

    /// <summary>Tells that a file was written; a click opens it.</summary>
    public static void Announce(Control owner, string path)
        => Toast.Success(owner, "Dosya kaydedildi", $"{Path.GetFileName(path)} · açmak için tıklayın", () =>
        {
            try
            {
                using var process = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch (Win32Exception)
            {
                Toast.Warn(owner, "Dosya açılamadı", "Bu dosya türünü açan bir program bulunamadı.");
            }
        });
}
