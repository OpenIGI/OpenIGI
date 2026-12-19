using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;

namespace OpenIGI.Game.Animation;

/// <summary>Finds a human skeleton's trunk and limbs by its shape: what the contact solve needs, on a rig of either game.</summary>
/// <remarks>
/// <para>
/// The pelvis is the root. Its children that run down are the legs, its child that runs up the spine. The spine is followed up
/// to the joint three bones branch from, the head and the two arms: that joint is the neck, the one below it the chest, the one
/// below that the spine's bend. An arm or a leg is the first three joints of its chain, past any zero-length pivot it hangs from.
/// Left is the side of negative x, as both games' rigs are built facing +y.
/// </para>
/// </remarks>
public static class HumanRigFinder
{
    /// <summary>Finds the rig.</summary>
    /// <param name="skeleton">The skeleton.</param>
    /// <returns>The rig, or <see langword="null"/> for a skeleton not built like a person.</returns>
    public static HumanRig? Find(BoneSkeleton skeleton)
    {
        ArgumentNullException.ThrowIfNull(skeleton);
        int[] parents = skeleton.Parents.ToArray();
        Vector3f[] rest = skeleton.RestTranslations.ToArray();
        int pelvis = Array.IndexOf(parents, BoneSkeleton.NoParent);
        if (pelvis < 0)
        {
            return null;
        }

        List<int> fromPelvis = Children(parents, pelvis);
        List<int> legs = [.. fromPelvis.Where(child => rest[child].Z < 0f)];
        int spine = fromPelvis.Where(child => rest[child].Z > 0f).DefaultIfEmpty(-1).MaxBy(child => child < 0 ? 0f : rest[child].Z);
        if (legs.Count < 2 || spine < 0)
        {
            return null;
        }

        // Up the spine to the branch of three or more: the neck.
        int neck = spine;
        while (Children(parents, neck) is { } above && above.Count < 3)
        {
            if (above.Count == 0)
            {
                return null;
            }

            neck = above.MaxBy(child => rest[child].Z);
        }

        int chest = parents[neck];
        int bend = parents[chest] == pelvis || parents[chest] < 0 ? chest : parents[chest];
        List<int> branch = Children(parents, neck);
        int headPivot = branch.MaxBy(child => rest[child].Z + rest[Past(parents, rest, child)].Z);
        int head = Past(parents, rest, headPivot);
        List<int> arms = [.. branch.Where(child => child != headPivot).Select(child => Past(parents, rest, child)).OrderBy(child => rest[child].X)];
        legs.Sort((a, b) => rest[a].X.CompareTo(rest[b].X));
        if (arms.Count < 2 || Chain(parents, arms[0]) is not { } leftArm || Chain(parents, arms[^1]) is not { } rightArm
            || Chain(parents, legs[0]) is not { } leftLeg || Chain(parents, legs[^1]) is not { } rightLeg)
        {
            return null;
        }

        return new HumanRig(pelvis, bend, chest, neck, head, leftArm, rightArm, leftLeg, rightLeg);
    }

    // Down past the zero-length pivots a rig hangs a limb or the head from (the sequel's collar and neck pivots), to the joint
    // the limb really turns at.
    private static int Past(ReadOnlySpan<int> parents, Vector3f[] rest, int bone)
    {
        while (rest[bone].LengthSquared < 4f && Children(parents, bone) is [int only])
        {
            bone = only;
        }

        return bone;
    }

    private static List<int> Children(ReadOnlySpan<int> parents, int bone)
    {
        List<int> children = [];
        for (int child = 0; child < parents.Length; child++)
        {
            if (parents[child] == bone)
            {
                children.Add(child);
            }
        }

        return children;
    }

    // A limb's first three joints, each the first child of the one before.
    private static LimbChain? Chain(ReadOnlySpan<int> parents, int upper)
    {
        List<int> below = Children(parents, upper);
        if (below.Count == 0)
        {
            return null;
        }

        int lower = below[0];
        List<int> end = Children(parents, lower);
        return end.Count == 0 ? null : new LimbChain(upper, lower, end[0]);
    }
}
