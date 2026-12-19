using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai.Stealth;
using Xunit;

namespace OpenIGI.Game.Tests.Stealth;

/// <summary>
/// A fight that has lost its enemy: held fifteen seconds on where he was seen, one second on where he was only heard, and then
/// the one sent charges the place -- at a run, and at a walk for the last five metres.
/// </summary>
public sealed class ChargeTests
{
    private const double Metre = StealthTuning.Metre;
    private const int Player = -1;
    private static readonly StealthTuning Tuning = new();
    private static readonly Vector3d Where = new(0, 20 * Metre, 0);

    /// <summary>Fifteen seconds after he last saw his enemy he charges where he was: running, then walking from five metres out.</summary>
    [Fact]
    public void HeHoldsFifteenSecondsThenChargesAtARunAndWalksTheLastFiveMetres()
    {
        (GuardMind mind, Runner guard) = Make();
        int tick = Fight(mind);
        int lost = tick - 1;

        tick = Run(mind, tick, lost + Tuning.LostContactTicks - 5, seen: false);
        Assert.Equal(StealthTier.Combat, mind.Tier);
        Assert.False(mind.Charging);

        // Alone he leads the search himself, and is off within half a second.
        tick = Run(mind, tick, lost + Tuning.LostContactTicks + 5 + Tuning.SearchLeaderStartMostTicks, seen: false);
        Assert.Equal(StealthTier.Searching, mind.Tier);
        Assert.Equal(StealthStep.Approach, mind.Step);
        Assert.True(mind.Charging);
        Assert.Equal((Where, true), guard.Orders[^1]);

        // Six metres out he runs on; four metres out he is told again, at a walk, and only once.
        int told = guard.Orders.Count;
        guard.Feet = new Vector3d(0, 14 * Metre, 0);
        tick = Run(mind, tick, tick + 3, seen: false);
        Assert.Equal(told, guard.Orders.Count);

        guard.Feet = new Vector3d(0, 16 * Metre, 0);
        tick = Run(mind, tick, tick + 3, seen: false);
        Assert.Equal(told + 1, guard.Orders.Count);
        Assert.Equal((Where, false), guard.Orders[^1]);
        Assert.True(mind.Charging);

        guard.Feet = new Vector3d(0, 18 * Metre, 0);
        Run(mind, tick, tick + 3, seen: false);
        Assert.Equal(told + 1, guard.Orders.Count);
    }

    /// <summary>Where his enemy was only heard holds the fight a second, not fifteen: he charges about there at once.</summary>
    [Fact]
    public void WhereHisEnemyWasOnlyHeardHoldsTheFightASecond()
    {
        StealthDirector director = new(Tuning);
        Runner guard = new();
        GuardMind mind = director.Enlist(guard);
        int tick = Fight(mind);
        tick = Run(mind, tick, tick + 60, seen: false);
        Assert.Equal(StealthTier.Combat, mind.Tier);

        Vector3d heard = new(10 * Metre, 20 * Metre, 0);
        int at = tick;
        director.Inform(Player, heard, at, spread: 8 * Metre);
        tick = Run(mind, tick, at + Tuning.LostContactAboutTicks - 2, seen: false);
        Assert.Equal(StealthTier.Combat, mind.Tier);

        Run(mind, tick, at + Tuning.LostContactAboutTicks + 5 + Tuning.SearchLeaderStartMostTicks, seen: false);
        Assert.Equal(StealthTier.Searching, mind.Tier);
        Assert.True(mind.Charging);
        Assert.Equal((heard, true), guard.Orders[^1]);
    }

    private static (GuardMind Mind, Runner Guard) Make()
    {
        Runner guard = new();
        return (new StealthDirector(Tuning).Enlist(guard), guard);
    }

    // Has him see the player twenty metres ahead until he fights him: the tick after the last he saw him on.
    private static int Fight(GuardMind mind)
    {
        int tick = Run(mind, 1, 200, seen: true);
        Assert.Equal(StealthTier.Combat, mind.Tier);
        return tick;
    }

    private static int Run(GuardMind mind, int from, int to, bool seen)
    {
        StealthSighting sighting = new(Player, Where, 20 * Metre, seen ? SightZone.Primary : SightZone.None, 40 * Metre, 1f, Alive: true);
        int tick = from;
        for (; tick < to; tick++)
        {
            mind.Observe(sighting, tick);
            mind.Think(tick);
        }

        return tick;
    }

    // A guard who stands where he is put and records where he is told to go, and how.
    private sealed class Runner : IStealthAgent
    {
        private int _random = 7;

        public List<(Vector3d Point, bool Run)> Orders { get; } = [];

        public Vector3d Feet { get; set; }

        public int Id => 400;

        public Vector3d Forward => new(0.0, 1.0, 0.0);

        public bool Alive => true;

        public SearchGraph? SearchGraph => null;

        public bool CanBeTakenOver => true;

        public bool Fighting { get; private set; }

        public bool Arrived => false;

        public bool CanSee(Vector3d eye, Vector3d target) => true;

        public void TakeOver() => Fighting = false;

        public void HandBack() => Fighting = false;

        public void MoveTo(Vector3d point, bool run) => Orders.Add((point, run));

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
