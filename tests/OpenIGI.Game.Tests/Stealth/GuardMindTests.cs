using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai.Stealth;
using Xunit;

namespace OpenIGI.Game.Tests.Stealth;

/// <summary>One guard's modern mind climbing and leaving its ladder, driven against a guard that only records its orders.</summary>
public sealed class GuardMindTests
{
    private const double Metre = StealthTuning.Metre;
    private const int Player = -1;

    /// <summary>A glimpse takes him from his script to look, then to go and see; nothing more, and he goes back to it.</summary>
    [Fact]
    public void AGlimpseMakesHimLookGoAndGiveItUp()
    {
        (GuardMind mind, Recorder guard) = Make();
        int tick = 0;
        while (mind.Tier == StealthTier.Unaware && tick < 300)
        {
            tick++;
            if (tick % 4 == 0)
            {
                mind.Observe(Seen(15, 0.6f), tick);
            }

            mind.Think(tick);
        }

        Assert.Equal(StealthTier.Suspicious, mind.Tier);
        Assert.Equal(1, guard.TakenOver);
        Assert.True(mind.HoldsScript);

        // Gone from sight: he looks, goes to see, looks about and gives up.
        for (int end = tick + 900; tick < end && mind.Tier != StealthTier.Unaware; tick++)
        {
            mind.Think(tick);
        }

        Assert.Equal(StealthTier.Unaware, mind.Tier);
        Assert.Equal(1, guard.HandedBack);
        Assert.True(guard.Moves > 0);
        Assert.True(guard.Looks > 1);
        Assert.False(mind.HoldsScript);
    }

    /// <summary>Watched long enough, he fights; the game hears he sees only then.</summary>
    [Fact]
    public void AFullMeterHasHimFightAndOnlyThenSee()
    {
        (GuardMind mind, Recorder guard) = Make();
        bool seenBeforeFight = false;
        for (int tick = 1; tick <= 120 && mind.Tier != StealthTier.Combat; tick++)
        {
            if (tick % 4 == 0)
            {
                seenBeforeFight |= mind.Observe(Seen(8, 1f), tick);
            }

            mind.Think(tick);
        }

        Assert.False(seenBeforeFight);
        Assert.Equal(StealthTier.Combat, mind.Tier);
        Assert.Equal(Player, guard.Engaged);
        Assert.True(mind.Observe(Seen(8, 1f), 200));
    }

    /// <summary>A loud shot has him search; a quiet noise only makes him wonder, and a second one has him search.</summary>
    [Fact]
    public void ShotsSearchAndASecondNoiseSearches()
    {
        (GuardMind shot, _) = Make();
        shot.Hear(new StealthStimulus(StealthStimulusKind.Gunshot, new Vector3d(0, 30 * Metre, 0), Player), 10);
        Assert.Equal(StealthTier.Searching, shot.Tier);

        (GuardMind noise, _) = Make();
        noise.Hear(new StealthStimulus(StealthStimulusKind.Noise, new Vector3d(0, 5 * Metre, 0), Player), 10);
        Assert.Equal(StealthTier.Suspicious, noise.Tier);
        noise.Hear(new StealthStimulus(StealthStimulusKind.Noise, new Vector3d(0, 6 * Metre, 0), Player), 100);
        Assert.Equal(StealthTier.Searching, noise.Tier);
    }

    /// <summary>Hit from out of sight, he fights back at once; his fight then reads its own hits.</summary>
    [Fact]
    public void BeingHitIsAFight()
    {
        (GuardMind mind, Recorder guard) = Make();

        Assert.True(mind.Hear(new StealthStimulus(StealthStimulusKind.Damage, new Vector3d(0, 20 * Metre, 0), Player), 10));
        Assert.Equal(StealthTier.Combat, mind.Tier);
        Assert.Equal(Player, guard.Engaged);
        Assert.False(mind.Hear(new StealthStimulus(StealthStimulusKind.Damage, new Vector3d(0, 20 * Metre, 0), Player), 11));
    }

    /// <summary>Out of his sight long enough, a fight becomes a search from where the intruder was last seen.</summary>
    [Fact]
    public void LosingContactTurnsAFightIntoASearch()
    {
        (GuardMind mind, _) = Make();
        mind.Hear(new StealthStimulus(StealthStimulusKind.Damage, new Vector3d(0, 20 * Metre, 0), Player), 10);
        int tick = 10;
        for (; tick < 10 + new StealthTuning().LostContactTicks + 5; tick++)
        {
            mind.Think(tick);
        }

        Assert.Equal(StealthTier.Searching, mind.Tier);
        Assert.Equal(new Vector3d(0, 20 * Metre, 0), mind.Focus);
    }

    /// <summary>A guard about the level's own business is not taken from it for a glimpse.</summary>
    [Fact]
    public void ASetPieceIsNotInterruptedBySuspicion()
    {
        (GuardMind mind, Recorder guard) = Make();
        guard.Busy = true;
        mind.Hear(new StealthStimulus(StealthStimulusKind.Noise, new Vector3d(0, 5 * Metre, 0), Player), 10);

        Assert.Equal(StealthTier.Unaware, mind.Tier);
        Assert.Equal(0, guard.TakenOver);
    }

    private static (GuardMind Mind, Recorder Guard) Make()
    {
        StealthDirector director = new(new StealthTuning());
        Recorder guard = new();
        return (director.Enlist(guard), guard);
    }

    private static StealthSighting Seen(double metres, float visibility) =>
        new(Player, new Vector3d(0, metres * Metre, 0), metres * Metre, SightZone.Primary, 26 * Metre, visibility, Alive: true);

    private sealed class Recorder : IStealthAgent
    {
        private int _random = 7;

        public int TakenOver { get; private set; }

        public int HandedBack { get; private set; }

        public int Moves { get; private set; }

        public int Looks { get; private set; }

        public int Engaged { get; private set; } = int.MinValue;

        public bool Busy { get; set; }

        public int Id => 400;

        public Vector3d Feet => default;

        public bool Alive => true;

        public SearchGraph? SearchGraph => null;

        public Vector3d Forward => new(0.0, 1.0, 0.0);

        public bool CanBeTakenOver => !Busy;

        public bool CanSee(Vector3d eye, Vector3d target) => true;

        public bool Fighting => Engaged != int.MinValue;

        public bool Arrived => true;

        public void TakeOver()
        {
            TakenOver++;
            Engaged = int.MinValue;
        }

        public void HandBack()
        {
            HandedBack++;
            Engaged = int.MinValue;
        }

        public void MoveTo(Vector3d point, bool run) => Moves++;

        public void LookAt(Vector3d point, float seconds) => Looks++;

        public void Engage(int humanId) => Engaged = humanId;

        public int NextRandom(int bound)
        {
            _random = (_random * 31) + 11;
            return (_random & 0x7FFF) % bound;
        }
    }
}
