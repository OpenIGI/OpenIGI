using System.Text.Json.Nodes;
using OpenIGI.Mcp;

namespace OpenIGI.Editor.Automation;

/// <summary>What a tool gives back: a line or two a model reads, the same facts as JSON, and any pictures.</summary>
/// <param name="Summary">What happened, in words.</param>
/// <param name="Data">The facts, as JSON, or <see langword="null"/>.</param>
public sealed record ToolOutcome(string Summary, JsonNode? Data = null)
{
    /// <summary>Gets any pictures: renders, maps, contact sheets.</summary>
    public IReadOnlyList<McpImage> Images { get; init; } = [];
}

/// <summary>How a tool touches the mission, which decides how the toolbox runs it.</summary>
public enum ToolEffect
{
    /// <summary>It reads and changes nothing.</summary>
    Reads,

    /// <summary>It changes the open mission's document: it runs as one undoable step, reversed whole if it fails.</summary>
    Edits,

    /// <summary>It acts outside the document's history (opens, saves, undoes, plays): run as it is.</summary>
    Acts,
}

/// <summary>One editing capability, described for a model and checked against its schema before it runs.</summary>
public abstract class AutomationTool
{
    /// <summary>Gets the name it is called by, such as <c>objects_find</c>.</summary>
    public abstract string Name { get; }

    /// <summary>Gets the group it is listed in, such as <c>objects</c>, which can be switched off as one.</summary>
    public abstract string Group { get; }

    /// <summary>Gets what it does and when to use it, written for the model.</summary>
    public abstract string Description { get; }

    /// <summary>Gets the schema of its arguments.</summary>
    public abstract JsonObject Schema { get; }

    /// <summary>Gets how it touches the mission.</summary>
    public abstract ToolEffect Effect { get; }

    /// <summary>Gets whether it may lose work that undo cannot get back (publishing, overwriting files).</summary>
    public virtual bool IsDestructive => false;

    /// <summary>Runs the tool on the editor's thread.</summary>
    /// <param name="context">What it works with.</param>
    /// <param name="arguments">Its arguments.</param>
    /// <param name="cancellation">Ends a long tool early.</param>
    /// <returns>What it gives back.</returns>
    /// <exception cref="ToolException">The arguments were wrong in a way the model can correct.</exception>
    public abstract Task<ToolOutcome> RunAsync(AutomationContext context, ToolArguments arguments, CancellationToken cancellation);

    /// <summary>Describes the tool for <c>tools/list</c>.</summary>
    /// <returns>The description.</returns>
    public McpTool Describe() => new(Name, Description, Schema)
    {
        Hints = new McpToolHints(ReadOnly: Effect == ToolEffect.Reads, Destructive: IsDestructive, Idempotent: Effect == ToolEffect.Reads),
    };
}

/// <summary>A tool made of its description and a function, so a toolset can state many small tools side by side.</summary>
/// <param name="name">The name it is called by.</param>
/// <param name="group">The group it is listed in.</param>
/// <param name="effect">How it touches the mission.</param>
/// <param name="description">What it does, for the model.</param>
/// <param name="schema">The schema of its arguments.</param>
/// <param name="run">Runs it.</param>
public sealed class FunctionTool(
    string name,
    string group,
    ToolEffect effect,
    string description,
    JsonObject schema,
    Func<AutomationContext, ToolArguments, CancellationToken, Task<ToolOutcome>> run) : AutomationTool
{
    /// <summary>Initializes a new instance of the <see cref="FunctionTool"/> class for work done at once.</summary>
    /// <param name="name">The name it is called by.</param>
    /// <param name="group">The group it is listed in.</param>
    /// <param name="effect">How it touches the mission.</param>
    /// <param name="description">What it does, for the model.</param>
    /// <param name="schema">The schema of its arguments.</param>
    /// <param name="run">Runs it.</param>
    public FunctionTool(string name, string group, ToolEffect effect, string description, JsonObject schema, Func<AutomationContext, ToolArguments, ToolOutcome> run)
        : this(name, group, effect, description, schema, (c, a, _) => Task.FromResult(run(c, a)))
    {
    }

    /// <inheritdoc/>
    public override string Name { get; } = name;

    /// <inheritdoc/>
    public override string Group { get; } = group;

    /// <inheritdoc/>
    public override string Description { get; } = description;

    /// <inheritdoc/>
    public override JsonObject Schema { get; } = schema;

    /// <inheritdoc/>
    public override ToolEffect Effect { get; } = effect;

    /// <summary>Gets or initializes whether it may lose work undo cannot get back.</summary>
    public bool Destroys { get; init; }

    /// <inheritdoc/>
    public override bool IsDestructive => Destroys;

    /// <inheritdoc/>
    public override Task<ToolOutcome> RunAsync(AutomationContext context, ToolArguments arguments, CancellationToken cancellation) => run(context, arguments, cancellation);
}
