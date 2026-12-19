using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Animation;
using OpenIGI.Game.CloseCombat.Animation;
using OpenIGI.Game.Player;

namespace OpenIGI.Game.Igi1.Player;

/// <summary>
/// The first-person arms holding the garrote ready: a grip in each fist, the wire drawn taut between them in front, as the ready
/// stance holds it. A stand that breathes and a walk that bobs, on the view rig (<see cref="HumanView"/>).
/// </summary>
/// <remarks>
/// Both are made from the rig's own two-handed pose (clip 70, the hands held level either side), each arm reached onto its grip by
/// the two-bone solve, its elbow bent as that pose bends it and its fist turned as it turns it.
/// </remarks>
public static class Igi1GarroteViewClips
{
    /// <summary>The standing hold's clip id.</summary>
    public const int Stand = 980;

    /// <summary>The moving hold's clip id.</summary>
    public const int Move = 981;

    // The rig's own pose with both hands held level either side, which the hold starts from.
    private const int Basis = 70;

    private const float Metre = 4096f;

    // The view rig's arms (right 4-6, left 27-29); its three weapon chains stand in for the legs, and are left where they are.
    private static readonly HumanRig Arms = new(
        0, 0, 0, 0, 0, new LimbChain(27, 28, 29), new LimbChain(4, 5, 6), new LimbChain(50, 51, 52), new LimbChain(53, 54, 55));

    /// <summary>Makes the hold's clips for the view rig's set.</summary>
    /// <param name="set">The set.</param>
    /// <returns>The clips, or none for a set that is not the view rig's.</returns>
    public static IReadOnlyList<BoneAnimation> For(BoneAnimationSet set)
    {
        ArgumentNullException.ThrowIfNull(set);
        BoneSkeleton skeleton = set.Skeleton;
        if (skeleton.Id != HumanView.SkeletonId || skeleton.BoneCount <= 55 || !set.TryGet(Basis, out BoneAnimation basis))
        {
            return [];
        }

        Quaternion32[] start = new Quaternion32[skeleton.BoneCount];
        for (int bone = 0; bone < start.Length; bone++)
        {
            ReadOnlySpan<BoneRotationKey> keys = bone < basis.BoneCount ? basis.Rotations(bone) : default;
            start[bone] = keys.Length > 0 ? keys[0].Rotation : Quaternion32.Identity;
        }

        Vector3f root = basis.Translation.Length > 0 ? basis.Translation[0].Position : Vector3f.Zero;
        ContactPoseSolver solver = new(skeleton, Arms);
        solver.Pose(start, root);
        Vector3f weapon = solver.Position(52);
        Vector3f secondary = solver.Position(55);

        // Each fist a little up and forward of where the pose holds it, still in the arm's easy reach so it runs unbroken from the
        // shoulder; then only the breath and the stride move it.
        Vector3f raise = new Vector3f(0f, 0.03f, 0.06f) * Metre;
        Vector3f rightGrip = solver.Position(Arms.RightArm.End) + raise;
        Vector3f leftGrip = solver.Position(Arms.LeftArm.End) + raise;

        // Clip 70 leaves the index and little fingers extended. Pose the glove
        // once on the view rig, then let both IK clips share the curled fingers.
        BonePose gloves = BonePose.Evaluate(skeleton, start);
        foreach (int finger in (ReadOnlySpan<int>)[7, 11, 15, 19, 30, 34, 38, 42])
        {
            float side = finger < 30 ? 1f : -1f;
            bool extended = finger is 11 or 19 or 38 or 42;
            gloves = gloves.TurnSubtree(finger, Vector3f.UnitZ, side * 0.38f)
                .TurnSubtree(finger + 1, Vector3f.UnitZ, side * (extended ? 0.55f : 0.18f))
                .TurnSubtree(finger + 2, Vector3f.UnitZ, side * (extended ? 0.75f : 0.27f));
        }

        start = ContactClipBuilder.LocalRotations(gloves);

        return
        [
            Clip(Stand, 3.2f, breath: 0.006f, bob: 0f),
            Clip(Move, 1.0f, breath: 0.004f, bob: 0.014f),
        ];

        BoneAnimation Clip(int id, float seconds, float breath, float bob) => ContactClipBuilder.KeyedClip(skeleton, id, seconds, loops: true, (t, locals) =>
        {
            // A slow breath lifts both fists and draws them a touch apart; a walk bobs them twice a stride.
            float lift = ((breath * SimMathF.Sin(MathF.Tau * t)) + (bob * SimMathF.Sin(2f * MathF.Tau * t))) * Metre;
            float apart = breath * 0.5f * SimMathF.Sin(MathF.Tau * t) * Metre;
            Vector3f right = rightGrip + new Vector3f(apart, 0f, lift);
            Vector3f left = leftGrip + new Vector3f(-apart, 0f, lift);
            ContactPose marks = new(root, root, root, root, root, root, left, right, root, root, weapon, secondary);
            return solver.Retarget(start, [], marks, locals);
        });
    }
}
