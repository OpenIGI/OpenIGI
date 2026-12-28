using OpenIGI.Core.Numerics;

namespace OpenIGI.Formats.Animation;

/// <summary>
/// A posed skeleton — the world rotation and world position of every bone, as the engine's bone matrix
/// palette holds them.
/// </summary>
/// <remarks>
/// <para>
/// This is what <c>0x4D3A90</c> fills, one 132-byte record per bone, and what the skinning path
/// (<c>0x49B700</c>) reads out of the record at byte offsets 24..71.
/// </para>
/// </remarks>
public sealed partial class BonePose
{
    private readonly Matrix3f[] _rotations;
    private readonly Vector3f[] _positions;
    private readonly ReadOnlyMemory<int> _parents;

    private BonePose(Matrix3f[] rotations, Vector3f[] positions, ReadOnlyMemory<int> parents)
    {
        _rotations = rotations;
        _positions = positions;
        _parents = parents;
    }

    /// <summary>A pose another evaluator has already composed, bone by bone.</summary>
    /// <param name="rotations">Each bone's world rotation.</param>
    /// <param name="positions">Each bone's world position.</param>
    /// <param name="parents">Each bone's parent, or <see cref="BoneSkeleton.NoParent"/>.</param>
    /// <returns>The pose, over copies of the arrays.</returns>
    /// <exception cref="ArgumentException">The arrays differ in length.</exception>
    public static BonePose FromBones(ReadOnlySpan<Matrix3f> rotations, ReadOnlySpan<Vector3f> positions, ReadOnlySpan<int> parents)
    {
        if (positions.Length != rotations.Length || parents.Length != rotations.Length)
        {
            throw new ArgumentException("One rotation, position and parent per bone.", nameof(positions));
        }

        return new BonePose(rotations.ToArray(), positions.ToArray(), parents.ToArray());
    }

    /// <summary>Gets each bone's world rotation.</summary>
    public ReadOnlySpan<Matrix3f> Rotations => _rotations;

    /// <summary>Gets each bone's world position, in engine units.</summary>
    public ReadOnlySpan<Vector3f> Positions => _positions;

    /// <summary>Gets each bone's parent, or <see cref="BoneSkeleton.NoParent"/> for the root.</summary>
    /// <remarks>
    /// Carried through from the skeleton so a consumer can treat the pose as a set of <b>segments</b>
    /// rather than a cloud of points — which is what anything measuring a distance to a limb needs.
    /// </remarks>
    public ReadOnlySpan<int> Parents => _parents.Span;

    /// <summary>Gets the number of bones.</summary>
    public int BoneCount => _rotations.Length;

    /// <summary>Poses a skeleton from a local rotation per bone.</summary>
    /// <param name="skeleton">The hierarchy and its rest translations.</param>
    /// <param name="localRotations">
    /// One orientation per bone, each relative to its parent — what a clip's rotation tracks yield.
    /// </param>
    /// <param name="rootPosition">Where the root sits; the clip's root-motion track supplies this.</param>
    /// <param name="rootRotation">The orientation applied above the root, usually the object's own.</param>
    /// <returns>The posed skeleton.</returns>
    /// <exception cref="ArgumentNullException">A required argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="localRotations"/> is the wrong length.</exception>
    /// <remarks>
    /// The original recurses down the child and sibling links; this walks the bones in index order,
    /// which is equivalent and needs no recursion because <see cref="BoneSkeleton.IsTopologicallySorted"/>
    /// holds for every retail skeleton — a parent is always at a lower index than its child.
    /// </remarks>
    public static BonePose Evaluate(
        BoneSkeleton skeleton,
        ReadOnlySpan<Quaternion32> localRotations,
        Vector3f rootPosition = default,
        Matrix3f? rootRotation = null)
    {
        ArgumentNullException.ThrowIfNull(skeleton);
        if (localRotations.Length != skeleton.BoneCount)
        {
            throw new ArgumentException(
                $"The skeleton has {skeleton.BoneCount} bones but {localRotations.Length} rotations were given.",
                nameof(localRotations));
        }

        if (!skeleton.IsTopologicallySorted())
        {
            throw new ArgumentException(
                "The skeleton's parents are not in index order, so it cannot be posed in one pass.",
                nameof(skeleton));
        }

        Matrix3f above = rootRotation ?? Matrix3f.Identity;
        int count = skeleton.BoneCount;
        Matrix3f[] rotations = new Matrix3f[count];
        Vector3f[] positions = new Vector3f[count];
        ReadOnlySpan<int> parents = skeleton.Parents;
        ReadOnlySpan<Vector3f> rest = skeleton.RestTranslations;

        for (int bone = 0; bone < count; bone++)
        {
            int parent = parents[bone];
            Matrix3f parentRotation = parent == BoneSkeleton.NoParent ? above : rotations[parent];
            Vector3f parentPosition = parent == BoneSkeleton.NoParent ? rootPosition : positions[parent];

            // The position comes first and uses the *parent's* rotation: a bone sits at its parent's
            // origin, offset by its rest translation turned into the parent's frame.
            positions[bone] = Add(Rotate(parentRotation, rest[bone]), parentPosition);

            // The world orientation is the parent's composed with this bone's local one, parent on the
            // left. The original composes the quaternions as parent * local and converts once;
            // composing the matrices in that order is the same rotation. Reversing it is the transpose
            // trap that M6's camera fell into, so `AChainComposesParentFirst` pins the order.
            rotations[bone] = parentRotation * ToMatrix(localRotations[bone]);
        }

        return new BonePose(rotations, positions, skeleton.ParentIndices);
    }

