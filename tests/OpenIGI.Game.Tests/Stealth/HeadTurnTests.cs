using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Animation;
using OpenIGI.Game.Igi1.Ai;
using Xunit;

namespace OpenIGI.Game.Tests.Stealth;

/// <summary>
/// A guard's look: glances of his own while nothing is on his mind, toward what he heard while he goes to see, his head leading
/// his body round while he looks about, and never faster than a head turns.
/// </summary>
public sealed class HeadTurnTests
{
    private const double Metre = StealthTuning.Metre;
    private const int Player = -1;
    private const int Second = StealthTuning.TicksPerSecond;

    /// <summary>A positive glance turns the eye to the right: facing north, toward the east.</summary>
    [Fact]
    public void A_positive_eye_turn_looks_to_the_right()
    {
        Matrix3f turned = Igi1HumanAi.TurnedBy(0.5f, Matrix3f.Identity);
        Assert.True(turned.M12 > 0.4f, $"facing north, a turn of 0.5 looks along ({turned.M12:F2}, {turned.M22:F2})");
    }

    /// <summary>
    /// A noise to his right turns his head right, a little at a time, as far as he looks without turning his body; his trunk comes
    /// after it, slower, and only for what lies past its reach.
    /// </summary>
    [Fact]
    public void A_noise_to_his_right_turns_his_head_right_and_his_trunk_after_it()
    {
        StealthTuning tuning = new();
        StealthDirector director = new(tuning);
        Sentry sentry = new() { OnLevelBusiness = true };
        GuardMind mind = director.Enlist(sentry);
        director.BeginTick(0);
        mind.Think(0);
        Assert.Equal(0f, mind.HeadTurn);

        sentry.OnLevelBusiness = false;
        mind.Hear(new StealthStimulus(StealthStimulusKind.Noise, new Vector3d(10 * Metre, 2 * Metre, 0), Player), 1);
        float last = mind.HeadTurn;
        for (int tick = 1; tick < Second; tick++)
        {
            director.BeginTick(tick);
            mind.Think(tick);
            Assert.True(MathF.Abs(mind.HeadTurn - last) <= (tuning.InvestigateLook.HeadSpeed / Second) + 1e-6f, "the head snapped round");
            Assert.True(mind.Look.Trunk <= mind.HeadTurn + 1e-6f, "the trunk went round ahead of the head");
            last = mind.HeadTurn;
        }

        Assert.NotEqual(StealthTier.Unaware, mind.Tier);
        Assert.Equal(tuning.HeadGlanceLimit, mind.HeadTurn, 1e-4f);
        Assert.Equal(tuning.HeadGlanceLimit - tuning.InvestigateLook.TrunkDead, mind.Look.Trunk, 1e-3f);
    }

    /// <summary>
    /// With nothing on his mind he glances about: here and there to both sides and up and down, each glance held a while, never
    /// past what a calm glance goes to -- and the same every time the game is played the same.
    /// </summary>
    [Fact]
    public void With_nothing_on_his_mind_he_glances_about()
    {
        StealthTuning tuning = new();
        LookMode calm = tuning.CalmLook;
        List<BodyLook> first = Watched(tuning, new Sentry(), 20 * Second, out GuardMind mind);
        List<BodyLook> again = Watched(tuning, new Sentry(), 20 * Second, out _);

        Assert.Equal(StealthTier.Unaware, mind.Tier);
        Assert.Equal(first, again);
        Assert.True(first.Max(static l => l.Turn) > 0.1f && first.Min(static l => l.Turn) < -0.1f, "he looked to one side only");
        Assert.True(first.Max(static l => l.Nod) > 0.02f && first.Min(static l => l.Nod) < -0.02f, "he looked neither up nor down");
        Assert.All(first, l => Assert.InRange(l.Turn, -calm.Across - 1e-6f, calm.Across + 1e-6f));
        Assert.All(first, l => Assert.InRange(l.Nod, calm.Down - 1e-6f, calm.Up + 1e-6f));

        // A calm glance is within his trunk's reach wherever it goes: only his head turns for it.
        Assert.All(first, static l => Assert.Equal(0f, l.Trunk));

        // He holds each for a second or two: some ten to twenty of them in twenty seconds, and his head still between them.
        int moves = 0, rests = 0;
        for (int i = 1; i < first.Count; i++)
        {
            float step = MathF.Abs(first[i].Turn - first[i - 1].Turn);
            Assert.True(step <= (calm.HeadSpeed / Second) + 1e-6f, "the head snapped round");
            bool moving = step > 0f;
            moves += moving && (i < 2 || first[i - 1].Turn == first[i - 2].Turn) ? 1 : 0;
            rests += moving ? 0 : 1;
        }

        Assert.InRange(moves, 8, 21);
        Assert.True(rests > first.Count / 2, $"his head was still for {rests} ticks of {first.Count}");
    }

