using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Igi1.Ai;
using Xunit;

namespace OpenIGI.Game.Tests.Stealth;

/// <summary>A guard's head: toward what he heard, swept about while he looks, never faster than a head turns, and straight while unaware.</summary>
public sealed class HeadTurnTests
{
    private const double Metre = StealthTuning.Metre;
    private const int Player = -1;

    /// <summary>A positive glance turns the eye to the right: facing north, toward the east.</summary>
    [Fact]
    public void A_positive_eye_turn_looks_to_the_right()
    {
        Matrix3f turned = Igi1HumanAi.TurnedBy(0.5f, Matrix3f.Identity);
        Assert.True(turned.M12 > 0.4f, $"facing north, a turn of 0.5 looks along ({turned.M12:F2}, {turned.M22:F2})");
    }

    /// <summary>A noise to his right turns his head right, a little at a time, no farther than a glance goes.</summary>
    [Fact]
    public void A_noise_to_his_right_turns_his_head_right_no_faster_than_a_head_turns()
    {
        StealthTuning tuning = new();
        StealthDirector director = new(tuning);
        Sentry sentry = new();
        GuardMind mind = director.Enlist(sentry);
        director.BeginTick(0);
        mind.Think(0);
        Assert.Equal(0f, mind.HeadTurn);

        mind.Hear(new StealthStimulus(StealthStimulusKind.Noise, new Vector3d(10 * Metre, 2 * Metre, 0), Player), 1);
        float last = 0f;
        for (int tick = 1; tick < 30; tick++)
        {
            director.BeginTick(tick);
            mind.Think(tick);
            Assert.True(mind.HeadTurn - last <= tuning.HeadTurnPerTick + 1e-6f, "the head snapped round");
            last = mind.HeadTurn;
        }

        Assert.NotEqual(StealthTier.Unaware, mind.Tier);
        Assert.InRange(mind.HeadTurn, 1.0f, tuning.HeadGlanceLimit + 1e-6f);
    }

    /// <summary>Looking about, his head sweeps both ways, no farther than the sweep.</summary>
    [Fact]
    public void Looking_about_his_head_sweeps_both_ways()
    {
        StealthTuning tuning = new();
        StealthDirector director = new(tuning);
        Sentry sentry = new() { Arrived = true };
        GuardMind mind = director.Enlist(sentry);
        director.BeginTick(0);
        mind.Hear(new StealthStimulus(StealthStimulusKind.Noise, new Vector3d(0, 0.5 * Metre, 0), Player), 0);
        float most = 0f, least = 0f;
        for (int tick = 1; tick < 30 * 12; tick++)
        {
            director.BeginTick(tick);
            mind.Think(tick);
            if (mind.Step == StealthStep.LookAround)
            {
                most = Math.Max(most, mind.HeadTurn);
                least = Math.Min(least, mind.HeadTurn);
            }
        }

        Assert.True(most > 0.8f && least < -0.8f, $"swept {least:F2} to {most:F2}");
        Assert.True(most <= tuning.HeadSweep + 1e-6f && least >= -tuning.HeadSweep - 1e-6f);
    }

    // A guard standing at the origin facing north, who arrives wherever he is sent at once.
    private sealed class Sentry : IStealthAgent
    {
        private int _random = 5;

        public int Id => 7;

        public Vector3d Feet => default;

        public Vector3d Forward => new(0, 1, 0);

        public bool Alive => true;

        public SearchGraph? SearchGraph => null;

        public bool CanBeTakenOver => true;

        public bool Fighting => false;

        public bool Arrived { get; init; }

        public bool CanSee(Vector3d eye, Vector3d target) => true;

        public void TakeOver()
        {
        }

        public void HandBack()
        {
        }

        public void MoveTo(Vector3d point, bool run)
        {
        }

        public void LookAt(Vector3d point, float seconds)
        {
        }

        public void Engage(int humanId)
        {
        }

        public int NextRandom(int bound)
        {
            _random = (_random * 31) + 11;
            return (_random & 0x7FFF) % bound;
        }
    }
}
