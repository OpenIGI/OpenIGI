using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Ai;
using OpenIGI.Game.Ai.Stealth;
using Xunit;

namespace OpenIGI.Game.Tests.Stealth;

/// <summary>The A* the modern mind routes by: as short as the level's own route table, kept out of sight where asked, and free.</summary>
public sealed class GraphPathSearchTests
{
    private const double Metre = StealthTuning.Metre;

    /// <summary>Unweighed, every way it finds costs what the route table says the shortest way costs.</summary>
    [Fact]
    public void Unweighed_it_finds_what_the_route_table_finds()
    {
        (List<GraphNode> nodes, List<GraphLink> links) = Scattered(60, seed: 11);
        SearchGraph graph = new(nodes, links);
        GraphPathSearch search = new(graph);
        GraphRouteTable table = GraphRouteTable.FromLinks(nodes.Count, nodes, links);
        Span<int> path = stackalloc int[graph.Count];
        int reachable = 0;
        for (int a = 0; a < graph.Count; a++)
        {
            for (int b = 0; b < graph.Count; b++)
            {
                if (a == b)
                {
                    continue;
                }

                bool routed = table.TryGetStep(graph.IdOf(a), graph.IdOf(b), out _, out float tableCost);
                int count = search.Find(a, b, [], path, out double cost);
                Assert.Equal(routed, count > 0);
                if (!routed)
                {
                    continue;
                }

                reachable++;
                Assert.Equal(tableCost, cost, tableCost * 1e-5);
                Assert.Equal(a, path[0]);
                Assert.Equal(b, path[count - 1]);
                for (int i = 1; i < count; i++)
                {
                    Assert.Contains(path[i], graph.Neighbours(path[i - 1]).ToArray());
                }
            }
        }

        Assert.True(reachable > 1000, $"only {reachable} pairs connected");
    }

    /// <summary>A row of nodes weighed four times over is walked round, the long way, where a way round exists.</summary>
    [Fact]
    public void A_way_weighed_heavy_is_walked_round()
    {
        // A grid five by nine: from the middle of the west side to the middle of the east, straight along row 2 unless weighed.
        List<GraphNode> nodes = [];
        List<GraphLink> links = [];
        for (int x = 0; x < 9; x++)
        {
            for (int y = 0; y < 5; y++)
            {
                nodes.Add(new GraphNode((x * 5) + y, new Vector3d(x * 4 * Metre, y * 4 * Metre, 0.0), 0f, 1f, -1, string.Empty, GraphNodeCriteria.None));
                if (y < 4)
                {
                    links.Add(new GraphLink((x * 5) + y, (x * 5) + y + 1, 0));
                }

                if (x < 8)
                {
                    links.Add(new GraphLink((x * 5) + y, ((x + 1) * 5) + y, 0));
                }
            }
        }

        SearchGraph graph = new(nodes, links);
        GraphPathSearch search = new(graph);
        int from = graph.IndexOf(2), to = graph.IndexOf((8 * 5) + 2);
        Span<int> path = stackalloc int[64];
        int straight = search.Find(from, to, [], path, out double shortest);
        Assert.Equal(9, straight);
        Assert.Equal(32 * Metre, shortest, 1e-6);

        float[] weights = new float[graph.Count];
        Array.Fill(weights, 1f);
        for (int x = 1; x < 8; x++)
        {
            for (int y = 1; y <= 3; y++)
            {
                weights[graph.IndexOf((x * 5) + y)] = 4f;
            }
        }

        int round = search.Find(from, to, weights, path, out double cost);
        Assert.True(round > 9);
        for (int i = 1; i < round - 1; i++)
        {
            int id = graph.IdOf(path[i]);
            Assert.True(id % 5 is 0 or 4 || id / 5 is 0 or 8, $"walked through the open at node {id}");
        }

        Assert.True(cost < 32 * Metre * 4);
    }