    /// <summary>A guard about the level's own business keeps his head as the level has it.</summary>
    [Fact]
    public void About_the_levels_own_business_he_keeps_his_head_still()
    {
        List<BodyLook> looks = Watched(new StealthTuning(), new Sentry { OnLevelBusiness = true }, 10 * Second, out _);

        Assert.All(looks, static l => Assert.True(l.IsNone));
    }

    /// <summary>
    /// Looking about a place, his head goes round first and his body turns after it; as his body comes round, his head gives
    /// back what his body took, and never turns past where it was looking.
    /// </summary>
    [Fact]
    public void Looking_about_his_head_leads_his_body_round()
    {
        StealthTuning tuning = new();
        StealthDirector director = new(tuning);
        Sentry sentry = new() { Arrived = true, Turns = true };
        GuardMind mind = director.Enlist(sentry);
        director.BeginTick(0);
        mind.Hear(new StealthStimulus(StealthStimulusKind.Noise, new Vector3d(0, 0.5 * Metre, 0), Player), 0);
        int led = 0, turns = 0;
        for (int tick = 1; tick < 12 * Second; tick++)
        {
            float before = mind.HeadTurn;
            int looks = sentry.Looks;
            director.BeginTick(tick);
            mind.Think(tick);
            if (mind.Step != StealthStep.LookAround || sentry.Looks == looks)
            {
                continue;
            }

            // The tick his body was turned: his head was already on its way there, and is no farther off it now.
            turns++;
            led += sentry.LastSide != 0 && MathF.Sign(before) == sentry.LastSide ? 1 : 0;

            // One more tick, for his mind to find his body turned.
            director.BeginTick(++tick);
            mind.Think(tick);
            Assert.True(MathF.Abs(mind.HeadTurn) <= MathF.Abs(before) + (tuning.InvestigateLook.HeadSpeed / Second) + 1e-6f);
        }

        Assert.True(turns >= 2, $"his body turned {turns} times");
        Assert.Equal(turns, led);
    }

    // What a guard's look is, tick by tick, left to himself.
    private static List<BodyLook> Watched(StealthTuning tuning, Sentry sentry, int ticks, out GuardMind mind)
    {
        StealthDirector director = new(tuning);
        mind = director.Enlist(sentry);
        List<BodyLook> looks = [];
        for (int tick = 0; tick < ticks; tick++)
        {
            director.BeginTick(tick);
            mind.Think(tick);
            looks.Add(mind.Look);
        }

        return looks;
    }

    // A guard standing at the origin facing north, who arrives wherever he is sent at once.
    private sealed class Sentry : IStealthAgent
    {
        private int _random = 5;

        public int Id => 7;

        public Vector3d Feet => default;

        public Vector3d Forward { get; private set; } = new(0, 1, 0);

        public bool Alive => true;

        public SearchGraph? SearchGraph => null;

        public bool OnLevelBusiness { get; set; }

        public bool CanBeTakenOver => !OnLevelBusiness;

        public bool Fighting => false;

        public bool Arrived { get; init; }

        // Whether he turns to face what he is told to look at, as a body does.
        public bool Turns { get; init; }

        public int Looks { get; private set; }

        // Which side of him the last place he was told to look at lay: one to his right, minus one to his left.
        public int LastSide { get; private set; }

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
            Looks++;
            double right = (point.X * Forward.Y) - (point.Y * Forward.X);
            LastSide = Math.Abs(right) < 0.05 * Metre ? 0 : Math.Sign(right);
            double length = Math.Sqrt((point.X * point.X) + (point.Y * point.Y));
            if (Turns && length > 0.0)
            {
                Forward = new Vector3d(point.X / length, point.Y / length, 0);
            }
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
