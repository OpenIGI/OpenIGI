using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Ai.Stealth;

/// <summary>
/// A* over a <see cref="SearchGraph"/>, with every node's cost to enter weighed: the shortest way from one node to another, or the
/// way that keeps out of an enemy's sight where it can. <b>Not retail</b>: Project I.G.I. walks a precomputed table of shortest
/// routes (<c>GraphRouteTable</c>), which cannot route around anything.
/// </summary>
/// <remarks>
/// A link costs its length, as the table's does, times the weight of the node it enters. Everything a search needs is allocated
/// once, for the graph's size, so a search allocates nothing; each graph has one, shared by its guards, a search at a time.
/// </remarks>
public sealed class GraphPathSearch
{
    // The least a link costs, as the route table has it, so that the cost still rises through nodes that stand on one another.
    private const double ShortestLink = 1e-3;

    private readonly SearchGraph _graph;
    private readonly double[] _cost;
    private readonly int[] _from;
    private readonly int[] _seen;
    private readonly int[] _closed;
    private readonly int[] _heap;
    private readonly double[] _heapKey;
    private readonly int[] _heapAt;
    private int _heapCount;
    private int _search;

    /// <summary>Initializes a new instance of the <see cref="GraphPathSearch"/> class.</summary>
    /// <param name="graph">The graph it searches.</param>
    public GraphPathSearch(SearchGraph graph)
    {
        _graph = graph ?? throw new ArgumentNullException(nameof(graph));
        int n = graph.Count;
        _cost = new double[n];
        _from = new int[n];
        _seen = new int[n];
        _closed = new int[n];
        _heap = new int[n];
        _heapKey = new double[n];
        _heapAt = new int[n];
    }

    /// <summary>Gets the graph it searches.</summary>
    public SearchGraph Graph => _graph;

    /// <summary>Gets how many nodes the last search took off its open list, for tests and budgets.</summary>
    public int Expanded { get; private set; }

    /// <summary>
    /// Finds the cheapest way from one node to another: its nodes, <paramref name="from"/> first and <paramref name="to"/> last.
    /// </summary>
    /// <param name="from">The node to start from, by index in the graph.</param>
    /// <param name="to">The node to reach.</param>
    /// <param name="weights">
    /// What entering each node costs, as a multiple of the link's length -- one or more; empty for one everywhere.
    /// </param>
    /// <param name="path">Receives the nodes, by index.</param>
    /// <param name="cost">The way's cost, in world units; -1 for none.</param>
    /// <returns>How many nodes the way has; nought when there is none, or it does not fit <paramref name="path"/>.</returns>
    public int Find(int from, int to, ReadOnlySpan<float> weights, Span<int> path, out double cost)
    {
        cost = -1.0;
        int n = _graph.Count;
        if ((uint)from >= (uint)n || (uint)to >= (uint)n)
        {
            return 0;
        }

        if (++_search == int.MaxValue)
        {
            Array.Clear(_seen);
            Array.Clear(_closed);
            _search = 1;
        }

        Expanded = 0;
        _heapCount = 0;
        Vector3d goal = _graph.Position(to);
        Open(from, -1, 0.0, Vector3d.Distance(_graph.Position(from), goal));
        while (_heapCount > 0)
        {
            int at = Pop();
            if (at == to)
            {
                cost = _cost[at];
                return Unwind(to, path);
            }

            _closed[at] = _search;
            Expanded++;
            Vector3d here = _graph.Position(at);
            foreach (int next in _graph.Neighbours(at))
            {
                if (_closed[next] == _search)
                {
                    continue;
                }

                Vector3d there = _graph.Position(next);
                double weight = weights.IsEmpty ? 1.0 : Math.Max(1.0, weights[next]);
                double through = _cost[at] + (Math.Max(Vector3d.Distance(here, there), ShortestLink) * weight);
                if (_seen[next] != _search || through < _cost[next])
                {
                    Open(next, at, through, through + Vector3d.Distance(there, goal));
                }
            }
        }

        return 0;
    }

    /// <summary>
    /// Finds the nearest node, by the way there, standing farther than a distance across the ground from a point: the first place
    /// a walk outward from <paramref name="from"/> reaches that is clear of it. Its way is given, <paramref name="from"/> first.
    /// </summary>
    /// <param name="from">The node to start from, by index in the graph.</param>
    /// <param name="point">The point to get clear of, in world units.</param>
    /// <param name="distance">How far across the ground from it is clear, in world units.</param>
    /// <param name="path">Receives the way's nodes, by index.</param>
    /// <returns>How many nodes the way has; nought when no node within reach is clear, or the way does not fit <paramref name="path"/>.</returns>
    public int NearestBeyond(int from, Vector3d point, double distance, Span<int> path) =>
        WalkOut(from, point, distance, path);

