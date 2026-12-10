using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai.Stealth;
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
        bytes[^3] = 9;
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
        Assert.True(read.Guards.Count > 250);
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

    // A guard who stands where he is put.
    private sealed class Still(int id, Vector3d feet) : IStealthAgent
    {
        private int _random = id;

        public int Id { get; } = id;

        public Vector3d Feet { get; } = feet;

        public Vector3d Forward => new(0, 1, 0);

        public bool Alive => true;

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
