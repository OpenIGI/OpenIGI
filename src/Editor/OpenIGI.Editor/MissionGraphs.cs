using OpenIGI.Core.Diagnostics;
using System.Globalization;
using OpenIGI.Core.Numerics;
using OpenIGI.Editor.Core.Commands;
using OpenIGI.Editor.Core.Missions;
using OpenIGI.Formats.Ai;
using OpenIGI.Game.World;
using OpenIGI.Host.Editor;

namespace OpenIGI.Editor;

/// <summary>
/// The open mission's AI graphs, read when first shown and kept until the mission changes: each AIGraph task's
/// <c>graphs/graph&lt;id&gt;.dat</c> as an editable document, with where its nodes stand in the world. Moved nodes are
/// saved into the project with the mission, the graph's route table rebuilt to follow them.
/// </summary>
internal sealed class MissionGraphs
{
    private readonly IEditorHost _host;
    private readonly Dictionary<int, Entry?> _graphs = [];

    public MissionGraphs(IEditorHost host)
    {
        _host = host;
    }

    /// <summary>Gets the frames of the graphs in this workspace.</summary>
    public GraphCoordinates Coordinates { get; } = new();

    /// <summary>Gets whether any graph has an edit not yet saved.</summary>
    public bool IsDirty => _graphs.Values.Any(static g => g?.Dirty == true);

    /// <summary>Gets whether a task is an AI graph.</summary>
    /// <param name="task">The task.</param>
    /// <returns><see langword="true"/> for an AIGraph.</returns>
    public static bool IsGraph(MissionTask task) => task.TypeName.Equals("AIGraph", StringComparison.OrdinalIgnoreCase) && task.Id >= 0;

    /// <summary>Forgets every graph, when the mission is closed or reloaded.</summary>
    public void Clear() => _graphs.Clear();

    /// <summary>Gets a graph task's document, reading it on first use.</summary>
    /// <param name="mission">The mission.</param>
    /// <param name="task">The AIGraph task.</param>
    /// <returns>The document, or <see langword="null"/> when the file is missing or not editable.</returns>
    public GraphDocument? Get(MissionDescriptor mission, MissionTask task)
    {
        if (!IsGraph(task))
        {
            return null;
        }

        if (!_graphs.TryGetValue(task.Id, out Entry? entry))
        {
            entry = Load(mission, task.Id);
            _graphs[task.Id] = entry;
        }

        return entry?.Document;
    }

    /// <summary>A command that moves a graph node, merging with the next move of the same node.</summary>
    /// <param name="task">The AIGraph task.</param>
    /// <param name="nodeId">The node id.</param>
    /// <param name="local">The new position, in the graph's frame and world units.</param>
    /// <returns>The command, or <see langword="null"/> when the graph is not loaded or has no such node.</returns>
    public IEditorCommand? MoveNode(MissionTask task, int nodeId, Vector3d local)
    {
        if (!_graphs.TryGetValue(task.Id, out Entry? entry) || entry is null
            || entry.Document.Nodes.FirstOrDefault(n => n.Id == nodeId) is not { PositionRecord: >= 0 } node)
        {
            return null;
        }

        return new MoveNodeCommand(entry, nodeId, node.Position, local);
    }

    /// <summary>Makes the command that links two nodes, or unlinks them when they are linked.</summary>
    /// <param name="task">The AIGraph task.</param>
    /// <param name="a">One node id.</param>
    /// <param name="b">The other.</param>
    /// <returns>The command, or <see langword="null"/> when the graph is not loaded or the nodes cannot be linked.</returns>
    public IEditorCommand? ToggleLink(MissionTask task, int a, int b)
    {
        if (a == b || !_graphs.TryGetValue(task.Id, out Entry? entry) || entry is null
            || !entry.Document.Nodes.Any(n => n.Id == a) || !entry.Document.Nodes.Any(n => n.Id == b))
        {
            return null;
        }

        return new LinkCommand(entry, a, b, unlink: entry.Document.AreLinked(a, b));
    }

    /// <summary>
    /// The step that adds a node to a graph where a world point is, linked to the nearest nodes a soldier can walk to from
    /// there, the routes baked again.
    /// </summary>
    /// <param name="task">The AIGraph task, whose graph is loaded.</param>
    /// <param name="worldMetres">The node's place, in world metres.</param>
    /// <param name="ground">The ground's height at a point, in metres, or null where there is none.</param>
    /// <param name="id">Receives the new node's id.</param>
    /// <returns>The step, or null when the graph is not loaded.</returns>
    public IEditorCommand? AddNode(MissionTask task, Vector3d worldMetres, Func<double, double, double?> ground, out int id)
    {
        id = -1;
        if (!_graphs.TryGetValue(task.Id, out Entry? entry) || entry is null)
        {
            return null;
        }

        // Its nearest few neighbours within a reach, each only if the way there is walkable.
        NavGraphRequest limits = new(worldMetres);
        int[] near = [.. entry.Document.Nodes.Where(static n => n.PositionRecord >= 0)
            .Select(n => (n.Id, At: Coordinates.ToWorldMetres(task, n.Position)))
            .Where(n => Vector3d.Distance(n.At, worldMetres) <= LinkReachMetres && NavGraphLayout.Walkable(n.At, worldMetres, limits, ground))
            .OrderBy(n => Vector3d.Distance(n.At, worldMetres))
            .Take(4)
            .Select(static n => n.Id)];
        GraphDocument before = entry.Document;
        GraphDocument after = before.WithNode(Coordinates.ToLocalUnits(task, worldMetres), near, out id);
        return new SwapGraphCommand("Add Graph Node", entry, before, after);
    }

