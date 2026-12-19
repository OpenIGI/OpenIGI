using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Animation;
using Xunit;

namespace OpenIGI.Game.Tests.Stealth;

/// <summary>What the modern mind shows of itself: filled from the base, written and read back as a co-op client is sent it.</summary>
public sealed class StealthReadoutTests
{
    private const double Metre = StealthTuning.Metre;

    /// <summary>A readout written and read back is the same, to the byte, and its guards are found by id.</summary>
    [Fact]
    public void A_readout_reads_back_as_it_was_written()
    {
        StealthReadout sent = new() { Alert = BaseAlert.Alarm, HasLastKnown = true, LastKnown = new Vector3d(-12345, 67890, 512), LastKnownAge = 95 };
        sent.Add(new StealthGuardReadout(40, StealthTier.Combat, 1f, 0f));
        sent.Add(new StealthGuardReadout(7, StealthTier.Suspicious, 0.4f, -0.83f));
        sent.Seal();

        StealthReadout read = new();
        Assert.True(read.Read(sent.Write()));
        Assert.Equal(sent.Write(), read.Write());
        Assert.Equal(BaseAlert.Alarm, read.Alert);
        Assert.Equal(new Vector3d(-12345, 67890, 512), read.LastKnown);
        Assert.Equal(95, read.LastKnownAge);
        Assert.True(read.TryGet(7, out StealthGuardReadout seven));
        Assert.Equal(StealthTier.Suspicious, seven.Tier);
        Assert.Equal(0.4f, seven.Awareness, 0.005f);
        Assert.Equal(-0.83f, seven.HeadTurn, 0.006f);
        Assert.False(read.TryGet(8, out _));
    }

    /// <summary>A guard's peek from cover is sent with him: its kind, and how far out he is to a sixty-third.</summary>
    [Fact]
    public void A_guards_peek_from_cover_reads_back()
    {
        StealthReadout sent = new() { Alert = BaseAlert.Alert };
        sent.Add(new StealthGuardReadout(3, StealthTier.Combat, 1f, 0f, new BodyPeek(PeekKind.Left, 0.4f)));
        sent.Add(new StealthGuardReadout(9, StealthTier.Combat, 1f, 0f, new BodyPeek(PeekKind.Over, 1f)));
        sent.Seal();

        StealthReadout read = new();
        Assert.True(read.Read(sent.Write()));
        Assert.True(read.TryGet(3, out StealthGuardReadout three));
        Assert.True(read.TryGet(9, out StealthGuardReadout nine));
        Assert.Equal(PeekKind.Left, three.Peek.Kind);
        Assert.Equal(0.4f, three.Peek.Amount, 1f / 126f);
        Assert.Equal(new BodyPeek(PeekKind.Over, 1f), nine.Peek);
    }

    /// <summary>A guard's start at what took him aback is sent with him: its kind, how far in he is and the side it came from.</summary>
    [Fact]
    public void A_guards_start_reads_back()
    {
        StealthReadout sent = new() { Alert = BaseAlert.Calm };
        sent.Add(new StealthGuardReadout(3, StealthTier.Suspicious, 0f, 0f, Reaction: new BodyReaction(ReactionKind.Surprise, 0.6f, -0.5f)));
        sent.Add(new StealthGuardReadout(9, StealthTier.Unaware, 0f, 0f, Reaction: new BodyReaction(ReactionKind.Small, 1f, 1f)));
        sent.Add(new StealthGuardReadout(12, StealthTier.Combat, 1f, 0f, Reaction: new BodyReaction(ReactionKind.Cower, 1f, -1f)));
        sent.Seal();

        StealthReadout read = new();
        Assert.True(read.Read(sent.Write()));
        Assert.True(read.TryGet(3, out StealthGuardReadout three));
        Assert.True(read.TryGet(9, out StealthGuardReadout nine));
        Assert.True(read.TryGet(12, out StealthGuardReadout twelve));
        Assert.Equal(ReactionKind.Surprise, three.Reaction.Kind);
        Assert.Equal(0.6f, three.Reaction.Amount, 1f / 62f);
        Assert.Equal(-0.5f, three.Reaction.Side, 1f / 127f);
        Assert.Equal(new BodyReaction(ReactionKind.Small, 1f, 1f), nine.Reaction);
        Assert.Equal(new BodyReaction(ReactionKind.Cower, 1f, -1f), twelve.Reaction);
        Assert.Equal(default, nine.Peek);
    }

