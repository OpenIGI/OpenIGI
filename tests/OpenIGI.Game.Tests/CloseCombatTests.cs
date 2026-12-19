using OpenIGI.Core.Numerics;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.CloseCombat.Front;
using OpenIGI.Game.Weapons;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>Moves made on a victim from behind: which move is made, when one may start, and the clock that runs it.</summary>
public sealed class CloseCombatTests
{
    private const double Metre = 4096.0;

    /// <summary>What is in hand picks the move, and asking for the kill changes only the moves that have one.</summary>
    [Theory]
    [InlineData(null, false, CloseCombatMove.Choke)]
    [InlineData(null, true, CloseCombatMove.NeckSnap)]
    [InlineData(WeaponCategory.Garrote, false, CloseCombatMove.Garrote)]
    [InlineData(WeaponCategory.Garrote, true, CloseCombatMove.Garrote)]
    [InlineData(WeaponCategory.Knife, false, CloseCombatMove.None)]
    [InlineData(WeaponCategory.Knife, true, CloseCombatMove.None)]
    [InlineData(WeaponCategory.Pistol, false, CloseCombatMove.KnockOut)]
    [InlineData(WeaponCategory.Gun, true, CloseCombatMove.NeckSnap)]
    [InlineData(WeaponCategory.Grenade, false, CloseCombatMove.None)]
    [InlineData(WeaponCategory.Medipack, false, CloseCombatMove.None)]
    public void TheHeldItemPicksTheMove(WeaponCategory? held, bool lethal, CloseCombatMove expected) =>
        Assert.Equal(expected, CloseCombatSelection.Select(held, lethal));

    /// <summary>The choke and the knock-out leave the victim alive; every other move kills.</summary>
    [Fact]
    public void OnlyTheChokeAndTheBlowAreNonLethal()
    {
        Assert.Equal(CloseCombatOutcome.Unconscious, CloseCombatSelection.OutcomeOf(CloseCombatMove.Choke));
        Assert.Equal(CloseCombatOutcome.Unconscious, CloseCombatSelection.OutcomeOf(CloseCombatMove.KnockOut));
        Assert.Equal(CloseCombatOutcome.Dead, CloseCombatSelection.OutcomeOf(CloseCombatMove.Garrote));
        Assert.Equal(CloseCombatOutcome.Dead, CloseCombatSelection.OutcomeOf(CloseCombatMove.NeckSnap));
    }

    /// <summary>The cone behind is 45 degrees either side of straight behind.</summary>
    [Theory]
    [InlineData(0.0, true)]
    [InlineData(40.0, true)]
    [InlineData(-40.0, true)]
    [InlineData(50.0, false)]
    [InlineData(90.0, false)]
    [InlineData(180.0, false)]
    public void TheAttackerMustStandWithinFortyFiveDegreesOfBehind(double degreesOffBehind, bool behind)
    {
        // Facing 0 looks along +Y, so straight behind is -Y.
        double angle = degreesOffBehind * Math.PI / 180.0;
        Vector3d point = new(Math.Sin(angle) * Metre, -Math.Cos(angle) * Metre, 0.0);

        Assert.Equal(behind, CloseCombatReach.IsBehind(point, Vector3d.Zero, facing: 0f));
    }

    /// <summary>A free attacker a metre straight behind a standing victim, with nothing between, may start.</summary>
    [Fact]
    public void AnAttackerJustBehindMayStart() =>
        Assert.Equal(CloseCombatRefusal.None, Check(Behind(1.0)));

    /// <summary>Each refusal is reported, and the first failing test is the one named.</summary>
    [Fact]
    public void RefusalsComeInCheckOrder()
    {
        Assert.Equal(CloseCombatRefusal.AttackerBusy, Check(Behind(1.0) with { FreeOnFeet = false }, victimDown: true));
        Assert.Equal(CloseCombatRefusal.HandsBusy, Check(Behind(1.0) with { HandsFree = false }));
        Assert.Equal(CloseCombatRefusal.VictimDown, Check(Behind(1.0), victimDown: true));
        Assert.Equal(CloseCombatRefusal.OutOfReach, Check(Behind(2.0)));
        Assert.Equal(CloseCombatRefusal.OutOfReach, Check(Behind(1.0), clear: false));
        Assert.Equal(CloseCombatRefusal.UnevenGround, Check(Behind(1.0) with { Position = new Vector3d(0.0, -Metre, 0.5 * Metre) }));
        Assert.Equal(CloseCombatRefusal.NotBehind, Check(Behind(1.0) with { Position = new Vector3d(0.0, Metre, 0.0) }));
    }

