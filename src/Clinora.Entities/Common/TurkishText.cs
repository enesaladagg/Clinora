using System.Globalization;

namespace Clinora.Entities.Common;

/// <summary>Culture-correct helpers for Turkish text.</summary>
public static class TurkishText
{
    public static CultureInfo Culture { get; } = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Collapses whitespace and upper-cases with Turkish casing rules.</summary>
    public static string NormalizeForSearch(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var words = value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', words).ToUpper(Culture);
    }
}
