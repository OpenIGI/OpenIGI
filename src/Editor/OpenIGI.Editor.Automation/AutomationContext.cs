using System.Globalization;
using System.Runtime.CompilerServices;
using OpenIGI.Editor.Core.Commands;
using OpenIGI.Editor.Core.Missions;

namespace OpenIGI.Editor.Automation;

/// <summary>
/// What a tool works with: the session, the world, and the handles that name the open mission's objects across calls.
/// </summary>
/// <remarks>
/// <para>
/// An object is named by its script id (<c>#412</c>) when it has one, otherwise by a handle (<c>@17</c>) this context gives
/// it the first time a tool reports it. A handle follows the object itself, not its place in the tree, so it survives
/// edits, undo and redo; it is forgotten only when another mission is opened.
/// </para>
/// </remarks>
public sealed class AutomationContext
{
    private readonly ConditionalWeakTable<MissionTask, object> _handles = [];
    private readonly Dictionary<int, WeakReference<MissionTask>> _byHandle = [];
    private MissionDocument? _handlesFor;
    private int _nextHandle = 1;

    /// <summary>Initializes a new instance of the <see cref="AutomationContext"/> class.</summary>
    /// <param name="session">The editor.</param>
    /// <param name="world">The running game.</param>
    public AutomationContext(IAutomationSession session, IAutomationWorld world)
    {
        Session = session ?? throw new ArgumentNullException(nameof(session));
        World = world ?? throw new ArgumentNullException(nameof(world));
    }

    /// <summary>Gets the editor.</summary>
    public IAutomationSession Session { get; }

    /// <summary>Gets the running game.</summary>
    public IAutomationWorld World { get; }

    /// <summary>Gets the open mission's document, or fails with what to do about it.</summary>
    public MissionDocument Document => Session.Document
        ?? throw new ToolException(Session.IsLoading
            ? "The mission is still loading; call editor_status until it is open."
            : Session.LoadError is { } error ? $"The open mission could not be read: {error}" : "No mission is open: call mission_open first.");

    /// <summary>Gets the open mission's history.</summary>
    public EditHistory History => Session.History;

    /// <summary>Gets the name a model should use for an object: its script id, or a handle.</summary>
    /// <param name="task">The object.</param>
    /// <returns>The reference.</returns>
    public string RefOf(MissionTask task)
    {
        ArgumentNullException.ThrowIfNull(task);
        if (task.Id >= 0)
        {
            return "#" + task.Id.ToString(CultureInfo.InvariantCulture);
        }

        ForgetIfDocumentChanged();
        object handle = _handles.GetValue(task, t =>
        {
            int next = _nextHandle++;
            _byHandle[next] = new WeakReference<MissionTask>(t);
            return next;
        });
        return "@" + ((int)handle).ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Finds an object by a reference a tool was given.</summary>
    /// <param name="reference">A script id (<c>#412</c> or <c>412</c>), a handle (<c>@17</c>), or an exact label.</param>
    /// <returns>The object.</returns>
    /// <exception cref="ToolException">Nothing, or more than one object, answers to it.</exception>
    public MissionTask Resolve(string reference)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);
        MissionDocument document = Document;
        ForgetIfDocumentChanged();
        string text = reference.Trim();
        if (text.StartsWith('@'))
        {
            return int.TryParse(text.AsSpan(1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int handle)
                && _byHandle.TryGetValue(handle, out WeakReference<MissionTask>? weak) && weak.TryGetTarget(out MissionTask? held) && document.Contains(held)
                ? held
                : throw new ToolException($"No object has the handle {text} now (it may have been deleted); find it again with objects_find.");
        }

        if (int.TryParse(text.TrimStart('#'), NumberStyles.Integer, CultureInfo.InvariantCulture, out int id))
        {
            return document.EnumerateTasks().FirstOrDefault(t => t.Id == id)
                ?? throw new ToolException($"No object has the script id {id}.");
        }

        List<MissionTask> named = [.. document.EnumerateTasks().Where(t => t.Label.Equals(text, StringComparison.Ordinal)).Take(3)];
        return named.Count switch
        {
            1 => named[0],
            0 => throw new ToolException($"No object is labelled '{text}'. Use objects_find to look objects up."),
            _ => throw new ToolException($"More than one object is labelled '{text}'; name it by its '#id' or '@handle' from objects_find."),
        };
    }

    /// <summary>Finds an object by an optional reference: none means the mission's top level.</summary>
    /// <param name="reference">The reference, or <see langword="null"/>.</param>
    /// <returns>The object, or <see langword="null"/>.</returns>
    public MissionTask? ResolveOptional(string? reference) => string.IsNullOrWhiteSpace(reference) ? null : Resolve(reference);

    private void ForgetIfDocumentChanged()
    {
        if (!ReferenceEquals(_handlesFor, Session.Document))
        {
            _handlesFor = Session.Document;
            _handles.Clear();
            _byHandle.Clear();
            _nextHandle = 1;
        }
    }
}
