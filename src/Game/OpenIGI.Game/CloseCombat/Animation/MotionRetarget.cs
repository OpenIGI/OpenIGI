using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Animation;

namespace OpenIGI.Game.CloseCombat.Animation;

/// <summary>
/// Maps a motion take's bones onto a skeleton: which of its bones follows which, and the turn that matches the two at rest, read off
/// both bodies standing at ease.
/// </summary>
/// <remarks>
/// <para>
/// <b>The map.</b> The hips, the spine's middle and top, the neck and the head; each arm's upper arm, forearm and hand, and the
/// three joints of the finger the hand carries; each leg's thigh, shin, foot and toes. On the first game's rig that is every bone
/// of the body: the hips 0, the spine 1 and 2, the neck 3, the head 4 (its top, 5, rides it), the arms 8 to 13 and 14 to 19, the
/// legs 23 to 27 and 28 to 32. The collarbones have none of their own, the arms hanging from the neck, so their turn is carried in
/// the upper arms'; the jaw and the carried gun's bones keep the stand's.
/// </para>
/// <para>
/// <b>The match.</b> For each bone, its turn standing at ease is first swung so the bone points where the take's does standing at
/// ease (the hips by their up and their across together), and the offset from the take's stand to that is kept. A frame's turn
/// for the bone is then the take's turn times that offset: the bone points where the take's does, and twists as it twists.
/// </para>
/// </remarks>
public sealed class MotionRetarget
{
    private readonly (MotionBone Source, int Bone)[] _map;
    private readonly Quaternion32[] _offsets;

    /// <summary>Initializes a new instance of the <see cref="MotionRetarget"/> class.</summary>
    /// <param name="skeleton">The skeleton.</param>
    /// <param name="rig">Its trunk and limbs.</param>
    /// <param name="solver">A solver over the skeleton, to pose its stand with.</param>
    /// <param name="stand">The skeleton's own stand, as local rotations.</param>
    /// <param name="takeStand">The take's body standing at ease.</param>
    public MotionRetarget(BoneSkeleton skeleton, HumanRig rig, ContactPoseSolver solver, ReadOnlySpan<Quaternion32> stand, MotionFrame takeStand)
    {
        ArgumentNullException.ThrowIfNull(skeleton);
        ArgumentNullException.ThrowIfNull(rig);
        ArgumentNullException.ThrowIfNull(solver);
        ArgumentNullException.ThrowIfNull(takeStand);
        List<(MotionBone Source, MotionBone Toward, int Bone, int Child)> map = [.. Map(skeleton, rig)];
        map.Sort(static (a, b) => a.Bone.CompareTo(b.Bone));

        solver.Pose(stand, Vector3f.Zero);
        _map = new (MotionBone, int)[map.Count];
        _offsets = new Quaternion32[map.Count];
        for (int i = 0; i < map.Count; i++)
        {
            (MotionBone source, MotionBone toward, int bone, int child) = map[i];
            Quaternion32 swing;
            if (source == MotionBone.Pelvis)
            {
                swing = ContactPoseSolver.Align(
                    solver.Position(rig.Neck) - solver.Position(rig.Pelvis),
                    solver.Position(rig.RightArm.Upper) - solver.Position(rig.LeftArm.Upper),
                    takeStand.Position(MotionBone.Neck) - takeStand.Position(MotionBone.Pelvis),
                    takeStand.Position(MotionBone.RightUpperArm) - takeStand.Position(MotionBone.LeftUpperArm));
            }
            else
            {
                swing = child < 0
                    ? Quaternion32.Identity
                    : ContactPoseSolver.FromTo(solver.Position(child) - solver.Position(bone), takeStand.Position(toward) - takeStand.Position(source));
            }

            _map[i] = (source, bone);
            _offsets[i] = (takeStand.Rotation(source).Conjugate() * swing * solver.WorldRotation(bone)).Normalized();
        }
    }

    /// <summary>Gets the skeleton's bones' world turns for a frame of a take, in bone order.</summary>
    /// <param name="frame">The frame.</param>
    /// <returns>Each mapped bone and its turn.</returns>
    public (int Bone, Quaternion32 World)[] Targets(MotionFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        (int, Quaternion32)[] targets = new (int, Quaternion32)[_map.Length];
        for (int i = 0; i < _map.Length; i++)
        {
            targets[i] = (_map[i].Bone, (frame.Rotation(_map[i].Source) * _offsets[i]).Normalized());
        }

        return targets;
    }

