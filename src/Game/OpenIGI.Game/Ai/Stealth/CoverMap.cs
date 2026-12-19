using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Ai.Stealth;

/// <summary>
/// What cover each node of a graph has, eight ways round at two heights: a wall close by at a kneeling man's chest is half
/// cover, one at a standing man's head full cover. Project I.G.I.'s graphs mark none, so it is felt for with short rays, a node's
/// first eight the first time a guard weighs it, and kept. <b>Not retail.</b>
/// </summary>
public sealed class CoverMap
{
    // The eight ways round, a compass rose: east, north-east, north, and on.
    private static readonly (double X, double Y)[] Ways =
    [
        (1.0, 0.0), (0.7071067811865476, 0.7071067811865476), (0.0, 1.0), (-0.7071067811865476, 0.7071067811865476),
        (-1.0, 0.0), (-0.7071067811865476, -0.7071067811865476), (0.0, -1.0), (0.7071067811865476, -0.7071067811865476),
    ];

    private readonly SearchGraph _graph;
    private readonly StealthTuning _tuning;
    private readonly byte[] _felt;
    private readonly byte[] _low;
    private readonly byte[] _high;

    /// <summary>Initializes a new instance of the <see cref="CoverMap"/> class.</summary>
    /// <param name="graph">The graph.</param>
    /// <param name="tuning">How far and how high it feels.</param>
    public CoverMap(SearchGraph graph, StealthTuning tuning)
    {
        _graph = graph ?? throw new ArgumentNullException(nameof(graph));
        _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
        _felt = new byte[graph.Count];
        _low = new byte[graph.Count];
        _high = new byte[graph.Count];
    }

    /// <summary>Gets how many rays it has cast, for tests and budgets.</summary>
    public int RaysCast { get; private set; }

    /// <summary>Gets which of the eight ways round a point lies from a node: the nearest of them.</summary>
    /// <param name="from">The node's position.</param>
    /// <param name="toward">The point.</param>
    /// <returns>The way, nought (east) to seven.</returns>
    public static int WayOf(Vector3d from, Vector3d toward)
    {
        double dx = toward.X - from.X, dy = toward.Y - from.Y;
        int best = 0;
        double most = double.MinValue;
        for (int i = 0; i < Ways.Length; i++)
        {
            double along = (dx * Ways[i].X) + (dy * Ways[i].Y);
            if (along > most)
            {
                (best, most) = (i, along);
            }
        }

        return best;
    }

    /// <summary>
    /// Gets the cover a node gives from a threat: nought for none, a half for something to kneel behind, one for a wall. Felt for
    /// the first time it is asked, within the rays left.
    /// </summary>
    /// <param name="node">The node, by index.</param>
    /// <param name="threat">Where the threat is, in world units.</param>
    /// <param name="feeler">Whose eyes the rays are cast with: any guard's sees the same level.</param>
    /// <param name="budget">The rays left to cast this tick; lowered by what it casts.</param>
    /// <returns>The cover, or <see langword="null"/> if the node has not been felt and no ray is left to feel it.</returns>
    public float? From(int node, Vector3d threat, IStealthAgent feeler, ref int budget)
    {
        ArgumentNullException.ThrowIfNull(feeler);
        Vector3d at = _graph.Position(node);
        int way = WayOf(at, threat);
        int bit = 1 << way;
        if ((_felt[node] & bit) == 0)
        {
            if (budget < 2)
            {
                return null;
            }

            budget -= 2;
            RaysCast += 2;
            (double x, double y) = Ways[way];
            double reach = _tuning.CoverProbe;
            Vector3d low = new(at.X, at.Y, at.Z + _tuning.CoverLowHeight);
            Vector3d high = new(at.X, at.Y, at.Z + _tuning.CoverHighHeight);
            if (!feeler.CanSee(low, new Vector3d(low.X + (x * reach), low.Y + (y * reach), low.Z)))
            {
                _low[node] |= (byte)bit;
            }

            if (!feeler.CanSee(high, new Vector3d(high.X + (x * reach), high.Y + (y * reach), high.Z)))
            {
                _high[node] |= (byte)bit;
            }

            _felt[node] |= (byte)bit;
        }

        return (_high[node] & bit) != 0 ? 1f : (_low[node] & bit) != 0 ? 0.5f : 0f;
    }
}
