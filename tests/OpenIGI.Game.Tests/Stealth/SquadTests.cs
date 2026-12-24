using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Ai;
using OpenIGI.Game.Ai.Stealth;
using Xunit;

namespace OpenIGI.Game.Tests.Stealth;

/// <summary>
/// The squad on an open field: who holds, who goes round and who closes in, the hurt falling back, a grenade where the enemy hides,
/// and the same every run.
/// </summary>
public sealed class SquadTests
{
    private const double Metre = StealthTuning.Metre;
    private const int Player = -1;

    // The enemy stands in the north of the field, a wall west of him; the guards come from the south.
    private static readonly Vector3d Enemy = At(20, 32);

    // The tick the fight is the group's from: each of them fights alone until the first has called the enemy out and been heard.
    private const int Told = 45 + 15;

    // The tick by which a flank has been sent on an enemy nobody has hit: ten seconds into the fight, and the second it is dealt in.
    private const int FlankDue = Told + (11 * 30) + 1;

    /// <summary>
    /// Nobody goes round his side until nobody has hit him for ten seconds: not in the first nine of the fight, and not for ten
    /// more after a round of theirs hits him.
    /// </summary>
    [Fact]
    public void No_flank_goes_until_nobody_has_hit_him_for_ten_seconds()
    {
        Field field = new();
        List<(GuardMind Mind, Squaddie Guard)> squad = field.Squad(At(16, 8), At(20, 6), At(24, 8), At(28, 10));
        bool flanked = false;
        int tick = 1;
        for (; tick < 9 * 30; tick++)
        {
            field.Run(squad, tick, tick + 1);
            flanked |= squad.Any(static s => s.Mind.Role == SquadRole.Flank);
        }

        Assert.False(flanked, "a flank went in the first nine seconds");
        field.Director.ReportHit(squad[0].Guard.Id, tick);
        for (; tick < 18 * 30; tick++)
        {
            field.Run(squad, tick, tick + 1);
            flanked |= squad.Any(static s => s.Mind.Role == SquadRole.Flank);
        }

        Assert.False(flanked, "a flank went inside ten seconds of a hit on him");
        field.Run(squad, tick, 21 * 30);
        Assert.Equal(1, squad.Count(static s => s.Mind.Role == SquadRole.Flank));
    }

    /// <summary>A guard whose bursts keep missing moves to the place a quarter nearer that sees his enemy; one close already stays.</summary>
    [Fact]
    public void A_guard_who_keeps_missing_moves_a_quarter_nearer_and_one_close_already_stays()
    {
        Field field = new();
        List<(GuardMind Mind, Squaddie Guard)> squad = field.Squad(At(20, 4), At(24, 22));
        (GuardMind far, Squaddie shooter) = squad[0];
        (_, Squaddie close) = squad[1];
        field.Run(squad, 1, 90);
        Assert.Equal(StealthTier.Combat, far.Tier);
        int before = shooter.Followed, closeBefore = close.Followed;

        shooter.CleanMisses = 1;
        field.Run(squad, 90, 95);
        Assert.Equal(before, shooter.Followed);

        shooter.CleanMisses = 2;
        close.CleanMisses = 2;
        field.Run(squad, 95, 97);
        Assert.Equal(before + 1, shooter.Followed);
        Assert.Equal(At(20, 8), shooter.Goal);
        Assert.Equal("moving closer", far.Reason);
        Assert.Equal(0, shooter.CleanMisses);
        Assert.Equal(closeBefore, close.Followed);
        Assert.Equal(0, close.CleanMisses);
    }

    [Fact]
    public void MovingCloserMustNotPutAFriendInTheNewLane()
    {
        Field field = new();
        var squad = field.Squad(At(20, 4), At(20, 22));
        field.Director.BeginTick(1);
        Assert.Equal(-1, field.Director.ChooseCloser(squad[0].Mind, Enemy));
    }

    /// <summary>Four guards on one enemy: the two who see him hold him, one goes round, one closes in; dealt the same each run.</summary>
    [Fact]
    public void Four_guards_are_dealt_two_suppressors_a_flanker_and_one_closing_in_the_same_each_run()
    {
        static SquadRole[] Deal()
        {
            Field field = new();
            List<(GuardMind Mind, Squaddie Guard)> squad = field.Squad(At(16, 8), At(20, 6), At(24, 8), At(28, 10));
            field.Run(squad, 1, FlankDue);
            return [.. squad.Select(static s => s.Mind.Role)];
        }

        SquadRole[] roles = Deal();
        Assert.Equal(roles, Deal());
        Assert.Equal(2, roles.Count(static r => r == SquadRole.Suppress));
        Assert.Equal(1, roles.Count(static r => r == SquadRole.Flank));
        Assert.Equal(1, roles.Count(static r => r == SquadRole.Advance));
    }

