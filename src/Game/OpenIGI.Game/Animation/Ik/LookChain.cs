using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;

namespace OpenIGI.Game.Animation.Ik;

/// <summary>
/// A turn of the head spread down the trunk, as a person turning to look does: the lower spine, the chest and the neck each take a
/// share of it, softly held within their limits, and the head the rest -- so the whole turn is always reached, and the head ends
/// turned exactly as far as asked.
/// </summary>
/// <remarks>
/// The shares and limits are <see cref="IkTuning.LookShares"/> and <see cref="IkTuning.LookLimits"/>. Every joint turns
/// about the same axis, so the turns add: anything reading the head's turn as the whole turn about that axis -- a guard's eye, undone
/// by it -- still reads it so.
/// </remarks>
public static class LookChain
{
    /// <summary>Spreads a turn about one axis down the trunk.</summary>
    /// <param name="pose">The pose.</param>
    /// <param name="rig">The body's working bones.</param>
    /// <param name="axis">The axis, of unit length: the body's up for a glance aside.</param>
    /// <param name="angle">The whole turn, radians.</param>
    /// <returns>The pose turned; the one given for no turn.</returns>
    public static BonePose Apply(BonePose pose, HumanRig rig, Vector3f axis, float angle) => Apply(pose, rig, axis, angle, 0f);

    /// <summary>Spreads a turn about one axis down the trunk, the trunk carrying a part of it that is its own.</summary>
    /// <param name="pose">The pose.</param>
    /// <param name="rig">The body's working bones.</param>
    /// <param name="axis">The axis, of unit length: the body's up for a glance aside.</param>
    /// <param name="angle">The whole turn, radians.</param>
    /// <param name="trunk">
    /// How much of the turn the trunk carries, radians (<see cref="BodyLook.Trunk"/>): laid on the lower spine and the chest by
    /// <see cref="IkTuning.TrunkLookShares"/>, on top of their shares of the rest.
    /// </param>
    /// <returns>The pose turned; the one given for no turn.</returns>
    public static BonePose Apply(BonePose pose, HumanRig rig, Vector3f axis, float angle, float trunk)
    {
        ArgumentNullException.ThrowIfNull(pose);
        ArgumentNullException.ThrowIfNull(rig);
        if (angle == 0f && trunk == 0f)
        {
            return pose;
        }

        ReadOnlySpan<int> joints = [rig.Spine, rig.Chest, rig.Neck];
        ReadOnlySpan<float> shares = IkTuning.LookShares;
        ReadOnlySpan<float> carried = IkTuning.TrunkLookShares;
        ReadOnlySpan<float> limits = IkTuning.LookLimits;
        float rest = angle - trunk;
        float left = angle;
        for (int i = 0; i < joints.Length; i++)
        {
            float part = SoftLimit((trunk * carried[i]) + (rest * shares[i]), limits[i]);
            pose = pose.TurnSubtree(joints[i], axis, part);
            left -= part;
        }

        return pose.TurnSubtree(rig.Head, axis, left);
    }

    /// <summary>Tips the head up or down on the neck, about the body's side.</summary>
    /// <param name="pose">The pose.</param>
    /// <param name="rig">The body's working bones.</param>
    /// <param name="side">The body's side, of unit length: its right.</param>
    /// <param name="angle">The nod, radians, positive up.</param>
    /// <returns>The pose nodded; the one given for no nod.</returns>
    public static BonePose Nodded(BonePose pose, HumanRig rig, Vector3f side, float angle)
    {
        ArgumentNullException.ThrowIfNull(pose);
        ArgumentNullException.ThrowIfNull(rig);
        return angle == 0f
            ? pose
            : pose.TurnSubtree(rig.Neck, side, angle * IkTuning.NeckNodShare).TurnSubtree(rig.Head, side, angle * (1f - IkTuning.NeckNodShare));
    }

    /// <summary>Holds a turn within a limit softly: as asked while small, easing toward the limit and never past it.</summary>
    /// <param name="angle">The turn.</param>
    /// <param name="limit">The limit, more than nought.</param>
    /// <returns>The turn held.</returns>
    public static float SoftLimit(float angle, float limit) => limit <= 0f ? 0f : limit * SimMathF.Tanh(angle / limit);
}
