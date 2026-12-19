using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Ai;

namespace OpenIGI.Game.Ai.Stealth;

/// <summary>
/// A level's AI graph as the modern mind searches it: its walkable nodes packed one after another, each with the nodes its links
/// reach, so a search can spread over it and score it without a lookup a node. <b>Not retail.</b>
/// </summary>
/// <remarks>
/// Positions are read from the graph's own nodes each time, so a graph that rides a moving parent is searched where it is. A
/// node the game keeps out of its nearest-node query (a <see cref="GraphNodeCriteria.View"/> node, a point to look at rather than
/// to stand on) is left out.
/// </remarks>
public sealed class SearchGraph
{
    private readonly GraphNode[] _nodes;
    private readonly int[] _start;
    private readonly int[] _links;
    private readonly int[] _indexOfId;

    /// <summary>Initializes a new instance of the <see cref="SearchGraph"/> class.</summary>
    /// <param name="nodes">The graph's nodes.</param>
    /// <param name="links">Its links, by node id.</param>
    public SearchGraph(IReadOnlyList<GraphNode> nodes, IReadOnlyList<GraphLink> links)
    {
        ArgumentNullException.ThrowIfNull(nodes);
        ArgumentNullException.ThrowIfNull(links);
        List<GraphNode> kept = [];
        int largest = -1;
        foreach (GraphNode node in nodes)
        {
            if (!node.IsExcludedFromNearestQuery)
            {
                kept.Add(node);
                largest = Math.Max(largest, node.Id);
            }
        }

        _nodes = [.. kept];
        _indexOfId = new int[largest + 1];
        Array.Fill(_indexOfId, -1);
        for (int i = 0; i < _nodes.Length; i++)
        {
            _indexOfId[_nodes[i].Id] = i;
        }

        // Each node's neighbours, packed: counted, then laid out.
        int[] count = new int[_nodes.Length];
        foreach (GraphLink link in links)
        {
            int a = IndexOf(link.NodeA), b = IndexOf(link.NodeB);
            if (a >= 0 && b >= 0 && a != b)
            {
                count[a]++;
                count[b]++;
            }
        }

        _start = new int[_nodes.Length + 1];
        for (int i = 0; i < _nodes.Length; i++)
        {
            _start[i + 1] = _start[i] + count[i];
        }

        _links = new int[_start[^1]];
        int[] filled = new int[_nodes.Length];
        foreach (GraphLink link in links)
        {
            int a = IndexOf(link.NodeA), b = IndexOf(link.NodeB);
            if (a >= 0 && b >= 0 && a != b)
            {
                _links[_start[a] + filled[a]++] = b;
                _links[_start[b] + filled[b]++] = a;
            }
        }
    }

    /// <summary>Gets how many nodes the search runs over.</summary>
    public int Count => _nodes.Length;

    /// <summary>Packs a level's graph for searching.</summary>
    /// <param name="graph">The graph.</param>
    /// <returns>The search graph.</returns>
    public static SearchGraph Of(GraphFile graph)
    {
        ArgumentNullException.ThrowIfNull(graph);
        return new SearchGraph(graph.Nodes, graph.Links);
    }

    /// <summary>Gets where a node is, in world units.</summary>
    /// <param name="index">The node's index in the search.</param>
    /// <returns>The position.</returns>
    public Vector3d Position(int index) => _nodes[index].Position;

    /// <summary>Gets a node's id in its graph.</summary>
    /// <param name="index">The node's index in the search.</param>
    /// <returns>The id.</returns>
    public int IdOf(int index) => _nodes[index].Id;

    /// <summary>Gets a node's index in the search, from its id in its graph.</summary>
    /// <param name="id">The id.</param>
    /// <returns>The index, or -1 for a node the search leaves out.</returns>
    public int IndexOf(int id) => id >= 0 && id < _indexOfId.Length ? _indexOfId[id] : -1;

    /// <summary>Gets the nodes a node's links reach.</summary>
    /// <param name="index">The node's index in the search.</param>
    /// <returns>Their indices.</returns>
    public ReadOnlySpan<int> Neighbours(int index) => _links.AsSpan(_start[index], _start[index + 1] - _start[index]);

    /// <summary>Gets the node nearest a point, a storey's difference counting double.</summary>
    /// <param name="at">The point, in world units.</param>
    /// <returns>The node's index, or -1 for an empty graph.</returns>
    public int Nearest(Vector3d at)
    {
        int best = -1;
        double bestDistance = double.MaxValue;
        for (int i = 0; i < _nodes.Length; i++)
        {
            double d = Spread(at, _nodes[i].Position);
            if (d < bestDistance)
            {
                bestDistance = d;
                best = i;
            }
        }

        return best;
    }

    /// <summary>
    /// Gets how far apart two points are for a search: straight, with the height between them counted double, so a node a floor
    /// up is farther than one as far off on the same floor.
    /// </summary>
    /// <param name="a">One point.</param>
    /// <param name="b">The other.</param>
    /// <returns>The distance, in world units.</returns>
    public static double Spread(Vector3d a, Vector3d b)
    {
        double dx = a.X - b.X, dy = a.Y - b.Y, dz = 2.0 * (a.Z - b.Z);
        return Math.Sqrt((dx * dx) + (dy * dy) + (dz * dz));
    }
}
