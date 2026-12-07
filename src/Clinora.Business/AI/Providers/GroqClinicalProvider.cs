using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using Clinora.Business.AI.Pipeline;
using Clinora.Business.AI.Prompts;
using Clinora.Entities.Enums;
using Microsoft.Extensions.Options;

namespace Clinora.Business.AI.Providers;

/// <summary>Tier 2: Groq OpenAI compatible chat completions with a strict JSON schema.</summary>
internal sealed class GroqClinicalProvider : RemoteClinicalProvider
{
    public GroqClinicalProvider(HttpClient client, IOptions<AiOptions> options)
        : base(client, options.Value.Groq)
    {
    }

    public override AiProviderKind Kind => AiProviderKind.Groq;

    protected override HttpRequestMessage CreateRequest(AiTask task, string data)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, Endpoint("openai/v1/chat/completions"))
        {
            Content = Body(new JsonObject
            {
                ["model"] = Options.Model,
                ["temperature"] = 0.2,
                ["max_completion_tokens"] = 4096,
                ["reasoning_effort"] = "low",
                ["include_reasoning"] = false,
                ["messages"] = new JsonArray(
                    new JsonObject { ["role"] = "system", ["content"] = task.SystemInstruction },
                    new JsonObject { ["role"] = "user", ["content"] = data }),
                ["response_format"] = new JsonObject
                {
                    ["type"] = "json_schema",
                    ["json_schema"] = new JsonObject
                    {
                        ["name"] = task.Name,
                        ["strict"] = true,
                        ["schema"] = task.SchemaNode,
                    },
                },
            }),
        };

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Options.ApiKey);
        return request;
    }

    protected override string ExtractText(JsonElement response)
    {
        var choice = response.GetProperty("choices")[0];
        if (choice.GetProperty("finish_reason").GetString() != "stop")
        {
            throw new AiProviderException("Groq yanıtı tamamlanmadı.");
        }

        var text = choice.GetProperty("message").GetProperty("content").GetString();
        return string.IsNullOrWhiteSpace(text) ? throw new AiProviderException("Groq boş yanıt döndürdü.") : text;
    }
}
