namespace Clinora.Business.AI.Providers;

/// <summary>
/// Configuration section "Ai". Keys come from environment variables or the untracked local file
/// (Ai__Gemini__ApiKey, Ai__Groq__ApiKey), never from a committed file.
/// </summary>
public sealed class AiOptions
{
    public const string SectionName = "Ai";

    public ProviderOptions Gemini { get; set; } = new()
    {
        BaseUrl = "https://generativelanguage.googleapis.com/",
        Model = "gemini-3.1-flash-lite",
        ApiRevision = "2026-05-20",
    };

    public ProviderOptions Groq { get; set; } = new()
    {
        BaseUrl = "https://api.groq.com/",
        Model = "openai/gpt-oss-120b",
    };
}

public sealed class ProviderOptions
{
    public string? ApiKey { get; set; }

    public string BaseUrl { get; set; } = string.Empty;

    public string Model { get; set; } = string.Empty;

    public string? ApiRevision { get; set; }

    public int TimeoutSeconds { get; set; } = 15;

    /// <summary>How long a reasoning model may think; less thinking answers sooner. Used by Gemini.</summary>
    public string ThinkingLevel { get; set; } = "low";
}
