using System.Text.Json.Nodes;

namespace OpenIGI.Mcp;

/// <summary>What a server's tools are and how one is called.</summary>
public interface IMcpToolSource
{
    /// <summary>Gets the tools, as a client lists them now.</summary>
    /// <returns>The tools.</returns>
    IReadOnlyList<McpTool> ListTools();

    /// <summary>Calls a tool.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="arguments">Its arguments, an object (empty when the client gave none).</param>
    /// <param name="cancellation">Ends the call early when the client gives up on it.</param>
    /// <returns>The result. A failure the model should correct is a result with <see cref="McpToolResult.IsError"/> set.</returns>
    /// <exception cref="McpException">No tool has that name.</exception>
    Task<McpToolResult> CallToolAsync(string name, JsonObject arguments, CancellationToken cancellation);
}

/// <summary>What a server's readable documents are.</summary>
public interface IMcpResourceSource
{
    /// <summary>Gets the documents.</summary>
    /// <returns>The documents.</returns>
    IReadOnlyList<McpResource> ListResources();

    /// <summary>Reads one.</summary>
    /// <param name="uri">Its address.</param>
    /// <param name="cancellation">Ends the read early.</param>
    /// <returns>Its contents.</returns>
    /// <exception cref="McpException">There is no such document.</exception>
    Task<McpResourceText> ReadResourceAsync(string uri, CancellationToken cancellation);
}

/// <summary>What a server's ready-made prompts are.</summary>
public interface IMcpPromptSource
{
    /// <summary>Gets the prompts.</summary>
    /// <returns>The prompts.</returns>
    IReadOnlyList<McpPrompt> ListPrompts();

    /// <summary>Fills a prompt in.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="arguments">Its arguments by name.</param>
    /// <returns>The description and the user message the client sends.</returns>
    /// <exception cref="McpException">There is no such prompt or a required argument is missing.</exception>
    (string Description, string Message) GetPrompt(string name, IReadOnlyDictionary<string, string> arguments);
}
