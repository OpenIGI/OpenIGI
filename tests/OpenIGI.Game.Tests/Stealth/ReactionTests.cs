using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Ai;
using OpenIGI.Game.Ai.Stealth;
using Xunit;

namespace OpenIGI.Game.Tests.Stealth;

/// <summary>
/// How a guard reacts to what comes at him: a live grenade by him -- a moment's start, then a run to the nearest place clear of it
/// until it goes off; a searcher's new shot heard, gone to; a friend's fight joined from a search; and the shot of an enemy he
/// cannot see telling the base where that enemy is.
/// </summary>
public sealed class ReactionTests
{
    private const double Metre = StealthTuning.Metre;
    private const int Player = -1;

    /// <summary>
    /// A grenade come down two metres from an unaware guard: he searches -- someone threw it -- but first stands half a second
    /// looking at it, then runs to the nearest place, by the way there, clear of its seven metres, and stays clear till it goes off.
    /// </summary>
    [Fact]
    public void A_guard_by_a_live_grenade_starts_then_runs_to_the_nearest_place_clear_of_it()
    {
        StealthDirector director = new(new StealthTuning());
        (GuardMind mind, Guard guard) = Enlist(director, 1, At(0, 0), Field(5, 5.0));
        int tick = Run(director, 1, 5);

        mind.Hear(new StealthStimulus(StealthStimulusKind.Grenade, At(2, 0), Player), tick);

        Assert.Equal(StealthTier.Searching, mind.Tier);
        Assert.True(mind.Escaping);
        Assert.Equal(BaseAlert.Alert, director.Alert);

        tick = Run(director, tick, tick + director.Tuning.GrenadeHoldTicks - 1);
        Assert.Equal(At(2, 0), guard.LookedAt);
        Assert.Equal(0, guard.Moves);

        tick = Run(director, tick, tick + 2);
        Assert.Equal(1, guard.Moves);
        Assert.True(guard.Ran);

        // (0, 10) and (10, 0) are the nearest clear, each ten metres' walk; the lower node breaks the tie.
        Assert.Equal(At(0, 10), guard.MovedTo);
        Assert.True(SearchGraph.Spread(guard.MovedTo, At(2, 0)) > director.Tuning.GrenadeBlastRadius);
        Assert.Equal("getting clear of a grenade", mind.Reason);

        // Clear of it he waits: no search walk while it is live.
        tick = Run(director, tick, tick + 30);
        Assert.Equal(1, guard.Moves);

        mind.Hear(new StealthStimulus(StealthStimulusKind.Explosion, At(2, 0), Player), tick);
        Assert.False(mind.Escaping);
        Run(director, tick, tick + 2);
        Assert.Equal(2, guard.Moves);
        Assert.Equal(At(2, 0), guard.MovedTo);
    }

    /// <summary>A guard who hears a grenade come down beyond its blast does not run from it: someone threw it, and he searches.</summary>
    [Fact]
    public void A_guard_clear_of_a_grenade_searches_without_running_from_it()
    {
        StealthDirector director = new(new StealthTuning());
        (GuardMind mind, _) = Enlist(director, 1, At(20, 20), Field(5, 5.0));
        int tick = Run(director, 1, 5);

        mind.Hear(new StealthStimulus(StealthStimulusKind.Grenade, At(0, 0), Player), tick);

        Assert.Equal(StealthTier.Searching, mind.Tier);
        Assert.False(mind.Escaping);
    }

    /// <summary>A grenade he never hears go off is given up once its fuse could have lasted no longer.</summary>
    [Fact]
    public void A_grenade_never_heard_going_off_is_given_up_after_its_fuse()
    {
        StealthDirector director = new(new StealthTuning());
        (GuardMind mind, _) = Enlist(director, 1, At(0, 0), Field(5, 5.0));
        int tick = Run(director, 1, 5);
        mind.Hear(new StealthStimulus(StealthStimulusKind.Grenade, At(2, 0), Player), tick);

        tick = Run(director, tick, tick + director.Tuning.GrenadeFuseTicks);
        Assert.True(mind.Escaping);
        Run(director, tick, tick + 2);
        Assert.False(mind.Escaping);
    }

    /// <summary>
    /// A grenade that bounces on after he has started to run is run from where it lies now; and with no graph to find a place on,
    /// he runs straight away from it, past its blast.
    /// </summary>
    [Fact]
    public void A_guard_without_a_graph_runs_straight_away_from_where_the_grenade_lies_now()
    {
        StealthDirector director = new(new StealthTuning());
        (GuardMind mind, Guard guard) = Enlist(director, 1, At(0, 0), graph: null);
        int tick = Run(director, 1, 5);
        mind.Hear(new StealthStimulus(StealthStimulusKind.Grenade, At(0, 3), Player), tick);
        tick = Run(director, tick, tick + director.Tuning.GrenadeHoldTicks + 1);
        Assert.True(guard.MovedTo.Y < 0.0);

        mind.Hear(new StealthStimulus(StealthStimulusKind.Grenade, At(3, 0), Player), tick);
        Run(director, tick, tick + 2);

        Assert.True(guard.MovedTo.X < 0.0);
        Assert.True(SearchGraph.Spread(guard.MovedTo, At(3, 0)) > director.Tuning.GrenadeBlastRadius);
    }

