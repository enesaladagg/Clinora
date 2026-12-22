using System.Drawing.Drawing2D;
using DevExpress.Utils;
using DevExpress.Utils.Drawing;

namespace Clinora.UI.Theme;

/// <summary>Draws rounded shapes: status pills, avatars and card surfaces.</summary>
internal static class BadgePainter
{
    public static GraphicsPath Rounded(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        var d = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
        if (d <= 0)
        {
            path.AddRectangle(bounds);
            return path;
        }

        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void Fill(GraphicsCache cache, Rectangle bounds, float radius, Color fill, Color? border = null)
    {
        var graphics = cache.Graphics;
        var before = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var path = Rounded(new RectangleF(bounds.X + .5F, bounds.Y + .5F, bounds.Width - 1, bounds.Height - 1), radius))
        {
            using var brush = new SolidBrush(fill);
            graphics.FillPath(brush, path);
            if (border is { } line)
            {
                using var pen = new Pen(line);
                graphics.DrawPath(pen, path);
            }
        }

        graphics.SmoothingMode = before;
    }

    /// <summary>A pill with its text, left aligned and vertically centred in the cell.</summary>
    public static void DrawPill(GraphicsCache cache, Rectangle cell, string text, Tone tone, Font font, Control scale)
    {
        if (text.Length == 0)
        {
            return;
        }

        var padding = scale.LogicalToDeviceUnits(10);
        var height = Math.Min(scale.LogicalToDeviceUnits(22), cell.Height - 2);
        var measured = (int)Math.Ceiling(cache.CalcTextSize(text, font).Width);
        var width = Math.Min(measured + padding * 2, cell.Width - scale.LogicalToDeviceUnits(4));
        var pill = new Rectangle(cell.X + scale.LogicalToDeviceUnits(4), cell.Y + (cell.Height - height) / 2, width, height);
        Fill(cache, pill, height / 2F, tone.Back);
        using var format = new StringFormat(StringFormatFlags.NoWrap)
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
        };
        cache.DrawString(text, font, cache.GetSolidBrush(tone.Fore), pill, format);
    }

    /// <summary>A round badge with the initials of a person.</summary>
    public static Bitmap Avatar(string name, int size, Color back, Color fore)
    {
        var bitmap = new Bitmap(size, size);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        using var brush = new SolidBrush(back);
        graphics.FillEllipse(brush, 0, 0, size - 1, size - 1);
        using var font = new Font("Segoe UI Semibold", size * .36F, GraphicsUnit.Pixel);
        using var text = new SolidBrush(fore);
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        graphics.DrawString(Initials(name), font, text, new RectangleF(0, 0, size, size), format);
        return bitmap;
    }

    /// <summary>First letters of the first and last name; titles such as "Uzm. Dr." are skipped.</summary>
    public static string Initials(string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => !w.EndsWith('.')).ToList();
        return words.Count switch
        {
            0 => "?",
            1 => words[0][..1],
            _ => $"{words[0][0]}{words[^1][0]}",
        };
    }
}
