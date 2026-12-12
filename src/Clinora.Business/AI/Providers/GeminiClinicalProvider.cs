using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Clinora.Business.AI.Pipeline;
using Clinora.Business.AI.Prompts;
using Clinora.Entities.Enums;
using Microsoft.Extensions.Options;

namespace Clinora.Business.AI.Providers;

/// <summary>Tier 1: Google AI Studio, Interactions API with structured JSON output.</summary>
internal sealed class GeminiClinicalProvider : RemoteClinicalProvider
{
    public GeminiClinicalProvider(HttpClient client, IOptions<AiOptions> options)
        : base(client, options.Value.Gemini)
    {
    }

    public override AiProviderKind Kind => AiProviderKind.Gemini;

    protected override HttpRequestMessage CreateRequest(AiTask task, string data)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, Endpoint("v1beta/interactions"))
        {
            Content = Body(new JsonObject
            {
                ["model"] = Options.Model,
                // Clinical data must not be kept as interaction history.
                ["store"] = false,
                ["system_instruction"] = task.SystemInstruction,
                ["input"] = data,
                ["generation_config"] = new JsonObject
                {
                    ["thinking_level"] = string.IsNullOrWhiteSpace(Options.ThinkingLevel) ? "low" : Options.ThinkingLevel,
                    ["max_output_tokens"] = 4096,
                },
                ["response_format"] = new JsonObject
                {
                    ["type"] = "text",
                    ["mime_type"] = "application/json",
                    ["schema"] = task.SchemaNode,
                },
            }),
        };

        request.Headers.Add("x-goog-api-key", Options.ApiKey);
        if (!string.IsNullOrWhiteSpace(Options.ApiRevision))
        {
            request.Headers.Add("Api-Revision", Options.ApiRevision);
        }

        return request;
    }

    protected override string ExtractText(JsonElement response)
    {
        if (response.GetProperty("status").GetString() != "completed")
        {
            throw new AiProviderException("Gemini yanıtı tamamlanmadı.");
        }

        var text = new StringBuilder();
        foreach (var step in response.GetProperty("steps").EnumerateArray())
        {
            if (step.GetProperty("type").GetString() != "model_output")
            {
                continue;
            }

            foreach (var content in step.GetProperty("content").EnumerateArray())
            {
                if (content.GetProperty("type").GetString() == "text")
                {
                    text.Append(content.GetProperty("text").GetString());
                }
            }
        }

        return text.Length > 0 ? text.ToString() : throw new AiProviderException("Gemini boş yanıt döndürdü.");
    }
}