    /// <summary>The flanker goes sixty degrees or more round the enemy's side from where the group holds him, and gets there.</summary>
    [Fact]
    public void The_flanker_goes_round_the_enemys_side_and_gets_there()
    {
        Field field = new();
        List<(GuardMind Mind, Squaddie Guard)> squad = field.Squad(At(16, 8), At(20, 6), At(24, 8), At(28, 10));
        field.Run(squad, 1, FlankDue);
        (GuardMind flanker, Squaddie walker) = squad.Single(static s => s.Mind.Role == SquadRole.Flank);

        // He may be closing in when he is sent round, and finishes that move first: the way he is on is the flank once he says so.
        int tick = FlankDue;
        for (; tick < FlankDue + 150 && flanker.Reason != "flanking"; tick++)
        {
            field.Run(squad, tick, tick + 1);
        }

        Assert.True(flanker.Reason == "flanking", $"the flanker never set off: {flanker.Reason}");
        Vector3d goal = walker.Goal;
        Assert.True(Field.Clear(goal, Enemy), "the flank ended behind a wall");

        // The others hold him from the south: the flank's bearing from him is sixty degrees or more off theirs.
        (double hx, double hy) = squad.Where(s => s.Mind != flanker)
            .Select(static s => Unit(s.Guard.Feet - Enemy))
            .Aggregate((0.0, 0.0), static (sum, u) => (sum.Item1 + u.X, sum.Item2 + u.Y));
        Vector3d held = Unit(new Vector3d(hx, hy, 0.0));
        Vector3d flank = Unit(goal - Enemy);
        Assert.True((flank.X * held.X) + (flank.Y * held.Y) <= 0.5 + 1e-9, $"flank at {goal.X / Metre:F0},{goal.Y / Metre:F0} is not round his side");

        double nearest = double.MaxValue;
        bool flanking = true;
        for (int end = tick + (20 * 30); tick < end; tick++)
        {
            field.Run(squad, tick, tick + 1);
            nearest = Math.Min(nearest, Vector3d.Distance(walker.Feet, goal));
            flanking |= flanker.Reason == "flanking";
        }

        Assert.True(nearest < 1.0 * Metre, $"the flanker never got there: {nearest / Metre:F1} m at nearest");
        Assert.True(flanking);
    }

    [Fact]
    public void ABlockedRifleDoesNotDisplaceAClearSuppressor()
    {
        Field field = new();
        var squad = field.Squad(At(20, 12), At(16, 8), At(24, 8));
        squad[0].Guard.FireBlocked = true;
        field.Run(squad, 1, Told + 31);
        Assert.Equal(SquadRole.Advance, squad[0].Mind.Role);
        Assert.All(squad.Skip(1), s => Assert.Equal(SquadRole.Suppress, s.Mind.Role));
    }

    [Fact]
    public void AConcealedFlankWatchesAConnectedExitUntilContactReturns()
    {
        Field field = new() { EnemyHidden = true };
        var squad = field.Squad(At(16, 8), At(20, 6), At(24, 8), At(28, 10));
        field.Run(squad, 1, FlankDue);
        (GuardMind mind, Squaddie guard) = squad.Single(s => s.Mind.Role == SquadRole.Flank);
        int tick = FlankDue;
        while (tick < FlankDue + 150 && mind.Reason != "flanking")
        {
            field.Run(squad, tick, tick + 1);
            tick++;
        }

        Assert.Equal("flanking", mind.Reason);
        Vector3d watch = Assert.IsType<Vector3d>(mind.FlankWatch);
        Assert.Contains(field.Graph.Nearest(watch), field.Graph.Neighbours(field.Graph.Nearest(guard.Goal)).ToArray());
        Assert.True(Field.Clear(guard.Goal, watch));
        field.Director.BeginTick(tick);
        mind.Observe(new StealthSighting(Player, Enemy, 15 * Metre, SightZone.Primary, 60 * Metre, 1f, Alive: true), tick);
        mind.Think(tick);
        Assert.Null(mind.FlankWatch);
    }

    [Fact]
    public void NoFlankWithoutCoveringFire()
    {
        Field field = new();
        var squad = field.Squad(At(16, 8), At(20, 6), At(24, 8), At(28, 10));
        foreach (var member in squad)
        {
            member.Guard.FireBlocked = true;
        }

        field.Run(squad, 1, FlankDue);
        Assert.DoesNotContain(squad, s => s.Mind.Role == SquadRole.Flank);
    }

