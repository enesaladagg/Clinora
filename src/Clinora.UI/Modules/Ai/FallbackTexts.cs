using Clinora.Entities.Enums;

namespace Clinora.UI.Modules.Ai;

/// <summary>Turns the stored trail of the fallback chain ("Gemini: HTTP 429; Groq: ...") into words for a doctor.</summary>
internal static class FallbackTexts
{
    public static string Readable(string? trail)
    {
        if (string.IsNullOrWhiteSpace(trail))
        {
            return "—";
        }

        // Several engines often stop for the same reason; it is then said once.
        return string.Join(" · ", trail
            .Split("; ", StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Split(": ", 2))
            .Where(part => part.Length == 2 && Enum.TryParse<AiProviderKind>(part[0], out _))
            .GroupBy(part => Reason(part[1]))
            .Select(group => $"{string.Join(" ve ", group.Select(part => part[0]).Distinct())}: {group.Key}"));
    }

    private static string Reason(string technical)
    {
        bool Has(string word) => technical.Contains(word, StringComparison.OrdinalIgnoreCase);
        return true switch
        {
            _ when Has("tanımlı değil") => "bağlantı kurulmamış",
            _ when Has("geçersiz") => "anahtar kabul edilmedi",
            _ when Has("429") => "kullanım sınırı doldu",
            _ when Has("zaman aşımı") => "zamanında yanıt vermedi",
            _ when Has("devre dışı") => "kısa süre beklemede",
            _ when Has("ağ hatası") => "internete ulaşılamadı",
            _ => "yanıt alınamadı",
        };
    }
}
