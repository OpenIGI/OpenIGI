using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Ai;
using OpenIGI.Game.Ai.Stealth;
using Xunit;

namespace OpenIGI.Game.Tests.Stealth;

/// <summary>
/// The modern mind's search: the belief of where a lost intruder is (<see cref="OccupancyMap"/>), what a searcher sees of a graph
/// (<see cref="NodeVisibilityCache"/>), and guards searching three rooms for a player hiding in one.
/// </summary>
public sealed class SearchTests
{
    private const double Metre = StealthTuning.Metre;
    private const int Player = -1;
    private static readonly StealthTuning Tuning = new();

    /// <summary>The belief is laid about the point, nearest most, and all of it there is to begin with.</summary>
    [Fact]
    public void ASeedLaysTheWholeBeliefAboutThePoint()
    {
        Rooms rooms = new();
        OccupancyMap map = new(rooms.Graph, Player);
        map.Seed(At(10, 20), 6 * Metre, tick: 0, Tuning.ExhaustedBelief);

        Assert.Equal(1f, map.Remaining, 4);
        int at = rooms.Graph.Nearest(At(10, 20));
        for (int i = 0; i < rooms.Graph.Count; i++)
        {
            Assert.True(map[i] <= map[at]);
            if (SearchGraph.Spread(rooms.Graph.Position(i), At(10, 20)) > 6 * Metre)
            {
                Assert.Equal(0f, map[i]);
            }
        }

        Assert.False(map.Exhausted);
    }

    /// <summary>Spreading moves belief along the links, never across a wall without one, and never makes or loses any.</summary>
    [Fact]
    public void SpreadingConservesTheBeliefAndFollowsTheLinks()
    {
        Rooms rooms = new();
        OccupancyMap map = new(rooms.Graph, Player);
        map.Seed(At(0, 0), 1 * Metre, tick: 0, Tuning.ExhaustedBelief);
        int corner = rooms.Graph.Nearest(At(0, 0));
        int neighbourInRoom = rooms.Graph.Nearest(At(5, 0));
        int acrossTheWall = rooms.Graph.Nearest(At(15, 0));

        map.Diffuse(Tuning.SearchDiffuseShare);
        Assert.True(map[neighbourInRoom] > 0f);
        Assert.Equal(0f, map[acrossTheWall]);
        Assert.True(map[corner] < 1f);

        for (int step = 0; step < 400; step++)
        {
            map.Diffuse(Tuning.SearchDiffuseShare);
        }

        map.Total(Tuning.ExhaustedBelief);
        Assert.Equal(1f, map.Remaining, 3);
        Assert.True(map[rooms.Graph.Nearest(At(40, 40))] > 0f, "belief never reached the far room through the doors");
    }

    /// <summary>What is cleared is gone from the whole, the chances still add to one, and a map nearly all searched is done.</summary>
    [Fact]
    public void ClearingRenormalisesAndASearchedOutMapIsExhausted()
    {
        Rooms rooms = new();
        OccupancyMap map = new(rooms.Graph, Player);
        map.Seed(At(20, 20), 12 * Metre, tick: 0, Tuning.ExhaustedBelief);
        float taken = map.Clear(rooms.Graph.Nearest(At(20, 20)));
        map.Total(Tuning.ExhaustedBelief);

        Assert.True(taken > 0f);
        Assert.Equal(1f - taken, map.Remaining, 4);
        float chances = 0f;
        for (int i = 0; i < rooms.Graph.Count; i++)
        {
            chances += map.Probability(i);
        }

        Assert.Equal(1f, chances, 4);
        Assert.False(map.Exhausted);

        for (int i = 0; i < rooms.Graph.Count; i++)
        {
            map.Clear(i);
        }

        map.Total(Tuning.ExhaustedBelief);
        Assert.True(map.Exhausted);
        Assert.Equal(-1, map.BestGoal(At(0, 0), Tuning.SearchGoalHalfCost, [], Tuning.SearchClaimRadius, Tuning.SearchLeastGoalShare));
    }

