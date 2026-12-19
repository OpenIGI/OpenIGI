using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Animation;
using OpenIGI.Game.Animation.Ik;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.Ai;

/// <summary>The bodies' IK, stepped once a tick: the ground under each foot found, and the body told it.</summary>
public sealed partial class SoldierSimulation
{
    // The simulation's tick, in seconds.
    private const float IkTickSeconds = 1f / 30f;

    /// <summary>Steps a body one tick: its clips, then its IK.</summary>
    /// <param name="view">The body.</param>
    /// <param name="standing">Whether it stands on the ground.</param>
    /// <param name="near">Where the player is, in world units.</param>
    internal void TickBody(SoldierView view, bool standing, Vector3d near)
    {
        view.Tick();
        StepBodyIk(view, standing, near);
    }

    // The clip a soldier's gun is carried up at the shoulder by: his body's own standing aim, while it stands or walks plainly;
    // and, the gun up already, while his body brings it up to fire, which it then need not be seen doing again. None in any
    // other state, which has the body's whole clip to itself.
    private static int ShoulderedClip(Igi1HumanAi brain, SoldierView view) =>
        brain.CombatState is HumanSoldierStates.StandState or HumanSoldierStates.WalkState or HumanSoldierStates.ForwardState
            or HumanSoldierStates.FastForwardState or HumanSoldierStates.RunState
            || (brain.CombatState == HumanSoldierStates.RackState && view.GunUp > 0f)
            ? brain.Body.StateTable.AnimationOf(HumanSoldierStates.ReadyState)
            : -1;

    /// <summary>Steps a body's IK one tick. <b>Not retail.</b></summary>
    /// <param name="view">The body.</param>
    /// <param name="standing">Whether it stands on the ground: not in the air, not staged in a scene.</param>
    /// <param name="near">Where the player is, in world units: a body far from them is left as its clips pose it.</param>
    /// <remarks>
    /// Near the player, three short casts a body: one under its middle, for its own ground, and one under each foot as the clip places
    /// it; each foot is put on its ground as far above or below the body's own as it is found. Farther off, the one under its middle
    /// alone, both feet held on that ground: they still plant and step as it turns, at a third of the cost.
    /// </remarks>
    internal void StepBodyIk(SoldierView view, bool standing, Vector3d near)
    {
        bool on = GameplayCVars.BodyIk.Value;
        Matrix3f o = view.Orientation;
        double metre = WorldScene.UnitsPerMetre;
        BodyFrame facing = new(new Vector3f(o.M11, o.M21, o.M31), new Vector3f(o.M12, o.M22, o.M32), new Vector3f(o.M13, o.M23, o.M33), (float)metre);
        Vector3d at = view.Position;
        bool alive = on && standing && !view.IsDead && !view.IsPoseBorrowed;
        bool close = (at - near).Length <= IkTuning.FarthestBody * metre;

        // The feet are held in the drawn hips' frame, which comes round after the facing for the feet to step through the turn. The
        // turn costs no casts, so it is drawn at any distance: a guard snapped round is seen coming round however far away he is.
        BodyFrame frame = view.TurnAfterFacing(facing, alive, IkTickSeconds);
        BodyPlacement placement = new(at, frame, 0f);
        if (!alive || view.Rig() is not { } rig || _context.GroundUnder(at.X, at.Y, at.Z) is not { } body)
        {
            view.StepIk(on, grounded: false, placement, FootGround.None, FootGround.None, IkTickSeconds);
            return;
        }

        // The pose has the hips at its origin and its ground the clip's root height below them; it is drawn with that ground on
        // the body's own.
        float rootHeight = view.RootSample.Z;
        placement = new BodyPlacement(new Vector3d(at.X, at.Y, body.Height + rootHeight), frame, -rootHeight);
        BonePose clip = view.ClipPose();
        view.StepIk(
            on,
            grounded: true,
            placement,
            close ? GroundUnderFoot(clip, rig.LeftLeg, placement, body.Height) : Level,
            close ? GroundUnderFoot(clip, rig.RightLeg, placement, body.Height) : Level,
            IkTickSeconds);
    }

    // The ground under a foot where the clip places it, measured from the body's own ground, its normal in the body's frame.
    private FootGround GroundUnderFoot(BonePose clip, LimbChain leg, in BodyPlacement placement, double bodyGround)
    {
        Vector3d foot = placement.ToWorld(clip.Positions[leg.End]);
        if (_context.GroundUnder(foot.X, foot.Y, bodyGround) is not { } ground)
        {
            return FootGround.None;
        }

        BodyFrame f = placement.Frame;
        Vector3f n = ground.Normal;
        return new FootGround(
            true,
            (float)(ground.Height - bodyGround),
            new Vector3f(Vector3f.Dot(n, f.Right), Vector3f.Dot(n, f.Ahead), Vector3f.Dot(n, f.Up)));
    }

    // The body's own ground, flat: what a foot of a body far from the player stands on.
    private static readonly FootGround Level = new(true, 0f, Vector3f.UnitZ);

    // Where the player is, for the bodies' IK to be stepped near them.
    private Vector3d PlayerNear()
    {
        SoldierEnemy enemy = Enemy?.Invoke() ?? default;
        return enemy.Feet ?? enemy.Eye;
    }
}
