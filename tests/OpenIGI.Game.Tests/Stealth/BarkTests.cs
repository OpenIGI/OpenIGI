using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai.Stealth;
using Xunit;

namespace OpenIGI.Game.Tests.Stealth;

/// <summary>
/// What guards call out in a fight -- an enemy found, an enemy seen again -- and the base's rule that keeps them from talking over
/// one another: one voice at a time, and each kind of call its own gap.
/// </summary>
public sealed class BarkTests
{
    private const double Metre = StealthTuning.Metre;
    private const int Player = -1;
    private static readonly StealthTuning Tuning = new();

    /// <summary>No call within a second of another; found calls ten seconds apart, calls in the fight two.</summary>
    [Fact]
    public void OneVoiceAtATimeAndEachKindKeepsItsOwnGap()
    {
        BarkGovernor barks = new(Tuning);
        Assert.Equal(300, barks.GapTicks(Bark.Detected));
        Assert.Equal(60, barks.GapTicks(Bark.SeenAgain));

        Assert.True(barks.Ask(Bark.Detected, 100));
        Assert.False(barks.Ask(Bark.SeenAgain, 129));
        Assert.True(barks.Ask(Bark.SeenAgain, 130));
        Assert.False(barks.Ask(Bark.SeenAgain, 189));
        Assert.True(barks.Ask(Bark.SeenAgain, 190));
        Assert.False(barks.Ask(Bark.Detected, 399));
        Assert.True(barks.Ask(Bark.Detected, 400));
        Assert.False(barks.Ask(Bark.SeenAgain, 429));
        Assert.True(barks.Ask(Bark.SeenAgain, 430));
    }

    /// <summary>A call that may not be made is dropped; a level begun again, or a tick before the last call, starts clean.</summary>
    [Fact]
    public void ACallRefusedIsDroppedAndABaseBegunAgainForgetsTheLast()
    {
        BarkGovernor barks = new(Tuning);
        Assert.True(barks.Ask(Bark.Detected, 0));
        Assert.False(barks.Ask(Bark.Detected, 10));
        Assert.False(barks.MayBeSaid(Bark.Detected, 299));
        Assert.True(barks.MayBeSaid(Bark.Detected, 300));

        barks.Reset();
        Assert.True(barks.Ask(Bark.Detected, 301));

        // A save read back to before the last call: that call has not been made yet.
        Assert.True(barks.MayBeSaid(Bark.Detected, 50));
    }

    /// <summary>
    /// He calls that an enemy is found a second and a half after he takes him on, having kept it to himself till then, and says
    /// no more while he has him in sight.
    /// </summary>
    [Fact]
    public void HeCallsThatAnEnemyIsFoundOnceAndNoMoreWhileHeSeesHim()
    {
        (GuardMind mind, Speaker guard) = Make(new StealthDirector(Tuning), 400);
        Assert.Null(mind.LastBark);

        int fought = -1;
        for (int tick = 1; tick <= 500; tick++)
        {
            Step(tick, seen: true, mind);
            fought = fought < 0 && mind.Tier == StealthTier.Combat ? tick : fought;
        }

        Assert.True(fought > 0, $"he never fought: {mind.Tier} {mind.Reason}");
        Assert.Equal([Bark.Detected], guard.Said);
        Assert.Equal(Bark.Detected, mind.LastBark);
        Assert.InRange(mind.LastBarkTick, fought + Tuning.DetectionPassTicks, fought + Tuning.DetectionPassTicks + 1);
    }