    /// <summary>Converts an orientation to the 3×3 the palette stores.</summary>
    /// <param name="q">The orientation.</param>
    /// <returns>The rotation matrix, row-major.</returns>
    /// <remarks>
    /// Transcribed from <c>0x4D3A90</c>'s tail. It is the textbook conversion for an <c>(x, y, z, w)</c>
    /// quaternion, which is a useful confirmation that the key records really are stored in that order.
    /// </remarks>
    public static Matrix3f ToMatrix(Quaternion32 q)
    {
        float xx = q.X * q.X;
        float xy = q.X * q.Y * 2f;
        float xz = q.X * q.Z * 2f;
        float xw = q.X * q.W * 2f;
        float yy = q.Y * q.Y * 2f;
        float yz = q.Y * q.Z * 2f;
        float yw = q.Y * q.W * 2f;
        float zz = q.Z * q.Z * 2f;
        float zw = q.Z * q.W * 2f;
        float oneMinusTwoXX = 1f - (xx + xx);

        return new Matrix3f(
            1f - yy - zz, xy - zw, yw + xz,
            zw + xy, oneMinusTwoXX - zz, yz - xw,
            xz - yw, yz + xw, oneMinusTwoXX - yy);
    }

    // The palette applies its 3x3 as M * v -- 0x4D3A90 dots the matrix's ROWS with the rest
    // translation. Matrix3f.Transform is the engine's other convention, v * M (the columns), which is
    // the inverse rotation; using it here would place every bone by the transpose of the rotation its
    // own matrix applies.
    /// <summary>Turns a bone and everything below it about the bone's own joint — <c>Bone_Rotate</c> (<c>0x4D7070</c>).</summary>
    /// <param name="bone">The bone whose joint the turn is about.</param>
    /// <param name="axis">The turn's unit axis, in the pose's own frame.</param>
    /// <param name="angle">The turn, in radians.</param>
    /// <returns>The turned pose; this one when the turn is nothing or the bone is not in the rig.</returns>
    /// <remarks>
    /// The original multiplies the turn onto the left of every world rotation in the subtree and re-seats each child on
    /// its parent's turned frame, which is the subtree turned rigidly about the bone's position; the bone itself does not
    /// move. The turn's quaternion is made the way <c>Quat_SetAxisAngle</c> (<c>0x4B4660</c>) makes it.
    /// </remarks>
    public BonePose TurnSubtree(int bone, Vector3f axis, float angle) => TurnSubtrees([(bone, axis, angle)]);

    /// <summary>Applies joint turns in sequence, copying the palette only once.</summary>
    /// <param name="turns">Bone, world axis and angle in radians for each turn.</param>
    /// <returns>A new pose, or this pose if every turn is a no-op.</returns>
    public BonePose TurnSubtrees(ReadOnlySpan<(int Bone, Vector3f Axis, float Angle)> turns)
    {
        BonePose? result = null;
        foreach (var (bone, axis, angle) in turns)
        {
            if (angle == 0f || (uint)bone >= (uint)_rotations.Length)
            {
                continue;
            }

            result ??= CopyForEditing();
            result.TurnInPlace(bone, axis, angle);
        }

        return result ?? this;
    }

    /// <summary>Gets the turn <see cref="TurnSubtree"/> lays on a bone's rotation: about an axis, by an angle.</summary>
    /// <param name="axis">The axis, of unit length.</param>
    /// <param name="angle">The angle, radians.</param>
    /// <returns>The turn; by the angle negated, its undoing.</returns>
    public static Matrix3f TurnAbout(Vector3f axis, float angle)
    {
        float half = angle * 0.5f;
        float sin = SimMathF.Sin(half);
        return ToMatrix(new Quaternion32(axis.X * sin, axis.Y * sin, axis.Z * sin, SimMathF.Cos(half)));
    }

    private BonePose CopyForEditing() => new((Matrix3f[])_rotations.Clone(), (Vector3f[])_positions.Clone(), _parents);

