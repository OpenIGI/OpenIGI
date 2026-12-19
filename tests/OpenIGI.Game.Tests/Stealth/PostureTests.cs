using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Animation;
using Xunit;

namespace OpenIGI.Game.Tests.Stealth;

/// <summary>
/// How a guard carries himself: his gun low while he is calm and up at his shoulder once he is braced for an enemy and near the
/// place; his head cocked to a noise and his hand to his ear as he reports in; and his fidgeting on a quiet post.
/// </summary>
public sealed class PostureTests
{
    private const double Metre = StealthTuning.Metre;
    private const int Player = -1;
    private static readonly StealthTuning Tuning = new();

    /// <summary>Looking into footsteps with his base calm, his gun stays low right up to the place.</summary>
    [Fact]
    public void ACalmLookKeepsHisGunLow()
    {
        StealthDirector director = new(Tuning);
        Post guard = new(1, At(0, 0));
        GuardMind mind = director.Enlist(guard);
        int tick = Run(director, 1, 5);

        Assert.True(mind.Hear(new StealthStimulus(StealthStimulusKind.Noise, At(0, 20), Player, What: HeardEvent.Footstep), tick));
        Assert.Equal(StealthTier.Suspicious, mind.Tier);
        foreach (double y in (ReadOnlySpan<double>)[0, 10, 14, 18, 19.5])
        {
            guard.Feet = At(0, y);
            tick = Run(director, tick, tick + 3);
            Assert.False(mind.GunUp, $"his gun came up {20 - y:0.0} m from the place with nothing to brace him");
        }
    }

    /// <summary>
    /// With his base alerted the same errand has him bring his gun up eight metres from the place; it stays up a metre farther
    /// out and comes down past that. Unaware again, it is low.
    /// </summary>
    [Fact]
    public void BracedHeBringsHisGunUpEightMetresFromThePlaceAndLetsItDownPastNine()
    {
        StealthDirector director = new(Tuning);
        Post guard = new(1, At(0, 0));
        GuardMind mind = director.Enlist(guard);
        int tick = Run(director, 1, 5);
        director.Raise(BaseAlert.Alert);

        Assert.True(mind.Hear(new StealthStimulus(StealthStimulusKind.Noise, At(0, 20), Player, What: HeardEvent.Footstep), tick));
        Assert.Equal(StealthTier.Suspicious, mind.Tier);
        tick = Run(director, tick, tick + 3);
        Assert.False(mind.GunUp, "his gun is up twenty metres from the place");
        guard.Feet = At(0, 11.5);
        tick = Run(director, tick, tick + 3);
        Assert.False(mind.GunUp, "his gun is up eight and a half metres from the place");
        guard.Feet = At(0, 12.5);
        tick = Run(director, tick, tick + 3);
        Assert.True(mind.GunUp, "his gun is low seven and a half metres from the place");
        guard.Feet = At(0, 11.5);
        tick = Run(director, tick, tick + 3);
        Assert.True(mind.GunUp, "his gun went down inside the metre he keeps it up for");
        guard.Feet = At(0, 10);
        Run(director, tick, tick + 3);
        Assert.False(mind.GunUp, "his gun is still up ten metres from the place");
    }

    /// <summary>In a fight his gun is up wherever he is; a search has it up near the place searched.</summary>
    [Fact]
    public void InAFightHisGunIsUp()
    {
        StealthDirector director = new(Tuning);
        Post guard = new(1, At(0, 0));
        GuardMind mind = director.Enlist(guard);
        int tick = Run(director, 1, 5);
        Assert.False(mind.GunUp);

        Assert.True(mind.Hear(new StealthStimulus(StealthStimulusKind.Damage, At(0, 30), Player), tick));
        Assert.Equal(StealthTier.Combat, mind.Tier);
        Run(director, tick, tick + 2);
        Assert.True(mind.GunUp, "his gun is low in a fight");
    }