    /// <summary>A guard's look reads back: its turn, how much of it his trunk carries, and the tip of his head.</summary>
    [Fact]
    public void A_guards_look_reads_back()
    {
        StealthReadout sent = new() { Alert = BaseAlert.Calm };
        sent.Add(new StealthGuardReadout(3, StealthTier.Searching, 0f, -0.9f, TrunkTurn: -0.45f, HeadNod: 0.2f));
        sent.Seal();

        StealthReadout read = new();
        Assert.True(read.Read(sent.Write()));
        Assert.True(read.TryGet(3, out StealthGuardReadout three));
        Assert.Equal(-0.9f, three.Look.Turn, 0.006f);
        Assert.Equal(-0.45f, three.Look.Trunk, 0.006f);
        Assert.Equal(0.2f, three.Look.Nod, 0.006f);
    }

    /// <summary>A guard's gesture and how he carries his gun read back, beside his tier.</summary>
    [Fact]
    public void A_guards_gesture_and_his_gun_carried_up_read_back()
    {
        StealthReadout sent = new() { Alert = BaseAlert.Alert };
        sent.Add(new StealthGuardReadout(3, StealthTier.Searching, 0f, 0f, Gesture: new BodyGesture(GestureKind.Radio, 0.6f, 0f), GunUp: true));
        sent.Add(new StealthGuardReadout(9, StealthTier.Unaware, 0f, 0f, Gesture: new BodyGesture(GestureKind.ShiftWeight, 1f, -1f)));
        sent.Add(new StealthGuardReadout(12, StealthTier.Combat, 1f, 0f, Gesture: new BodyGesture(GestureKind.Listen, 0.3f, 1f), GunUp: true));
        sent.Add(new StealthGuardReadout(15, StealthTier.Suspicious, 0.2f, 0f, Gesture: new BodyGesture(GestureKind.Stretch, 1f, 0f)));
        sent.Seal();

        StealthReadout read = new();
        Assert.True(read.Read(sent.Write()));
        Assert.True(read.TryGet(3, out StealthGuardReadout three));
        Assert.True(read.TryGet(9, out StealthGuardReadout nine));
        Assert.True(read.TryGet(12, out StealthGuardReadout twelve));
        Assert.True(read.TryGet(15, out StealthGuardReadout fifteen));
        Assert.Equal((StealthTier.Searching, true, GestureKind.Radio), (three.Tier, three.GunUp, three.Gesture.Kind));
        Assert.Equal(0.6f, three.Gesture.Amount, 0.02f);
        Assert.Equal((StealthTier.Unaware, false), (nine.Tier, nine.GunUp));
        Assert.Equal(new BodyGesture(GestureKind.ShiftWeight, 1f, -1f), nine.Gesture);
        Assert.Equal((StealthTier.Combat, true, GestureKind.Listen, 1f), (twelve.Tier, twelve.GunUp, twelve.Gesture.Kind, twelve.Gesture.Side));
        Assert.Equal((StealthTier.Suspicious, false, GestureKind.Stretch), (fifteen.Tier, fifteen.GunUp, fifteen.Gesture.Kind));
    }

    /// <summary>A calm base sends nothing; bytes that are not a readout are refused and leave it calm.</summary>
    [Fact]
    public void A_calm_base_sends_nothing_and_bad_bytes_are_refused()
    {
        StealthReadout calm = new();
        Assert.Empty(calm.Write());

        StealthReadout read = new() { Alert = BaseAlert.Alert };
        Assert.True(read.Read([]));
        Assert.Equal(BaseAlert.Calm, read.Alert);

        StealthReadout sent = new() { Alert = BaseAlert.Alert };
        sent.Add(new StealthGuardReadout(1, StealthTier.Searching, 0.5f, 0f));
        byte[] bytes = sent.Write();
        Assert.False(read.Read(bytes.AsSpan(0, bytes.Length - 1)));
        bytes[^10] = 9;
        Assert.False(read.Read(bytes));
        Assert.Empty(read.Guards);
        Assert.Equal(BaseAlert.Calm, read.Alert);
    }

