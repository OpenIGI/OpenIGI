using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Ai;
using OpenIGI.Game.Ai.Stealth;
using Xunit;

namespace OpenIGI.Game.Tests.Stealth;

/// <summary>
/// A friend who is down: the body a guard sees, which he runs to and gets down by before the base hears of it; the friend who stood
/// by him and went quiet, whom he goes to look for; and how a guard who went to look and found nothing stops short and gives it up.
/// </summary>
public sealed class BodyCheckTests
{
    private const double Metre = StealthTuning.Metre;
    private const int Player = -1;
    private static readonly StealthTuning Tuning = new();

    /// <summary>
    /// He runs to a body he sees, stops short of it, turns to it and is down by it three seconds; he gets up, and only then is the
    /// base on alert, and he searches about it for thirty seconds.
    /// </summary>
    [Fact]
    public void HeRunsToABodyGetsDownByItAndOnlyThenTheBaseHearsAndHeSearchesHalfAMinute()
    {
        StealthDirector director = new(Tuning);
        Post dead = new(1, At(0, 10));
        Post guard = new(2, At(0, 0)) { Graph = Line() };
        director.Enlist(dead);
        GuardMind finder = director.Enlist(guard);
        int tick = Run(director, 1, 5);
        dead.Alive = false;
        tick = Run(director, tick, tick + 2);

        Assert.True(finder.FoundBody(1, dead.Feet, tick));
        Assert.Equal((StealthTier.Searching, StealthStep.Approach), (finder.Tier, finder.Step));
        tick = Run(director, tick, tick + Tuning.ReactionRootTicks + 3);
        Assert.Equal((dead.Feet, true), guard.Moves[^1]);
        Assert.Equal(0, guard.Kneels);

        // A metre off he runs on; half a metre off he stops and gets down.
        guard.Feet = At(0, 9);
        tick = Run(director, tick, tick + 3);
        Assert.Equal(StealthStep.Approach, finder.Step);
        guard.Feet = At(0, 9.5);
        tick = Run(director, tick, tick + 2);
        int down = tick;
        Assert.Equal(StealthStep.CheckBody, finder.Step);
        Assert.Equal(1, guard.Halts);
        Assert.Equal(dead.Feet, guard.LookedAt);

        tick = Run(director, tick, down + Tuning.BodyCheckTicks - 5);
        Assert.Equal(StealthStep.CheckBody, finder.Step);
        Assert.Equal(BaseAlert.Calm, director.Alert);
        Assert.InRange(guard.Kneels, Tuning.BodyCheckTicks - 10, Tuning.BodyCheckTicks);
        Assert.True(finder.Look.Nod < -0.1f, $"his head is not down to it: {finder.Look.Nod}");

        // His time by it over, he gets up; the base hears only once he is on his feet.
        guard.Down = true;
        tick = Run(director, tick, down + Tuning.BodyCheckTicks + 20);
        Assert.Equal(StealthStep.CheckBody, finder.Step);
        Assert.Equal(BaseAlert.Calm, director.Alert);
        Assert.InRange(guard.Kneels, Tuning.BodyCheckTicks - 3, Tuning.BodyCheckTicks);
        guard.Down = false;
        tick = Run(director, tick, tick + 2);
        int told = tick;
        int knelt = guard.Kneels;
        Assert.Equal(BaseAlert.Alert, director.Alert);
        Assert.Equal(-1, finder.Checking);
        Assert.Equal(StealthTier.Searching, finder.Tier);
        Assert.NotEqual(StealthStep.CheckBody, finder.Step);

        tick = Run(director, tick, told + Tuning.BodySearchTicks - 60);
        Assert.Equal(StealthTier.Searching, finder.Tier);
        Assert.Equal(knelt, guard.Kneels);
        Run(director, tick, told + Tuning.BodySearchTicks + 5);
        Assert.Equal(StealthTier.Unaware, finder.Tier);
    }

    /// <summary>A body gone from where he saw it by the time he gets there he does not get down for, and the base hears of it all the same.</summary>
    [Fact]
    public void ABodyGoneWhenHeGetsThereIsToldOfWithoutGettingDown()
    {
        StealthDirector director = new(Tuning);
        Post dead = new(1, At(0, 10));
        Post guard = new(2, At(0, 0));
        director.Enlist(dead);
        GuardMind finder = director.Enlist(guard);
        int tick = Run(director, 1, 5);
        dead.Alive = false;
        tick = Run(director, tick, tick + 2);
        Assert.True(finder.FoundBody(1, dead.Feet, tick));
        director.BodyCarried(1, carried: true);
        director.BodyMoved(1, At(30, 30));
        director.BodyHidden(1, hidden: true);

        guard.Feet = At(0, 10);
        Run(director, tick, tick + Tuning.ReactionRootTicks + 5);
        Assert.Equal(0, guard.Kneels);
        Assert.Equal(BaseAlert.Alert, director.Alert);
        Assert.Equal(-1, finder.Checking);
    }

