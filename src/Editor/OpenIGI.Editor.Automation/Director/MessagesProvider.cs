using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using OpenIGI.Mcp;

namespace OpenIGI.Editor.Automation.Director;

/// <summary>Where the hosted assistant service is and which model it runs.</summary>
/// <param name="Model">The model's id.</param>
/// <param name="Key">The access key.</param>
public sealed record MessagesSettings(string Model, string Key)
{
    /// <summary>The model used when none is set.</summary>
    public const string DefaultModel = "claude-opus-5-5";

    /// <summary>Gets the service's messages endpoint.</summary>
    public Uri Endpoint { get; init; } = new("https://api.anthropic.com/v1/messages");

    /// <summary>Gets how hard the model thinks: low, medium, high, xhigh or max.</summary>
    public string Effort { get; init; } = "high";

    /// <summary>Gets the most it writes in one reply.</summary>
    public int MaxTokens { get; init; } = 32000;
}

/// <summary>
/// The hosted assistant service, over its Messages HTTP interface: the tools as client tools, the instructions and tools cached
/// across the conversation's requests, every reply kept as it came (its thinking included) and sent back unchanged.
/// </summary>
/// <param name="http">The client requests are sent with.</param>
/// <param name="settings">The endpoint, model and key.</param>
public sealed class MessagesProvider(HttpClient http, MessagesSettings settings) : IAssistantProvider
{
    private const string ApiVersion = "2026-10-21";
    private const string FallbackBeta = "server-side-fallback-2026-07-01";

    /// <inheritdoc/>
    public string Name => settings.Model;

    /// <inheritdoc/>
    public IAssistantConversation Start(string instructions, IReadOnlyList<McpTool> tools)
    {
        ArgumentNullException.ThrowIfNull(tools);
        JsonArray toolList = [.. tools.OrderBy(static t => t.Name, StringComparer.Ordinal).Select(static t => (JsonNode)new JsonObject
        {
            ["name"] = t.Name,
            ["description"] = t.Description,
            ["input_schema"] = t.InputSchema.DeepClone(),
        })];
        return new Conversation(http, settings, instructions, toolList);
    }

    private sealed class Conversation(HttpClient http, MessagesSettings settings, string instructions, JsonArray tools) : IAssistantConversation
    {
        private readonly JsonArray _messages = [];

        public void AddUser(string text, IReadOnlyList<ReadOnlyMemory<byte>> images)
        {
            JsonArray content = [.. images.Select(static i => (JsonNode)Image(i))];
            content.Add((JsonNode)new JsonObject { ["type"] = "text", ["text"] = text });
            _messages.Add((JsonNode)new JsonObject { ["role"] = "user", ["content"] = content });
        }

        public void AddResults(IReadOnlyList<AssistantToolResult> results)
        {
            JsonArray content = [];
            foreach (AssistantToolResult result in results)
            {
                JsonArray parts = [];
                foreach (McpContent part in result.Result.Content)
                {
                    parts.Add((JsonNode)(part switch
                    {
                        McpText text => new JsonObject { ["type"] = "text", ["text"] = text.Text.Length > 0 ? text.Text : "(no text)" },
                        McpImage image => Image(image.Data, image.MimeType),
                        _ => new JsonObject { ["type"] = "text", ["text"] = part.ToJson().ToJsonString() },
                    }));
                }

                if (result.Result.Structured is { } structured)
                {
                    parts.Add((JsonNode)new JsonObject { ["type"] = "text", ["text"] = structured.ToJsonString() });
                }

                content.Add((JsonNode)new JsonObject
                {
                    ["type"] = "tool_result",
                    ["tool_use_id"] = result.Id,
                    ["content"] = parts.Count > 0 ? parts : new JsonArray((JsonNode)new JsonObject { ["type"] = "text", ["text"] = "(done)" }),
                    ["is_error"] = result.Result.IsError,
                });
            }

            _messages.Add((JsonNode)new JsonObject { ["role"] = "user", ["content"] = content });
        }

        public async Task<AssistantReply> NextAsync(CancellationToken cancellation)
        {
            JsonObject body = new()
            {
                ["model"] = settings.Model,
                ["max_tokens"] = settings.MaxTokens,
                ["system"] = new JsonArray((JsonNode)new JsonObject { ["type"] = "text", ["text"] = instructions }),
                ["tools"] = tools.DeepClone(),
                ["messages"] = _messages.DeepClone(),
                ["output_config"] = new JsonObject { ["effort"] = settings.Effort },

                // The tools and instructions are the same every request: the service keeps them cached.
                ["cache_control"] = new JsonObject { ["type"] = "ephemeral" },
                ["fallbacks"] = "default",
            };

            using HttpRequestMessage request = new(HttpMethod.Post, settings.Endpoint)
            {
                Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"),
            };
            request.Headers.Add("x-api-key", settings.Key);
            request.Headers.Add("anthropic-version", ApiVersion);
            request.Headers.Add("anthropic-beta", FallbackBeta);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            using HttpResponseMessage response = await http.SendAsync(request, cancellation).ConfigureAwait(false);
            string text = await response.Content.ReadAsStringAsync(cancellation).ConfigureAwait(false);
            JsonNode? json = JsonNode.Parse(text);
            if (!response.IsSuccessStatusCode)
            {
                string message = json?["error"]?["message"]?.GetValue<string>() ?? text;
                throw new AssistantException($"The assistant service answered {(int)response.StatusCode}: {message}");
            }

            JsonArray content = json?["content"] as JsonArray ?? throw new AssistantException("The assistant service's reply had no content.");
            string stop = json!["stop_reason"]?.GetValue<string>() ?? "end_turn";

            // Kept as it came: thinking blocks are sent back unchanged, or the service drops them.
            _messages.Add((JsonNode)new JsonObject { ["role"] = "assistant", ["content"] = content.DeepClone() });

            StringBuilder said = new();
            List<AssistantToolCall> calls = [];
            foreach (JsonNode? block in content)
            {
                switch (block?["type"]?.GetValue<string>())
                {
                    case "text":
                        said.Append(block["text"]?.GetValue<string>());
                        break;
                    case "tool_use":
                        calls.Add(new AssistantToolCall(
                            block["id"]!.GetValue<string>(),
                            block["name"]!.GetValue<string>(),
                            block["input"] as JsonObject is { } input ? (JsonObject)input.DeepClone() : []));
                        break;
                }
            }

            string? note = stop switch
            {
                "refusal" => "The assistant declined this request.",
                "max_tokens" => "The reply was cut short at its length limit; ask it to go on.",
                _ => null,
            };

            // A reply cut short may hold a half-written tool call: none of it runs.
            if (stop is "refusal" or "max_tokens" && calls.Count > 0)
            {
                _messages.RemoveAt(_messages.Count - 1);
                calls.Clear();
            }

            return new AssistantReply(said.ToString(), calls, note);
        }

        private static JsonObject Image(ReadOnlyMemory<byte> data, string mimeType = "image/png") => new()
        {
            ["type"] = "image",
            ["source"] = new JsonObject { ["type"] = "base64", ["media_type"] = mimeType, ["data"] = Convert.ToBase64String(data.Span) },
        };
    }
}
