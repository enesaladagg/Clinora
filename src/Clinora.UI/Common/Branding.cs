using System.Drawing.Drawing2D;
using System.Reflection;

namespace Clinora.UI.Common;

/// <summary>The Clinora mark: a "C" embracing a medical cross.</summary>
internal static class Branding
{
    private static readonly Lazy<Icon> LazyIcon = new(() =>
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Clinora.ico")!;
        return new Icon(stream);
    });

    public static Icon AppIcon => LazyIcon.Value;

    /// <summary>Draws the mark on a 48 unit grid, the same geometry as docs/logo.svg.</summary>
    public static Bitmap CreateMark(int size)
    {
        var bitmap = new Bitmap(size, size);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        graphics.ScaleTransform(size / 48F, size / 48F);

        using (var tile = new GraphicsPath())
        {
            const float Corner = 22;
            tile.AddArc(0, 0, Corner, Corner, 180, 90);
            tile.AddArc(48 - Corner, 0, Corner, Corner, 270, 90);
            tile.AddArc(48 - Corner, 48 - Corner, Corner, Corner, 0, 90);
            tile.AddArc(0, 48 - Corner, Corner, Corner, 90, 90);
            tile.CloseFigure();
            using var blue = new SolidBrush(Color.FromArgb(11, 95, 179));
            graphics.FillPath(blue, tile);
        }

        using (var white = RoundPen(Color.White, 5.5F))
        {
            graphics.DrawArc(white, 8.79F, 9F, 30F, 30F, 44.4F, 271.2F);
        }

        using var mint = RoundPen(Color.FromArgb(125, 227, 212), 5F);
        graphics.DrawLine(mint, 27, 18, 27, 30);
        graphics.DrawLine(mint, 21, 24, 33, 24);
        return bitmap;
    }

    private static Pen RoundPen(Color color, float width)
        => new(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round };
}
