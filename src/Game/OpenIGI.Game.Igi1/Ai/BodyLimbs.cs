using OpenIGI.Core.Numerics;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.Igi1.Physics;

namespace OpenIGI.Game.Igi1.Ai;

/// <summary>Where a body on the ground lies, by the parts a dragger finds and takes it by, in world units.</summary>
/// <param name="Head">Its head.</param>
/// <param name="Hips">Its hips.</param>
/// <param name="LeftHand">Its left wrist.</param>
/// <param name="RightHand">Its right wrist.</param>
/// <param name="LeftFoot">Its left ankle.</param>
/// <param name="RightFoot">Its right ankle.</param>
public readonly record struct BodyLimbs(
    Vector3d Head,
    Vector3d Hips,
    Vector3d LeftHand,
    Vector3d RightHand,
    Vector3d LeftFoot,
    Vector3d RightFoot)
{
    /// <summary>Gets where the part a grip takes hold of lies.</summary>
    /// <param name="grip">The grip.</param>
    /// <returns>The part's position.</returns>
    public Vector3d Of(BodyGrip grip) => grip switch
    {
        BodyGrip.LeftHand => LeftHand,
        BodyGrip.RightHand => RightHand,
        BodyGrip.LeftFoot => LeftFoot,
        BodyGrip.RightFoot => RightFoot,
        _ => Head,
    };

    /// <summary>Gets the ragdoll bone a grip holds.</summary>
    /// <param name="grip">The grip.</param>
    /// <returns>The bone, in <see cref="HumanRagdollProfile"/>'s numbering.</returns>
    public static int BoneOf(BodyGrip grip) => grip switch
    {
        BodyGrip.LeftHand => HumanRagdollProfile.LeftHand,
        BodyGrip.RightHand => HumanRagdollProfile.RightHand,
        BodyGrip.LeftFoot => HumanRagdollProfile.LeftFoot,
        BodyGrip.RightFoot => HumanRagdollProfile.RightFoot,
        _ => HumanRagdollProfile.Head,
    };

    /// <summary>Reads where a body's parts lie from a pose of it.</summary>
    /// <param name="at">Where a bone of the pose lies, given its <see cref="HumanRagdollProfile"/> number.</param>
    /// <returns>The parts.</returns>
    public static BodyLimbs From(Func<int, Vector3d> at)
    {
        ArgumentNullException.ThrowIfNull(at);
        return new BodyLimbs(
            at(HumanRagdollProfile.Head),
            at(HumanRagdollProfile.Pelvis),
            at(HumanRagdollProfile.LeftHand),
            at(HumanRagdollProfile.RightHand),
            at(HumanRagdollProfile.LeftFoot),
            at(HumanRagdollProfile.RightFoot));
    }
}