    /// <summary>
    /// A footstep to his right cocks his head, his right ear raised to it, for at least a second; the first guard to hear a shot
    /// puts his hand to his ear as he calls it in, and the next, the base knowing already, does not.
    /// </summary>
    [Fact]
    public void HeCocksHisHeadToAFootstepAndTheFirstToHearAShotReportsIt()
    {
        StealthDirector director = new(Tuning);
        Post guard = new(1, At(0, 0));
        Post friend = new(2, At(40, 0));
        GuardMind mind = director.Enlist(guard);
        GuardMind other = director.Enlist(friend);
        int tick = Run(director, 1, 5);

        Assert.True(mind.Hear(new StealthStimulus(StealthStimulusKind.Noise, At(6, 1), Player, What: HeardEvent.Footstep), tick));
        int heard = tick;
        tick = Run(director, tick, tick + 12);
        BodyGesture listening = mind.GestureAt(tick);
        Assert.Equal(GestureKind.Listen, listening.Kind);
        Assert.True(listening.Side > 0f && listening.HeadRoll > 0.1f, $"his right ear is not up to it: side {listening.Side}, roll {listening.HeadRoll}");
        Assert.Equal(GestureKind.Listen, mind.GestureAt(heard + Tuning.ListenLeastTicks - 8).Kind);
        Assert.True(mind.GestureAt(heard + Tuning.ListenMostTicks + 1).IsNone, "he listens on past four seconds");
        Assert.True(other.GestureAt(tick).IsNone, "a guard who heard nothing listens");

        Assert.True(mind.Hear(new StealthStimulus(StealthStimulusKind.Gunshot, At(0, 60), Player), tick));
        Assert.True(other.Hear(new StealthStimulus(StealthStimulusKind.Gunshot, At(0, 60), Player), tick));
        tick = Run(director, tick, tick + 15);
        Assert.Equal(GestureKind.Radio, mind.GestureAt(tick).Kind);
        Assert.True(mind.GestureAt(tick).Amount > 0.8f, "his hand is not up yet half a second on");
        Assert.NotEqual(GestureKind.Radio, other.GestureAt(tick).Kind);
        Assert.True(mind.GestureAt(tick + Tuning.RadioTicks).IsNone, "his hand stays at his ear");
    }

    /// <summary>
    /// Guards standing at ease on a quiet post break their stance now and again -- never sooner than eight seconds after the last
    /// one ended, about one due moment in three, mostly a shift of weight, to the other leg each time -- and one not at ease never does.
    /// </summary>
    [Fact]
    public void GuardsAtEaseFidgetNowAndAgainAndOthersNever()
    {
        StealthDirector director = new(Tuning);
        List<(Post Guard, GuardMind Mind)> posts = [];
        for (int i = 0; i < 30; i++)
        {
            Post guard = new(i + 1, At(i * 50, 0)) { AtEase = i != 0 };
            posts.Add((guard, director.Enlist(guard)));
        }

        const int Seconds = 240;
        Dictionary<int, List<(int Tick, GestureKind Kind, float Side)>> breaks = [];
        GestureKind[] was = new GestureKind[posts.Count];
        for (int tick = 1; tick < Seconds * StealthTuning.TicksPerSecond; tick++)
        {
            Run(director, tick, tick + 1);
            for (int i = 0; i < posts.Count; i++)
            {
                BodyGesture now = posts[i].Mind.GestureAt(tick);
                if (now.Kind != GestureKind.None && was[i] == GestureKind.None)
                {
                    if (!breaks.TryGetValue(i, out List<(int, GestureKind, float)>? list))
                    {
                        breaks[i] = list = [];
                    }

                    list.Add((tick, now.Kind, now.Side));
                }

                was[i] = now.Kind;
                Assert.Equal(StealthTier.Unaware, posts[i].Mind.Tier);
            }
        }

        Assert.False(breaks.ContainsKey(0), "a guard not at ease fidgeted");
        int all = breaks.Values.Sum(static b => b.Count);
        int shifts = breaks.Values.Sum(static b => b.Count(static g => g.Kind == GestureKind.ShiftWeight));

        // A due moment every fourteen seconds a guard on average, one in three taken and the wait run from its end: some five
        // breaks each in four minutes.
        Assert.InRange(all, 29 * 3, 29 * 8);
        Assert.True(shifts * 2 > all, $"{shifts} of {all} breaks were shifts of weight");
        Assert.Contains(breaks.Values, static b => b.Exists(static g => g.Kind == GestureKind.RubNeck));
        Assert.Contains(breaks.Values, static b => b.Exists(static g => g.Kind == GestureKind.Stretch));
        Assert.True(breaks.Count >= 25, $"only {breaks.Count} of 29 guards ever broke their stance");
        foreach (List<(int Tick, GestureKind Kind, float Side)> list in breaks.Values)
        {
            float side = 0f;
            for (int i = 0; i < list.Count; i++)
            {
                int least = Tuning.IdleBreakLeastTicks + (i == 0 ? 0 : LengthOf(list[i - 1].Kind));
                Assert.True(i == 0 || list[i].Tick - list[i - 1].Tick >= least, $"two breaks {list[i].Tick - (i == 0 ? 0 : list[i - 1].Tick)} ticks apart, the first a {(i == 0 ? default : list[i - 1].Kind)}");
                if (list[i].Kind == GestureKind.ShiftWeight)
                {
                    Assert.NotEqual(side, list[i].Side);
                    side = list[i].Side;
                }
            }
        }
    }

