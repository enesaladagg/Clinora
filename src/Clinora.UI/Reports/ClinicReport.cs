using Clinora.Entities.Common;
using Clinora.UI.Common;
using DevExpress.Drawing;
using DevExpress.Drawing.Printing;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;

namespace Clinora.UI.Reports;

/// <summary>
/// The letterhead every printed document shares: logo and title at the top, page number and
/// disclaimer at the bottom. Derived reports only add their own content.
/// </summary>
internal abstract class ClinicReport : XtraReport
{
    // Hundredths of an inch on A4 with half inch margins.
    protected const float PageContentWidth = 727F;
    private const float RowHeight = 20F;

    private float _top;

    protected ClinicReport(string title, string reference, DateTime dateLocal)
    {
        PaperKind = DXPaperKind.A4;
        Margins = new DXMargins(50, 50, 50, 60);
        Font = new DXFont("Segoe UI", 9.75F);
        ForeColor = ClinoraTheme.Text;
        DisplayName = title;
        RequestParameters = false;

        Bands.Add(new TopMarginBand { HeightF = 50 });
        Body = new DetailBand { HeightF = 0 };
        Bands.Add(Body);
        // A report without a data source prints its detail band exactly once.
        var header = new ReportHeaderBand { HeightF = 74 };
        header.Controls.Add(new XRPictureBox
        {
            BoundsF = new RectangleF(0, 4, 50, 50),
            Image = Branding.CreateMark(200),
            Sizing = ImageSizeMode.ZoomImage,
        });
        header.Controls.Add(Label("Clinora", 60, 4, 260, 28, new DXFont("Segoe UI Semibold", 17F), ClinoraTheme.Ink));
        header.Controls.Add(Label("Klinik yönetimi ve tedavi takibi", 60, 32, 300, 20, new DXFont("Segoe UI", 9F), ClinoraTheme.Muted));
        header.Controls.Add(Label(title, 367, 0, 360, 34, new DXFont("Segoe UI Semibold", 17F), ClinoraTheme.Primary, TextAlignment.MiddleRight));
        header.Controls.Add(Label(
            $"{reference}   ·   {dateLocal.ToString("dd.MM.yyyy HH:mm", TurkishText.Culture)}".TrimStart(' ', '·'),
            327, 32, 400, 20, new DXFont("Segoe UI", 9F), ClinoraTheme.Muted, TextAlignment.MiddleRight));
        header.Controls.Add(new XRLine
        {
            BoundsF = new RectangleF(0, 62, PageContentWidth, 4), ForeColor = ClinoraTheme.Primary, LineWidth = 2,
        });
        Bands.Add(header);

        var footer = new PageFooterBand { HeightF = 26 };
        footer.Controls.Add(Label(Disclaimer, 0, 6, 560, 18, new DXFont("Segoe UI", 8F), ClinoraTheme.Muted));
        footer.Controls.Add(new XRPageInfo
        {
            BoundsF = new RectangleF(567, 6, 160, 18),
            PageInfo = PageInfo.NumberOfTotal,
            TextFormatString = "Sayfa {0} / {1}",
            Font = new DXFont("Segoe UI", 8F),
            ForeColor = ClinoraTheme.Muted,
            TextAlignment = TextAlignment.MiddleRight,
        });
        Bands.Add(footer);
        Bands.Add(new BottomMarginBand { HeightF = 60 });
    }

    protected virtual string Disclaimer => "Eğitim amaçlı örnek çıktıdır; resmî belge yerine geçmez.";

    protected DetailBand Body { get; }

    /// <summary>Two columns of name and value, e.g. patient on the left and doctor on the right.</summary>
    protected void AddFacts(params (string Name, string? Value)[] facts)
    {
        var table = Table(0, (facts.Length + 1) / 2 * (RowHeight + 3));
        table.BackColor = ClinoraTheme.Canvas;
        table.BeginInit();
        for (var i = 0; i < facts.Length; i += 2)
        {
            var row = new XRTableRow();
            foreach (var (name, value) in new[] { facts[i], i + 1 < facts.Length ? facts[i + 1] : (string.Empty, null) })
            {
                row.Cells.Add(Cell(name, 95, new DXFont("Segoe UI", 8.75F), ClinoraTheme.Muted));
                row.Cells.Add(Cell(value ?? string.Empty, 268.5F, new DXFont("Segoe UI Semibold", 9.5F), ClinoraTheme.Ink));
            }

            table.Rows.Add(row);
        }

        table.EndInit();
        Place(table, 14);
    }

    /// <summary>A pale word across every page.</summary>
    protected void MarkAsDraft()
    {
        Watermark.Text = "TASLAK";
        Watermark.Font = new DXFont("Segoe UI Semibold", 96F);
        Watermark.ForeColor = ClinoraTheme.Muted;
        Watermark.TextTransparency = 215;
        Watermark.TextDirection = DevExpress.XtraPrinting.Drawing.DirectionMode.ForwardDiagonal;
    }

    protected void AddHeading(string text)
        => Place(Label(text, 0, 0, PageContentWidth, 24, new DXFont("Segoe UI Semibold", 11.5F), ClinoraTheme.Primary), 2);

