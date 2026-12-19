using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Animation;
using Xunit;

namespace OpenIGI.Game.Tests.Stealth;

/// <summary>
/// A guard under fire: four rounds past his head within a second put him down for six; in his fight he gets his head down for a
/// second or two, behind his cover or crouched where he stands; and a round on its own only makes him flinch.
/// </summary>
public sealed class SuppressionTests
{
    private const double Metre = StealthTuning.Metre;
    private const int Player = -1;
    private static readonly StealthTuning Tuning = new();

    /// <summary>The fourth round within a second puts him down, for six seconds from it.</summary>
    [Fact]
    public void FourRoundsWithinASecondPutHimDownForSixSeconds()
    {
        Suppression fire = new(Tuning);

        Assert.False(fire.RoundPast(100));
        Assert.False(fire.RoundPast(109));
        Assert.False(fire.RoundPast(118));
        Assert.False(fire.Active(119));
        Assert.True(fire.RoundPast(127));

        Assert.Equal(127, fire.Since);
        Assert.True(fire.Active(127 + (6 * StealthTuning.TicksPerSecond) - 1));
        Assert.False(fire.Active(127 + (6 * StealthTuning.TicksPerSecond)));
    }

    /// <summary>Four rounds that take a second or more between them do not; nor do any number as far apart.</summary>
    [Fact]
    public void RoundsFurtherApartDoNotPutHimDown()
    {
        Suppression fire = new(Tuning);
        for (int round = 0; round < 12; round++)
        {
            Assert.False(fire.RoundPast(100 + (round * 10)));
        }

        Assert.False(fire.Active(215));
    }

    /// <summary>Rounds in one tick -- a shotgun's blast, a round told of twice -- count as one.</summary>
    [Fact]
    public void RoundsInOneTickAreOneRound()
    {
        Suppression fire = new(Tuning);
        for (int pellet = 0; pellet < 9; pellet++)
        {
            Assert.False(fire.RoundPast(100));
        }

        Assert.False(fire.RoundPast(103));
        Assert.False(fire.RoundPast(106));
        Assert.True(fire.RoundPast(109));
    }

    /// <summary>Once he is down the count starts afresh: it takes as many rounds again to put him down again, and that keeps him down longer.</summary>
    [Fact]
    public void AsManyRoundsAgainKeepHimDownLonger()
    {
        Suppression fire = new(Tuning);
        for (int round = 0; round < 3; round++)
        {
            fire.RoundPast(100 + (round * 3));
        }

        Assert.True(fire.RoundPast(109));
        Assert.False(fire.RoundPast(112));
        Assert.False(fire.RoundPast(115));
        Assert.False(fire.RoundPast(118));
        Assert.True(fire.RoundPast(121));
        Assert.True(fire.Active(121 + Tuning.SuppressedTicks - 1));

        fire.Clear();
        Assert.False(fire.Active(122));
    }

    /// <summary>In the open he crouches where he stands, as behind low cover, his trigger held; and is up once it is over.</summary>
    [Fact]
    public void InTheOpenHeCrouchesWhereHeStandsAndIsUpAgain()
    {
        CoverPeek peek = new(Tuning);
        peek.Duck(10, 45);

        Assert.True(peek.Ducking);
        Assert.False(peek.InCover);
        Assert.True(peek.Hidden(11));
        Assert.Equal(PeekKind.Over, peek.Pose(11).Kind);
        Assert.Equal(1f, peek.Pose(10 + Tuning.PeekMoveTicks).Duck);

        // His head stays down the whole of it, whatever his gun would have him do.
        for (int tick = 11; tick < 55; tick++)
        {
            peek.Update(new PeekSituation(tick, 1f, Reloading: false, tick, 1f));
            Assert.True(peek.Hidden(tick));
        }

        peek.Update(new PeekSituation(55, 1f, Reloading: false, -1, 1f));
        Assert.False(peek.Ducking);
        Assert.Equal(PeekKind.None, peek.Kind);
        Assert.InRange(peek.Pose(55 + (Tuning.PeekMoveTicks / 2)).Duck, 0.3f, 0.7f);
        Assert.Equal(default, peek.Pose(55 + Tuning.PeekMoveTicks));
    }

