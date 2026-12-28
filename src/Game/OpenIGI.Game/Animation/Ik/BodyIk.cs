using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;

namespace OpenIGI.Game.Animation.Ik;

/// <summary>The ground under one foot, as the world's collision found it.</summary>
/// <param name="Found">Whether any ground was found within reach of the foot.</param>
/// <param name="Height">How high it is over the body's own ground, in pose units: nought for level with it.</param>
/// <param name="Normal">Its normal, in the body's frame (right, ahead, up).</param>
public readonly record struct FootGround(bool Found, float Height, Vector3f Normal)
{
    /// <summary>Gets no ground found.</summary>
    public static FootGround None => new(false, 0f, Vector3f.UnitZ);

    /// <summary>Converts a ground hit into the height and slope the foot solver expects.</summary>
    /// <param name="frame">The body's axes in the world.</param>
    /// <param name="bodyHeight">Height of the ground under the body in world units.</param>
    /// <param name="footHeight">Height of the ground under the foot in world units.</param>
    /// <param name="normal">The surface normal in world space.</param>
    /// <returns>The height relative to the body and the normal in body space.</returns>
    public static FootGround FromWorld(in BodyFrame frame, double bodyHeight, double footHeight, Vector3f normal) =>
        new(true, (float)(footHeight - bodyHeight),
            new Vector3f(Vector3f.Dot(normal, frame.Right), Vector3f.Dot(normal, frame.Ahead), Vector3f.Dot(normal, frame.Up)));
}

/// <summary>Where a body stands in the world: its pose's origin, its axes, and where its pose has its ground.</summary>
/// <param name="Origin">Where the pose's origin stands, in world units.</param>
/// <param name="Frame">The body's axes in the world, and the world's units in a metre.</param>
/// <param name="GroundLevel">How high the body's ground is in its pose, along its up, in pose units.</param>
public readonly record struct BodyPlacement(Vector3d Origin, BodyFrame Frame, float GroundLevel)
{
    /// <summary>Gets where a point of the body's unturned pose stands in the world.</summary>
    /// <param name="local">The point, in the pose's own (unturned) frame.</param>
    /// <returns>It in the world, in world units.</returns>
    public Vector3d ToWorld(Vector3f local)
    {
        Vector3f w = FootPlacement.Into(Frame, local);
        return new Vector3d(Origin.X + w.X, Origin.Y + w.Y, Origin.Z + w.Z);
    }
}

/// <summary>
/// A body's IK: its feet put on the ground, held where they plant, and stepped one at a time as the body turns or drifts over them. Stepped once a simulation tick (<see cref="Step"/>), where it
/// reads the ground and keeps its few states; laid on whatever pose the body is drawn or tested in (<see cref="Apply"/>), which keeps
/// nothing -- so a pose built any number of times between ticks is the same pose.
/// </summary>
/// <remarks>
/// Fades in and out linearly over <see cref="IkTuning.FadeSeconds"/>, holding its last setting while it fades out; the hips and each foot ease after the ground, so a step's edge is stepped over rather than snapped to.
/// </remarks>
public sealed class BodyIk
{
    private readonly FootHold _leftHold = new();
    private readonly FootHold _rightHold = new();
    private FootSet _left = FootSet.AsPlayed;
    private FootSet _right = FootSet.AsPlayed;
    private float _hipDrop;

    /// <summary>Gets how much of the IK is laid on, nought to one.</summary>
    public float Weight { get; private set; }

    /// <summary>Gets the left foot's hold.</summary>
    public FootHold LeftHold => _leftHold;

    /// <summary>Gets the right foot's hold.</summary>
    public FootHold RightHold => _rightHold;

    /// <summary>Gets how far the hips are dropped, in pose units.</summary>
    public float HipDrop => _hipDrop;

    /// <summary>Lets go of everything at once, as at a cut: no weight, no holds.</summary>
    public void Reset()
    {
        Weight = 0f;
        _hipDrop = 0f;
        _left = FootSet.AsPlayed;
        _right = FootSet.AsPlayed;
        _leftHold.Reset();
        _rightHold.Reset();
    }

