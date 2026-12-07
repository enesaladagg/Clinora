using System.Globalization;
using System.Text.RegularExpressions;
using Clinora.Entities.Common;

namespace Clinora.Business.AI.Safety;

/// <summary>
/// Masks identifiers in free text before it may leave the machine. Names of third parties cannot
/// be detected reliably, so only synthetic data should be sent to free tier services.
/// </summary>
internal static partial class PatientDataMinimizer
{
    public static string Mask(string? text, params string?[] patientNameParts)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var masked = Email().Replace(text, "[e-posta]");
        masked = NationalId().Replace(masked, "[kimlik]");
        masked = Phone().Replace(masked, "[telefon]");

        var compare = TurkishText.Culture.CompareInfo;
        foreach (var part in patientNameParts
                     .Where(p => !string.IsNullOrWhiteSpace(p))
                     .SelectMany(p => p!.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                     .Where(p => p.Length >= 2))
        {
            var start = 0;
            while (start < masked.Length)
            {
                var index = compare.IndexOf(
                    masked.AsSpan(start), part, CompareOptions.IgnoreCase, out var length);
                if (index < 0)
                {
                    break;
                }

                index += start;
                // Only at the start of a word, so that Turkish suffixes are kept: "Ali'nin".
                if (index == 0 || !char.IsLetter(masked[index - 1]))
                {
                    var end = index + length;
                    if (end == masked.Length || !char.IsLetter(masked[end]))
                    {
                        masked = string.Concat(masked.AsSpan(0, index), "[hasta]", masked.AsSpan(end));
                        start = index + "[hasta]".Length;
                        continue;
                    }
                }

                start = index + length;
            }
        }

        return masked;
    }

    [GeneratedRegex(@"[\w.+-]+@[\w-]+\.[\w.-]+")]
    private static partial Regex Email();

    [GeneratedRegex(@"(?<!\d)[1-9]\d{10}(?!\d)")]
    private static partial Regex NationalId();

    [GeneratedRegex(@"(?<!\d)(?:\+?90[\s-]?|0)?\(?5\d{2}\)?[\s-]?\d{3}[\s-]?\d{2}[\s-]?\d{2}(?!\d)")]
    private static partial Regex Phone();
}