    /// <summary>Fighting from cover he is kept behind it, and it is still his cover after.</summary>
    [Fact]
    public void BehindCoverHeIsKeptBehindIt()
    {
        CoverPeek peek = new(Tuning);
        peek.Take(PeekKind.Left, 0);
        peek.Update(new PeekSituation(Tuning.PeekWaitTicks, 1f, Reloading: false, -1, 1f));
        Assert.Equal(PeekStance.Out, peek.Stance);

        peek.Duck(40, 45);

        Assert.False(peek.Ducking);
        Assert.True(peek.InCover);
        Assert.Equal(PeekStance.In, peek.Stance);
        Assert.True(peek.Held(84));
        Assert.False(peek.Held(85));
        Assert.Equal(PeekKind.Left, peek.Kind);
    }

    /// <summary>Cover found where he crouched in the open is his to fight from: he does not stand up out of it.</summary>
    [Fact]
    public void CoverFoundWhereHeCrouchedIsHis()
    {
        CoverPeek peek = new(Tuning);
        peek.Duck(10, 30);
        peek.Take(PeekKind.Over, 20);

        Assert.False(peek.Ducking);
        Assert.True(peek.InCover);
        Assert.Equal(PeekStance.In, peek.Stance);
    }

    /// <summary>One round past him in his fight makes him flinch, from the side it came, and no more.</summary>
    [Fact]
    public void ARoundPastHimMakesHimFlinchAndNoMore()
    {
        (GuardMind mind, _) = Fighting();
        mind.Hear(RoundPast(new Vector3d(20 * Metre, 20 * Metre, 0)), 20);

        BodyReaction flinch = mind.ReactionAt(23);
        Assert.Equal(ReactionKind.Flinch, flinch.Kind);
        Assert.True(flinch.Side > 0.5f, "it came from his right");
        Assert.Equal(ReactionKind.None, mind.ReactionAt(20 + Tuning.FlinchTicks).Kind);
        Assert.False(mind.SuppressedAt(21));
        Assert.False(mind.Peek.Ducking);
        Assert.Equal(StealthTier.Combat, mind.Tier);
    }

    /// <summary>
    /// A burst past him in his fight puts him down: he cowers, crouches where he stands for a second or two with his trigger held
    /// and goes nowhere, is up again, and is kept down -- his aim off -- for six seconds from the round that did it.
    /// </summary>
    [Fact]
    public void ABurstPastHimInHisFightPutsHisHeadDown()
    {
        (GuardMind mind, Soldier guard) = Fighting();
        for (int round = 0; round < 4; round++)
        {
            mind.Hear(RoundPast(new Vector3d(0, 20 * Metre, 0)), 20 + (round * 3));
            mind.Think(20 + (round * 3));
        }

        Assert.True(mind.SuppressedAt(30));
        Assert.Equal(ReactionKind.Cower, mind.ReactionAt(32).Kind);
        Assert.True(mind.Peek.Ducking);
        Assert.True(mind.Peek.Hidden(31));
        Assert.Equal("kept down by fire", mind.Reason);

        int up = -1;
        for (int tick = 30; tick <= 29 + Tuning.SuppressedMostCrouchTicks + 1; tick++)
        {
            mind.Think(tick);
            if (up < 0 && !mind.Peek.Ducking)
            {
                up = tick;
            }
        }

        Assert.InRange(up - 29, Tuning.SuppressedLeastCrouchTicks, Tuning.SuppressedMostCrouchTicks);
        Assert.Equal(0, guard.Paths);
        Assert.True(mind.SuppressedAt(29 + Tuning.SuppressedTicks - 1));
        Assert.False(mind.SuppressedAt(29 + Tuning.SuppressedTicks));
    }

    /// <summary>On the move in his fight a burst past him makes him cower, and he keeps his feet: he is kept down all the same.</summary>
    [Fact]
    public void OnTheMoveHeKeepsHisFeet()
    {
        (GuardMind mind, Soldier guard) = Fighting();
        guard.Walking = true;
        for (int round = 0; round < 4; round++)
        {
            mind.Hear(RoundPast(new Vector3d(0, 20 * Metre, 0)), 20 + (round * 3));
        }

        Assert.True(mind.SuppressedAt(30));
        Assert.False(mind.Peek.Ducking);
        Assert.Equal(ReactionKind.Cower, mind.ReactionAt(32).Kind);
    }

