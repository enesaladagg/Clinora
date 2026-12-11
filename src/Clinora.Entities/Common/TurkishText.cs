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

    /// <summary>
    /// Search key that also ignores Turkish letters: "isik", "ışık" and "IŞIK" all give "ISIK",
    /// because names are often typed on keyboards without them.
    /// </summary>
    public static string FoldForSearch(string? value)
    {
        var upper = NormalizeForSearch(value);
        var folded = new char[upper.Length];
        for (var index = 0; index < upper.Length; index++)
        {
            folded[index] = upper[index] switch
            {
                'Ç' => 'C',
                'Ğ' => 'G',
                'İ' => 'I',
                'Ö' => 'O',
                'Ş' => 'S',
                'Ü' => 'U',
                'Â' => 'A',
                'Î' => 'I',
                'Û' => 'U',
                var other => other,
            };
        }

        return new string(folded);
    }
}