    /// <summary>A guard fighting runs clear of a grenade along a way his fight runs, and is walking there for the squad to see.</summary>
    [Fact]
    public void A_guard_fighting_runs_clear_of_a_grenade_along_the_way_his_fight_runs()
    {
        StealthDirector director = new(new StealthTuning());
        (GuardMind mind, Guard guard) = Enlist(director, 1, At(0, 0), Field(5, 5.0));
        int tick = Run(director, 1, 5);
        mind.Hear(new StealthStimulus(StealthStimulusKind.Damage, At(20, 20), Player), tick);
        Assert.Equal(StealthTier.Combat, mind.Tier);

        mind.Hear(new StealthStimulus(StealthStimulusKind.Grenade, At(2, 0), Player), tick);
        Run(director, tick, tick + director.Tuning.GrenadeHoldTicks + 1);

        Assert.Equal(StealthTier.Combat, mind.Tier);
        Assert.NotEmpty(guard.Path);
        Assert.Equal(0, guard.Moves);
        Assert.True(mind.HasMoveGoal);
        Assert.Equal(At(0, 10), mind.MoveGoal);
    }

    /// <summary>A searcher who hears a new shot elsewhere goes to it, and the base learns of it.</summary>
    [Fact]
    public void A_searcher_hearing_a_new_shot_goes_to_it()
    {
        StealthDirector director = new(new StealthTuning());
        (GuardMind mind, Guard guard) = Enlist(director, 1, At(0, 0));
        int tick = Run(director, 1, 5);
        mind.Hear(new StealthStimulus(StealthStimulusKind.Gunshot, At(0, 20), Player), tick);

        // Past the moment the shot roots him, and on his way.
        tick = Run(director, tick, tick + 10 + director.Tuning.ReactionRootTicks);
        Assert.Equal(StealthTier.Searching, mind.Tier);
        int moves = guard.Moves;

        mind.Hear(new StealthStimulus(StealthStimulusKind.Gunshot, At(30, 0), Player), tick);
        Run(director, tick, tick + 2);

        Assert.Equal(At(30, 0), mind.Focus);
        Assert.Equal(StealthStep.Approach, mind.Step);
        Assert.Equal(moves + 1, guard.Moves);
        Assert.True(director.TryLastKnown(Player, out Vector3d known, out _));
        Assert.Equal(At(30, 0), known);
    }

    /// <summary>More shots from about where a searcher is already going do not start his walk afresh with each.</summary>
    [Fact]
    public void A_searcher_already_going_to_shots_goes_on_as_more_come_from_there()
    {
        StealthDirector director = new(new StealthTuning());
        (GuardMind mind, Guard guard) = Enlist(director, 1, At(0, 0));
        int tick = Run(director, 1, 5);
        mind.Hear(new StealthStimulus(StealthStimulusKind.Gunshot, At(0, 20), Player), tick);

        // Past the moment the shot roots him, and on his way.
        tick = Run(director, tick, tick + 10 + director.Tuning.ReactionRootTicks);
        int moves = guard.Moves;

        for (int shot = 0; shot < 6; shot++)
        {
            mind.Hear(new StealthStimulus(StealthStimulusKind.Gunshot, At(1, 20), Player), tick);
            tick = Run(director, tick, tick + 3);
        }

        Assert.Equal(moves, guard.Moves);
        Assert.Equal(StealthStep.Approach, mind.Step);
    }

    /// <summary>A searcher whose friend opens fire leaves his search for his friend's fight, at where the base knows the enemy to be.</summary>
    [Fact]
    public void A_searcher_joins_a_friend_s_fight()
    {
        StealthDirector director = new(new StealthTuning());
        (GuardMind fighter, _) = Enlist(director, 1, At(0, 0));
        (GuardMind searcher, _) = Enlist(director, 2, At(40, 0));
        int tick = Run(director, 1, 5);
        searcher.Hear(new StealthStimulus(StealthStimulusKind.Gunshot, At(60, 0), Player), tick);
        tick = Run(director, tick, tick + 5);
        fighter.Hear(new StealthStimulus(StealthStimulusKind.Damage, At(0, 20), Player), tick);

        // The fighter has called it, and the base knows where.
        tick = Run(director, tick, tick + director.Tuning.DetectionPassTicks + director.Tuning.CallHeardTicks + 3);

        searcher.Hear(new StealthStimulus(StealthStimulusKind.FriendFiring, At(0, 0), fighter.Agent.Id), tick);

        Assert.Equal(StealthTier.Searching, searcher.Tier);
        Assert.Equal(At(0, 20), searcher.Focus);
        Assert.Equal(StealthStep.Approach, searcher.Step);
    }