    /// <summary>A body its finder never got to -- he was killed on his way -- is news to the next guard who sees it; in a fight it is told of at once.</summary>
    [Fact]
    public void ABodyItsFinderNeverGotToIsNewsToTheNextAndAFighterTellsOfItAtOnce()
    {
        StealthDirector director = new(Tuning);
        Post dead = new(1, At(0, 10));
        Post first = new(2, At(0, 0));
        Post second = new(3, At(5, 0));
        director.Enlist(dead);
        GuardMind finder = director.Enlist(first);
        GuardMind next = director.Enlist(second);
        int tick = Run(director, 1, 5);
        dead.Alive = false;
        tick = Run(director, tick, tick + 2);
        Assert.True(finder.FoundBody(1, dead.Feet, tick));
        Assert.False(next.FoundBody(1, dead.Feet, tick));

        first.Alive = false;
        tick = Run(director, tick, tick + 2);
        next.Hear(new StealthStimulus(StealthStimulusKind.Damage, At(20, 0), Player), tick);
        Assert.Equal(StealthTier.Combat, next.Tier);
        Assert.True(next.FoundBody(1, dead.Feet, tick));
        Assert.Equal(StealthTier.Combat, next.Tier);
        Assert.Equal(-1, next.Checking);
        Assert.False(next.FoundBody(1, dead.Feet, tick));
        Assert.True((director.Bodies[1].Handling & StealthBodyHandling.Reported) != 0);
    }

    /// <summary>
    /// A guard who has stood by a friend four seconds misses him seven seconds after he goes down: he walks to where the friend was
    /// and stops two metres short. One who stood apart, or only just came by, misses nobody.
    /// </summary>
    [Fact]
    public void AGuardWhoStoodByAFriendMissesHimSevenSecondsOnAndWalksToWhereHeWas()
    {
        StealthDirector director = new(Tuning);
        Post friend = new(1, At(0, 0));
        Post near = new(2, At(5, 0)) { Sees = true };
        Post apart = new(3, At(0, 12));
        Post late = new(4, At(40, 40));
        director.Enlist(friend);
        GuardMind neighbour = director.Enlist(near);
        GuardMind other = director.Enlist(apart);
        GuardMind passer = director.Enlist(late);
        int tick = Run(director, 1, 6 * 30);

        // One comes by two seconds before; then the friend goes down.
        late.Feet = At(-3, 0);
        tick = Run(director, tick, tick + 60);
        friend.Alive = false;
        int fell = tick;
        tick = Run(director, tick, fell + Tuning.NeighbourMissTicks - 3);
        Assert.Equal(StealthTier.Unaware, neighbour.Tier);

        tick = Run(director, tick, fell + Tuning.NeighbourMissTicks + 3);
        Assert.Equal(StealthTier.Suspicious, neighbour.Tier);
        Assert.Equal("his friend has gone quiet", neighbour.Reason);
        Assert.Equal(At(0, 0), neighbour.Focus);
        Assert.Equal(StealthTier.Unaware, other.Tier);
        Assert.Equal(StealthTier.Unaware, passer.Tier);

        // He walks there, and stops two metres short once he sees the place.
        tick = Run(director, tick, tick + 60);
        Assert.Equal((At(0, 0), false), near.Moves[^1]);
        Assert.Equal(0, near.Halts);
        near.Feet = At(1.5, 0);
        Run(director, tick, tick + 3);
        Assert.Equal(1, near.Halts);
        Assert.Equal(StealthStep.LookAround, neighbour.Step);
    }

    /// <summary>A friend the base already knows is down is missed by nobody.</summary>
    [Fact]
    public void AFriendTheBaseKnowsIsDownIsNotGoneToLookFor()
    {
        StealthDirector director = new(Tuning);
        Post friend = new(1, At(0, 0));
        Post near = new(2, At(5, 0));
        director.Enlist(friend);
        GuardMind neighbour = director.Enlist(near);
        int tick = Run(director, 1, 6 * 30);
        friend.Alive = false;
        tick = Run(director, tick, tick + 2);
        Assert.True(director.ReportBody(1, friend.Feet));

        Run(director, tick, tick + Tuning.NeighbourMissTicks + 30);
        Assert.Equal(StealthTier.Unaware, neighbour.Tier);
    }

