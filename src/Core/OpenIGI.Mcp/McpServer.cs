using System.Text.Json;
using System.Text.Json.Nodes;
using OpenIGI.Core.Diagnostics;

namespace OpenIGI.Mcp;

/// <summary>
/// A Model Context Protocol server, apart from how messages reach it: given one JSON-RPC message, it gives back the reply,
/// or nothing for a notification.
/// </summary>
/// <remarks>
/// <para>
/// It answers <c>initialize</c>, <c>ping</c>, <c>tools/*</c>, <c>resources/*</c> and <c>prompts/*</c>, each from the source
/// given for it; a method whose source was not given is not offered in the capabilities and is refused if called. Requests
/// may be handled concurrently: what a source does with that (the editor runs every call on its own frame) is its business.
/// </para>
/// </remarks>
public sealed class McpServer
{
    /// <summary>The protocol revisions this server speaks, newest first.</summary>
    public static readonly IReadOnlyList<string> ProtocolVersions = ["2025-11-25", "2025-06-18", "2025-03-26", "2024-11-05"];

    private readonly string _name;
    private readonly string _version;
    private readonly string? _instructions;
    private readonly IMcpToolSource? _tools;
    private readonly IMcpResourceSource? _resources;
    private readonly IMcpPromptSource? _prompts;
    private readonly IOpenIgiLogger _logger;

    /// <summary>Initializes a new instance of the <see cref="McpServer"/> class.</summary>
    /// <param name="name">The server's name, as a client shows it.</param>
    /// <param name="version">Its version.</param>
    /// <param name="instructions">What a model should know before using it, or <see langword="null"/>.</param>
    /// <param name="tools">Its tools, or <see langword="null"/>.</param>
    /// <param name="resources">Its documents, or <see langword="null"/>.</param>
    /// <param name="prompts">Its prompts, or <see langword="null"/>.</param>
    /// <param name="logger">Where failures are logged.</param>
    public McpServer(
        string name,
        string version,
        string? instructions,
        IMcpToolSource? tools,
        IMcpResourceSource? resources,
        IMcpPromptSource? prompts,
        IOpenIgiLogger? logger = null)
    {
        _name = name;
        _version = version;
        _instructions = instructions;
        _tools = tools;
        _resources = resources;
        _prompts = prompts;
        _logger = logger ?? NullLogger.Instance;
    }

    /// <summary>The category the server logs under.</summary>
    public const string LogCategory = "Mcp";

    /// <summary>Handles one message's text.</summary>
    /// <param name="text">The message: one JSON-RPC request, notification or batch.</param>
    /// <param name="cancellation">Ends the handling early.</param>
    /// <returns>The reply's text, or <see langword="null"/> when nothing is owed.</returns>
    public async Task<string?> HandleAsync(string text, CancellationToken cancellation)
    {
        JsonNode? message;
        try
        {
            message = JsonNode.Parse(text);
        }
        catch (JsonException error)
        {
            return Failure(null, McpException.ParseError, error.Message).ToJsonString();
        }

        if (message is JsonArray batch)
        {
            List<JsonNode> replies = [];
            foreach (JsonNode? part in batch)
            {
                if (await HandleAsync(part, cancellation).ConfigureAwait(false) is { } reply)
                {
                    replies.Add(reply);
                }
            }

            return replies.Count == 0 ? null : new JsonArray([.. replies]).ToJsonString();
        }

        return (await HandleAsync(message, cancellation).ConfigureAwait(false))?.ToJsonString();
    }

    /// <summary>Handles one parsed message.</summary>
    /// <param name="message">The message.</param>
    /// <param name="cancellation">Ends the handling early.</param>
    /// <returns>The reply, or <see langword="null"/> for a notification or a client's own reply.</returns>
    public async Task<JsonNode?> HandleAsync(JsonNode? message, CancellationToken cancellation)
    {
        if (message is not JsonObject request || request["method"]?.GetValue<string>() is not { } method)
        {
            // A reply to something the server asked (it asks nothing), or not JSON-RPC at all.
            return message is JsonObject { } reply && reply.ContainsKey("id") && (reply.ContainsKey("result") || reply.ContainsKey("error"))
                ? null
                : Failure(null, McpException.InvalidRequest, "Not a JSON-RPC request.");
        }

        JsonNode? id = request["id"]?.DeepClone();
        bool isNotification = !request.ContainsKey("id");
        JsonObject parameters = request["params"] as JsonObject ?? [];
        try
        {
            JsonNode result = await DispatchAsync(method, parameters, cancellation).ConfigureAwait(false);
            return isNotification ? null : new JsonObject { ["jsonrpc"] = "2.0", ["id"] = id, ["result"] = result };
        }
        catch (McpException error)
        {
            return isNotification ? null : Failure(id, error.Code, error.Message);
        }
        catch (OperationCanceledException)
        {
            return isNotification ? null : Failure(id, McpException.InternalError, "The request was cancelled.");
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            _logger.Error(LogCategory, $"{method} failed.", error);
            return isNotification ? null : Failure(id, McpException.InternalError, error.Message);
        }
    }

