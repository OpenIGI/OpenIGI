using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Player.Aim;

/// <summary>The move that brings a held weapon's sights onto the eye's line of sight.</summary>
/// <remarks>
/// <para>
/// The rig is posed in the eye's frame -- x right, y ahead, z up, as the original's view model is -- and hangs the weapon off
/// one bone. Its two sights, given in that bone's frame, are carried into the eye's; the move turns the line through them onto
/// the y axis and then shifts the rear sight to <see cref="AdsProfile.EyeReliefMetres"/> ahead of the eye. Both the world's and
/// the view model's projections are centred on that axis, so a sight on it sits in the middle of the screen at any field of
/// view.
/// </para>
/// <para>
/// A weapon's clip moves the bone every tick -- a breath at rest, a kick on every shot, the muzzle thrown up. The round goes
/// along the eye's line of sight whatever the clip does, so the sights are laid on that line in the pose being drawn
/// (<see cref="Hold"/>): only the clip's push along the line, back and forth, is let through, and the profile's
/// <see cref="AdsProfile.Steadiness"/> holds that share of it still. Turned off the line by the clip, the front sight stood above
/// where every round of a burst went.
/// </para>
/// </remarks>
public static class SightAlignment
{
    private static readonly Vector3f Ahead = new(0f, 1f, 0f);

    /// <summary>The move that aligns a weapon held on a bone at this pose.</summary>
    /// <param name="profile">The weapon's profile.</param>
    /// <param name="hold">The rig's hold offset, its root-motion track, in world units in the eye's frame.</param>
    /// <param name="bonePosition">The weapon bone's position from the rig's origin, in world units.</param>
    /// <param name="boneRotation">The weapon bone's rotation, applied as <c>M · v</c>.</param>
    /// <returns>The move, in world units.</returns>
    public static RigOffset Solve(AdsProfile profile, Vector3f hold, Vector3f bonePosition, in Matrix3f boneRotation)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (profile.Kind == AdsKind.Focus)
        {
            return new RigOffset(Matrix3f.Identity, profile.FocusOffsetMetres * (float)WorldScene.UnitsPerMetre);
        }

        (Vector3f rear, Vector3f front) = Sights(profile, hold, bonePosition, boneRotation);
        Matrix3f turn = Turn(front - rear, Ahead);
        Vector3f relief = new(0f, profile.EyeReliefMetres * (float)WorldScene.UnitsPerMetre, 0f);
        return new RigOffset(turn, relief - RigOffset.Multiply(turn, rear));
    }

    /// <summary>
    /// The move that keeps a weapon's sights on the eye's line of sight in the pose being drawn, its clip's push along that line
    /// held <see cref="AdsProfile.Steadiness"/> still.
    /// </summary>
    /// <param name="profile">The weapon's profile.</param>
    /// <param name="reference">The move at the weapon's still stand pose (<see cref="Reference"/>).</param>
    /// <param name="hold">The rig's hold offset in this pose, in world units in the eye's frame.</param>
    /// <param name="bonePosition">The weapon bone's position in this pose, from the rig's origin, in world units.</param>
    /// <param name="boneRotation">The weapon bone's rotation in this pose, applied as <c>M · v</c>.</param>
    /// <returns>The move, in world units: both sights on the line, the rear one where the stand pose's move and the steadiness put it along it.</returns>
    public static RigOffset Hold(AdsProfile profile, RigOffset reference, Vector3f hold, Vector3f bonePosition, in Matrix3f boneRotation)
    {
        ArgumentNullException.ThrowIfNull(profile);
        RigOffset aligned = Solve(profile, hold, bonePosition, boneRotation);
        if (profile.Kind == AdsKind.Focus)
        {
            return aligned;
        }

        // How far the clip has carried the rear sight along the line from where the still pose's move lays it, of which the
        // unsteady share is left in.
        Vector3f rear = Sights(profile, hold, bonePosition, boneRotation).Rear;
        float push = reference.Apply(rear).Y - (profile.EyeReliefMetres * (float)WorldScene.UnitsPerMetre);
        float left = (1f - Math.Clamp(profile.Steadiness, 0f, 1f)) * push;
        return aligned.Then(new RigOffset(Matrix3f.Identity, new Vector3f(0f, left, 0f)));
    }

    /// <summary>The move that aligns a weapon at its own stand pose: its stand clip's first frame, still.</summary>
    /// <param name="profile">The weapon's profile.</param>
    /// <param name="set">The view rig's animation set.</param>
    /// <param name="standAnimation">The weapon's stand clip.</param>
    /// <returns>The move, or the identity when the set has no such clip.</returns>
    public static RigOffset Reference(AdsProfile profile, BoneAnimationSet set, int standAnimation)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(set);
        BoneObject bones = new(set);
        if (bones.Play(0, standAnimation, loops: true) is null)
        {
            return RigOffset.Identity;
        }

        BonePose pose = bones.Pose(Matrix3f.Identity);
        int bone = profile.SlideSights ? HumanAttachPoints.FirstPersonTertiary : HumanAttachPoints.FirstPersonWeapon;
        return bone < pose.BoneCount
            ? Solve(profile, bones.SampleRootMotion(), pose.Positions[bone], pose.Rotations[bone])
            : RigOffset.Identity;
    }

    // The rear and front sights of a weapon held on a bone at this pose, in world units in the eye's frame.
    private static (Vector3f Rear, Vector3f Front) Sights(AdsProfile profile, Vector3f hold, Vector3f bonePosition, in Matrix3f boneRotation)
    {
        float unitsPerMetre = (float)WorldScene.UnitsPerMetre;
        Vector3f bone = hold + bonePosition;
        return (
            bone + RigOffset.Multiply(boneRotation, profile.RearSight * unitsPerMetre),
            bone + RigOffset.Multiply(boneRotation, profile.FrontSight * unitsPerMetre));
    }

    // The shortest turn that takes one direction onto another.
    private static Matrix3f Turn(Vector3f from, Vector3f to)
    {
        float length = from.Length;
        if (length <= 1e-6f)
        {
            return Matrix3f.Identity;
        }

        Vector3f direction = from / length;
        Vector3f axis = Vector3f.Cross(direction, to);
        float sin = axis.Length;
        float cos = Vector3f.Dot(direction, to);
        return sin <= 1e-7f
            ? Matrix3f.Identity
            : Matrix3f.RotationAxis(new Vector3d(axis.X, axis.Y, axis.Z), SimMathF.Atan2(sin, cos));
    }
}