    /// <summary>
    /// Gone to look into footsteps, he stops a metre short once he sees the place; having looked about and found nothing he shakes
    /// his head, to one side and the other, and only then goes back to what he was about.
    /// </summary>
    [Fact]
    public void HeStopsShortOfFootstepsAndShakesHisHeadBeforeHeGoesBack()
    {
        StealthDirector director = new(Tuning);
        Post guard = new(2, At(0, 0));
        GuardMind mind = director.Enlist(guard);
        int tick = Run(director, 1, 5);
        mind.Hear(new StealthStimulus(StealthStimulusKind.Noise, At(0, 10), Player, What: HeardEvent.Footstep), tick);
        Assert.Equal(StealthTier.Suspicious, mind.Tier);
        tick = Run(director, tick, tick + 90);
        Assert.Equal(StealthStep.Approach, mind.Step);

        // Near it and blind to the place he goes on; seeing it, he stops.
        guard.Feet = At(0, 9.2);
        tick = Run(director, tick, tick + 3);
        Assert.Equal(StealthStep.Approach, mind.Step);
        guard.Sees = true;
        tick = Run(director, tick, tick + 2);
        Assert.Equal(StealthStep.LookAround, mind.Step);
        Assert.Equal(1, guard.Halts);

        // Footsteps are looked about for ten seconds; then the shake, and he is his script's again.
        int looked = tick + (10 * 30);
        tick = Run(director, tick, looked - 5);
        Assert.Equal(StealthTier.Suspicious, mind.Tier);
        float left = 0f, right = 0f;
        int back = -1;
        for (; tick < looked + 90 && back < 0; tick++)
        {
            Run(director, tick, tick + 1);
            if (tick > looked + 1)
            {
                left = Math.Min(left, mind.HeadTurn);
                right = Math.Max(right, mind.HeadTurn);
            }

            back = mind.Tier == StealthTier.Unaware ? tick : back;
        }

        Assert.InRange(back - looked, Tuning.DismissTicks - 2, Tuning.DismissTicks + 4);
        Assert.True(left < -0.15f && right > 0.15f, $"his head went {left:F2} to {right:F2}");
        Assert.Equal("nothing there", mind.Reason);
    }

    private static Vector3d At(double x, double y) => new(x * Metre, y * Metre, 0.0);

    // A row of places to search, twenty metres long.
    private static SearchGraph Line()
    {
        List<GraphNode> nodes = [];
        List<GraphLink> links = [];
        for (int i = 0; i <= 5; i++)
        {
            nodes.Add(new GraphNode(i, At(0, i * 4), 0f, 1f, -1, string.Empty, GraphNodeCriteria.None));
            if (i < 5)
            {
                links.Add(new GraphLink(i, i + 1, 0));
            }
        }

        return new SearchGraph(nodes, links);
    }

    // Ticks the base and every living mind from one tick up to another, and returns the last.
    private static int Run(StealthDirector director, int from, int to)
    {
        int tick = from;
        for (; tick < to; tick++)
        {
            director.BeginTick(tick);
            foreach (GuardMind mind in director.Minds)
            {
                if (mind.Agent.Alive)
                {
                    mind.Think(tick);
                }
            }
        }

        return tick;
    }

    // A guard who stands where he is put and records what he is told to do.
    private sealed class Post(int id, Vector3d feet) : IStealthAgent
    {
        private int _random = id;

        public int Id { get; } = id;

        public Vector3d Feet { get; set; } = feet;

        public bool Alive { get; set; } = true;

        public bool Sees { get; set; }

        public SearchGraph? Graph { get; init; }

        public int Kneels { get; private set; }

        public bool Down { get; set; }

        public bool Kneeling => Down;

        public int Halts { get; private set; }

        public Vector3d LookedAt { get; private set; }

        public List<(Vector3d Point, bool Run)> Moves { get; } = [];

        public Vector3d Forward => new(0.0, 1.0, 0.0);

        public SearchGraph? SearchGraph => Graph;

        public bool CanBeTakenOver => true;

        public bool Fighting { get; private set; }

        public bool Arrived => false;

        public bool CanSee(Vector3d eye, Vector3d target) => Sees;

        public void TakeOver() => Fighting = false;

        public void HandBack() => Fighting = false;

        public void Kneel() => Kneels++;

        public void Halt() => Halts++;

        public void MoveTo(Vector3d point, bool run) => Moves.Add((point, run));

        public void LookAt(Vector3d point, float seconds) => LookedAt = point;

        public void Engage(int humanId) => Fighting = true;

        public int NextRandom(int bound)
        {
            _random = (_random * 31) + 11;
            return (_random & 0x7FFF) % bound;
        }
    }
}