    /// <summary>A clock run in small steps passes every moment once, in order, and ends with the attacker in control.</summary>
    [Fact]
    public void TheClockPassesEveryMomentOnceInOrder()
    {
        CloseCombatClock clock = new(CloseCombatMove.Garrote);
        List<CloseCombatMoments> seen = [];
        for (int step = 0; step < 1000 && clock.Phase != CloseCombatPhase.Done; step++)
        {
            CloseCombatMoments moments = clock.Advance(1f / 60f);
            foreach (CloseCombatMoments moment in Enum.GetValues<CloseCombatMoments>())
            {
                if (moment != CloseCombatMoments.None && moments.HasFlag(moment))
                {
                    seen.Add(moment);
                }
            }
        }

        Assert.Equal(
            [CloseCombatMoments.Grabbed, CloseCombatMoments.Noise, CloseCombatMoments.Limp, CloseCombatMoments.Control, CloseCombatMoments.Finished],
            seen);
        Assert.True(clock.AttackerControls);
    }

    /// <summary>One step longer than the whole move passes every moment at once.</summary>
    [Fact]
    public void OneLongStepPassesEveryMoment()
    {
        CloseCombatClock clock = new(CloseCombatMove.KnockOut);

        CloseCombatMoments moments = clock.Advance(60f);

        Assert.Equal(
            CloseCombatMoments.Grabbed | CloseCombatMoments.Noise | CloseCombatMoments.Limp | CloseCombatMoments.Control | CloseCombatMoments.Finished,
            moments);
        Assert.Equal(CloseCombatPhase.Done, clock.Phase);
    }

    /// <summary>A clock restored past the noise does not make it again.</summary>
    [Fact]
    public void ARestoredClockDoesNotRepeatPastMoments()
    {
        CloseCombatClock clock = new(CloseCombatMove.Choke);
        clock.Restore(CloseCombatPhase.Hold, 0.5f);

        CloseCombatMoments moments = clock.Advance(0.01f);

        Assert.Equal(CloseCombatMoments.None, moments);
        Assert.Equal(1f, clock.AlignWeight);
    }

    /// <summary>A choke's kill is refused until enough presses are in; then it ends the hold at once as a neck break.</summary>
    [Fact]
    public void AChokePressedFarEnoughCanBeFinishedLethally()
    {
        CloseCombatClock clock = new(CloseCombatMove.Choke);
        clock.Restore(CloseCombatPhase.Hold, 0.5f, CloseCombatClock.KillAllowedPresses - 1);
        Assert.False(clock.TryFinishLethally());

        Assert.True(clock.Press());
        Assert.True(clock.TryFinishLethally());
        CloseCombatMoments moments = clock.Advance(1f / 30f);

        Assert.Equal(CloseCombatMove.NeckSnap, clock.Move);
        Assert.True(moments.HasFlag(CloseCombatMoments.Limp));
        Assert.Equal(CloseCombatOutcome.Dead, CloseCombatSelection.OutcomeOf(clock.Move));
    }

    /// <summary>A choke's hold goes round for as long as no one presses, and the presses, not the time, put the victim out.</summary>
    [Fact]
    public void AChokeIsPutOutByPressesNotTime()
    {
        CloseCombatClock clock = new(CloseCombatMove.Choke);
        clock.Restore(CloseCombatPhase.Hold, 0f);

        CloseCombatMoments waited = clock.Advance(60f);
        Assert.Equal(CloseCombatPhase.Hold, clock.Phase);
        Assert.False(waited.HasFlag(CloseCombatMoments.Limp));

        for (int press = 0; press < CloseCombatClock.ChokePresses; press++)
        {
            Assert.True(clock.Press());
        }

        Assert.False(clock.Press());
        Assert.Equal(1f, clock.PressProgress);
        CloseCombatMoments moments = clock.Advance(CloseCombatTiming.Of(CloseCombatMove.Choke).HoldSeconds);
        Assert.True(moments.HasFlag(CloseCombatMoments.Limp));
        Assert.Equal(CloseCombatMove.Choke, clock.Move);
    }

    private static CloseCombatAttacker Behind(double metres) =>
        new(new Vector3d(0.0, -metres * Metre, 0.0), FreeOnFeet: true, HandsFree: true);

