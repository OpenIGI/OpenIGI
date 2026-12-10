using System.Text.Json;
using System.Text.Json.Nodes;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Editor.Core.Missions;
using OpenIGI.Mcp;

namespace OpenIGI.Editor.Automation;

/// <summary>Runs work on the editor's own thread, where the document may be touched, and hands back its result.</summary>
public interface IEditorThread
{
    /// <summary>Runs work on the editor's thread; anything it awaits resumes there too.</summary>
    /// <typeparam name="T">What it gives back.</typeparam>
    /// <param name="work">The work.</param>
    /// <param name="cancellation">Gives up waiting.</param>
    /// <returns>Its result.</returns>
    Task<T> RunAsync<T>(Func<Task<T>> work, CancellationToken cancellation);
}

/// <summary>One finished tool call, for whoever shows what automation has done (the editor's banner, the Director's log).</summary>
/// <param name="Tool">The tool's name.</param>
/// <param name="Arguments">Its arguments, as given.</param>
/// <param name="Succeeded">Whether it did what was asked.</param>
/// <param name="Summary">What it said.</param>
public sealed record ToolCallRecord(string Tool, JsonObject Arguments, bool Succeeded, string Summary);

/// <summary>
/// Every automation tool behind one door: listed for a client, checked, run on the editor's thread, and for a tool that
/// edits, wrapped as one undoable step that is reversed whole if the tool fails half way.
/// </summary>
/// <remarks>
/// <para>
/// An edit's result also carries what the mission's checks now say about the objects it touched, so a model sees a
/// mistake (a duplicate id, a model the level lacks) in the same reply as the change that made it.
/// </para>
/// </remarks>
public sealed class AutomationToolbox : IMcpToolSource
{
    /// <summary>The category the toolbox logs under.</summary>
    public const string LogCategory = "Automation";

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = false };

    private readonly Dictionary<string, AutomationTool> _tools;
    private readonly AutomationContext _context;
    private readonly IEditorThread _thread;
    private readonly IOpenIgiLogger _logger;
    private readonly HashSet<string> _disabledGroups = new(StringComparer.Ordinal);

    /// <summary>Initializes a new instance of the <see cref="AutomationToolbox"/> class.</summary>
    /// <param name="tools">The tools.</param>
    /// <param name="context">What they work with.</param>
    /// <param name="thread">Where they run.</param>
    /// <param name="logger">Where failures are logged.</param>
    public AutomationToolbox(IEnumerable<AutomationTool> tools, AutomationContext context, IEditorThread thread, IOpenIgiLogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(tools);
        _tools = tools.ToDictionary(static t => t.Name, StringComparer.Ordinal);
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _thread = thread ?? throw new ArgumentNullException(nameof(thread));
        _logger = logger ?? NullLogger.Instance;
    }

    /// <summary>Raised after every call, on the editor's thread.</summary>
    public event Action<ToolCallRecord>? Called;

    /// <summary>Gets the context the tools share.</summary>
    public AutomationContext Context => _context;

    /// <summary>Gets every tool, enabled or not.</summary>
    public IReadOnlyCollection<AutomationTool> All => _tools.Values;

    /// <summary>Gets the groups the tools are in.</summary>
    public IReadOnlyList<string> Groups => [.. _tools.Values.Select(static t => t.Group).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];

    /// <summary>Switches a group of tools on or off.</summary>
    /// <param name="group">The group.</param>
    /// <param name="enabled">Whether its tools are offered.</param>
    public void SetGroupEnabled(string group, bool enabled)
    {
        if (enabled)
        {
            _disabledGroups.Remove(group);
        }
        else
        {
            _disabledGroups.Add(group);
        }
    }

    /// <inheritdoc/>
    public IReadOnlyList<McpTool> ListTools() =>
        [.. _tools.Values.Where(IsEnabled).OrderBy(static t => t.Group, StringComparer.Ordinal).ThenBy(static t => t.Name, StringComparer.Ordinal).Select(static t => t.Describe())];

    /// <inheritdoc/>
    public Task<McpToolResult> CallToolAsync(string name, JsonObject arguments, CancellationToken cancellation)
    {
        if (!_tools.TryGetValue(name, out AutomationTool? tool) || !IsEnabled(tool))
        {
            throw new McpException(McpException.InvalidParams, $"No tool '{name}'.");
        }

        return _thread.RunAsync(() => RunOnEditorAsync(tool, arguments ?? [], cancellation), cancellation);
    }

    private bool IsEnabled(AutomationTool tool) => !_disabledGroups.Contains(tool.Group);

    private async Task<McpToolResult> RunOnEditorAsync(AutomationTool tool, JsonObject arguments, CancellationToken cancellation)
    {
        McpToolResult result;
        try
        {
            if (ArgumentProblem(tool, arguments) is { } problem)
            {
                throw new ToolException(problem);
            }

            ToolOutcome outcome = tool.Effect == ToolEffect.Edits
                ? await RunAsStepAsync(tool, arguments, cancellation).ConfigureAwait(true)
                : await tool.RunAsync(_context, new ToolArguments(arguments), cancellation).ConfigureAwait(true);
            result = ToResult(outcome);
        }
        catch (ToolException failure)
        {
            result = McpToolResult.Error(failure.Message);
        }
        catch (Exception error) when (error is not (OutOfMemoryException or OperationCanceledException))
        {
            _logger.Error(LogCategory, $"{tool.Name} failed.", error);
            result = McpToolResult.Error($"{tool.Name} failed inside the editor: {error.Message}. Nothing it did was kept.");
        }

        string said = result.Content.OfType<McpText>().FirstOrDefault()?.Text ?? string.Empty;
        Called?.Invoke(new ToolCallRecord(tool.Name, arguments, !result.IsError, said.Split('\n')[0]));
        return result;
    }

    // What is wrong with a call's arguments at the top level: one the tool requires and was not given, or a name it does
    // not take (a misspelt name would otherwise be passed over, and the call do something other than was asked).
    private static string? ArgumentProblem(AutomationTool tool, JsonObject arguments)
    {
        JsonObject? properties = tool.Schema["properties"] as JsonObject;
        List<string> missing = tool.Schema["required"] is JsonArray required
            ? [.. required.Select(static r => r?.GetValue<string>()).OfType<string>().Where(r => arguments[r] is null)]
            : [];
        bool open = tool.Schema["additionalProperties"] is JsonValue value && value.TryGetValue(out bool allowed) && allowed;
        List<string> unknown = open ? [] : [.. arguments.Select(static a => a.Key).Where(k => properties?.ContainsKey(k) != true)];
        if (missing.Count == 0 && unknown.Count == 0)
        {
            return null;
        }

        // Both are said: a misspelt name is most often why a required one is missing.
        static string Quoted(IEnumerable<string> names) => string.Join(", ", names.Select(static n => $"'{n}'"));
        return string.Join(' ',
            new[]
            {
                missing.Count > 0 ? $"{tool.Name} needs {Quoted(missing)}." : null,
                unknown.Count > 0 ? $"{tool.Name} has no argument {Quoted(unknown)}." : null,
                properties is { Count: > 0 } ? $"It takes: {string.Join(", ", properties.Select(static p => p.Key))}." : "It takes no arguments.",
            }.OfType<string>());
    }

    // An edit is one entry of the history, named for the tool; if it throws, everything it did so far is reversed.
    private async Task<ToolOutcome> RunAsStepAsync(AutomationTool tool, JsonObject arguments, CancellationToken cancellation)
    {
        MissionDocument document = _context.Document;
        HashSet<MissionTask> touched = [];
        void Touch(MissionChange change) => touched.Add(change.Task);
        document.Changed += Touch;
        Core.Commands.EditTransaction step = _context.History.BeginTransaction($"Automation: {tool.Name}");
        ToolOutcome outcome;
        try
        {
            outcome = await tool.RunAsync(_context, new ToolArguments(arguments), cancellation).ConfigureAwait(true);
        }
        catch
        {
            step.Cancel();
            throw;
        }
        finally
        {
            document.Changed -= Touch;
        }

        step.Dispose();
        return WithIssues(outcome, document, touched);
    }

    private ToolOutcome WithIssues(ToolOutcome outcome, MissionDocument document, HashSet<MissionTask> touched)
    {
        if (touched.Count == 0)
        {
            return outcome;
        }

        List<MissionIssue> issues = [.. MissionValidator.Validate(document, _context.Session.Facts).Where(i => i.Task is not null && touched.Contains(i.Task)).Take(12)];
        if (issues.Count == 0)
        {
            return outcome;
        }

        JsonObject data = outcome.Data as JsonObject ?? (outcome.Data is null ? [] : new JsonObject { ["result"] = outcome.Data.DeepClone() });
        data["issues"] = new JsonArray([.. issues.Select(i => (JsonNode)IssueJson(_context, i))]);
        return outcome with { Summary = $"{outcome.Summary} The checks found {issues.Count} problem(s) with what changed; see 'issues'.", Data = data };
    }

    /// <summary>Writes one problem the checks found.</summary>
    /// <param name="context">What names the objects.</param>
    /// <param name="issue">The problem.</param>
    /// <returns>The JSON.</returns>
    internal static JsonObject IssueJson(AutomationContext context, MissionIssue issue)
    {
        JsonObject json = new()
        {
            ["severity"] = issue.Severity == IssueSeverity.Error ? "error" : "warning",
            ["check"] = issue.Check,
            ["message"] = issue.Message,
        };
        if (issue.Task is { } task)
        {
            json["object"] = context.RefOf(task);
        }

        if (issue.Fixes.Count > 0)
        {
            json["fixes"] = new JsonArray([.. issue.Fixes.Select(static f => (JsonNode)f.Label)]);
        }

        return json;
    }

    private static McpToolResult ToResult(ToolOutcome outcome)
    {
        List<McpContent> content = [new McpText(outcome.Data is null ? outcome.Summary : $"{outcome.Summary}\n{outcome.Data.ToJsonString(Indented)}")];
        content.AddRange(outcome.Images);
        return new McpToolResult(content) { Structured = outcome.Data as JsonObject };
    }
}
