using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Ai.Stealth;

/// <summary>
/// Which nodes of a graph a searcher standing at one sees from it, learned one ray at a time and kept: the level does not move,
/// so a pair once cast is never cast again. <b>Not retail.</b>
/// </summary>
/// <remarks>
/// A ray runs from a standing eye over the one node to a crouching man's chest over the other, so a node counts as seen only where
/// someone hiding there would be. One byte a pair, made on the first look across the graph.
/// </remarks>
public sealed class NodeVisibilityCache
{
    private const byte Unknown = 0;
    private const byte Visible = 1;
    private const byte Blocked = 2;

    private readonly SearchGraph _graph;
    private byte[]? _pairs;

    /// <summary>Initializes a new instance of the <see cref="NodeVisibilityCache"/> class.</summary>
    /// <param name="graph">The graph.</param>
    public NodeVisibilityCache(SearchGraph graph) => _graph = graph ?? throw new ArgumentNullException(nameof(graph));

    /// <summary>Gets how many rays it has cast.</summary>
    public int RaysCast { get; private set; }

    /// <summary>Gets whether one node is seen from another, casting the ray if it must and may.</summary>
    /// <param name="from">The node the searcher stands at.</param>
    /// <param name="to">The node he looks to.</param>
    /// <param name="eyeHeight">How high his eye is over a node, in world units.</param>
    /// <param name="targetHeight">How high over the other node someone hiding would be seen, in world units.</param>
    /// <param name="sees">The world's sight line, for a pair not yet cast.</param>
    /// <param name="budget">The rays still to be cast this tick: one is spent on a pair not yet cast.</param>
    /// <returns>Whether it is seen; <see langword="null"/> when not yet cast and no ray is left to cast it.</returns>
    public bool? Sees(int from, int to, double eyeHeight, double targetHeight, IStealthAgent sees, ref int budget)
    {
        ArgumentNullException.ThrowIfNull(sees);
        if (from == to)
        {
            return true;
        }

        int count = _graph.Count;
        _pairs ??= new byte[count * count];
        int key = (from * count) + to;
        byte known = _pairs[key];
        if (known != Unknown)
        {
            return known == Visible;
        }

        if (budget <= 0)
        {
            return null;
        }

        budget--;
        RaysCast++;
        Vector3d a = _graph.Position(from), b = _graph.Position(to);
        bool seen = sees.CanSee(new Vector3d(a.X, a.Y, a.Z + eyeHeight), new Vector3d(b.X, b.Y, b.Z + targetHeight));
        _pairs[key] = seen ? Visible : Blocked;
        return seen;
    }
}