    /// <summary>A guard who walks off in the middle of shifting his weight lets it go over a moment, without a jump; so does one who hears something.</summary>
    [Fact]
    public void WalkingOffOrHearingSomethingEndsHisFidgetingWithoutAJump()
    {
        foreach (bool hears in (ReadOnlySpan<bool>)[false, true])
        {
            StealthDirector director = new(Tuning);
            Post guard = new(7, At(0, 0)) { AtEase = true };
            GuardMind mind = director.Enlist(guard);
            int tick = 1;
            for (; tick < 600 * StealthTuning.TicksPerSecond; tick++)
            {
                Run(director, tick, tick + 1);
                if (mind.GestureAt(tick) is { Kind: GestureKind.ShiftWeight, Amount: >= 1f })
                {
                    break;
                }
            }

            Assert.Equal(GestureKind.ShiftWeight, mind.GestureAt(tick).Kind);
            if (hears)
            {
                Assert.True(mind.Hear(new StealthStimulus(StealthStimulusKind.Gunshot, At(0, 60), Player), tick));
            }
            else
            {
                guard.AtEase = false;
            }

            float before = mind.GestureAt(tick).Amount;
            int release = (int)MathF.Ceiling(BodyGesture.TimesOf(GestureKind.ShiftWeight).Release * StealthTuning.TicksPerSecond);
            int gone = -1;
            for (int i = 1; i <= release + 3; i++)
            {
                Run(director, tick + i, tick + i + 1);
                BodyGesture now = mind.GestureAt(tick + i);
                if (now.Kind != GestureKind.ShiftWeight)
                {
                    // A report of the shot takes the place of his fidgeting only once that is as good as gone.
                    gone = gone < 0 ? i : gone;
                    Assert.True(before < 0.2f || now.Kind == GestureKind.None || hears, $"it stopped dead at {before:0.00}");
                    break;
                }

                Assert.True(before - now.Amount < 0.2f, $"it dropped {before - now.Amount:0.00} in a tick");
                Assert.True(now.Amount <= before + 0.001f, "it came back on");
                before = now.Amount;
            }

            Assert.True(hears || gone > 0, "he goes on shifting his weight as he walks");
        }
    }

    private static Vector3d At(double x, double y) => new(x * Metre, y * Metre, 0.0);

    // The least a break lasts.
    private static int LengthOf(GestureKind kind) => kind switch
    {
        GestureKind.ShiftWeight => Tuning.ShiftWeightLeastTicks,
        GestureKind.RubNeck => Tuning.RubNeckTicks,
        GestureKind.Stretch => Tuning.StretchTicks,
        _ => 0,
    };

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

    private sealed class Post(int id, Vector3d feet) : IStealthAgent
    {
        private int _random = id;

        public int Id { get; } = id;

        public Vector3d Feet { get; set; } = feet;

        public bool Alive { get; set; } = true;

        public bool AtEase { get; set; }

        public bool StandsAtEase => AtEase;

        public Vector3d Forward => new(0.0, 1.0, 0.0);

        public SearchGraph? SearchGraph => null;

        public bool CanBeTakenOver => true;

        public bool Fighting { get; private set; }

        public bool Arrived => false;

        public bool CanSee(Vector3d eye, Vector3d target) => false;

        public void TakeOver() => Fighting = false;

        public void HandBack() => Fighting = false;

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
