using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;

namespace OpenIGI.Game.Animation.Ik;

/// <summary>The few things a pose built in code does to a posed rig: moved whole, a bone turned with all below it, a bone laid back.</summary>
public static class PoseOps
{
    // The most of its length a leg is stretched to, so its knee always has a bend to solve.
    private const float LegReachShare = 0.98f;

    /// <summary>
    /// Moves the hips, and all the body with them, over feet left where they stand: the hips sink as far as the legs need to reach
    /// them still, and each leg is bent onto its own foot again, the knee forward and the foot kept turned as it was.
    /// </summary>
    /// <param name="pose">The pose.</param>
    /// <param name="rig">The body's working bones.</param>
    /// <param name="hips">How far the hips move, in the pose's frame.</param>
    /// <param name="up">The body's up.</param>
    /// <param name="ahead">Where the body faces: the way the knees bend.</param>
    /// <returns>The pose with its hips moved; the one given for no move.</returns>
    public static BonePose Planted(BonePose pose, HumanRig rig, Vector3f hips, Vector3f up, Vector3f ahead)
    {
        ArgumentNullException.ThrowIfNull(pose);
        ArgumentNullException.ThrowIfNull(rig);
        if (hips == Vector3f.Zero)
        {
            return pose;
        }

        hips -= up * Math.Max(Sink(pose, rig.LeftLeg, hips, up), Sink(pose, rig.RightLeg, hips, up));
        BonePose.Builder moved = pose.Edit();
        moved.Shift(hips);
        Reach(moved, rig.LeftLeg, pose.Positions[rig.LeftLeg.End], ahead);
        Reach(moved, rig.RightLeg, pose.Positions[rig.RightLeg.End], ahead);
        return moved.Build();
    }

    /// <summary>Moves every bone of a pose by one offset.</summary>
    /// <param name="pose">The pose.</param>
    /// <param name="by">The offset, in the pose's frame.</param>
    /// <returns>The pose moved; the one given for no offset.</returns>
    public static BonePose Shifted(BonePose pose, Vector3f by)
    {
        ArgumentNullException.ThrowIfNull(pose);
        if (by == Vector3f.Zero)
        {
            return pose;
        }

        BonePose.Builder moved = pose.Edit();
        moved.Shift(by);
        return moved.Build();
    }

    /// <summary>Turns a bone and all below it about its joint.</summary>
    /// <param name="pose">The pose.</param>
    /// <param name="bone">The bone.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>The pose turned.</returns>
    public static BonePose Turned(BonePose pose, int bone, AxisTurn turn)
    {
        ArgumentNullException.ThrowIfNull(pose);
        return turn.Angle == 0f ? pose : pose.TurnSubtree(bone, turn.Axis, turn.Angle);
    }

    /// <summary>Turns a bone and all below it about its joint by the shortest turn taking one direction onto another.</summary>
    /// <param name="pose">The pose.</param>
    /// <param name="bone">The bone.</param>
    /// <param name="from">The direction turned.</param>
    /// <param name="to">The direction it ends along.</param>
    /// <returns>The pose turned.</returns>
    public static BonePose Turned(BonePose pose, int bone, Vector3f from, Vector3f to) => Turned(pose, bone, AxisTurn.Between(from, to));

    /// <summary>Turns a bone and all below it so the bone lies turned as given: a foot laid back as it lay before its leg was bent.</summary>
    /// <param name="pose">The pose.</param>
    /// <param name="bone">The bone.</param>
    /// <param name="rotation">The rotation it should have, in the pose's frame.</param>
    /// <returns>The pose with the bone so turned.</returns>
    public static BonePose Laid(BonePose pose, int bone, Matrix3f rotation)
    {
        ArgumentNullException.ThrowIfNull(pose);
        BonePose.Builder laid = pose.Edit();
        Lay(laid, bone, rotation);
        return laid.Build();
    }

    private static void Lay(BonePose.Builder pose, int bone, Matrix3f rotation)
    {
        Matrix3f back = rotation * pose.Rotations[bone].Transposed();
        Quaternion32 q = BonePose.ToQuaternion(back);
        float w = Math.Clamp(q.W, -1f, 1f);
        float half = MathF.Sqrt(Math.Max(0f, 1f - (w * w)));
        if (half >= 1e-5f)
        {
            pose.TurnSubtree(bone, new Vector3f(q.X / half, q.Y / half, q.Z / half), 2f * SimMathF.Acos(w));
        }
    }

    /// <summary>Bends a limb onto a mark with the two-bone solve, keeping its end turned as it was.</summary>
    /// <param name="pose">The pose.</param>
    /// <param name="limb">The limb.</param>
    /// <param name="mark">Where its end goes.</param>
    /// <param name="pole">Which way its middle joint points.</param>
    /// <param name="soften">The share of its reach softening starts at; one for none.</param>
    /// <returns>The pose with the limb bent onto the mark.</returns>
    public static BonePose Reached(BonePose pose, LimbChain limb, Vector3f mark, Vector3f pole, float soften = 1f)
    {
        ArgumentNullException.ThrowIfNull(pose);
        BonePose.Builder bent = pose.Edit();
        Reach(bent, limb, mark, pole, soften);
        return bent.Build();
    }

    internal static void Reach(BonePose.Builder pose, LimbChain limb, Vector3f mark, Vector3f pole, float soften = 1f)
    {
        Matrix3f endRotation = pose.Rotations[limb.End];
        TwoBoneSolution solved = TwoBoneIk.Solve(pose.Positions[limb.Upper], pose.Positions[limb.Lower], pose.Positions[limb.End], mark, pole, soften);
        pose.TurnSubtree(limb.Upper, solved.Upper.Axis, solved.Upper.Angle);
        pose.TurnSubtree(limb.Lower, solved.Lower.Axis, solved.Lower.Angle);
        Lay(pose, limb.End, endRotation);
    }

    // How much farther the hips must sink, moved by an offset, for a leg to reach its foot still.
    private static float Sink(BonePose pose, LimbChain leg, Vector3f offset, Vector3f up)
    {
        Vector3f hip = pose.Positions[leg.Upper] + offset;
        Vector3f foot = pose.Positions[leg.End];
        float length = ((pose.Positions[leg.Lower] - pose.Positions[leg.Upper]).Length + (foot - pose.Positions[leg.Lower]).Length) * LegReachShare;
        Vector3f span = hip - foot;
        float height = Vector3f.Dot(span, up);
        float across = (span - (up * height)).Length;
        return across >= length ? 0f : Math.Max(0f, height - MathF.Sqrt((length * length) - (across * across)));
    }
}