    /// <summary>
    /// A guard fighting an enemy he cannot see, shot by him, learns where the shot came from: the base knows the enemy there, and
    /// he is not lost.
    /// </summary>
    [Fact]
    public void A_fighter_shot_by_an_enemy_he_cannot_see_learns_where_the_shot_came_from()
    {
        StealthDirector director = new(new StealthTuning());
        (GuardMind mind, _) = Enlist(director, 1, At(0, 0));
        int tick = Run(director, 1, 5);
        mind.Hear(new StealthStimulus(StealthStimulusKind.Damage, At(0, 20), Player), tick);
        tick = Run(director, tick, tick + (director.Tuning.LostContactTicks - 30));

        mind.Hear(new StealthStimulus(StealthStimulusKind.Damage, At(-15, -5), Player), tick);

        Assert.True(director.TryLastKnown(Player, out Vector3d known, out int when));
        Assert.Equal(At(-15, -5), known);
        Assert.Equal(tick, when);
        Assert.Equal(At(-15, -5), mind.Focus);

        // Where his contact would have run out from the first hit, it has not: the second renewed it.
        Run(director, tick, tick + 60);
        Assert.Equal(StealthTier.Combat, mind.Tier);
    }

    /// <summary>A guard shot by a friend's stray round while fighting learns nothing of the enemy from it.</summary>
    [Fact]
    public void A_fighter_hit_by_someone_other_than_his_enemy_learns_nothing_of_his_enemy()
    {
        StealthDirector director = new(new StealthTuning());
        (GuardMind mind, _) = Enlist(director, 1, At(0, 0));
        int tick = Run(director, 1, 5);
        mind.Hear(new StealthStimulus(StealthStimulusKind.Damage, At(0, 20), Player), tick);
        tick = Run(director, tick, tick + director.Tuning.DetectionPassTicks + director.Tuning.CallHeardTicks + 3);

        mind.Hear(new StealthStimulus(StealthStimulusKind.Damage, At(-15, -5), 7), tick);

        Assert.True(director.TryLastKnown(Player, out Vector3d known, out _));
        Assert.Equal(At(0, 20), known);
    }

    private static (GuardMind Mind, Guard Guard) Enlist(StealthDirector director, int id, Vector3d at, SearchGraph? graph = null)
    {
        Guard guard = new(id, at, graph);
        return (director.Enlist(guard), guard);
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

    private static Vector3d At(double x, double y) => new(x * Metre, y * Metre, 0.0);

    // An open square of nodes, side by side and linked to their neighbours.
    private static SearchGraph Field(int side, double spacing)
    {
        List<GraphNode> nodes = [];
        List<GraphLink> links = [];
        for (int x = 0; x < side; x++)
        {
            for (int y = 0; y < side; y++)
            {
                nodes.Add(new GraphNode((x * side) + y, At(x * spacing, y * spacing), 0f, 1f, -1, string.Empty, GraphNodeCriteria.None));
                if (y + 1 < side)
                {
                    links.Add(new GraphLink((x * side) + y, (x * side) + y + 1, 0));
                }

                if (x + 1 < side)
                {
                    links.Add(new GraphLink((x * side) + y, ((x + 1) * side) + y, 0));
                }
            }
        }

        return new SearchGraph(nodes, links);
    }

    // A guard who stays where he is put, and records what he is told: where he is sent and how, where he looks, the way he is given.
    private sealed class Guard(int id, Vector3d feet, SearchGraph? graph) : IStealthAgent
    {
        private int _random = id + 5;

        public int Id { get; } = id;

        public Vector3d Feet { get; set; } = feet;

        public bool Alive { get; set; } = true;

        public Vector3d Forward => new(0.0, 1.0, 0.0);

        public SearchGraph? SearchGraph => graph;

        public bool CanBeTakenOver => true;

        public bool Fighting { get; private set; }

        public bool Arrived => false;

        public int Moves { get; private set; }

        public Vector3d MovedTo { get; private set; }

        public bool Ran { get; private set; }

        public Vector3d LookedAt { get; private set; }

        public int[] Path { get; private set; } = [];

        public bool Moving { get; set; }

        public bool CanSee(Vector3d eye, Vector3d target) => true;

        public bool FollowPath(ReadOnlySpan<int> nodeIds)
        {
            Path = nodeIds.ToArray();
            Moving = true;
            return true;
        }

        public void TakeOver() => Fighting = false;

        public void HandBack() => Fighting = false;

        public void MoveTo(Vector3d point, bool run)
        {
            Moves++;
            MovedTo = point;
            Ran = run;
        }

        public void LookAt(Vector3d point, float seconds) => LookedAt = point;

        public void Engage(int humanId) => Fighting = true;

        public int NextRandom(int bound)
        {
            _random = (_random * 31) + 11;
            return (_random & 0x7FFF) % bound;
        }
    }
}
