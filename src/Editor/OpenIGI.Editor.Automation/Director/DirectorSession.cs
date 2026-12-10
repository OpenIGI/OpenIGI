using System.Text.Json.Nodes;
using OpenIGI.Mcp;

namespace OpenIGI.Editor.Automation.Director;

/// <summary>Who an entry of the Director's transcript is from.</summary>
public enum DirectorRole
{
    /// <summary>The user.</summary>
    User,

    /// <summary>The assistant.</summary>
    Assistant,

    /// <summary>A tool it ran, and what came back.</summary>
    Tool,

    /// <summary>Something went wrong, or a note on how a turn ended.</summary>
    Notice,
}

/// <summary>One entry of the transcript.</summary>
/// <param name="Role">Who it is from.</param>
/// <param name="Text">What it says.</param>
/// <param name="Failed">For a tool, whether the call failed.</param>
public sealed record DirectorEntry(DirectorRole Role, string Text, bool Failed = false);

/// <summary>
/// The Director: a conversation in which an assistant builds the open mission with the editor's own tools. The user asks; the
/// assistant answers and asks for tools; each is run through the same toolbox the protocol serves (one undoable step a call),
/// its result goes back, until the assistant's turn is over, the user stops it, or the step limit is reached.
/// </summary>
/// <param name="provider">The service the assistant runs on.</param>
/// <param name="tools">The tools.</param>
/// <param name="instructions">What the assistant is told first.</param>
public sealed class DirectorSession(IAssistantProvider provider, IMcpToolSource tools, string instructions)
{
    /// <summary>The most tool rounds one request may take before it is stopped and the user asked to go on.</summary>
    public const int MaxRounds = 120;

    private readonly Lock _lock = new();
    private readonly List<DirectorEntry> _entries = [];
    private IAssistantConversation? _conversation;
    private CancellationTokenSource? _running;

    /// <summary>Raised, on a worker thread, whenever the transcript or <see cref="IsBusy"/> changes.</summary>
    public event Action? Changed;

    /// <summary>Gets the service's name.</summary>
    public string ProviderName => provider.Name;

    /// <summary>Gets whether a request is being worked on.</summary>
    public bool IsBusy
    {
        get
        {
            lock (_lock)
            {
                return _running is not null;
            }
        }
    }

    /// <summary>Gets a copy of the transcript.</summary>
    public IReadOnlyList<DirectorEntry> Entries
    {
        get
        {
            lock (_lock)
            {
                return [.. _entries];
            }
        }
    }

    /// <summary>Asks the assistant something; it works on it in the background.</summary>
    /// <param name="text">The request.</param>
    /// <param name="images">Pictures sent with it (PNG), such as the viewport.</param>
    /// <returns>Whether it was taken (not while another request is being worked on).</returns>
    public bool Ask(string text, IReadOnlyList<ReadOnlyMemory<byte>>? images = null)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        CancellationTokenSource running = new();
        lock (_lock)
        {
            if (_running is not null)
            {
                running.Dispose();
                return false;
            }

            _running = running;
            _conversation ??= provider.Start(instructions, tools.ListTools());
            _conversation.AddUser(text, images ?? []);
            _entries.Add(new DirectorEntry(DirectorRole.User, text));
        }

        Changed?.Invoke();
        _ = Task.Run(() => WorkAsync(running.Token));
        return true;
    }

    /// <summary>Stops the request being worked on, after the tool running now (if any) finishes.</summary>
    public void Stop()
    {
        lock (_lock)
        {
            _running?.Cancel();
        }
    }

    /// <summary>Forgets the conversation, starting the next request afresh. Edits already made stay (undo them in the history).</summary>
    public void Clear()
    {
        lock (_lock)
        {
            if (_running is not null)
            {
                return;
            }

            _conversation = null;
            _entries.Clear();
        }

        Changed?.Invoke();
    }

    private async Task WorkAsync(CancellationToken cancellation)
    {
        try
        {
            for (int round = 0; ; round++)
            {
                AssistantReply reply = await _conversation!.NextAsync(cancellation).ConfigureAwait(false);
                if (reply.Text.Length > 0)
                {
                    Add(new DirectorEntry(DirectorRole.Assistant, reply.Text.Trim()));
                }

                if (reply.Note is { } note)
                {
                    Add(new DirectorEntry(DirectorRole.Notice, note));
                }

                if (reply.Calls.Count == 0)
                {
                    return;
                }

                List<AssistantToolResult> results = [];
                foreach (AssistantToolCall call in reply.Calls)
                {
                    McpToolResult result = cancellation.IsCancellationRequested
                        ? McpToolResult.Error("The user stopped the request before this tool ran.")
                        : await tools.CallToolAsync(call.Name, call.Arguments, CancellationToken.None).ConfigureAwait(false);
                    results.Add(new AssistantToolResult(call.Id, result));
                    Add(new DirectorEntry(DirectorRole.Tool, $"{call.Name} {Brief(call.Arguments)}\n{Summary(result)}", result.IsError));
                }

                _conversation.AddResults(results);
                cancellation.ThrowIfCancellationRequested();
                if (round + 1 >= MaxRounds)
                {
                    Add(new DirectorEntry(DirectorRole.Notice, $"Stopped after {MaxRounds} rounds of tools; ask it to go on to continue."));
                    _conversation.AddUser($"(The editor paused you after {MaxRounds} rounds of tools. Say where you are and what is left.)", []);
                    return;
                }
            }
        }
        catch (OperationCanceledException)
        {
            Add(new DirectorEntry(DirectorRole.Notice, "Stopped."));
        }
        catch (Exception error) when (error is AssistantException or HttpRequestException or System.Text.Json.JsonException or InvalidOperationException)
        {
            Add(new DirectorEntry(DirectorRole.Notice, error.Message));
        }
        finally
        {
            lock (_lock)
            {
                _running?.Dispose();
                _running = null;
            }

            Changed?.Invoke();
        }
    }

    private void Add(DirectorEntry entry)
    {
        lock (_lock)
        {
            _entries.Add(entry);
        }

        Changed?.Invoke();
    }

    private static string Brief(JsonObject arguments)
    {
        string text = arguments.ToJsonString();
        return text.Length <= 160 ? text : string.Concat(text.AsSpan(0, 157), "...");
    }

    private static string Summary(McpToolResult result)
    {
        string text = string.Join(" ", result.Content.OfType<McpText>().Select(static t => t.Text)).Trim();
        int images = result.Content.Count(static c => c is McpImage);
        if (text.Length > 400)
        {
            text = string.Concat(text.AsSpan(0, 397), "...");
        }

        return images > 0 ? $"{text} [{images} picture(s)]" : text;
    }
}
