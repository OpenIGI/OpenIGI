using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Ai.Stealth;

/// <summary>
/// Where the base believes an intruder it lost could be, over the nodes of a graph: Third Eye Crime's occupancy map. Belief is
/// laid around where he was last known to be, spreads along the graph as the time he has had to move grows, and is taken away
/// wherever a searcher looks and does not find him. <b>Not retail.</b>
/// </summary>
/// <remarks>
/// <para>
/// The map keeps the belief itself rather than its share: it starts at one, spreading never changes the whole, and what a
/// searcher sees is taken out of it. So <see cref="Remaining"/> is how much of the base's first belief is still unsearched, and
/// a node's chance is its belief over that (<see cref="Probability"/>) -- the same as clearing and renormalising, with the
/// search's progress kept. Once nearly all of it has been looked over the map is <see cref="Exhausted"/>: the intruder is not
/// where the base thought, and the search stands down.
/// </para>
/// <para>Fixed arrays the size of the graph; nothing is made after it is.</para>
/// </remarks>
public sealed class OccupancyMap
{
    private readonly float[] _belief;
    private readonly float[] _next;

    /// <summary>Initializes a new instance of the <see cref="OccupancyMap"/> class.</summary>
    /// <param name="graph">The graph it lies over.</param>
    /// <param name="subject">Whom it is a belief about.</param>
    public OccupancyMap(SearchGraph graph, int subject)
    {
        Graph = graph ?? throw new ArgumentNullException(nameof(graph));
        Subject = subject;
        _belief = new float[graph.Count];
        _next = new float[graph.Count];
        SeedTick = -1;
    }

    /// <summary>Gets the graph it lies over.</summary>
    public SearchGraph Graph { get; }

    /// <summary>Gets whom it is a belief about.</summary>
    public int Subject { get; }

    /// <summary>Gets the tick of the knowledge it was last laid from; -1 before it is.</summary>
    public int SeedTick { get; private set; }

    /// <summary>Gets a value indicating whether the belief was last laid for a search after a fight (<see cref="SeedAfterFight"/>).</summary>
    public bool AfterFight { get; private set; }

    /// <summary>Gets or sets the tick a searcher last used it.</summary>
    public int UsedTick { get; set; }

    /// <summary>Gets how much of its first belief is still unsearched, nought to one.</summary>
    public float Remaining { get; private set; }

    /// <summary>Gets a value indicating whether it has been searched out: less than <see cref="StealthTuning.ExhaustedBelief"/> remains.</summary>
    public bool Exhausted { get; private set; }

    /// <summary>Gets the belief left on a node.</summary>
    /// <param name="index">The node.</param>
    /// <returns>Its belief.</returns>
    public float this[int index] => _belief[index];

    /// <summary>Gets the chance the intruder is at a node, given he was not where the search has looked.</summary>
    /// <param name="index">The node.</param>
    /// <returns>The chance, nought to one; the chances of every node add to one.</returns>
    public float Probability(int index) => Remaining > 0f ? _belief[index] / Remaining : 0f;

    /// <summary>Lays the belief afresh about where he was last known to be.</summary>
    /// <param name="at">Where, in world units.</param>
    /// <param name="radius">How far about it he may be, in world units: the nodes within it share the belief, the nearest most.</param>
    /// <param name="tick">The tick of that knowledge.</param>
    /// <param name="exhaustedBelief">The belief below which the map is searched out.</param>
    public void Seed(Vector3d at, double radius, int tick, float exhaustedBelief)
    {
        Array.Clear(_belief);
        SeedTick = tick;
        UsedTick = tick;
        AfterFight = false;
        double total = 0.0;
        for (int i = 0; i < _belief.Length; i++)
        {
            double share = 1.0 - (SearchGraph.Spread(at, Graph.Position(i)) / radius);
            if (share > 0.0)
            {
                _belief[i] = (float)(share * share);
                total += _belief[i];
            }
        }

        if (total <= 0.0)
        {
            // Nothing within reach: it all lies on the nearest node.
            int nearest = Graph.Nearest(at);
            if (nearest >= 0)
            {
                _belief[nearest] = 1f;
                total = 1.0;
            }
        }

        Settle(total, exhaustedBelief);
    }

