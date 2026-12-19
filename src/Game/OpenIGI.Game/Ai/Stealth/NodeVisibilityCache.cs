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

    // Leaning out from one node toward another: two bits a side, the left's low, the right's above them.
    private byte[]? _leans;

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

    /// <summary>
    /// Gets whether a man at one node sees another leaning out to a side, as round a wall's edge: his eye stood
    /// <paramref name="reach"/> to that side of the line between them. Cast once, as <see cref="Sees"/> is.
    /// </summary>
    /// <param name="from">The node he stands at.</param>
    /// <param name="to">The node he looks to.</param>
    /// <param name="right">Whether he leans out to his right, facing the other node; to his left otherwise.</param>
    /// <param name="reach">How far to the side the lean puts his eye, in world units.</param>
    /// <param name="eyeHeight">How high his eye is over his node, in world units.</param>
    /// <param name="targetHeight">How high over the other node he looks, in world units.</param>
    /// <param name="sees">The world's sight line, for a lean not yet cast.</param>
    /// <param name="budget">The rays still to be cast this tick: one is spent on a lean not yet cast.</param>
    /// <returns>Whether it is seen; <see langword="null"/> when not yet cast and no ray is left to cast it.</returns>
    public bool? SeesLeaning(int from, int to, bool right, double reach, double eyeHeight, double targetHeight, IStealthAgent sees, ref int budget)
    {
        ArgumentNullException.ThrowIfNull(sees);
        int count = _graph.Count;
        _leans ??= new byte[count * count];
        int key = (from * count) + to;
        int shift = right ? 2 : 0;
        byte known = (byte)((_leans[key] >> shift) & 3);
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
        double dx = b.X - a.X, dy = b.Y - a.Y;
        double length = Math.Sqrt((dx * dx) + (dy * dy));
        double side = length > 0.0 ? (right ? reach : -reach) / length : 0.0;

        // His right, facing along (dx, dy), is (dy, -dx).
        Vector3d eye = new(a.X + (dy * side), a.Y - (dx * side), a.Z + eyeHeight);
        bool seen = sees.CanSee(eye, new Vector3d(b.X, b.Y, b.Z + targetHeight));
        _leans[key] |= (byte)((seen ? Visible : Blocked) << shift);
        return seen;
    }
}
