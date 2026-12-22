using System.Drawing.Drawing2D;
using System.Reflection;

namespace Clinora.UI.Common;

/// <summary>The Clinora logo: a "C" embracing a medical cross with a pulse line.</summary>
internal static class Branding
{
    private static readonly Lazy<Icon> LazyIcon = new(() =>
    {
        using var stream = Resource("Clinora.ico");
        return new Icon(stream);
    });

    private static readonly Lazy<Bitmap> Master = new(() =>
    {
        using var stream = Resource("Clinora.png");
        using var image = Image.FromStream(stream);
        // Copied, because an image read from a stream needs that stream for its whole life.
        return new Bitmap(image);
    });

    public static Icon AppIcon => LazyIcon.Value;

    /// <summary>The product version, e.g. "1.2".</summary>
    public static string Version { get; } = Assembly.GetExecutingAssembly().GetName().Version?.ToString(2) ?? "1.0";

    /// <summary>The logo scaled to a square of the given pixel size.</summary>
    public static Bitmap CreateMark(int size)
    {
        var bitmap = new Bitmap(size, size);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        graphics.DrawImage(Master.Value, 0, 0, size, size);
        return bitmap;
    }

    private static System.IO.Stream Resource(string name)
        => Assembly.GetExecutingAssembly().GetManifestResourceStream(name)!;
}