    /// <summary>
    /// Spreads belief around the last sighting, favouring the direction of travel when known.
    /// With no node in the ring it is laid about the place, as <see cref="Seed"/> lays it.
    /// </summary>
    /// <param name="at">Where he was lost, in world units.</param>
    /// <param name="inner">How far from there the ring begins, in world units.</param>
    /// <param name="outer">How far from there the ring ends, in world units.</param>
    /// <param name="radius">How far about the place the belief is laid with no node in the ring, in world units.</param>
    /// <param name="tick">The tick of that knowledge.</param>
    /// <param name="exhaustedBelief">The belief below which the map is searched out.</param>
    /// <param name="heading">Last observed horizontal direction of travel, or zero with no reliable heading.</param>
    public void SeedAfterFight(Vector3d at, double inner, double outer, double radius, int tick, float exhaustedBelief, Vector3d heading = default)
    {
        Array.Clear(_belief);
        double total = 0.0;
        for (int i = 0; i < _belief.Length; i++)
        {
            double distance = SearchGraph.Spread(at, Graph.Position(i));
            if (distance >= inner && distance <= outer)
            {
                // Favour continuing along the observed heading, but leave weight for a double back.
                double along = Vector3d.Dot(Graph.Position(i) - at, heading) / Math.Max(1, distance);
                _belief[i] = 1f + (0.5f * (float)Math.Clamp(along, -1, 1));
                total += _belief[i];
            }
        }

        if (total > 0.0)
        {
            SeedTick = tick;
            UsedTick = tick;
            Settle(total, exhaustedBelief);
        }
        else
        {
            Seed(at, radius, tick, exhaustedBelief);
        }

        AfterFight = true;
    }

    // Brings the belief just laid to a whole of one, and counts it.
    private void Settle(double total, float exhaustedBelief)
    {
        if (total > 0.0)
        {
            for (int i = 0; i < _belief.Length; i++)
            {
                _belief[i] = (float)(_belief[i] / total);
            }
        }

        Total(exhaustedBelief);
    }

    /// <summary>
    /// Spreads the belief one step along the graph: each node passes a share of its own evenly to the nodes it links to. The whole
    /// is unchanged.
    /// </summary>
    /// <param name="share">The share each node passes on, nought to one.</param>
    public void Diffuse(float share)
    {
        Array.Clear(_next);
        for (int i = 0; i < _belief.Length; i++)
        {
            float belief = _belief[i];
            if (belief == 0f)
            {
                continue;
            }

            ReadOnlySpan<int> neighbours = Graph.Neighbours(i);
            if (neighbours.Length == 0)
            {
                _next[i] += belief;
                continue;
            }

            float passed = belief * share;
            float each = passed / neighbours.Length;
            _next[i] += belief - (each * neighbours.Length);
            foreach (int neighbour in neighbours)
            {
                _next[neighbour] += each;
            }
        }

        Array.Copy(_next, _belief, _belief.Length);
    }

    /// <summary>Takes away the belief on a node a searcher has seen empty.</summary>
    /// <param name="index">The node.</param>
    /// <returns>The belief taken.</returns>
    public float Clear(int index)
    {
        float taken = _belief[index];
        _belief[index] = 0f;
        return taken;
    }

    /// <summary>Adds the belief up again, after nodes are cleared, and says whether the map is searched out.</summary>
    /// <param name="exhaustedBelief">The belief below which the map is searched out.</param>
    public void Total(float exhaustedBelief)
    {
        float total = 0f;
        foreach (float belief in _belief)
        {
            total += belief;
        }

        Remaining = total;
        Exhausted = SeedTick >= 0 && total < exhaustedBelief;
    }

    /// <summary>
    /// Gets the node most worth going to from a place: the most belief for the least walk (<c>belief / (1 + distance / halfCost)</c>),
    /// away from where other searchers are already going.
    /// </summary>
    /// <param name="from">Where the searcher is, in world units.</param>
    /// <param name="halfCost">The distance at which a node's worth is halved, in world units.</param>
    /// <param name="taken">Where other searchers are going, in world units.</param>
    /// <param name="takenRadius">How near one of those a node may not be.</param>
    /// <param name="least">The least belief, as a share of what remains, a node must have to be worth a walk.</param>
    /// <param name="keepOff">A place no node may be near, in world units; <see langword="null"/> for none.</param>
    /// <param name="keepOffRadius">How near that place a node may not be.</param>
    /// <returns>The node, or -1 for none worth it.</returns>
    /// <param name="walk">Route costs from the searcher, infinity for unreachable nodes. Empty uses straight-line distance.</param>
    public int BestGoal(
        Vector3d from,
        double halfCost,
        ReadOnlySpan<Vector3d> taken,
        double takenRadius,
        float least,
        Vector3d? keepOff = null,
        double keepOffRadius = 0.0,
        ReadOnlySpan<double> walk = default)
    {
        int best = -1;
        double bestScore = 0.0;
        float floor = least * Remaining;
        for (int i = 0; i < _belief.Length; i++)
        {
            float belief = _belief[i];
            if (belief <= floor)
            {
                continue;
            }

            Vector3d at = Graph.Position(i);
            bool claimed = keepOff is { } off && SearchGraph.Spread(at, off) < keepOffRadius;
            foreach (Vector3d other in taken)
            {
                if (SearchGraph.Spread(at, other) < takenRadius)
                {
                    claimed = true;
                    break;
                }
            }

            if (claimed)
            {
                continue;
            }

            double distance = walk.IsEmpty ? SearchGraph.Spread(from, at) : walk[i];
            double score = belief / (1.0 + (distance / halfCost));
            if (score > bestScore)
            {
                bestScore = score;
                best = i;
            }
        }

        return best;
    }
}
