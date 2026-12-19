namespace OpenIGI.Game.Animation;

/// <summary>
/// A human skeleton's working bones, as either game's rig has them: the root, the trunk, the head's carrier and the four limbs.
/// What a pose built in code moves -- a close-combat contact, a peek from cover.
/// </summary>
/// <param name="Pelvis">The root bone, at the hips.</param>
/// <param name="Spine">The lower spine, which bends the trunk onto the chest's mark.</param>
/// <param name="Chest">The chest's joint, between the shoulder blades.</param>
/// <param name="Neck">The neck's joint, which the arms hang from.</param>
/// <param name="Head">The head's joint, at the top of the neck.</param>
/// <param name="LeftArm">The left upper arm, forearm and hand.</param>
/// <param name="RightArm">The right upper arm, forearm and hand.</param>
/// <param name="LeftLeg">The left thigh, shin and foot.</param>
/// <param name="RightLeg">The right thigh, shin and foot.</param>
public sealed record HumanRig(
    int Pelvis,
    int Spine,
    int Chest,
    int Neck,
    int Head,
    LimbChain LeftArm,
    LimbChain RightArm,
    LimbChain LeftLeg,
    LimbChain RightLeg);

/// <summary>A limb of three joints: the one at the body, the middle one that bends, and the end.</summary>
/// <param name="Upper">The joint at the body: a shoulder or a hip.</param>
/// <param name="Lower">The middle joint: an elbow or a knee.</param>
/// <param name="End">The end: a hand or a foot.</param>
public readonly record struct LimbChain(int Upper, int Lower, int End);