    /// <summary>An enemy back in his sight after more than a second out of it is called out; after less, he is not.</summary>
    [Fact]
    public void SeenAgainAfterMoreThanASecondIsCalledAndAfterLessIsNot()
    {
        (GuardMind mind, Speaker guard) = Make(new StealthDirector(Tuning), 400);
        int tick = Run(1, 200, seen: true, mind);
        Assert.Equal([Bark.Detected], guard.Said);

        tick = Run(tick, 20, seen: false, mind);
        tick = Run(tick, 60, seen: true, mind);
        Assert.Equal([Bark.Detected], guard.Said);

        tick = Run(tick, 45, seen: false, mind);
        Assert.Equal(StealthTier.Combat, mind.Tier);
        int back = tick;
        Run(tick, 60, seen: true, mind);
        Assert.Equal([Bark.Detected, Bark.SeenAgain], guard.Said);
        Assert.Equal(back, mind.LastBarkTick);
    }

    /// <summary>
    /// Two who find him together make one call between them; so with seeing him again, and a second time inside two seconds of
    /// the last such call nobody makes it.
    /// </summary>
    [Fact]
    public void TwoWhoSeeHimTogetherMakeOneCallAndTheNextKeepsItsGap()
    {
        StealthDirector director = new(Tuning);
        (GuardMind first, Speaker one) = Make(director, 400);
        (GuardMind second, Speaker two) = Make(director, 401);
        int tick = Run(1, 200, seen: true, first, second);
        Assert.Equal(StealthTier.Combat, first.Tier);
        Assert.Equal(StealthTier.Combat, second.Tier);
        Assert.Equal(1, one.Said.Count + two.Said.Count);

        tick = Run(tick, 45, seen: false, first, second);
        tick = Run(tick, 5, seen: true, first, second);
        Assert.Equal(2, one.Said.Count + two.Said.Count);

        // Out of sight and back again within two seconds of that call: nobody calls it.
        tick = Run(tick, 45, seen: false, first, second);
        tick = Run(tick, 5, seen: true, first, second);
        Assert.Equal(2, one.Said.Count + two.Said.Count);

        tick = Run(tick, 45, seen: false, first, second);
        Run(tick, 5, seen: true, first, second);
        Assert.Equal(3, one.Said.Count + two.Said.Count);
        Assert.Equal(2, one.Said.Concat(two.Said).Count(bark => bark == Bark.SeenAgain));
    }

    private static (GuardMind Mind, Speaker Guard) Make(StealthDirector director, int id)
    {
        Speaker guard = new(id);
        return (director.Enlist(guard), guard);
    }

    // Runs some ticks from one on, the player in every mind's plain sight ten metres off, or out of it: the tick after the last.
    private static int Run(int from, int ticks, bool seen, params GuardMind[] minds)
    {
        int tick = from;
        for (; tick < from + ticks; tick++)
        {
            Step(tick, seen, minds);
        }

        return tick;
    }

    private static void Step(int tick, bool seen, params GuardMind[] minds)
    {
        StealthSighting sighting = new(Player, new Vector3d(0, 10 * Metre, 0), 10 * Metre, seen ? SightZone.Primary : SightZone.None, 26 * Metre, 1f, Alive: true);
        foreach (GuardMind mind in minds)
        {
            mind.Observe(sighting, tick);
            mind.Think(tick);
        }
    }

    // A guard who does nothing he is told but records what he is told to say.
    private sealed class Speaker(int id) : IStealthAgent
    {
        private int _random = 7;

        public List<Bark> Said { get; } = [];

        public int Id => id;

        public Vector3d Feet => default;

        public Vector3d Forward => new(0.0, 1.0, 0.0);

        public bool Alive => true;

        public SearchGraph? SearchGraph => null;

        public bool CanBeTakenOver => true;

        public bool Fighting { get; private set; }

        public bool Arrived => true;

        public bool CanSee(Vector3d eye, Vector3d target) => true;

        public void TakeOver() => Fighting = false;

        public void HandBack() => Fighting = false;

        public void MoveTo(Vector3d point, bool run)
        {
        }

        public void LookAt(Vector3d point, float seconds)
        {
        }

        public void Engage(int humanId) => Fighting = true;

        public void Say(Bark bark) => Said.Add(bark);

        public int NextRandom(int bound)
        {
            _random = (_random * 31) + 11;
            return (_random & 0x7FFF) % bound;
        }
    }
}