    /// <summary>Short of a fight a burst past him has him search for whoever fired, on his feet; he is kept down all the same.</summary>
    [Fact]
    public void ShortOfAFightHeSearchesOnHisFeet()
    {
        (GuardMind mind, _) = Make();
        for (int round = 0; round < 4; round++)
        {
            mind.Hear(RoundPast(new Vector3d(0, 20 * Metre, 0)), 20 + (round * 3));
            mind.Think(20 + (round * 3));
        }

        Assert.Equal(StealthTier.Searching, mind.Tier);
        Assert.True(mind.SuppressedAt(30));
        Assert.False(mind.Peek.Ducking);
        Assert.Equal(default, mind.Peek.Pose(31));
    }

    /// <summary>A round striking right by him in his fight makes him flinch; one striking a way off, or only taken for one past him, puts nobody down.</summary>
    [Fact]
    public void ARoundStrikingByHimMakesHimFlinchAndIsNotCounted()
    {
        (GuardMind far, _) = Fighting();
        far.Hear(new StealthStimulus(StealthStimulusKind.Noise, new Vector3d(0, 8 * Metre, 0), Player, What: HeardEvent.RoundStrike), 20);
        Assert.Equal(ReactionKind.None, far.ReactionAt(23).Kind);

        (GuardMind near, _) = Fighting();
        for (int round = 0; round < 6; round++)
        {
            near.Hear(new StealthStimulus(StealthStimulusKind.Noise, new Vector3d(0, 3 * Metre, 0), Player, What: HeardEvent.RoundStrike), 20 + (round * 3));
            Assert.Equal(ReactionKind.Flinch, near.ReactionAt(21 + (round * 3)).Kind);
        }

        Assert.False(near.SuppressedAt(36));

        (GuardMind taken, _) = Fighting();
        for (int round = 0; round < 6; round++)
        {
            taken.Hear(new StealthStimulus(StealthStimulusKind.NearMiss, new Vector3d(0, 20 * Metre, 0), Player), 20 + (round * 3));
            Assert.Equal(ReactionKind.Flinch, taken.ReactionAt(21 + (round * 3)).Kind);
        }

        Assert.False(taken.SuppressedAt(36));
    }

    private static StealthStimulus RoundPast(Vector3d from) => new(StealthStimulusKind.NearMiss, from, Player, What: HeardEvent.RoundPast);

    // A guard hit by the player, and so in a fight with him.
    private static (GuardMind Mind, Soldier Guard) Fighting()
    {
        (GuardMind mind, Soldier guard) = Make();
        mind.Hear(new StealthStimulus(StealthStimulusKind.Damage, new Vector3d(0, 20 * Metre, 0), Player), 10);
        Assert.Equal(StealthTier.Combat, mind.Tier);
        return (mind, guard);
    }

    private static (GuardMind Mind, Soldier Guard) Make()
    {
        StealthDirector director = new(Tuning);
        Soldier guard = new();
        return (director.Enlist(guard), guard);
    }

    private sealed class Soldier : IStealthAgent
    {
        private int _random = 7;
        private int _engaged = int.MinValue;

        public bool Walking { get; set; }

        public int Paths { get; private set; }

        public int Id => 400;

        public Vector3d Feet => default;

        public bool Alive => true;

        public SearchGraph? SearchGraph => null;

        public Vector3d Forward => new(0.0, 1.0, 0.0);

        public bool CanBeTakenOver => true;

        public bool CanSee(Vector3d eye, Vector3d target) => true;

        public bool Fighting => _engaged != int.MinValue;

        public bool Arrived => true;

        public bool Moving => Walking;

        public void TakeOver() => _engaged = int.MinValue;

        public void HandBack() => _engaged = int.MinValue;

        public void MoveTo(Vector3d point, bool run)
        {
        }

        public void LookAt(Vector3d point, float seconds)
        {
        }

        public void Engage(int humanId) => _engaged = humanId;

        public bool FollowPath(ReadOnlySpan<int> nodeIds)
        {
            Paths++;
            return true;
        }

        public int NextRandom(int bound)
        {
            _random = (_random * 31) + 11;
            return (_random & 0x7FFF) % bound;
        }
    }
}