    /// <summary>The best goal weighs belief against the walk, and keeps clear of where another searcher is going.</summary>
    [Fact]
    public void TheBestGoalIsLikelyNearAndUnclaimed()
    {
        Rooms rooms = new();
        OccupancyMap map = new(rooms.Graph, Player);
        map.Seed(At(20, 20), 12 * Metre, tick: 0, Tuning.ExhaustedBelief);

        int best = map.BestGoal(At(20, 0), Tuning.SearchGoalHalfCost, [], Tuning.SearchClaimRadius, Tuning.SearchLeastGoalShare);
        Assert.Equal(rooms.Graph.Nearest(At(20, 20)), best);

        Vector3d[] claimed = [At(20, 20)];
        int other = map.BestGoal(At(20, 0), Tuning.SearchGoalHalfCost, claimed, Tuning.SearchClaimRadius, Tuning.SearchLeastGoalShare);
        Assert.True(other >= 0);
        Assert.True(SearchGraph.Spread(rooms.Graph.Position(other), At(20, 20)) >= Tuning.SearchClaimRadius);
    }

    /// <summary>A node the game keeps out of its nearest-node query (a view point) is no place to search.</summary>
    [Fact]
    public void ViewNodesAreLeftOutOfTheSearch()
    {
        GraphNode floor = new(0, At(0, 0), 0f, 1f, -1, string.Empty, GraphNodeCriteria.None);
        GraphNode view = new(1, At(5, 0), 0f, 1f, -1, "VIEW", GraphNodeCriteria.View);
        GraphNode other = new(2, At(10, 0), 0f, 1f, -1, string.Empty, GraphNodeCriteria.None);
        SearchGraph graph = new([floor, view, other], [new GraphLink(0, 1, 0), new GraphLink(0, 2, 0)]);

        Assert.Equal(2, graph.Count);
        Assert.Equal(-1, graph.IndexOf(1));
        Assert.Equal(1, graph.Neighbours(graph.IndexOf(0)).Length);
        Assert.Equal(graph.IndexOf(0), graph.Nearest(At(4, 0)));
    }

    /// <summary>Each pair is cast once and kept; with no rays left a pair not yet known waits.</summary>
    [Fact]
    public void SightLinesAreCastOnceWithinTheBudget()
    {
        Rooms rooms = new();
        NodeVisibilityCache sight = new(rooms.Graph);
        Walker watcher = new(rooms, At(0, 0), id: 1);
        int a = rooms.Graph.Nearest(At(0, 0)), b = rooms.Graph.Nearest(At(5, 5)), c = rooms.Graph.Nearest(At(20, 0));

        int budget = 1;
        Assert.True(sight.Sees(a, b, Tuning.SearchEyeHeight, Tuning.SearchTargetHeight, watcher, ref budget));
        Assert.Null(sight.Sees(a, c, Tuning.SearchEyeHeight, Tuning.SearchTargetHeight, watcher, ref budget));

        budget = 5;
        Assert.False(sight.Sees(a, c, Tuning.SearchEyeHeight, Tuning.SearchTargetHeight, watcher, ref budget));
        Assert.True(sight.Sees(a, b, Tuning.SearchEyeHeight, Tuning.SearchTargetHeight, watcher, ref budget));
        Assert.Equal(2, sight.RaysCast);
        Assert.Equal(4, budget);
    }

    /// <summary>
    /// Lost at the door of the west room, the player slips into the middle room and crouches in its far corner, out of sight of the
    /// door. The searcher runs to where he was last seen, sweeps the likeliest places and finds him.
    /// </summary>
    [Fact]
    public void ASearcherFindsAPlayerHidingInTheNextRoom()
    {
        Rooms rooms = new();
        Vector3d hiding = At(25, 40);
        StealthDirector director = new(Tuning);
        Walker walker = new(rooms, At(0, 0), id: 7);
        GuardMind mind = director.Enlist(walker);

        (int found, string trace) = Search(director, [(walker, mind)], hiding, At(10, 20));

        Assert.True(found >= 0, $"never found him: {trace}");
        Assert.Equal(StealthTier.Combat, mind.Tier);
        Assert.Equal("spotted while searching", mind.Reason);
    }

    /// <summary>With nobody to find, the search looks the rooms over and stands down before its time is up.</summary>
    [Fact]
    public void ASearchWithNobodyToFindStandsDownWhenSearchedOut()
    {
        Rooms rooms = new();
        StealthDirector director = new(Tuning);
        Walker walker = new(rooms, At(0, 0), id: 7);
        GuardMind mind = director.Enlist(walker);

        (int found, string trace) = Search(director, [(walker, mind)], hiding: null, At(10, 20));

        Assert.Equal(-1, found);
        Assert.Equal(StealthTier.Unaware, mind.Tier);
        Assert.True(mind.Reason is "searched everywhere" or "nowhere left to look", mind.Reason);
        Assert.True(walker.StoodDownTick < Tuning.SearchTicks, trace);
    }

