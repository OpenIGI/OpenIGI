using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Animation;
using OpenIGI.Game.Animation.Ik;
using OpenIGI.Game.Igi2.Animation;
using OpenIGI.Game.Physics;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi2.Humans;

/// <content>The body's IK: its feet put on the ground and held where they plant. <b>Not retail.</b></content>
public abstract partial class Igi2Human
{
    // The simulation's tick, in seconds.
    private const float IkTickSeconds = 1f / 30f;

    private readonly BodyIk _ik = new();

    // Under the body's middle and under each foot, cast together.
    private readonly WorldLineTrace _feetGround = new(3) { Mesh = FootingMesh };

    // The rig the IK works on, found once for the hierarchy it was found on.
    private HumanRig? _ikRig;
    private Igi2BoneHierarchy? _ikRigOf;

    /// <summary>Gets the body's IK, as the last tick stepped it.</summary>
    public BodyIk Ik => _ik;

    // The clips' pose with the body's IK laid on it; stepped first when the simulation takes it, once a tick.
    private BonePose Grounded(BonePose clip, Igi2BoneHierarchy hierarchy, bool step)
    {
        if (IkRig(hierarchy) is not { } rig)
        {
            return clip;
        }

        BodyFrame frame = Frame();
        if (step)
        {
            StepIk(clip, rig, frame);
        }

        return _ik.Weight > 0f ? _ik.Apply(clip, rig, frame) : clip;
    }

    private void StepIk(BonePose clip, HumanRig rig, in BodyFrame frame)
    {
        bool on = GameplayCVars.BodyIk.Value;
        if (!on && _ik.Weight <= 0f)
        {
            return;
        }

        // The pose's ground is at the body's feet; each foot is put on its ground as far above or below the ground under the
        // body's middle as it is found, so a body stood on the AI's graph rather than on what it can strike keeps its height.
        BodyPlacement placement = new(Position, frame, 0f);
        bool grounded = on && !IsDead && (Locomotion.Flags & GroundedSignal) != 0;
        FootGround left = FootGround.None;
        FootGround right = FootGround.None;
        if (grounded && CastFeet(placement.ToWorld(clip.Positions[rig.LeftLeg.End]), placement.ToWorld(clip.Positions[rig.RightLeg.End])))
        {
            WorldIntersection body = _feetGround.Intersections[0];
            left = FootGroundOf(_feetGround.Intersections[1], body, frame);
            right = FootGroundOf(_feetGround.Intersections[2], body, frame);
        }
        else
        {
            grounded = false;
        }

        _ik.Step(clip, rig, placement, left, right, grounded, IkTickSeconds);
    }

    // The ground under the body's middle and under each foot; whether there is any under its middle.
    private bool CastFeet(Vector3d left, Vector3d right)
    {
        double above = IkTuning.ProbeAbove * WorldScene.UnitsPerMetre;
        double reach = -(IkTuning.ProbeAbove + IkTuning.ProbeBelow) * WorldScene.UnitsPerMetre;
        double top = Position.Z + above;
        _feetGround.Starts[0] = new Vector3d(Position.X, Position.Y, top);
        _feetGround.Starts[1] = new Vector3d(left.X, left.Y, top);
        _feetGround.Starts[2] = new Vector3d(right.X, right.Y, top);
        Surroundings.Collision.NextZ(_feetGround, [reach, reach, reach], FootingGroups);
        return IsFloor(_feetGround.Intersections[0]);
    }

    private static bool IsFloor(WorldIntersection hit) => hit.IsHit && hit.Normal.Z > 0f;

    // A foot's ground, measured from the body's, its normal in the body's frame.
    private static FootGround FootGroundOf(WorldIntersection foot, WorldIntersection body, in BodyFrame frame)
    {
        if (!IsFloor(foot))
        {
            return FootGround.None;
        }

        Vector3f n = foot.Normal;
        return new FootGround(
            true,
            (float)(foot.Position.Z - body.Position.Z),
            new Vector3f(Vector3f.Dot(n, frame.Right), Vector3f.Dot(n, frame.Ahead), Vector3f.Dot(n, frame.Up)));
    }

    private BodyFrame Frame()
    {
        Matrix3f o = Orientation;
        return new BodyFrame(
            new Vector3f(o.M11, o.M21, o.M31),
            new Vector3f(o.M12, o.M22, o.M32),
            new Vector3f(o.M13, o.M23, o.M33),
            (float)WorldScene.UnitsPerMetre);
    }

    private HumanRig? IkRig(Igi2BoneHierarchy hierarchy)
    {
        if (!ReferenceEquals(hierarchy, _ikRigOf))
        {
            _ikRigOf = hierarchy;
            _ikRig = HumanRigFinder.Find(hierarchy.CreateSkeleton());
        }

        return _ikRig;
    }
}