    private async Task<JsonNode> DispatchAsync(string method, JsonObject parameters, CancellationToken cancellation)
    {
        switch (method)
        {
            case "initialize":
                return Initialize(parameters);
            case "ping":
            case "logging/setLevel":
                return new JsonObject();
            case "tools/list":
                return new JsonObject { ["tools"] = new JsonArray([.. Require(_tools, method).ListTools().Select(static t => (JsonNode)t.ToJson())]) };
            case "tools/call":
                return (await CallToolAsync(parameters, cancellation).ConfigureAwait(false)).ToJson();
            case "resources/list":
                return new JsonObject { ["resources"] = new JsonArray([.. Require(_resources, method).ListResources().Select(static r => (JsonNode)r.ToJson())]) };
            case "resources/templates/list":
                Require(_resources, method);
                return new JsonObject { ["resourceTemplates"] = new JsonArray() };
            case "resources/read":
                McpResourceText contents = await Require(_resources, method).ReadResourceAsync(RequiredString(parameters, "uri"), cancellation).ConfigureAwait(false);
                return new JsonObject { ["contents"] = new JsonArray(contents.ToJson()) };
            case "prompts/list":
                return new JsonObject { ["prompts"] = new JsonArray([.. Require(_prompts, method).ListPrompts().Select(static p => (JsonNode)p.ToJson())]) };
            case "prompts/get":
                return GetPrompt(parameters);
            default:
                if (method.StartsWith("notifications/", StringComparison.Ordinal))
                {
                    return new JsonObject();
                }

                throw new McpException(McpException.MethodNotFound, $"No method '{method}'.");
        }
    }

    private JsonObject Initialize(JsonObject parameters)
    {
        string asked = parameters["protocolVersion"]?.GetValue<string>() ?? ProtocolVersions[0];
        JsonObject capabilities = new() { ["logging"] = new JsonObject() };
        if (_tools is not null)
        {
            capabilities["tools"] = new JsonObject { ["listChanged"] = false };
        }

        if (_resources is not null)
        {
            capabilities["resources"] = new JsonObject { ["listChanged"] = false, ["subscribe"] = false };
        }

        if (_prompts is not null)
        {
            capabilities["prompts"] = new JsonObject { ["listChanged"] = false };
        }

        JsonObject result = new()
        {
            ["protocolVersion"] = ProtocolVersions.Contains(asked) ? asked : ProtocolVersions[0],
            ["capabilities"] = capabilities,
            ["serverInfo"] = new JsonObject { ["name"] = _name, ["version"] = _version },
        };
        if (_instructions is not null)
        {
            result["instructions"] = _instructions;
        }

        return result;
    }

    private async Task<McpToolResult> CallToolAsync(JsonObject parameters, CancellationToken cancellation)
    {
        IMcpToolSource tools = Require(_tools, "tools/call");
        string name = RequiredString(parameters, "name");
        JsonObject arguments = parameters["arguments"] switch
        {
            JsonObject given => (JsonObject)given.DeepClone(),
            null => [],
            _ => throw new McpException(McpException.InvalidParams, "'arguments' must be an object."),
        };
        return await tools.CallToolAsync(name, arguments, cancellation).ConfigureAwait(false);
    }

    private JsonObject GetPrompt(JsonObject parameters)
    {
        IMcpPromptSource prompts = Require(_prompts, "prompts/get");
        Dictionary<string, string> arguments = new(StringComparer.Ordinal);
        if (parameters["arguments"] is JsonObject given)
        {
            foreach ((string key, JsonNode? value) in given)
            {
                arguments[key] = value is JsonValue v && v.TryGetValue(out string? s) ? s : value?.ToJsonString() ?? string.Empty;
            }
        }

        (string description, string message) = prompts.GetPrompt(RequiredString(parameters, "name"), arguments);
        return new JsonObject
        {
            ["description"] = description,
            ["messages"] = new JsonArray(new JsonObject { ["role"] = "user", ["content"] = new McpText(message).ToJson() }),
        };
    }

    private static T Require<T>(T? source, string method)
        where T : class =>
        source ?? throw new McpException(McpException.MethodNotFound, $"This server offers no '{method}'.");

    private static string RequiredString(JsonObject parameters, string name) =>
        parameters[name] is JsonValue value && value.TryGetValue(out string? text) && text.Length > 0
            ? text
            : throw new McpException(McpException.InvalidParams, $"'{name}' is required.");

    private static JsonObject Failure(JsonNode? id, int code, string message) => new()
    {
        ["jsonrpc"] = "2.0",
        ["id"] = id,
        ["error"] = new JsonObject { ["code"] = code, ["message"] = message },
    };
}