    /// <summary>A readout of more guards than fit is cut to the most a snapshot carries.</summary>
    [Fact]
    public void A_readout_never_outgrows_what_a_snapshot_carries()
    {
        StealthReadout sent = new() { Alert = BaseAlert.Alert };
        for (int i = 0; i < 1000; i++)
        {
            sent.Add(new StealthGuardReadout(i, StealthTier.Searching, 0.5f, 0f));
        }

        sent.Seal();
        byte[] bytes = sent.Write();
        Assert.True(bytes.Length <= StealthReadout.MaxBytes);
        StealthReadout read = new();
        Assert.True(read.Read(bytes));
        Assert.True(read.Guards.Count > 200);
    }

    /// <summary>The base lists the guards onto the player, in id order, with what they have and where they last knew him.</summary>
    [Fact]
    public void The_base_lists_the_guards_onto_the_player_in_id_order()
    {
        StealthDirector director = new(new StealthTuning());
        Still far = new(30, new Vector3d(0, 0, 0));
        Still near = new(5, new Vector3d(4 * Metre, 0, 0));
        Still idle = new(12, new Vector3d(-4 * Metre, 0, 0));
        GuardMind farMind = director.Enlist(far);
        GuardMind nearMind = director.Enlist(near);
        director.Enlist(idle);
        director.BeginTick(0);
        Vector3d heard = new(10 * Metre, 0, 0);
        farMind.Hear(new StealthStimulus(StealthStimulusKind.Gunshot, heard, -1), 0);
        nearMind.Observe(new StealthSighting(-1, heard, 6 * Metre, SightZone.Primary, 26 * Metre, 1f, Alive: true), 0);
        for (int tick = 1; tick < 10; tick++)
        {
            director.BeginTick(tick);
            farMind.Think(tick);
            nearMind.Think(tick);
        }

        StealthReadout readout = new();
        director.Fill(readout, -1);
        Assert.Equal([5, 30], readout.Guards.Select(static g => g.GuardId));
        Assert.True(readout.TryGet(5, out StealthGuardReadout seeing) && seeing.Awareness > 0f);
        Assert.True(readout.TryGet(30, out StealthGuardReadout hearing) && hearing.Tier != StealthTier.Unaware);
        Assert.False(readout.TryGet(12, out _));
    }

    /// <summary>
    /// The only guard after the player is killed: the base still remembers where he was, but nobody living is looking for him, so
    /// no last known place is shown -- the base stays on its guard all the same.
    /// </summary>
    [Fact]
    public void No_last_known_place_is_shown_once_nobody_living_is_after_the_player()
    {
        StealthDirector director = new(new StealthTuning());
        Still guard = new(5, new Vector3d(0, 0, 0));
        GuardMind mind = director.Enlist(guard);
        director.BeginTick(0);
        mind.Hear(new StealthStimulus(StealthStimulusKind.Damage, new Vector3d(0, 15 * Metre, 0), -1), 0);

        // He calls it, and the base knows where.
        int told = director.Tuning.DetectionPassTicks + director.Tuning.CallHeardTicks + 1;
        for (int tick = 1; tick <= told; tick++)
        {
            director.BeginTick(tick);
            mind.Think(tick);
        }

        StealthReadout readout = new();
        director.Fill(readout, -1);
        Assert.True(readout.HasLastKnown);

        guard.Alive = false;
        director.BeginTick(told + 1);
        director.Fill(readout, -1);

        Assert.False(readout.HasLastKnown);
        Assert.True(director.TryLastKnown(-1, out _, out _));
    }

    // A guard who stands where he is put.
    private sealed class Still(int id, Vector3d feet) : IStealthAgent
    {
        private int _random = id;

        public int Id { get; } = id;

        public Vector3d Feet { get; } = feet;

        public Vector3d Forward => new(0, 1, 0);

        public bool Alive { get; set; } = true;

        public SearchGraph? SearchGraph => null;

        public bool CanBeTakenOver => true;

        public bool Fighting => false;

        public bool Arrived => false;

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