    /// <summary>The step that takes a node and its links out of a graph.</summary>
    /// <param name="task">The AIGraph task, whose graph is loaded.</param>
    /// <param name="nodeId">The node.</param>
    /// <returns>The step, or null when the graph is not loaded or has no such node.</returns>
    public IEditorCommand? RemoveNode(MissionTask task, int nodeId)
    {
        if (!_graphs.TryGetValue(task.Id, out Entry? entry) || entry is null || entry.Document.Nodes.All(n => n.Id != nodeId))
        {
            return null;
        }

        return new SwapGraphCommand("Delete Graph Node", entry, entry.Document, entry.Document.WithoutNode(nodeId));
    }

    /// <summary>How far a node added by hand reaches for neighbours to link to, in metres.</summary>
    public const double LinkReachMetres = 25;

    /// <summary>Takes in a graph built for a new AIGraph task, to be written with the mission when it is next saved.</summary>
    /// <param name="mission">The mission.</param>
    /// <param name="graphId">The AIGraph task's id, which names the file.</param>
    /// <param name="file">The graph file's bytes.</param>
    public void Adopt(MissionDescriptor mission, int graphId, byte[] file)
    {
        ArgumentNullException.ThrowIfNull(mission);
        _graphs[graphId] = new Entry(GamePath(mission, graphId), GraphDocument.Read(file)) { Dirty = true, Id = graphId };
    }

    /// <summary>Writes every edited graph into the project.</summary>
    /// <param name="workspace">The workspace whose project receives them.</param>
    /// <returns>How many graphs were written.</returns>
    /// <exception cref="IOException">The project cannot be written.</exception>
    public int Save(MissionWorkspace workspace)
    {
        int written = 0;
        foreach (Entry? entry in _graphs.Values)
        {
            // A graph built for a task that has since been undone away is not written: nothing would read it.
            if (entry is { Dirty: true, Id: { } id } && workspace.Document?.EnumerateTasks().Any(t => IsGraph(t) && t.Id == id) != true)
            {
                continue;
            }

            if (entry is { Dirty: true })
            {
                // Moved nodes and changed links change which way is shortest; an I.G.I. graph's table is baked again to follow.
                entry.Document.RebuildRoutes();
                workspace.WriteToProject(entry.GamePath, entry.Document.Write());
                entry.Dirty = false;
                written++;
            }
        }

        return written;
    }

    /// <summary>Gets the game path of an AI graph task's file, relative to the installation.</summary>
    /// <param name="mission">The mission.</param>
    /// <param name="graphId">The AIGraph task's id.</param>
    /// <returns>The path.</returns>
    public static string GamePath(MissionDescriptor mission, int graphId) =>
        MissionWorkspace.GamePath(mission, string.Create(CultureInfo.InvariantCulture, $"graphs/graph{graphId}.dat"));

    private Entry? Load(MissionDescriptor mission, int graphId)
    {
        string path = GamePath(mission, graphId);
        try
        {
            if (!_host.TryReadFile("LOCAL:" + path, out ReadOnlyMemory<byte> bytes))
            {
                return null;
            }

            if (!GraphDocument.IsNamed(bytes.Span))
            {
                _host.Logger.Information("Editor", $"{path} is a positional graph; it is shown in the game but cannot be edited.");
                return null;
            }

            return new Entry(path, GraphDocument.Read(bytes));
        }
        catch (Exception error) when (error is IOException or GraphFormatException)
        {
            _host.Logger.Warning("Editor", $"Could not read {path}: {error.Message}");
            return null;
        }
    }

    private sealed class Entry(string gamePath, GraphDocument document)
    {
        public string GamePath { get; } = gamePath;

        public GraphDocument Document { get; set; } = document;

        public bool Dirty { get; set; }

        // The task id of a graph built in the editor, which is only written while its task stands.
        public int? Id { get; init; }
    }

    // Links two nodes, or unlinks them, keeping the removed link's type so undo puts the same link back.
    private sealed class LinkCommand(Entry entry, int a, int b, bool unlink) : IEditorCommand
    {
        private int? _type;

        public string Name => unlink ? "Unlink Graph Nodes" : "Link Graph Nodes";

        public void Apply() => Set(linked: !unlink);

        public void Undo() => Set(linked: unlink);

        private void Set(bool linked)
        {
            if (linked)
            {
                entry.Document.AddLink(a, b, _type);
            }
            else
            {
                _type = entry.Document.RemoveLink(a, b) ?? _type;
            }

            entry.Dirty = true;
        }
    }

    // A graph replaced whole by an edited copy, and put back on undo.
    private sealed class SwapGraphCommand(string name, Entry entry, GraphDocument before, GraphDocument after) : IEditorCommand
    {
        public string Name => name;

        public void Apply()
        {
            entry.Document = after;
            entry.Dirty = true;
        }

        public void Undo()
        {
            entry.Document = before;
            entry.Dirty = true;
        }
    }

    private sealed class MoveNodeCommand(Entry entry, int nodeId, Vector3d from, Vector3d to) : IEditorCommand
    {
        private Vector3d _to = to;

        public string Name => "Move Graph Node";

        public void Apply()
        {
            entry.Document.SetNodePosition(nodeId, _to);
            entry.Dirty = true;
        }

        public void Undo()
        {
            entry.Document.SetNodePosition(nodeId, from);
            entry.Dirty = true;
        }

        public bool TryMerge(IEditorCommand following)
        {
            if (!CanMerge(following))
            {
                return false;
            }

            _to = ((MoveNodeCommand)following).To;
            return true;
        }

        public bool CanMerge(IEditorCommand following) =>
            following is MoveNodeCommand next && ReferenceEquals(next.Entry, entry) && next.NodeId == nodeId;

        private Entry Entry => entry;

        private int NodeId => nodeId;

        private Vector3d To => _to;
    }
}