    // Reuse the same Dijkstra walk and scratch space for a whole set of candidates.
    // The span is valid until the next search on this graph.
    internal ReadOnlySpan<double> DistancesFrom(int from, double limit = double.PositiveInfinity)
    {
        Array.Fill(_cost, double.PositiveInfinity);
        WalkOut(from, default, double.PositiveInfinity, [], limit);
        return _cost;
    }

    private int WalkOut(int from, Vector3d point, double distance, Span<int> path, double limit = double.PositiveInfinity)
    {
        int n = _graph.Count;
        if ((uint)from >= (uint)n)
        {
            return 0;
        }

        if (++_search == int.MaxValue)
        {
            Array.Clear(_seen);
            Array.Clear(_closed);
            _search = 1;
        }

        Expanded = 0;
        _heapCount = 0;
        double clear = distance * distance;
        Open(from, -1, 0.0, 0.0);
        while (_heapCount > 0)
        {
            int at = Pop();
            Vector3d here = _graph.Position(at);
            double dx = here.X - point.X, dy = here.Y - point.Y;
            if ((dx * dx) + (dy * dy) > clear)
            {
                return Unwind(at, path);
            }

            _closed[at] = _search;
            Expanded++;
            foreach (int next in _graph.Neighbours(at))
            {
                if (_closed[next] == _search)
                {
                    continue;
                }

                double through = _cost[at] + Math.Max(Vector3d.Distance(here, _graph.Position(next)), ShortestLink);
                if (through <= limit && (_seen[next] != _search || through < _cost[next]))
                {
                    Open(next, at, through, through);
                }
            }
        }

        return 0;
    }

    // Lays the way down from its end, then turns it round to run from its start; nought if it is longer than the room for it.
    private int Unwind(int to, Span<int> path)
    {
        int count = 0;
        for (int at = to; at >= 0; at = _from[at])
        {
            if (count == path.Length)
            {
                return 0;
            }

            path[count++] = at;
        }

        path[..count].Reverse();
        return count;
    }

    // Opens a node, or lowers its cost if it is open already.
    private void Open(int node, int from, double cost, double key)
    {
        _cost[node] = cost;
        _from[node] = from;
        if (_seen[node] != _search)
        {
            _seen[node] = _search;
            _heap[_heapCount] = node;
            _heapKey[_heapCount] = key;
            _heapAt[node] = _heapCount;
            _heapCount++;
        }
        else
        {
            _heapKey[_heapAt[node]] = key;
        }

        Rise(_heapAt[node]);
    }

    private int Pop()
    {
        int top = _heap[0];
        _heapCount--;
        if (_heapCount > 0)
        {
            Place(0, _heap[_heapCount], _heapKey[_heapCount]);
            Sink(0);
        }

        return top;
    }

    private void Rise(int i)
    {
        int node = _heap[i];
        double key = _heapKey[i];
        while (i > 0)
        {
            int parent = (i - 1) / 2;
            if (!Before(key, node, _heapKey[parent], _heap[parent]))
            {
                break;
            }

            Place(i, _heap[parent], _heapKey[parent]);
            i = parent;
        }

        Place(i, node, key);
    }

    private void Sink(int i)
    {
        int node = _heap[i];
        double key = _heapKey[i];
        while (true)
        {
            int child = (2 * i) + 1;
            if (child >= _heapCount)
            {
                break;
            }

            if (child + 1 < _heapCount && Before(_heapKey[child + 1], _heap[child + 1], _heapKey[child], _heap[child]))
            {
                child++;
            }

            if (!Before(_heapKey[child], _heap[child], key, node))
            {
                break;
            }

            Place(i, _heap[child], _heapKey[child]);
            i = child;
        }

        Place(i, node, key);
    }

    // Ties broken by node, so a search is the same every run.
    private static bool Before(double key, int node, double otherKey, int other) => key < otherKey || (key == otherKey && node < other);

    private void Place(int i, int node, double key)
    {
        _heap[i] = node;
        _heapKey[i] = key;
        _heapAt[node] = i;
    }
}