    /// <summary>Two searchers split the rooms: never both going to the same place.</summary>
    [Fact]
    public void TwoSearchersGoToDifferentPlaces()
    {
        Rooms rooms = new();
        StealthDirector director = new(Tuning);
        Walker first = new(rooms, At(0, 0), id: 7);
        Walker second = new(rooms, At(0, 40), id: 8);
        GuardMind one = director.Enlist(first);
        GuardMind two = director.Enlist(second);

        int bothSearching = 0;
        Search(director, [(first, one), (second, two)], hiding: null, At(10, 20), each: () =>
        {
            if (one.HasSearchGoal && two.HasSearchGoal)
            {
                bothSearching++;
                Assert.True(SearchGraph.Spread(one.SearchGoal, two.SearchGoal) >= Tuning.SearchClaimRadius);
            }
        });

        Assert.True(bothSearching > 0, "the two never searched at once");
    }

    // Starts the searchers off from a shot heard at a point and runs them until one sees the hiding player or every one stands down.
    private static (int Found, string Trace) Search(
        StealthDirector director,
        (Walker Walker, GuardMind Mind)[] guards,
        Vector3d? hiding,
        Vector3d heard,
        Action? each = null)
    {
        System.Text.StringBuilder trace = new();
        const int Start = 1;
        director.BeginTick(Start);
        foreach ((Walker _, GuardMind mind) in guards)
        {
            mind.Hear(new StealthStimulus(StealthStimulusKind.Gunshot, heard, Player), Start);
        }

        for (int tick = Start + 1; tick < Start + Tuning.AlarmSearchTicks + 60; tick++)
        {
            director.BeginTick(tick);
            bool anySearching = false;
            foreach ((Walker walker, GuardMind mind) in guards)
            {
                walker.Step();
                if (hiding is { } player && mind.Tier != StealthTier.Unaware && walker.Sees(player))
                {
                    double distance = Vector3d.Distance(walker.Feet, player);
                    mind.Observe(new StealthSighting(Player, player, distance, SightZone.Primary, 40 * Metre, 0.6f, Alive: true), tick);
                }

                StealthTier before = mind.Tier;
                StealthStep step = mind.Step;
                mind.Think(tick);
                if (mind.Step != step || mind.Tier != before)
                {
                    trace.Append(System.Globalization.CultureInfo.InvariantCulture, $"[{tick} #{walker.Id} {mind.Tier}/{mind.Step} at {walker.Feet.X / Metre:F0},{walker.Feet.Y / Metre:F0} {mind.Reason}] ");
                }

                if (mind.Tier == StealthTier.Combat)
                {
                    return (walker.Id, trace.ToString());
                }

                if (before != StealthTier.Unaware && mind.Tier == StealthTier.Unaware)
                {
                    walker.StoodDownTick = tick;
                }

                anySearching |= mind.Tier != StealthTier.Unaware;
            }

            each?.Invoke();
            if (!anySearching)
            {
                return (-1, trace.ToString());
            }
        }

        return (-1, trace.ToString());
    }

    private static Vector3d At(double x, double y) => new(x * Metre, y * Metre, 0.0);

    // Three rooms side by side, west to east, each 10 by 40 metres of nodes five metres apart; walls between them with one door each
    // halfway along, the only links across.
    private sealed class Rooms
    {
        private const double WestWall = 12.5 * Metre;
        private const double EastWall = 27.5 * Metre;
        private const double DoorLow = 17.5 * Metre;
        private const double DoorHigh = 22.5 * Metre;

        public Rooms()
        {
            List<GraphNode> nodes = [];
            List<GraphLink> links = [];
            for (int x = 0; x <= 8; x++)
            {
                for (int y = 0; y <= 8; y++)
                {
                    nodes.Add(new GraphNode(Id(x, y), At(x * 5, y * 5), 0f, 1f, -1, string.Empty, GraphNodeCriteria.None));
                    if (y < 8)
                    {
                        links.Add(new GraphLink(Id(x, y), Id(x, y + 1), 0));
                    }

                    if (x < 8 && (x is not (2 or 5) || y == 4))
                    {
                        links.Add(new GraphLink(Id(x, y), Id(x + 1, y), 0));
                    }
                }
            }

            Graph = new SearchGraph(nodes, links);
        }

