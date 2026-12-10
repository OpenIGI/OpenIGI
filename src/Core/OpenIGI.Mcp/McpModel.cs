using System.Text.Json.Nodes;

namespace OpenIGI.Mcp;

/// <summary>What a tool promises about its effects, which a client may use to decide whether to ask before calling it.</summary>
/// <param name="ReadOnly">It changes nothing.</param>
/// <param name="Destructive">It may remove or overwrite something that cannot be got back by undo.</param>
/// <param name="Idempotent">Calling it again with the same arguments changes nothing more.</param>
public readonly record struct McpToolHints(bool ReadOnly = false, bool Destructive = false, bool Idempotent = false);

/// <summary>One tool a client may call.</summary>
/// <param name="Name">The name it is called by: letters, digits, <c>_</c>, <c>-</c> and <c>.</c>.</param>
/// <param name="Description">What it does and when to use it, for the model reading the list.</param>
/// <param name="InputSchema">The JSON Schema of its arguments, an object schema.</param>
public sealed record McpTool(string Name, string Description, JsonObject InputSchema)
{
    /// <summary>Gets a short human title, or <see langword="null"/>.</summary>
    public string? Title { get; init; }

    /// <summary>Gets what it promises about its effects.</summary>
    public McpToolHints Hints { get; init; }

    /// <summary>Writes the tool as <c>tools/list</c> lists it.</summary>
    /// <returns>The JSON.</returns>
    public JsonObject ToJson()
    {
        JsonObject json = new()
        {
            ["name"] = Name,
            ["description"] = Description,
            ["inputSchema"] = InputSchema.DeepClone(),
            ["annotations"] = new JsonObject
            {
                ["readOnlyHint"] = Hints.ReadOnly,
                ["destructiveHint"] = Hints.Destructive,
                ["idempotentHint"] = Hints.Idempotent,
                ["openWorldHint"] = false,
            },
        };
        if (Title is not null)
        {
            json["title"] = Title;
        }

        return json;
    }
}

/// <summary>One piece of a tool's result or a prompt's message.</summary>
public abstract record McpContent
{
    private protected McpContent()
    {
    }

    /// <summary>Writes the content.</summary>
    /// <returns>The JSON.</returns>
    public abstract JsonObject ToJson();
}

/// <summary>Text.</summary>
/// <param name="Text">The text.</param>
public sealed record McpText(string Text) : McpContent
{
    /// <inheritdoc/>
    public override JsonObject ToJson() => new() { ["type"] = "text", ["text"] = Text };
}

/// <summary>A picture, such as a rendered view, that a client shows the model.</summary>
/// <param name="Data">The encoded image.</param>
/// <param name="MimeType">Its type, such as <c>image/png</c>.</param>
public sealed record McpImage(ReadOnlyMemory<byte> Data, string MimeType = "image/png") : McpContent
{
    /// <inheritdoc/>
    public override JsonObject ToJson() => new() { ["type"] = "image", ["data"] = Convert.ToBase64String(Data.Span), ["mimeType"] = MimeType };
}

/// <summary>What a tool call returns.</summary>
/// <param name="Content">What the model reads: text first, then any pictures.</param>
/// <param name="IsError">Whether the call failed in a way the model should correct, rather than the protocol failing.</param>
public sealed record McpToolResult(IReadOnlyList<McpContent> Content, bool IsError = false)
{
    /// <summary>Gets the same result as structured JSON, or <see langword="null"/>.</summary>
    public JsonNode? Structured { get; init; }

    /// <summary>A result of text alone.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The result.</returns>
    public static McpToolResult FromText(string text) => new([new McpText(text)]);

    /// <summary>A failure the model should read and correct.</summary>
    /// <param name="message">What went wrong and what to do instead.</param>
    /// <returns>The result.</returns>
    public static McpToolResult Error(string message) => new([new McpText(message)], IsError: true);

    /// <summary>Writes the result as <c>tools/call</c> returns it.</summary>
    /// <returns>The JSON.</returns>
    public JsonObject ToJson()
    {
        JsonObject json = new()
        {
            ["content"] = new JsonArray([.. Content.Select(static c => (JsonNode)c.ToJson())]),
            ["isError"] = IsError,
        };
        if (Structured is JsonObject structured)
        {
            json["structuredContent"] = structured.DeepClone();
        }

        return json;
    }
}

/// <summary>A document a client may read: a guide, a catalogue, the open mission as text.</summary>
/// <param name="Uri">Its address, such as <c>openigi://guides/sp-mission-design</c>.</param>
/// <param name="Name">Its name.</param>
/// <param name="Description">What it holds.</param>
/// <param name="MimeType">Its type.</param>
public sealed record McpResource(string Uri, string Name, string Description, string MimeType = "text/markdown")
{
    /// <summary>Writes the resource as <c>resources/list</c> lists it.</summary>
    /// <returns>The JSON.</returns>
    public JsonObject ToJson() => new() { ["uri"] = Uri, ["name"] = Name, ["description"] = Description, ["mimeType"] = MimeType };
}

/// <summary>A resource's contents.</summary>
/// <param name="Uri">Its address.</param>
/// <param name="Text">Its text.</param>
/// <param name="MimeType">Its type.</param>
public sealed record McpResourceText(string Uri, string Text, string MimeType = "text/markdown")
{
    /// <summary>Writes the contents as <c>resources/read</c> returns them.</summary>
    /// <returns>The JSON.</returns>
    public JsonObject ToJson() => new() { ["uri"] = Uri, ["mimeType"] = MimeType, ["text"] = Text };
}

/// <summary>One argument a prompt takes.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Description">What to give.</param>
/// <param name="Required">Whether it must be given.</param>
public sealed record McpPromptArgument(string Name, string Description, bool Required = false);

/// <summary>A ready-made way of working a client may offer its user, such as designing a whole mission.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Description">What it does.</param>
/// <param name="Arguments">What it takes.</param>
public sealed record McpPrompt(string Name, string Description, IReadOnlyList<McpPromptArgument> Arguments)
{
    /// <summary>Writes the prompt as <c>prompts/list</c> lists it.</summary>
    /// <returns>The JSON.</returns>
    public JsonObject ToJson() => new()
    {
        ["name"] = Name,
        ["description"] = Description,
        ["arguments"] = new JsonArray([.. Arguments.Select(static a => (JsonNode)new JsonObject
        {
            ["name"] = a.Name,
            ["description"] = a.Description,
            ["required"] = a.Required,
        })]),
    };
}

/// <summary>A failure the protocol reports as a JSON-RPC error rather than as a tool's result.</summary>
/// <param name="code">The JSON-RPC error code.</param>
/// <param name="message">The message.</param>
public sealed class McpException(int code, string message) : Exception(message)
{
    /// <summary>The request was not valid JSON-RPC.</summary>
    public const int InvalidRequest = -32600;

    /// <summary>No such method.</summary>
    public const int MethodNotFound = -32601;

    /// <summary>The method's parameters were wrong.</summary>
    public const int InvalidParams = -32602;

    /// <summary>The server failed.</summary>
    public const int InternalError = -32603;

    /// <summary>The message was not JSON.</summary>
    public const int ParseError = -32700;

    /// <summary>Gets the JSON-RPC error code.</summary>
    public int Code { get; } = code;
}