    /// <summary>A guard badly hurt falls back, farther from the enemy than he was.</summary>
    [Fact]
    public void A_badly_hurt_guard_falls_back()
    {
        Field field = new();
        List<(GuardMind Mind, Squaddie Guard)> squad = field.Squad(At(16, 20), At(24, 20));
        squad[0].Guard.Health = 0.2f;
        double before = Vector3d.Distance(squad[0].Guard.Feet, Enemy);
        field.Run(squad, 1, 31 + (10 * 30));

        Assert.Equal(SquadRole.Retreat, squad[0].Mind.Role);
        Assert.True(Vector3d.Distance(squad[0].Guard.Feet, Enemy) > before + (4 * Metre), "he never fell back");
        Assert.NotEqual(SquadRole.Retreat, squad[1].Mind.Role);
    }

    /// <summary>An enemy who sits unseen in one place gets a grenade from a guard in range, and not another for ten seconds.</summary>
    [Fact]
    public void An_enemy_dug_in_gets_one_grenade_and_not_another_for_a_while()
    {
        Field field = new() { EnemyHidden = true };
        List<(GuardMind Mind, Squaddie Guard)> squad = field.Squad(At(14, 16), At(26, 16));
        squad[1].Guard.CanThrowGrenade = true;
        field.Run(squad, 1, 30 * 8);

        Assert.Equal(1, squad[1].Guard.Grenades);
        Assert.Equal(0, squad[0].Guard.Grenades);
        field.Run(squad, 30 * 8, 30 * 12);
        Assert.Equal(1, squad[1].Guard.Grenades);
    }

    /// <summary>Those closing in move one at a time: never two of them on the move at once.</summary>
    [Fact]
    public void Those_closing_in_move_one_at_a_time()
    {
        Field field = new();
        List<(GuardMind Mind, Squaddie Guard)> squad = field.Squad(At(4, 4), At(36, 4), At(20, 0), At(10, 2), At(30, 2));
        int most = 0;
        int moved = 0;
        for (int tick = 1; tick < 30 * 20; tick++)
        {
            field.Run(squad, tick, tick + 1);
            int moving = squad.Count(static s => s.Mind.Role == SquadRole.Advance && s.Guard.Moving);
            most = Math.Max(most, moving);
            moved += moving;
        }

        Assert.True(moved > 0, "nobody closed in: " + string.Join("; ", squad.Select(static q => $"{q.Mind.Tier}/{q.Mind.Step} {q.Mind.Role} {q.Mind.Reason} {q.Guard.Feet.X / Metre:F1},{q.Guard.Feet.Y / Metre:F1} f{q.Guard.Followed}")));
        Assert.Equal(1, most);
    }

    private static Vector3d At(double x, double y) => new(x * Metre, y * Metre, 0.0);

    private static Vector3d Unit(Vector3d v)
    {
        double length = Math.Sqrt((v.X * v.X) + (v.Y * v.Y));
        return new Vector3d(v.X / length, v.Y / length, 0.0);
    }

    // A field forty metres square, a node every four, and a wall west of where the enemy stands.
    private sealed class Field
    {
        private static readonly (Vector3d A, Vector3d B)[] Walls = [(At(14, 26), At(14, 38))];

        public Field()
        {
            List<GraphNode> nodes = [];
            List<GraphLink> links = [];
            for (int x = 0; x <= 10; x++)
            {
                for (int y = 0; y <= 10; y++)
                {
                    nodes.Add(new GraphNode((x * 11) + y, At(x * 4, y * 4), 0f, 1f, -1, string.Empty, GraphNodeCriteria.None));
                    if (y < 10)
                    {
                        links.Add(new GraphLink((x * 11) + y, (x * 11) + y + 1, 0));
                    }

                    if (x < 10)
                    {
                        links.Add(new GraphLink((x * 11) + y, ((x + 1) * 11) + y, 0));
                    }
                }
            }

            Graph = new SearchGraph(nodes, links);
            Director = new StealthDirector(new StealthTuning());
        }

        public SearchGraph Graph { get; }

        public StealthDirector Director { get; }

        // Whether the guards' eyes find the enemy: hidden, they only know where he was.
        public bool EnemyHidden { get; init; }

        public static bool Clear(Vector3d a, Vector3d b)
        {
            foreach ((Vector3d p, Vector3d q) in Walls)
            {
                if (Crosses(a, b, p, q))
                {
                    return false;
                }
            }

            return true;
        }