    /// <summary>A paragraph that grows with its text and continues on the next page when needed.</summary>
    protected void AddText(string text, Color? color = null)
    {
        var label = Label(text, 0, 0, PageContentWidth, 20, new DXFont("Segoe UI", 9.75F), color ?? ClinoraTheme.Text, TextAlignment.TopLeft);
        label.Multiline = true;
        label.CanGrow = true;
        Place(label, 10);
    }

    /// <summary>A table with a tinted header; long cells wrap. Lines that need attention stand out in their bold column.</summary>
    protected void AddTable(
        (string Title, float Width)[] columns, IEnumerable<string[]> rows, IReadOnlySet<int>? emphasized = null)
    {
        var lines = rows.ToList();
        var table = Table(0, (lines.Count + 1) * 26);
        table.BeginInit();
        var head = new XRTableRow { BackColor = ClinoraTheme.PrimaryTint };
        foreach (var (title, width) in columns)
        {
            head.Cells.Add(Cell(title, width, new DXFont("Segoe UI Semibold", 9F), ClinoraTheme.Primary));
        }

        table.Rows.Add(head);
        for (var index = 0; index < lines.Count; index++)
        {
            var line = lines[index];
            var strong = emphasized?.Contains(index) == true ? Tone.Danger.Fore : ClinoraTheme.Text;
            var row = new XRTableRow { Borders = BorderSide.Bottom, BorderColor = ClinoraTheme.Border, BorderWidth = 1 };
            for (var i = 0; i < columns.Length; i++)
            {
                row.Cells.Add(Cell(
                    line[i], columns[i].Width, new DXFont(i == 1 ? "Segoe UI Semibold" : "Segoe UI", 9.5F), i == 1 ? strong : ClinoraTheme.Text));
            }

            table.Rows.Add(row);
        }

        table.EndInit();
        Place(table, 14);
    }

    protected void AddSignature(string doctor, string? diploma)
    {
        const float left = PageContentWidth - 240;
        _top += 26;
        Body.Controls.Add(new XRLine { BoundsF = new RectangleF(left, _top, 240, 3), ForeColor = ClinoraTheme.Slate });
        Body.Controls.Add(Label(doctor, left, _top + 4, 240, 20, new DXFont("Segoe UI Semibold", 9.75F), ClinoraTheme.Ink, TextAlignment.MiddleCenter));
        Body.Controls.Add(Label(diploma is null ? "Kaşe / İmza" : $"Diploma no: {diploma}  ·  Kaşe / İmza", left, _top + 24, 240, 18, new DXFont("Segoe UI", 8.5F), ClinoraTheme.Muted, TextAlignment.MiddleCenter));
        _top += 46;
        Body.HeightF = _top;
    }

    /// <summary>All pictures together on one page of their own, one or two in a row.</summary>
    protected void AddPictures(string title, IReadOnlyList<(string Name, Image Picture)> pictures)
    {
        if (pictures.Count == 0)
        {
            return;
        }

        const float height = 900F;
        const float gap = 14F;
        const float caption = 18F;
        var columns = pictures.Count == 1 ? 1 : 2;
        var rows = (pictures.Count + columns - 1) / columns;
        var width = (PageContentWidth - (gap * (columns - 1))) / columns;
        var cell = height / rows;
        var band = new ReportFooterBand { HeightF = 30 + height, PageBreak = PageBreak.BeforeBand };
        band.Controls.Add(Label(title, 0, 0, PageContentWidth, 24, new DXFont("Segoe UI Semibold", 11.5F), ClinoraTheme.Primary));
        for (var i = 0; i < pictures.Count; i++)
        {
            var left = i % columns * (width + gap);
            var top = 30 + (i / columns * cell);
            band.Controls.Add(new XRPictureBox
            {
                BoundsF = new RectangleF(left, top, width, cell - caption - gap),
                ImageSource = new DevExpress.XtraPrinting.Drawing.ImageSource(pictures[i].Picture, true),
                Sizing = ImageSizeMode.ZoomImage,
                ImageAlignment = ImageAlignment.MiddleCenter,
            });
            band.Controls.Add(Label(
                pictures[i].Name, left, top + cell - caption - gap, width, caption, new DXFont("Segoe UI", 8.5F), ClinoraTheme.Muted,
                TextAlignment.MiddleCenter));
        }

        Bands.Add(band);
    }

    private void Place(XRControl control, float gap)
    {
        control.TopF = _top;
        Body.Controls.Add(control);
        _top += control.HeightF + gap;
        Body.HeightF = _top;
    }

    private static XRTable Table(float left, float height)
        => new() { BoundsF = new RectangleF(left, 0, PageContentWidth, height) };

    private static XRTableCell Cell(string text, float width, DXFont font, Color color) => new()
    {
        Text = text,
        WidthF = width,
        Font = font,
        ForeColor = color,
        Multiline = true,
        CanGrow = true,
        Padding = new PaddingInfo(8, 6, 3, 3),
        TextAlignment = TextAlignment.MiddleLeft,
    };

    private static XRLabel Label(
        string text, float left, float top, float width, float height, DXFont font, Color color,
        TextAlignment alignment = TextAlignment.MiddleLeft) => new()
    {
        Text = text,
        BoundsF = new RectangleF(left, top, width, height),
        Font = font,
        ForeColor = color,
        TextAlignment = alignment,
        Padding = new PaddingInfo(0, 0, 0, 0),
        CanGrow = false,
    };
}
