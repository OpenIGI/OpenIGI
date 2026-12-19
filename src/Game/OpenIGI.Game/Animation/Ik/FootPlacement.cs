using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;

namespace OpenIGI.Game.Animation.Ik;

/// <summary>
/// How one foot is put on its ground this moment, in the body's own frame (right, ahead, up): what <see cref="BodyIk"/> worked out
/// on the tick, laid on whatever pose the body is drawn in.
/// </summary>
/// <param name="Shift">How far the ankle goes from where the clip has it, in pose units, in the body's frame.</param>
/// <param name="Normal">The ground's normal under it, in the body's frame.</param>
/// <param name="Twist">How far the foot is turned about the body's up from where the clip turns it, radians: a planted foot held still.</param>
/// <param name="Lift">How high the foot is lifted off its ground, in pose units: a foot stepping.</param>
public readonly record struct FootSet(Vector3f Shift, Vector3f Normal, float Twist, float Lift = 0f)
{
    /// <summary>Gets a foot left as the clip has it.</summary>
    public static FootSet AsPlayed => new(Vector3f.Zero, Vector3f.UnitZ, 0f);
}

/// <summary>
/// The feet put on the ground, laid over any pose of a human rig: the hips dropped as far as the lower foot needs, each leg bent onto
/// its foot's mark, each foot tipped to lie along its ground and turned as it is held.
/// </summary>
/// <remarks>
/// The hips only ever drop -- the leg bends to reach higher
/// ground -- and each leg is solved in the plane its knee already points along, so a knee never flips.
/// </remarks>
public static class FootPlacement
{
    /// <summary>Lays the feet on their ground.</summary>
    /// <param name="pose">The pose, as the body plays it.</param>
    /// <param name="rig">The body's working bones.</param>
    /// <param name="frame">The body's axes in the pose's frame.</param>
    /// <param name="left">How the left foot is set.</param>
    /// <param name="right">How the right foot is set.</param>
    /// <param name="hipDrop">How far the hips drop, in pose units: nought or more.</param>
    /// <param name="weight">How much of it is laid on, nought to one.</param>
    /// <returns>The pose with its feet on the ground; the one given at no weight.</returns>
    public static BonePose Apply(BonePose pose, HumanRig rig, in BodyFrame frame, in FootSet left, in FootSet right, float hipDrop, float weight)
    {
        ArgumentNullException.ThrowIfNull(pose);
        ArgumentNullException.ThrowIfNull(rig);
        if (weight <= 0f)
        {
            return pose;
        }

        Vector3f leftMark = pose.Positions[rig.LeftLeg.End] + (Into(frame, Lifted(left)) * weight);
        Vector3f rightMark = pose.Positions[rig.RightLeg.End] + (Into(frame, Lifted(right)) * weight);
        BonePose placed = PoseOps.Shifted(pose, frame.Up * (-hipDrop * weight));
        placed = Leg(placed, rig.LeftLeg, leftMark, frame, left, weight);
        return Leg(placed, rig.RightLeg, rightMark, frame, right, weight);
    }

    /// <summary>Gets a direction given in the body's frame in the pose's.</summary>
    /// <param name="frame">The body's axes in the pose's frame.</param>
    /// <param name="v">The direction, in the body's frame (right, ahead, up).</param>
    /// <returns>It in the pose's frame.</returns>
    public static Vector3f Into(in BodyFrame frame, Vector3f v) => (frame.Right * v.X) + (frame.Ahead * v.Y) + (frame.Up * v.Z);

    private static Vector3f Lifted(in FootSet set) => set.Shift + new Vector3f(0f, 0f, set.Lift);

    private static BonePose Leg(BonePose pose, LimbChain leg, Vector3f mark, in BodyFrame frame, in FootSet set, float weight)
    {
        Vector3f hip = pose.Positions[leg.Upper];
        Vector3f knee = pose.Positions[leg.Lower];
        Vector3f ankle = pose.Positions[leg.End];

        // The knee bends the way it already points; a straight leg bends forward.
        Vector3f pole = (knee - ((hip + ankle) * 0.5f)).NormalizedOr(frame.Ahead, 1e-3f * (hip - ankle).Length);
        BonePose bent = (mark - ankle).LengthSquared > 1e-6f
            ? PoseOps.Reached(pose, leg, mark, pole, IkTuning.LegSoften)
            : pose;

        // Then the foot: tipped onto its ground's slope, no more than a foot tips, and turned as it is held.
        Vector3f normal = Into(frame, set.Normal).NormalizedOr(frame.Up);
        AxisTurn tilt = AxisTurn.Between(frame.Up, normal);
        tilt = tilt with { Angle = Math.Clamp(tilt.Angle, -IkTuning.MostAnkleTilt, IkTuning.MostAnkleTilt) * weight };
        bent = PoseOps.Turned(bent, leg.End, tilt);
        return set.Twist == 0f ? bent : bent.TurnSubtree(leg.End, frame.Up, set.Twist * weight);
    }
}
