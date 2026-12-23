using System.Drawing.Drawing2D;
using System.IO;

namespace Clinora.UI.Modules.Treatments;

/// <summary>Turns stored pictures into images that can be drawn.</summary>
internal static class ImagingPictures
{
    private const int OrientationTag = 0x0112;

    /// <summary>
    /// Upright and not larger than needed: a photograph of 48 megapixels would take 190 MB of memory.
    /// Null when the file is damaged.
    /// </summary>
    public static Bitmap? Decode(byte[] content, int longestSide)
    {
        try
        {
            using var stream = new MemoryStream(content);
            using var source = Image.FromStream(stream);
            Straighten(source);
            var scale = Math.Min(1, (double)longestSide / Math.Max(source.Width, source.Height));
            var result = new Bitmap(
                Math.Max(1, (int)(source.Width * scale)), Math.Max(1, (int)(source.Height * scale)));
            using var graphics = Graphics.FromImage(result);
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.DrawImage(source, 0, 0, result.Width, result.Height);
            return result;
        }
        catch (Exception exception) when (exception is ArgumentException or OutOfMemoryException or System.Runtime.InteropServices.ExternalException)
        {
            // GDI+ reports a broken picture with any of these.
            return null;
        }
    }

    /// <summary>Phones store how the camera was held instead of turning the picture.</summary>
    private static void Straighten(Image image)
    {
        if (!image.PropertyIdList.Contains(OrientationTag))
        {
            return;
        }

        var turn = image.GetPropertyItem(OrientationTag)?.Value?[0] switch
        {
            3 => RotateFlipType.Rotate180FlipNone,
            6 => RotateFlipType.Rotate90FlipNone,
            8 => RotateFlipType.Rotate270FlipNone,
            _ => RotateFlipType.RotateNoneFlipNone,
        };
        image.RotateFlip(turn);
    }
}