    /// <summary>A search allocates nothing, however many are run; and one with no way, or no room for the way, finds none.</summary>
    [Fact]
    public void A_search_allocates_nothing_and_says_when_there_is_no_way()
    {
        (List<GraphNode> nodes, List<GraphLink> links) = Scattered(200, seed: 5);
        nodes.Add(new GraphNode(999, new Vector3d(9999 * Metre, 0.0, 0.0), 0f, 1f, -1, string.Empty, GraphNodeCriteria.None));
        SearchGraph graph = new(nodes, links);
        GraphPathSearch search = new(graph);
        Span<int> path = stackalloc int[graph.Count];
        // Warmed up on the very searches measured: the runtime's tiered compiler may allocate on this thread the first few
        // hundred times a method runs, which is the compiler's, not the search's.
        for (int i = 0; i < 500; i++)
        {
            search.Find(i % 200, (i * 7) % 200, [], path, out _);
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 500; i++)
        {
            search.Find(i % 200, (i * 7) % 200, [], path, out _);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Equal(0, search.Find(0, graph.IndexOf(999), [], path, out double none));
        Assert.Equal(-1.0, none);
        Assert.Equal(0, search.Find(0, 150, [], path[..1], out _));
    }

    /// <summary>
    /// The nearest place clear of a point is the nearest by the way there, not across the ground: a node just past the radius but
    /// only reached the long way round loses to one farther off down an open way. With nothing clear in reach, there is none.
    /// </summary>
    [Fact]
    public void The_nearest_place_clear_of_a_point_is_the_nearest_by_the_way_there()
    {
        // From the start: north to (0, 5) and (0, 9); east, (7.5, 0) is reached only round by (7.5, 9).
        List<GraphNode> nodes =
        [
            Node(0, 0.0, 0.0),
            Node(1, 7.5, 0.0),
            Node(2, 0.0, 5.0),
            Node(3, 0.0, 9.0),
            Node(4, 7.5, 9.0),
        ];
        List<GraphLink> links = [new(0, 2, 0), new(2, 3, 0), new(3, 4, 0), new(4, 1, 0)];
        GraphPathSearch search = new(new SearchGraph(nodes, links));
        Span<int> path = stackalloc int[8];

        int count = search.NearestBeyond(0, new Vector3d(0.0, 0.0, 0.0), 7.0 * Metre, path);

        Assert.Equal([0, 2, 3], path[..count].ToArray());
        Assert.Equal(0, search.NearestBeyond(0, new Vector3d(0.0, 0.0, 0.0), 30.0 * Metre, path));
        Assert.Equal(0, search.NearestBeyond(9, new Vector3d(0.0, 0.0, 0.0), 7.0 * Metre, path));

        // Standing clear already, he is where he should be.
        Assert.Equal(1, search.NearestBeyond(3, new Vector3d(0.0, 0.0, 0.0), 7.0 * Metre, path));
        Assert.Equal(3, path[0]);
    }

    private static GraphNode Node(int id, double x, double y) =>
        new(id, new Vector3d(x * Metre, y * Metre, 0.0), 0f, 1f, -1, string.Empty, GraphNodeCriteria.None);

    // Nodes strewn over a field, each linked to its few nearest: a graph a level might have.
    private static (List<GraphNode> Nodes, List<GraphLink> Links) Scattered(int count, int seed)
    {
#pragma warning disable CA5394 // A test's own fixed layout, not security.
        Random random = new(seed);
        List<GraphNode> nodes = [];
        for (int i = 0; i < count; i++)
        {
            nodes.Add(new GraphNode(i, new Vector3d(random.NextDouble() * 80 * Metre, random.NextDouble() * 80 * Metre, random.NextDouble() * 3 * Metre), 0f, 1f, -1, string.Empty, GraphNodeCriteria.None));
        }
#pragma warning restore CA5394

        List<GraphLink> links = [];
        for (int i = 0; i < count; i++)
        {
            foreach (GraphNode near in nodes.Where(n => n.Id != i).OrderBy(n => Vector3d.Distance(n.Position, nodes[i].Position)).Take(3))
            {
                if (near.Id > i || !links.Any(l => l.NodeA == near.Id && l.NodeB == i))
                {
                    links.Add(new GraphLink(i, near.Id, 0));
                }
            }
        }

        return (nodes, links);
    }
}
