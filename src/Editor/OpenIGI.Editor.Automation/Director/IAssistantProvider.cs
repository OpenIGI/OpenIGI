using System.Text.Json.Nodes;
using OpenIGI.Mcp;

namespace OpenIGI.Editor.Automation.Director;

/// <summary>A tool the assistant asked to run.</summary>
/// <param name="Id">The call's id, which its result answers.</param>
/// <param name="Name">The tool.</param>
/// <param name="Arguments">Its arguments.</param>
public sealed record AssistantToolCall(string Id, string Name, JsonObject Arguments);

/// <summary>What a tool call came back with.</summary>
/// <param name="Id">The call it answers.</param>
/// <param name="Result">The result.</param>
public sealed record AssistantToolResult(string Id, McpToolResult Result);

/// <summary>One reply of the assistant: what it said and the tools it wants run.</summary>
/// <param name="Text">What it said.</param>
/// <param name="Calls">The tools it asked for; none when its turn is over.</param>
/// <param name="Note">Why it stopped, when that was not the end of its turn (cut short, declined); otherwise <see langword="null"/>.</param>
public sealed record AssistantReply(string Text, IReadOnlyList<AssistantToolCall> Calls, string? Note = null);

/// <summary>A conversation with an assistant, kept in the form its service wants, so nothing it said is lost between turns.</summary>
public interface IAssistantConversation
{
    /// <summary>Adds what the user says.</summary>
    /// <param name="text">The text.</param>
    /// <param name="images">Pictures sent with it (PNG).</param>
    void AddUser(string text, IReadOnlyList<ReadOnlyMemory<byte>> images);

    /// <summary>Adds the results of the tools the last reply asked for, all at once.</summary>
    /// <param name="results">The results, in the order asked.</param>
    void AddResults(IReadOnlyList<AssistantToolResult> results);

    /// <summary>Asks for the assistant's next reply, which is kept in the conversation.</summary>
    /// <param name="cancellation">Cancels the request.</param>
    /// <returns>The reply.</returns>
    Task<AssistantReply> NextAsync(CancellationToken cancellation);
}

/// <summary>A service that holds conversations which can use the editor's tools.</summary>
public interface IAssistantProvider
{
    /// <summary>Gets what the service is, for the panel.</summary>
    string Name { get; }

    /// <summary>Starts a conversation.</summary>
    /// <param name="instructions">What the assistant is told first: its role and the conventions of the tools.</param>
    /// <param name="tools">The tools it may ask for.</param>
    /// <returns>The conversation.</returns>
    IAssistantConversation Start(string instructions, IReadOnlyList<McpTool> tools);
}

/// <summary>The service refused or failed a request in a way the user should read.</summary>
/// <param name="message">What went wrong.</param>
public sealed class AssistantException(string message) : Exception(message);