    /// <summary>The garrote is made close by under 1.8 m, lunged from further back as far as the lunge's take starts its victim.</summary>
    [Fact]
    public void TheGarroteIsLungedFromFurtherBack()
    {
        Assert.Equal(CloseCombatMove.Garrote, CloseCombatTiming.GarroteAt(1.2));
        Assert.Equal(CloseCombatMove.GarroteLunge, CloseCombatTiming.GarroteAt(2.2));
        Assert.True(CloseCombatMove.GarroteLunge.EndsInDrag());
        Assert.Equal(CloseCombatOutcome.Dead, CloseCombatSelection.OutcomeOf(CloseCombatMove.GarroteLunge));
        Assert.Equal(GarroteTake.Lunge.StartMetres, CloseCombatTiming.ReachMetresOf(CloseCombatMove.Garrote));

        CloseCombatTiming lunge = CloseCombatTiming.Of(CloseCombatMove.GarroteLunge);
        float total = lunge.AlignSeconds + lunge.HoldSeconds + lunge.ReleaseSeconds;
        Assert.Equal(GarroteTake.Lunge.Seconds, total, 3);
        Assert.Equal(GarroteTake.Lunge.KillFraction * GarroteTake.Lunge.Seconds, lunge.AlignSeconds + lunge.HoldSeconds, 3);
    }

    /// <summary>A moment of a move packs into a snapshot's 16 bits and back, and nought is no move.</summary>
    [Fact]
    public void AMomentOfAMovePacksAndUnpacks()
    {
        foreach (CloseCombatMove move in Enum.GetValues<CloseCombatMove>().Where(static move => move != CloseCombatMove.None))
        {
            foreach (CloseCombatPhase phase in new[] { CloseCombatPhase.Align, CloseCombatPhase.Hold, CloseCombatPhase.Release })
            {
                ushort packed = new CloseCombatShown(move, phase, 0.37f).Pack();
                Assert.NotEqual(0, packed);
                CloseCombatShown back = Assert.NotNull(CloseCombatShown.Unpack(packed));
                Assert.Equal(move, back.Move);
                Assert.Equal(phase, back.Phase);
                Assert.Equal(0.37f, back.Progress, 0.005f);
                Assert.Null(back.Take);
            }
        }

        foreach (string take in FrontTakes.Names.Append(CoupDeGrace.Take))
        {
            CloseCombatShown back = Assert.NotNull(CloseCombatShown.Unpack(CloseCombatShown.OfTake(take, 0.37f).Pack()));
            Assert.Equal(take, back.Take);
            Assert.Equal(0.37f, back.Progress, 0.005f);
        }

        Assert.Null(CloseCombatShown.Unpack(0));
        // Retired move 5 leaves its snapshot tags unused. The lunge retains its original id.
        Assert.Null(CloseCombatShown.Unpack(0x0D00));
        Assert.Null(CloseCombatShown.Unpack(0x0E00));
        Assert.Null(CloseCombatShown.Unpack(0x0F00));
        Assert.Equal(CloseCombatMove.GarroteLunge, CloseCombatShown.Unpack(0x1000)?.Move);
        Assert.Null(CloseCombatShown.Unpack(0xFF00));
    }

    /// <summary>The move's frame turns as a body is drawn turned, at every facing, not only at nought.</summary>
    [Theory]
    [InlineData(0f)]
    [InlineData(0.9f)]
    [InlineData(-2.4f)]
    [InlineData(3.1f)]
    public void TheMovesFrameTurnsAsABodyIsDrawn(float facing)
    {
        Vector3f local = new(0.3f, 1.2f, 0.4f);
        Vector3f drawn = Matrix3f.RotationZ(facing).Transposed().Transform(local);
        Vector3f world = CloseCombatFrame.ToWorld(facing, local);
        Assert.Equal(drawn.X, world.X, 0.0001f);
        Assert.Equal(drawn.Y, world.Y, 0.0001f);
        Vector3f back = CloseCombatFrame.ToLocal(facing, world);
        Assert.Equal(local.X, back.X, 0.0001f);
        Assert.Equal(local.Y, back.Y, 0.0001f);

        // Forward is a soldier's forward.
        Vector3f ahead = CloseCombatFrame.ToWorld(facing, new Vector3f(0f, 1f, 0f));
        Assert.Equal(-MathF.Sin(facing), ahead.X, 0.0001f);
        Assert.Equal(MathF.Cos(facing), ahead.Y, 0.0001f);
    }

    private static CloseCombatRefusal Check(CloseCombatAttacker attacker, bool victimDown = false, bool clear = true)
    {
        CloseCombatVictim victim = new(Vector3d.Zero, Facing: 0f, Down: victimDown, Exempt: false, PoseAllows: true);
        return CloseCombatReach.Check(attacker, victim, (_, _) => clear);
    }
}
