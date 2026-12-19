using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.CloseCombat.Animation;

/// <summary>Where a body's landmarks are at one moment of a move, in metres, in the attacker's frame: forward +Y, up +Z, right +X.</summary>
/// <param name="Pelvis">The hips.</param>
/// <param name="Chest">The chest, between the shoulder blades.</param>
/// <param name="Neck">The base of the neck.</param>
/// <param name="Head">The head, at the top of the neck.</param>
/// <param name="LeftShoulder">The left shoulder.</param>
/// <param name="RightShoulder">The right shoulder.</param>
/// <param name="LeftHand">The left hand.</param>
/// <param name="RightHand">The right hand.</param>
/// <param name="LeftHip">The left hip joint.</param>
/// <param name="RightHip">The right hip joint.</param>
/// <param name="LeftFoot">The left foot.</param>
/// <param name="RightFoot">The right foot.</param>
public readonly record struct ContactPose(
    Vector3f Pelvis,
    Vector3f Chest,
    Vector3f Neck,
    Vector3f Head,
    Vector3f LeftShoulder,
    Vector3f RightShoulder,
    Vector3f LeftHand,
    Vector3f RightHand,
    Vector3f LeftHip,
    Vector3f RightHip,
    Vector3f LeftFoot,
    Vector3f RightFoot)
{
    /// <summary>Blends two poses landmark by landmark.</summary>
    /// <param name="from">The pose at 0.</param>
    /// <param name="to">The pose at 1.</param>
    /// <param name="amount">How far between.</param>
    /// <returns>The blend.</returns>
    public static ContactPose Lerp(in ContactPose from, in ContactPose to, float amount) => new(
        Vector3f.Lerp(from.Pelvis, to.Pelvis, amount),
        Vector3f.Lerp(from.Chest, to.Chest, amount),
        Vector3f.Lerp(from.Neck, to.Neck, amount),
        Vector3f.Lerp(from.Head, to.Head, amount),
        Vector3f.Lerp(from.LeftShoulder, to.LeftShoulder, amount),
        Vector3f.Lerp(from.RightShoulder, to.RightShoulder, amount),
        Vector3f.Lerp(from.LeftHand, to.LeftHand, amount),
        Vector3f.Lerp(from.RightHand, to.RightHand, amount),
        Vector3f.Lerp(from.LeftHip, to.LeftHip, amount),
        Vector3f.Lerp(from.RightHip, to.RightHip, amount),
        Vector3f.Lerp(from.LeftFoot, to.LeftFoot, amount),
        Vector3f.Lerp(from.RightFoot, to.RightFoot, amount));

    /// <summary>Scales every landmark about the attacker's feet, for a body of another height.</summary>
    /// <param name="scale">The scale.</param>
    /// <returns>The scaled pose.</returns>
    public ContactPose Scaled(float scale) => new(
        Pelvis * scale, Chest * scale, Neck * scale, Head * scale, LeftShoulder * scale, RightShoulder * scale,
        LeftHand * scale, RightHand * scale, LeftHip * scale, RightHip * scale, LeftFoot * scale, RightFoot * scale);
}
