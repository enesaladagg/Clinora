using System.Text;
using System.Text.RegularExpressions;
using Clinora.Entities.Common;

namespace Clinora.Business.AI.Safety;

/// <summary>
/// Masks identifiers in free text before it may leave the machine. Names of third parties cannot
/// be detected reliably, so only synthetic data should be sent to free tier services.
/// </summary>
internal static partial class PatientDataMinimizer
{
    private const int MaxSuffix = 6;

    public static string Mask(string? text, params string?[] patientNameParts)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var masked = Email().Replace(text, "[e-posta]");
        masked = NationalId().Replace(masked, "[kimlik]");
        masked = Phone().Replace(masked, "[telefon]");
        masked = FixedLine().Replace(masked, "[telefon]");

        // Compared without Turkish letters and case, so "AYSE" and "ayşe" are both found. Folding keeps the length.
        foreach (var part in patientNameParts
                     .Where(p => !string.IsNullOrWhiteSpace(p))
                     .SelectMany(p => p!.Split([' ', '-'], StringSplitOptions.RemoveEmptyEntries))
                     .Where(p => p.Length >= 2)
                     .OrderByDescending(p => p.Length))
        {
            masked = MaskName(masked, Fold(part));
        }

        return masked;
    }

    private static string MaskName(string text, string name)
    {
        var folded = Fold(text);
        var result = new StringBuilder(text.Length);
        var from = 0;
        while (folded.IndexOf(name, from, StringComparison.Ordinal) is var index and >= 0)
        {
            var end = index + name.Length;
            var wordEnd = end;
            while (wordEnd < text.Length && char.IsLetter(text[wordEnd]))
            {
                wordEnd++;
            }

            var startsWord = index == 0 || !char.IsLetter(text[index - 1]);
            // "Ayşenin": a suffix written without an apostrophe. Only for a capitalised word and a name long
            // enough not to be the beginning of an ordinary one.
            var suffix = wordEnd - end;
            var matches = startsWord
                && (suffix == 0 || (name.Length >= 4 && suffix <= MaxSuffix && char.IsUpper(text[index])));
            result.Append(text, from, index - from).Append(matches ? "[hasta]" : text.AsSpan(index, name.Length));
            from = end;
        }

        return result.Append(text, from, text.Length - from).ToString();
    }

    private static string Fold(string text) => string.Create(text.Length, text, static (target, source) =>
    {
        for (var i = 0; i < source.Length; i++)
        {
            target[i] = TurkishText.FoldForSearch(source[i].ToString()) is [var letter] ? letter : source[i];
        }
    });

    [GeneratedRegex(@"[\w.+-]+@[\w-]+\.[\w.-]+")]
    private static partial Regex Email();

    // Not where a date begins: "15.12.2026 500 mg" has eleven digits too.
    [GeneratedRegex(@"(?<!\d|\d\.)(?!\d{1,2}[.-]\d{1,2}[.-]\d{4})[1-9](?:[ .-]?\d){10}(?!\d)")]
    private static partial Regex NationalId();

    [GeneratedRegex(@"(?<!\d)(?:\+?90[\s-]?|0)?\(?5\d{2}\)?[\s-]?\d{3}[\s-]?\d{2}[\s-]?\d{2}(?!\d)")]
    private static partial Regex Phone();

    // Fixed lines need their leading zero or country code; otherwise laboratory values would match.
    [GeneratedRegex(@"(?<!\d)(?:\+?90[\s-]?|0)\(?[2-4]\d{2}\)?[\s-]?\d{3}[\s-]?\d{2}[\s-]?\d{2}(?!\d)")]
    private static partial Regex FixedLine();
}