    // Keep the rig's own closed grip below the wrist. The take only describes one finger,
    // which otherwise straightens the entire glove on a rig with a single finger chain.
    internal void RestoreGrip(ReadOnlySpan<Quaternion32> stand, Span<Quaternion32> locals)
    {
        foreach ((MotionBone source, int bone) in _map)
        {
            if (source is MotionBone.RightFinger or MotionBone.RightFinger1 or MotionBone.RightFinger2
                or MotionBone.LeftFinger or MotionBone.LeftFinger1 or MotionBone.LeftFinger2)
            {
                locals[bone] = stand[bone];
            }
        }
    }

    // Each take bone, the take bone it points towards, the skeleton's bone and the bone it points towards (-1 for none).
    private static List<(MotionBone Source, MotionBone Toward, int Bone, int Child)> Map(BoneSkeleton skeleton, HumanRig rig)
    {
        List<(MotionBone, MotionBone, int, int)> map = [(MotionBone.Pelvis, MotionBone.Neck, rig.Pelvis, rig.Neck)];
        if (rig.Spine != rig.Chest)
        {
            map.Add((MotionBone.Spine1, MotionBone.Spine2, rig.Spine, rig.Chest));
        }

        map.Add((MotionBone.Spine2, MotionBone.Neck, rig.Chest, rig.Neck));
        map.Add((MotionBone.Neck, MotionBone.Head, rig.Neck, rig.Head));
        map.Add((MotionBone.Head, MotionBone.HeadEnd, rig.Head, Child(skeleton, rig.Head, upward: true)));
        Arm(map, skeleton, rig.LeftArm, [MotionBone.LeftUpperArm, MotionBone.LeftForearm, MotionBone.LeftHand, MotionBone.LeftFinger, MotionBone.LeftFinger1, MotionBone.LeftFinger2, MotionBone.LeftFingerEnd]);
        Arm(map, skeleton, rig.RightArm, [MotionBone.RightUpperArm, MotionBone.RightForearm, MotionBone.RightHand, MotionBone.RightFinger, MotionBone.RightFinger1, MotionBone.RightFinger2, MotionBone.RightFingerEnd]);
        Leg(map, skeleton, rig.LeftLeg, [MotionBone.LeftThigh, MotionBone.LeftCalf, MotionBone.LeftFoot, MotionBone.LeftToe, MotionBone.LeftToeEnd]);
        Leg(map, skeleton, rig.RightLeg, [MotionBone.RightThigh, MotionBone.RightCalf, MotionBone.RightFoot, MotionBone.RightToe, MotionBone.RightToeEnd]);
        return map;
    }

    // Upper arm, forearm, hand, and the three joints of the hand's finger, each pointing at the next.
    private static void Arm(List<(MotionBone, MotionBone, int, int)> map, BoneSkeleton skeleton, LimbChain arm, MotionBone[] take)
    {
        int[] fingers = Chain(skeleton, arm.End, 3);
        int[] bones = [arm.Upper, arm.Lower, arm.End, .. fingers];
        Link(map, skeleton, bones, take);
    }

    // Thigh, shin, foot and toes, each pointing at the next.
    private static void Leg(List<(MotionBone, MotionBone, int, int)> map, BoneSkeleton skeleton, LimbChain leg, MotionBone[] take)
    {
        int[] toes = Chain(skeleton, leg.End, 1);
        int[] bones = [leg.Upper, leg.Lower, leg.End, .. toes];
        Link(map, skeleton, bones, take);
    }

    private static void Link(List<(MotionBone, MotionBone, int, int)> map, BoneSkeleton skeleton, int[] bones, MotionBone[] take)
    {
        for (int i = 0; i < bones.Length && i + 1 < take.Length; i++)
        {
            map.Add((take[i], take[i + 1], bones[i], i + 1 < bones.Length ? bones[i + 1] : Child(skeleton, bones[i])));
        }
    }

    // A bone's longest child, or with upward its highest: the one a chain runs on through; -1 for none.
    private static int Child(BoneSkeleton skeleton, int bone, bool upward = false)
    {
        int best = -1;
        float score = float.MinValue;
        for (int child = 0; child < skeleton.BoneCount; child++)
        {
            if (skeleton.Parents[child] != bone)
            {
                continue;
            }

            Vector3f rest = skeleton.RestTranslations[child];
            float measure = upward ? rest.Z : rest.LengthSquared;
            if (measure > score)
            {
                score = measure;
                best = child;
            }
        }

        return best;
    }

    // Up to a number of joints below a bone, each the longest child of the one before.
    private static int[] Chain(BoneSkeleton skeleton, int from, int count)
    {
        List<int> chain = [];
        int bone = from;
        while (chain.Count < count && Child(skeleton, bone) is >= 0 and var next)
        {
            chain.Add(next);
            bone = next;
        }

        return [.. chain];
    }
}