    /// <summary>Steps the IK one tick.</summary>
    /// <param name="clip">The pose the clips put the body in this tick, unturned, before anything is laid on it.</param>
    /// <param name="rig">The body's working bones.</param>
    /// <param name="placement">Where the body stands.</param>
    /// <param name="leftGround">The ground under the left foot.</param>
    /// <param name="rightGround">The ground under the right foot.</param>
    /// <param name="on">Whether the feet should be on the ground: off in the air, on a ladder, or far from the player.</param>
    /// <param name="seconds">How long the tick is.</param>
    public void Step(BonePose clip, HumanRig rig, in BodyPlacement placement, in FootGround leftGround, in FootGround rightGround, bool on, float seconds)
    {
        ArgumentNullException.ThrowIfNull(clip);
        ArgumentNullException.ThrowIfNull(rig);
        bool grounded = on && leftGround.Found && rightGround.Found;
        float fade = seconds / IkTuning.FadeSeconds;
        Weight = Math.Clamp(Weight + (grounded ? fade : -fade), 0f, 1f);
        if (!grounded)
        {
            // Fading out holds the last setting; faded out, nothing is held.
            if (Weight == 0f)
            {
                Reset();
            }

            return;
        }

        // One foot steps at a time: the one left furthest behind first, and the other once it is down.
        float ease = 1f - SimMathF.Exp(-seconds / IkTuning.GroundEaseSeconds);
        bool leftFirst = _leftHold.Need >= _rightHold.Need;
        FootTick tick = new(clip, placement, ease, seconds);
        _left = Foot(tick, rig.LeftLeg, leftGround, _leftHold, _left, !_rightHold.Stepping && leftFirst);
        _right = Foot(tick, rig.RightLeg, rightGround, _rightHold, _right, !_leftHold.Stepping);

        // The hips drop as far as the lower foot needs, never rise: a leg bends to reach higher ground.
        float drop = Math.Clamp(-Math.Min(_left.Shift.Z, _right.Shift.Z), 0f, IkTuning.MostHipDrop * placement.Frame.Metre);
        _hipDrop += (drop - _hipDrop) * ease;
    }

    /// <summary>Lays the IK on a pose.</summary>
    /// <param name="pose">The pose, as the body plays it and turned however it is drawn.</param>
    /// <param name="rig">The body's working bones.</param>
    /// <param name="frame">The body's axes in the pose's frame.</param>
    /// <returns>The pose with its feet on the ground; the one given at no weight.</returns>
    public BonePose Apply(BonePose pose, HumanRig rig, in BodyFrame frame) =>
        Weight <= 0f ? pose : FootPlacement.Apply(pose, rig, frame, _left, _right, _hipDrop, Weight);

    private static FootSet Foot(in FootTick tick, LimbChain leg, in FootGround ground, FootHold hold, in FootSet was, bool mayStep)
    {
        BodyPlacement placement = tick.Placement;
        float ease = tick.Ease;

        // The ankle stands as high over its ground as the clip has it over the body's; on a slope, that high along the slope's normal,
        // kept over the same spot.
        Vector3f ankle = tick.Clip.Positions[leg.End];
        float height = ankle.Z - placement.GroundLevel;
        float upright = Math.Max(ground.Normal.Z, IkTuning.SteepestGround);
        float lift = ground.Height + (height > 0f ? height * ((1f / upright) - 1f) : 0f);

        hold.Step(placement.ToWorld(ankle), height / placement.Frame.Metre, placement, tick.Seconds, mayStep);
        Vector3f normal = Vector3f.Lerp(was.Normal, ground.Normal.NormalizedOr(Vector3f.UnitZ), ease).NormalizedOr(Vector3f.UnitZ);
        float eased = was.Shift.Z + ((lift - was.Shift.Z) * ease);
        return new FootSet(new Vector3f(hold.Slide.X, hold.Slide.Y, eased), normal, hold.Twist, hold.Lift);
    }

    // What both feet share in one tick: the clip's pose, where the body stands, how far the ground eases, and how long the tick is.
    private readonly record struct FootTick(BonePose Clip, BodyPlacement Placement, float Ease, float Seconds);
}
