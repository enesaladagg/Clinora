using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Clinora.Business.AI.Contracts;
using Clinora.Business.AI.Pipeline;
using Clinora.Business.AI.Prompts;
using Clinora.Business.AI.Safety;
using Clinora.Entities.Enums;

namespace Clinora.Business.AI.Providers;

/// <summary>Shared HTTP flow of the remote providers; subclasses only describe their wire format.</summary>
internal abstract class RemoteClinicalProvider : IClinicalAiProvider
{
    private readonly HttpClient _client;

    protected RemoteClinicalProvider(HttpClient client, ProviderOptions options)
    {
        _client = client;
        Options = options;
    }

    protected ProviderOptions Options { get; }

    public abstract AiProviderKind Kind { get; }

    public string ModelId => Options.Model;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Options.ApiKey);

    public TimeSpan Timeout => TimeSpan.FromSeconds(Math.Clamp(Options.TimeoutSeconds, 1, 120));

    public async Task<AnamnesisResult> ParseNoteAsync(
        ClinicalNoteRequest request, CancellationToken cancellationToken)
        => AiResponseValidator.Validate(await GenerateAsync<ClinicalNoteRequest, AnamnesisResult>(
            AiTask.Anamnesis, request, cancellationToken));

    public async Task<ProviderRiskResult> AssessRiskAsync(
        RiskCheckRequest request, CancellationToken cancellationToken)
        => AiResponseValidator.Validate(await GenerateAsync<RiskCheckRequest, ProviderRiskResult>(
            AiTask.Risk, request, cancellationToken));

    public async Task<PostCareResult> GeneratePostCareAsync(
        PostCareRequest request, CancellationToken cancellationToken)
        => AiResponseValidator.Validate(await GenerateAsync<PostCareRequest, PostCareResult>(
            AiTask.PostCare, request, cancellationToken));

    public async Task<PatientSummaryResult> SummarizeAsync(
        PatientSummaryRequest request, CancellationToken cancellationToken)
        => AiResponseValidator.Validate(await GenerateAsync<PatientSummaryRequest, PatientSummaryResult>(
            AiTask.Summary, request, cancellationToken));

    protected abstract HttpRequestMessage CreateRequest(AiTask task, string data);

    /// <summary>Returns the model text, or throws when the response is incomplete.</summary>
    protected abstract string ExtractText(JsonElement response);

    protected Uri Endpoint(string path)
    {
        var baseUri = new Uri(Options.BaseUrl, UriKind.Absolute);
        // The API key must never travel unencrypted.
        return baseUri.Scheme == Uri.UriSchemeHttps
            ? new Uri(baseUri, path)
            : throw new AiProviderException("Sağlayıcı adresi https olmalıdır.");
    }

    protected static JsonContent Body(JsonObject body) => JsonContent.Create(body, options: AiTask.Json);

    private async Task<TResult> GenerateAsync<TRequest, TResult>(
        AiTask task, TRequest request, CancellationToken cancellationToken)
    {
        using var message = CreateRequest(task, AiTask.WrapData(request));
        using var response = await _client.SendAsync(message, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            // The body is not echoed: it may repeat parts of the request.
            throw new AiProviderException(
                $"HTTP {(int)response.StatusCode}", response.StatusCode, response.Headers.RetryAfter?.Delta);
        }

        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            var text = ExtractText(document.RootElement);
            return JsonSerializer.Deserialize<TResult>(text, AiTask.Json)
                ?? throw new AiProviderException("Boş yanıt.");
        }
        catch (Exception exception) when (exception is JsonException or KeyNotFoundException
                                              or InvalidOperationException or IndexOutOfRangeException)
        {
            throw new AiProviderException("Yanıt çözümlenemedi.", exception);
        }
    }
}