    private void TurnInPlace(int bone, Vector3f axis, float angle)
    {
        Matrix3f turn = TurnAbout(axis, angle);

        Matrix3f[] rotations = _rotations;
        Vector3f[] positions = _positions;
        // On the stack: a soldier's look turns its head and spine every frame it is drawn.
        Span<bool> turned = rotations.Length <= 256 ? stackalloc bool[rotations.Length] : new bool[rotations.Length];
        turned.Clear();
        Vector3f joint = _positions[bone];
        turned[bone] = true;
        rotations[bone] = turn * rotations[bone];
        for (int i = bone + 1; i < rotations.Length; i++)
        {
            int parent = Parents[i];
            if (parent == BoneSkeleton.NoParent || !turned[parent])
            {
                continue;
            }

            turned[i] = true;
            rotations[i] = turn * rotations[i];
            Vector3f offset = new(positions[i].X - joint.X, positions[i].Y - joint.Y, positions[i].Z - joint.Z);
            positions[i] = Add(Rotate(turn, offset), joint);
        }
    }

    /// <summary>Gets the pose part of the way from one pose to another, turned joint by joint rather than moved point by point.</summary>
    /// <param name="from">The pose at <c>amount = 0</c>.</param>
    /// <param name="to">The pose at <c>amount = 1</c>, of the same rig.</param>
    /// <param name="amount">How far, 0 to 1.</param>
    /// <returns>The pose between.</returns>
    /// <remarks>
    /// Each bone's orientation is turned along the shorter arc, and each bone is seated on its parent's turned frame at its
    /// offset from the parent, so a limb swinging between the two poses sweeps its arc. Moving the points straight across
    /// instead takes the chord: a fist thrown through 60 degrees between two ticks drew an arm a seventh short at the middle,
    /// and bent sharply at every tick. A bone listed before its parent, which no evaluated pose has, is moved straight across.
    /// </remarks>
    /// <exception cref="ArgumentException">The poses are of different rigs.</exception>
    public static BonePose Blend(BonePose from, BonePose to, float amount)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        if (from.BoneCount != to.BoneCount)
        {
            throw new ArgumentException("Both poses must be of the same rig.", nameof(to));
        }

        if (amount <= 0f)
        {
            return from;
        }

        if (amount >= 1f)
        {
            return to;
        }

        int count = from.BoneCount;
        Matrix3f[] rotations = new Matrix3f[count];
        Vector3f[] positions = new Vector3f[count];
        for (int bone = 0; bone < count; bone++)
        {
            rotations[bone] = ToMatrix(BoneRotationSampler.Slerp(ToQuaternion(from._rotations[bone]), ToQuaternion(to._rotations[bone]), amount));
            int parent = to.Parents[bone];
            if (parent == BoneSkeleton.NoParent || parent >= bone)
            {
                positions[bone] = Vector3f.Lerp(from._positions[bone], to._positions[bone], amount);
                continue;
            }

            Vector3f offset = Vector3f.Lerp(Offset(from, bone, parent), Offset(to, bone, parent), amount);
            positions[bone] = Add(Rotate(rotations[parent], offset), positions[parent]);
        }

