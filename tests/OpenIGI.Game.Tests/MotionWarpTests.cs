using OpenIGI.Core.Numerics;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.CloseCombat.Animation;
using OpenIGI.Game.World;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>
/// The warp a paired move's attacker is carried onto its victim by: each axis in step with the take's own motion along it, and
/// the victim left where they stood.
/// </summary>
public sealed class MotionWarpTests
{
    private const float Step = 1f / 30f;

    /// <summary>A take that steps forward and then across carries the forward correction with the step, the sideways with the shuffle.</summary>
    [Fact]
    public void EachAxisIsCarriedAsTheTakeMovesAlongIt()
    {
        MotionWarp warp = MotionWarp.FromPath(
            [new Vector3f(0f, 0f, 0f), new Vector3f(0f, 1f, 0f), new Vector3f(1f, 1f, 0f)],
            [0f, 0f, 0f]);

        WarpWeights half = warp.At(0.5f);
        Assert.Equal(1f, half.Forward, 4);
        Assert.Equal(0f, half.Side, 4);
        Assert.Equal(WarpWeights.Full, warp.At(1f));
        Assert.Equal(WarpWeights.None, warp.At(0f));
    }

    /// <summary>A take that moves almost straight carries both ground axes by the distance gone along its path.</summary>
    [Fact]
    public void AStraightTakeCarriesBothAxesByItsDistance()
    {
        MotionWarp warp = MotionWarp.FromPath(
            [new Vector3f(0f, 0f, 0f), new Vector3f(0.05f, 0.2f, 0f), new Vector3f(0f, 1f, 0f)],
            [0f, 0f, 0f]);

        WarpWeights half = warp.At(0.5f);
        Assert.Equal(half.Forward, half.Side, 4);
        Assert.InRange(half.Forward, 0.2f, 0.21f);
    }

    /// <summary>A take that hardly moves or turns carries its correction evenly through the stretch; one that turns carries the turn with it.</summary>
    [Fact]
    public void AStillTakeIsEvenAndATurningOneCarriesTheTurn()
    {
        Assert.Equal(new WarpWeights(0.3f, 0.3f, 0.3f, 0.3f), MotionWarp.Even.At(0.3f));

        MotionWarp turning = MotionWarp.FromPath([Vector3f.Zero, Vector3f.Zero, Vector3f.Zero], [0f, 0.5f, 0.6f]);
        Assert.Equal(0.5f / 0.6f, turning.At(0.5f).Yaw, 4);
        Assert.Equal(0.5f, turning.At(0.5f).Forward, 4);
    }

    /// <summary>
    /// A victim posed by the takes is held where they stood all through, and the attacker is carried onto the spot the take starts
    /// them from, facing their way, by the end of the pull-in.
    /// </summary>
    [Fact]
    public void TheVictimStaysAndTheAttackerIsCarriedOntoThem()
    {
        Vector3f takeStart = new(0f, (float)WorldUnits.FromMetres(0.6), 0f);
        Victim victim = new(new Vector3d(400.0, 3000.0, 0.0), facing: 0.3f, takeStart);
        Vector3d own = Vector3d.Zero;
        CloseCombatDriver driver = new();
        driver.Begin(new CloseCombatOffer(victim, CloseCombatMove.Choke, CloseCombatMove.NeckSnap), lethal: false);

        float facing = 0.1f;
        for (int tick = 0; tick < 200 && driver.Clock is { Phase: CloseCombatPhase.Align }; tick++)
        {
            driver.Tick(Step, own, facing);
            Assert.Equal(victim.Start, victim.Held.Position);
        }

        (Vector3d offset, float turn) = driver.Carry!.Value;
        Vector3f start = CloseCombatFrame.ToWorld(0.3f, takeStart);
        Assert.Equal(400.0 - start.X, own.X + offset.X, 2);
        Assert.Equal(3000.0 - start.Y, own.Y + offset.Y, 2);
        Assert.Equal(0.2f, turn, 4);
        Assert.Equal(own.X + offset.X, victim.Held.Attacker.X, 2);
        Assert.Equal(0.3f, victim.Held.AttackerFacing, 4);
    }

    /// <summary>The knockout uses the current pelvis displacement for both bodies, even on a diagonal entry.</summary>
    [Fact]
    public void TheKnockOutCarriesBothBodiesOnTheSameSample()
    {
        Vector3f separation = new(1600f, 2300f, 0f);
        Victim victim = new(new Vector3d(300.0, 3300.0, 0.0), 0.8f, separation);
        CloseCombatDriver driver = new();
        driver.Begin(new CloseCombatOffer(victim, CloseCombatMove.KnockOut, CloseCombatMove.KnockOut), lethal: false);
        for (int tick = 0; tick < 60; tick++)
        {
            driver.Tick(Step, Vector3d.Zero, -0.3f);
            CloseCombatClock clock = Assert.IsType<CloseCombatClock>(driver.Clock);
            Vector3f relative = separation - victim.TakeTravel(clock);
            Vector3f world = CloseCombatFrame.ToWorld(victim.Facing, relative);
            Assert.Equal(victim.Start.X, victim.Held.Attacker.X + world.X, 2);
            Assert.Equal(victim.Start.Y, victim.Held.Attacker.Y + world.Y, 2);
            if (clock.Phase != CloseCombatPhase.Align)
            {
                (Vector3d offset, float turn) = driver.Carry!.Value;
                Assert.Equal(victim.Held.Attacker, offset);
                Assert.Equal(victim.Facing, turn - 0.3f, 5);
            }
        }
    }

    private sealed class Victim(Vector3d start, float facing, Vector3f takeStart) : ICloseCombatTarget
    {
        public Vector3d Start { get; } = start;

        public CloseCombatHold Held { get; private set; }

        public int Id => 3;

        public Vector3d Position => Start;

        public float Facing { get; } = facing;

        public bool IsDown => false;

        public bool IsExempt => false;

        public bool PoseAllows => true;

        public Vector3f? TakeStart(CloseCombatMove move) => takeStart;

        public Vector3f TakeTravel(CloseCombatClock clock) => new(100f * clock.Progress, 500f * clock.Progress, 0f);

        public void Seize(CloseCombatMove move)
        {
        }

        public void Hold(in CloseCombatHold hold) => Held = hold;

        public void Finish(CloseCombatOutcome outcome, CloseCombatMove move, Vector3d attacker)
        {
        }

        public void Free()
        {
        }
    }
}