        public SearchGraph Graph { get; }

        // Whether a line crosses either wall outside its door.
        public static bool Clear(Vector3d a, Vector3d b)
        {
            foreach (double wall in new[] { WestWall, EastWall })
            {
                if ((a.X - wall) * (b.X - wall) < 0.0)
                {
                    double y = a.Y + ((b.Y - a.Y) * (wall - a.X) / (b.X - a.X));
                    if (y < DoorLow || y > DoorHigh)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private static int Id(int x, int y) => (x * 9) + y;
    }

    // A guard who walks straight to where he is sent, at a walk or a run, through the doors when he must.
    private sealed class Walker(Rooms rooms, Vector3d start, int id) : IStealthAgent
    {
        private const double WalkPerTick = 1.5 * Metre / StealthTuning.TicksPerSecond;
        private const double RunPerTick = 4.0 * Metre / StealthTuning.TicksPerSecond;
        private readonly List<Vector3d> _route = [];
        private bool _running;
        private int _random = id * 97;

        public int Id => id;

        public Vector3d Feet { get; private set; } = start;

        public Vector3d Forward { get; private set; } = new(0.0, 1.0, 0.0);

        public int StoodDownTick { get; set; } = int.MaxValue;

        public bool Alive => true;

        public SearchGraph? SearchGraph => rooms.Graph;

        public bool CanBeTakenOver => true;

        public bool Fighting { get; private set; }

        public bool Arrived => _route.Count == 0;

        public bool CanSee(Vector3d eye, Vector3d target) => Rooms.Clear(eye, target);

        // Whether he sees a point: in reach, before him, nothing in the way.
        public bool Sees(Vector3d point)
        {
            double dx = point.X - Feet.X, dy = point.Y - Feet.Y;
            double distance = Math.Sqrt((dx * dx) + (dy * dy));
            return distance < 25 * Metre
                && (distance < Metre || ((dx * Forward.X) + (dy * Forward.Y)) / distance > 0.5)
                && Rooms.Clear(Feet, point);
        }

        private void Face(Vector3d point)
        {
            double dx = point.X - Feet.X, dy = point.Y - Feet.Y;
            double length = Math.Sqrt((dx * dx) + (dy * dy));
            if (length > 0.0)
            {
                Forward = new Vector3d(dx / length, dy / length, 0.0);
            }
        }

        public void TakeOver() => Fighting = false;

        public void HandBack()
        {
            Fighting = false;
            _route.Clear();
        }

        public void MoveTo(Vector3d point, bool run)
        {
            _route.Clear();
            _running = run;

            // Through the door of every wall between here and there.
            double[] doors = [12.5 * Metre, 27.5 * Metre];
            foreach (double wall in point.X > Feet.X ? doors : doors.Reverse())
            {
                if ((Feet.X - wall) * (point.X - wall) < 0.0)
                {
                    _route.Add(new Vector3d(wall + (point.X > Feet.X ? -2.5 : 2.5) * Metre, 20 * Metre, 0.0));
                    _route.Add(new Vector3d(wall + (point.X > Feet.X ? 2.5 : -2.5) * Metre, 20 * Metre, 0.0));
                }
            }

            _route.Add(point);
        }

        public void LookAt(Vector3d point, float seconds) => Face(point);

        public void Engage(int humanId) => Fighting = true;

        public int NextRandom(int bound)
        {
            _random = (_random * 1103515245) + 12345;
            return ((_random >> 8) & 0x7FFF) % bound;
        }

        public void Step()
        {
            if (_route.Count == 0)
            {
                return;
            }

            Vector3d to = _route[0];
            Face(to);
            double dx = to.X - Feet.X, dy = to.Y - Feet.Y;
            double left = Math.Sqrt((dx * dx) + (dy * dy));
            double step = _running ? RunPerTick : WalkPerTick;
            if (left <= step)
            {
                Feet = to;
                _route.RemoveAt(0);
                return;
            }

            Feet = new Vector3d(Feet.X + (dx / left * step), Feet.Y + (dy / left * step), 0.0);
        }
    }
}