        return new BonePose(rotations, positions, to._parents);
    }

    /// <summary>
    /// Gets this pose with one bone and everything it carries part of the way to another pose's: the bone stays seated where
    /// this pose has it and is turned toward how the other pose faces it, and each joint it carries is turned in its own
    /// parent's frame. The rest of the body stays as it is.
    /// </summary>
    /// <param name="bone">The bone the mixed part hangs from.</param>
    /// <param name="over">The pose mixed in, of the same rig and in the same frame.</param>
    /// <param name="amount">How far, 0 to 1.</param>
    /// <returns>The pose mixed; this one for no amount.</returns>
    /// <remarks>
    /// The bone is turned in the poses' own frame, not its parent's, so what it carries ends up facing as it does in the other
    /// pose however differently the two set the hips under it: an aiming stance's trunk laid on a walk aims where it aimed.
    /// </remarks>
    /// <exception cref="ArgumentException">The poses are of different rigs.</exception>
    public BonePose MixSubtree(int bone, BonePose over, float amount)
    {
        ArgumentNullException.ThrowIfNull(over);
        if (over.BoneCount != BoneCount)
        {
            throw new ArgumentException("Both poses must be of the same rig.", nameof(over));
        }

        if (amount <= 0f || (uint)bone >= (uint)_rotations.Length)
        {
            return this;
        }

        float share = Math.Min(amount, 1f);
        Matrix3f[] rotations = (Matrix3f[])_rotations.Clone();
        Vector3f[] positions = (Vector3f[])_positions.Clone();
        bool[] mixed = new bool[rotations.Length];
        mixed[bone] = true;
        rotations[bone] = ToMatrix(BoneRotationSampler.Slerp(ToQuaternion(_rotations[bone]), ToQuaternion(over._rotations[bone]), share));
        for (int i = bone + 1; i < rotations.Length; i++)
        {
            int parent = Parents[i];
            if (parent == BoneSkeleton.NoParent || parent >= i || !mixed[parent])
            {
                continue;
            }

            mixed[i] = true;
            Quaternion32 mine = ToQuaternion(_rotations[parent].Transposed() * _rotations[i]);
            Quaternion32 theirs = ToQuaternion(over._rotations[parent].Transposed() * over._rotations[i]);
            rotations[i] = rotations[parent] * ToMatrix(BoneRotationSampler.Slerp(mine, theirs, share));
            Vector3f offset = Vector3f.Lerp(Offset(this, i, parent), Offset(over, i, parent), share);
            positions[i] = Add(Rotate(rotations[parent], offset), positions[parent]);
        }

        return new BonePose(rotations, positions, _parents);
    }

    /// <summary>Gets a pose turned as a whole, as <see cref="Evaluate"/> turns every bone under a root rotation.</summary>
    /// <param name="pose">The pose, in its own frame.</param>
    /// <param name="orientation">The turn.</param>
    /// <returns>The pose turned: each bone's rotation on the left, each position by the palette's <c>M . v</c>.</returns>
    public static BonePose Turn(BonePose pose, Matrix3f orientation)
    {
        ArgumentNullException.ThrowIfNull(pose);
        int count = pose.BoneCount;
        Matrix3f[] rotations = new Matrix3f[count];
        Vector3f[] positions = new Vector3f[count];
        Matrix3f inverse = orientation.Transposed();
        for (int bone = 0; bone < count; bone++)
        {
            rotations[bone] = orientation * pose._rotations[bone];
            positions[bone] = inverse.Transform(pose._positions[bone]);
        }

        return new BonePose(rotations, positions, pose._parents);
    }

    /// <summary>Gets the orientation a rotation matrix of this rig's convention (as <see cref="ToMatrix"/> builds it) is.</summary>
    /// <param name="m">The rotation, row-major.</param>
    /// <returns>The unit quaternion.</returns>
    public static Quaternion32 ToQuaternion(Matrix3f m)
    {
        float trace = m.M11 + m.M22 + m.M33;
        if (trace > 0f)
        {
            float s = MathF.Sqrt(trace + 1f) * 2f;
            return new Quaternion32((m.M32 - m.M23) / s, (m.M13 - m.M31) / s, (m.M21 - m.M12) / s, 0.25f * s).Normalized();
        }

        if (m.M11 > m.M22 && m.M11 > m.M33)
        {
            float s = MathF.Sqrt(1f + m.M11 - m.M22 - m.M33) * 2f;
            return new Quaternion32(0.25f * s, (m.M12 + m.M21) / s, (m.M13 + m.M31) / s, (m.M32 - m.M23) / s).Normalized();
        }

        if (m.M22 > m.M33)
        {
            float s = MathF.Sqrt(1f + m.M22 - m.M11 - m.M33) * 2f;
            return new Quaternion32((m.M12 + m.M21) / s, 0.25f * s, (m.M23 + m.M32) / s, (m.M13 - m.M31) / s).Normalized();
        }

        float r = MathF.Sqrt(1f + m.M33 - m.M11 - m.M22) * 2f;
        return new Quaternion32((m.M13 + m.M31) / r, (m.M23 + m.M32) / r, 0.25f * r, (m.M21 - m.M12) / r).Normalized();
    }

    // Where a bone sits from its parent, in the parent's own frame: the parent's rotation undone (its transpose) on the gap.
    private static Vector3f Offset(BonePose pose, int bone, int parent)
    {
        Matrix3f m = pose._rotations[parent];
        Vector3f gap = new(
            pose._positions[bone].X - pose._positions[parent].X,
            pose._positions[bone].Y - pose._positions[parent].Y,
            pose._positions[bone].Z - pose._positions[parent].Z);
        return new Vector3f(
            (m.M11 * gap.X) + (m.M21 * gap.Y) + (m.M31 * gap.Z),
            (m.M12 * gap.X) + (m.M22 * gap.Y) + (m.M32 * gap.Z),
            (m.M13 * gap.X) + (m.M23 * gap.Y) + (m.M33 * gap.Z));
    }

    private static Vector3f Rotate(Matrix3f m, Vector3f v) => new(
        (m.M11 * v.X) + (m.M12 * v.Y) + (m.M13 * v.Z),
        (m.M21 * v.X) + (m.M22 * v.Y) + (m.M23 * v.Z),
        (m.M31 * v.X) + (m.M32 * v.Y) + (m.M33 * v.Z));

    private static Vector3f Add(Vector3f left, Vector3f right) =>
        new(left.X + right.X, left.Y + right.Y, left.Z + right.Z);
}