        // Enlists guards where given, each hit by the enemy on the first tick: a fight with him from the start.
        public List<(GuardMind Mind, Squaddie Guard)> Squad(params Vector3d[] at)
        {
            List<(GuardMind, Squaddie)> squad = [];
            for (int i = 0; i < at.Length; i++)
            {
                Squaddie guard = new(this, 100 + i, at[i]);
                squad.Add((Director.Enlist(guard), guard));
            }

            Director.BeginTick(0);
            foreach ((GuardMind mind, _) in squad)
            {
                mind.Hear(new StealthStimulus(StealthStimulusKind.Damage, Enemy, Player), 0);
            }

            return squad;
        }

        public void Run(List<(GuardMind Mind, Squaddie Guard)> squad, int from, int to)
        {
            for (int tick = from; tick < to; tick++)
            {
                Director.BeginTick(tick);
                foreach ((GuardMind mind, Squaddie guard) in squad)
                {
                    if (!EnemyHidden && tick % 4 == 0 && Clear(guard.Eye, Enemy))
                    {
                        double distance = Vector3d.Distance(guard.Feet, Enemy);
                        mind.Observe(new StealthSighting(Player, Enemy, distance, SightZone.Primary, 60 * Metre, 1f, Alive: true), tick);
                    }

                    mind.Think(tick);
                }

                foreach ((_, Squaddie guard) in squad)
                {
                    guard.Step();
                }
            }
        }

        private static bool Crosses(Vector3d a, Vector3d b, Vector3d p, Vector3d q)
        {
            static double Side(Vector3d o, Vector3d u, Vector3d v) => ((u.X - o.X) * (v.Y - o.Y)) - ((u.Y - o.Y) * (v.X - o.X));
            return Side(a, b, p) * Side(a, b, q) < 0.0 && Side(p, q, a) * Side(p, q, b) < 0.0;
        }
    }

    // A guard who walks whatever way he is given, at a run, and records what he is told.
    private sealed class Squaddie(Field ground, int id, Vector3d feet) : IStealthAgent
    {
        private const double RunPerTick = 4.0 * Metre / 30.0;
        private readonly Queue<Vector3d> _way = new();
        private int _random = id;

        public int Id { get; } = id;

        public Vector3d Feet { get; private set; } = feet;

        public Vector3d Eye => new(Feet.X, Feet.Y, Feet.Z + (1.6 * Metre));

        public float Health { get; set; } = 1f;

        public bool CanThrowGrenade { get; set; }

        public int Grenades { get; private set; }

        public int CleanMisses { get; set; }

        public int Followed { get; private set; }

        public Vector3d Goal { get; private set; }

        public bool Moving => _way.Count > 0;

        public bool FireBlocked { get; set; }

        public Vector3d Forward => new(0.0, 1.0, 0.0);

        public bool Alive => true;

        public SearchGraph? SearchGraph => ground.Graph;

        public bool CanBeTakenOver => true;

        public bool Fighting { get; private set; }

        public bool Arrived => !Moving;

        public bool CanSee(Vector3d eye, Vector3d target) =>
            !(ground.EnemyHidden && target.X == Enemy.X && target.Y == Enemy.Y) && Field.Clear(eye, target);

        public bool FollowPath(ReadOnlySpan<int> nodeIds)
        {
            _way.Clear();
            foreach (int id in nodeIds)
            {
                _way.Enqueue(ground.Graph.Position(ground.Graph.IndexOf(id)));
            }

            Followed++;
            Goal = ground.Graph.Position(ground.Graph.IndexOf(nodeIds[^1]));
            return true;
        }

        public void ForgetMisses() => CleanMisses = 0;

        public bool ThrowGrenade()
        {
            Grenades++;
            return true;
        }

        public void Step()
        {
            double left = RunPerTick;
            while (left > 0.0 && _way.TryPeek(out Vector3d next))
            {
                double distance = Vector3d.Distance(Feet, next);
                if (distance <= left)
                {
                    Feet = next;
                    left -= distance;
                    _way.Dequeue();
                }
                else
                {
                    Feet += (next - Feet) * (left / distance);
                    left = 0.0;
                }
            }
        }

        public void TakeOver() => _way.Clear();

        public void HandBack() => _way.Clear();

        public void MoveTo(Vector3d point, bool run)
        {
        }

        public void LookAt(Vector3d point, float seconds)
        {
        }

        public void Engage(int humanId) => Fighting = true;

        public int NextRandom(int bound)
        {
            _random = (_random * 31) + 11;
            return (_random & 0x7FFF) % bound;
        }
    }
}
