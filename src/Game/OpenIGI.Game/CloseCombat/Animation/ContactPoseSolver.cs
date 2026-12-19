using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Animation;
using OpenIGI.Game.Animation.Ik;

namespace OpenIGI.Game.CloseCombat.Animation;

/// <summary>Poses a skeleton so its landmarks meet a <see cref="ContactPose"/>: the root placed and turned, the trunk bent, the four limbs reached.</summary>
/// <remarks>
/// <para>
/// The solve starts from a base pose of the skeleton's own, a stand or a kneel from its own clips, and changes only what the contacts
/// ask for, so the hands, the fingers and every bone the contacts do not name keep the base's own shape.
/// </para>
/// <para>
/// <b>Order.</b> The root is put at the hips and turned so the line from hips to chest and the line across the shoulders match
/// the contact's. The spine then bends the chest onto its mark, and the chest turns the head onto its own. Each limb last, by the
/// two-bone solution: the middle joint bent in the plane of the limb's root, its target and a pole, an elbow out and down, a knee
/// forward.
/// </para>
/// <para>
/// Every bone composes as <see cref="BonePose.Evaluate"/> does: a bone's world rotation is its parent's times its own, its
/// position its parent's plus its rest translation turned by the parent.
/// </para>
/// </remarks>
public sealed class ContactPoseSolver
{
    private readonly BoneSkeleton _skeleton;
    private readonly HumanRig _rig;
    private readonly Quaternion32[] _world;
    private readonly Vector3f[] _position;

    /// <summary>Initializes a new instance of the <see cref="ContactPoseSolver"/> class.</summary>
    /// <param name="skeleton">The skeleton.</param>
    /// <param name="rig">Which of its bones the contacts move.</param>
    public ContactPoseSolver(BoneSkeleton skeleton, HumanRig rig)
    {
        ArgumentNullException.ThrowIfNull(skeleton);
        ArgumentNullException.ThrowIfNull(rig);
        _skeleton = skeleton;
        _rig = rig;
        _world = new Quaternion32[skeleton.BoneCount];
        _position = new Vector3f[skeleton.BoneCount];
    }

    /// <summary>Solves one moment.</summary>
    /// <param name="basePose">The skeleton's own local rotations to start from.</param>
    /// <param name="target">Where the landmarks go, in world units, in the body's frame.</param>
    /// <param name="locals">Receives the solved local rotations.</param>
    /// <returns>The root's position: where the pose puts the hips.</returns>
    public Vector3f Solve(ReadOnlySpan<Quaternion32> basePose, in ContactPose target, Span<Quaternion32> locals)
    {
        basePose.CopyTo(locals);
        Vector3f root = target.Pelvis;
        Evaluate(locals, root);

        // The root, turned so the trunk and the shoulders lie as the contact's do.
        int pelvis = _rig.Pelvis;
        Vector3f up = Position(_rig.Neck) - Position(pelvis);
        Vector3f across = Position(_rig.RightArm.Upper) - Position(_rig.LeftArm.Upper);
        Quaternion32 turn = Align(up, across, target.Neck - target.Pelvis, target.RightShoulder - target.LeftShoulder);
        locals[pelvis] = (turn * locals[pelvis]).Normalized();
        Evaluate(locals, root);

        // Each joint of the trunk leans the next onto its mark, bottom to top: the spine the chest, the chest the neck, the neck the
        // head. A joint takes only the share of its turn the ones above it cannot, so the back curves rather than folds.
        AimPart(locals, _rig.Spine, _rig.Chest, target.Chest, root, 0.7f);
        Aim(locals, _rig.Spine, _rig.Chest, target.Chest, root);
        Aim(locals, _rig.Chest, _rig.Neck, target.Neck, root);
        Aim(locals, _rig.Neck, _rig.Head, target.Head, root);

        // Then each limb.
        Vector3f forward = _world[pelvis].Rotate(new Vector3f(0f, 1f, 0f));
        Vector3f down = new(0f, 0f, -1f);
        Reach(locals, _rig.LeftArm, target.LeftHand, down - forward + Side(_rig.LeftArm), root);
        Reach(locals, _rig.RightArm, target.RightHand, down - forward + Side(_rig.RightArm), root);
        Reach(locals, _rig.LeftLeg, target.LeftFoot, forward, root);
        Reach(locals, _rig.RightLeg, target.RightFoot, forward, root);
        return root;
    }

    /// <summary>
    /// Poses the skeleton from a motion frame: each bone the frame names turned to its world turn, parents first, the root stood at the
    /// hips; then each limb reached onto its end's mark, bent the way the turns bent it and its end kept turned as they turned it.
    /// </summary>
    /// <param name="basePose">The skeleton's own local rotations, which every bone the frame does not name keeps.</param>
    /// <param name="worlds">The world turns, by bone, in index order.</param>
    /// <param name="effectors">Where the hips stand and the hands and feet go, in world units, in the body's frame.</param>
    /// <param name="locals">Receives the local rotations.</param>
    /// <returns>The root's position: where the pose puts the hips.</returns>
    public Vector3f Retarget(ReadOnlySpan<Quaternion32> basePose, ReadOnlySpan<(int Bone, Quaternion32 World)> worlds, in ContactPose effectors, Span<Quaternion32> locals)
    {
        basePose.CopyTo(locals);
        Vector3f root = effectors.Pelvis;
        Evaluate(locals, root);
        foreach ((int bone, Quaternion32 world) in worlds)
        {
            Rotate(locals, bone, (world * _world[bone].Conjugate()).Normalized());
            Evaluate(locals, root);
        }

        Pin(locals, _rig.LeftArm, effectors.LeftHand, root);
        Pin(locals, _rig.RightArm, effectors.RightHand, root);
        Pin(locals, _rig.LeftLeg, effectors.LeftFoot, root);
        Pin(locals, _rig.RightLeg, effectors.RightFoot, root);
        return root;
    }

    /// <summary>Poses the skeleton as it stands in a set of local rotations, for its joints and turns to be read.</summary>
    /// <param name="locals">The local rotations.</param>
    /// <param name="root">Where the root stands.</param>
    public void Pose(ReadOnlySpan<Quaternion32> locals, Vector3f root) => Evaluate(locals, root);

    /// <summary>Gets a bone's world turn after the last solve or pose.</summary>
    /// <param name="bone">The bone.</param>
    /// <returns>Its turn.</returns>
    public Quaternion32 WorldRotation(int bone) => _world[bone];

    // A limb's end put on its mark: the middle joint kept bent the way it is, the end kept turned the way it is.
    private void Pin(Span<Quaternion32> locals, LimbChain limb, Vector3f mark, Vector3f root)
    {
        Quaternion32 end = _world[limb.End];
        Vector3f pole = Position(limb.Lower) - ((Position(limb.Upper) + Position(limb.End)) * 0.5f);
        Reach(locals, limb, mark, pole, root);
        Rotate(locals, limb.End, (end * _world[limb.End].Conjugate()).Normalized());
        Evaluate(locals, root);
    }

    /// <summary>Gets where a bone's joint is after the last solve, in world units.</summary>
    /// <param name="bone">The bone.</param>
    /// <returns>Its joint.</returns>
    public Vector3f Position(int bone) => _position[bone];

    // Outward from the body on the limb's own side: the direction from the chest to the limb's root, flattened.
    private Vector3f Side(LimbChain limb)
    {
        Vector3f side = Position(limb.Upper) - Position(_rig.Neck);
        return new Vector3f(side.X, side.Y, 0f).NormalizedOr(Vector3f.Zero);
    }

    // Turns a bone about its own joint so a child's joint heads for a mark.
    private void Aim(Span<Quaternion32> locals, int bone, int child, Vector3f mark, Vector3f root)
    {
        Vector3f from = Position(child) - Position(bone);
        Vector3f to = mark - Position(bone);
        Rotate(locals, bone, FromTo(from, to));
        Evaluate(locals, root);
    }

    // Turns a bone part of the way towards aiming a child at a mark, so a chain of joints shares a bend.
    private void AimPart(Span<Quaternion32> locals, int bone, int child, Vector3f mark, Vector3f root, float share)
    {
        Quaternion32 full = FromTo(Position(child) - Position(bone), mark - Position(bone));
        Quaternion32 part = Scaled(full, share);
        Rotate(locals, bone, part);
        Evaluate(locals, root);
    }

    // The two-bone solution (TwoBoneIk): the middle joint placed in the plane of the root, the target and the pole, then each bone turned onto it.
    internal void Reach(Span<Quaternion32> locals, LimbChain limb, Vector3f target, Vector3f pole, Vector3f root)
    {
        TwoBoneSolution solved = TwoBoneIk.Solve(Position(limb.Upper), Position(limb.Lower), Position(limb.End), target, pole);
        Rotate(locals, limb.Upper, Turn(solved.Upper));
        Evaluate(locals, root);
        Rotate(locals, limb.Lower, Turn(solved.Lower));
        Evaluate(locals, root);
    }

    private static Quaternion32 Turn(AxisTurn turn) => turn.Angle == 0f ? Quaternion32.Identity : Quaternion32.FromAxisAngle(turn.Axis, turn.Angle);

    // Applies a world-space turn to a bone, as a change of its local rotation.
    private void Rotate(Span<Quaternion32> locals, int bone, Quaternion32 worldTurn)
    {
        int parent = _skeleton.Parents[bone];
        Quaternion32 above = parent == BoneSkeleton.NoParent ? Quaternion32.Identity : _world[parent];
        Quaternion32 world = (worldTurn * _world[bone]).Normalized();
        locals[bone] = (above.Conjugate() * world).Normalized();
    }

    private void Evaluate(ReadOnlySpan<Quaternion32> locals, Vector3f root)
    {
        ReadOnlySpan<int> parents = _skeleton.Parents;
        ReadOnlySpan<Vector3f> rest = _skeleton.RestTranslations;
        for (int bone = 0; bone < parents.Length; bone++)
        {
            int parent = parents[bone];
            if (parent == BoneSkeleton.NoParent)
            {
                _world[bone] = locals[bone];
                _position[bone] = root + rest[bone];
                continue;
            }

            _world[bone] = (_world[parent] * locals[bone]).Normalized();
            _position[bone] = _position[parent] + _world[parent].Rotate(rest[bone]);
        }
    }

    // The turn that takes a frame given by an up and an across onto another.
    internal static Quaternion32 Align(Vector3f up, Vector3f across, Vector3f toUp, Vector3f toAcross)
    {
        Quaternion32 first = FromTo(up, toUp);
        Vector3f turnedAcross = first.Rotate(across);
        Vector3f axis = toUp.NormalizedOr(new Vector3f(0f, 0f, 1f));
        Vector3f fromFlat = turnedAcross - (axis * Vector3f.Dot(turnedAcross, axis));
        Vector3f toFlat = toAcross - (axis * Vector3f.Dot(toAcross, axis));
        return (FromTo(fromFlat, toFlat) * first).Normalized();
    }

    /// <summary>Gets the shortest turn taking one direction onto another.</summary>
    /// <param name="from">The direction turned.</param>
    /// <param name="to">The direction it ends along.</param>
    /// <returns>The turn; the identity for a direction of no length.</returns>
    public static Quaternion32 FromTo(Vector3f from, Vector3f to)
    {
        if (from.LengthSquared < 1e-12f || to.LengthSquared < 1e-12f)
        {
            return Quaternion32.Identity;
        }

        Vector3f u = from.Normalized();
        Vector3f v = to.Normalized();
        float dot = Vector3f.Dot(u, v);
        if (dot < -0.9999f)
        {
            return Quaternion32.FromAxisAngle(Perpendicular(u), MathF.PI);
        }

        Vector3f axis = Vector3f.Cross(u, v);
        return new Quaternion32(axis.X, axis.Y, axis.Z, 1f + dot).Normalized();
    }

    // The same turn about the same axis, by a share of its angle.
    private static Quaternion32 Scaled(Quaternion32 turn, float share)
    {
        float w = Math.Clamp(turn.W, -1f, 1f);
        float angle = 2f * SimMathF.Acos(w);
        float sine = MathF.Sqrt(Math.Max(0f, 1f - (w * w)));
        return sine < 1e-5f
            ? Quaternion32.Identity
            : Quaternion32.FromAxisAngle(new Vector3f(turn.X / sine, turn.Y / sine, turn.Z / sine), angle * share);
    }

    private static Vector3f Perpendicular(Vector3f v) =>
        (MathF.Abs(v.X) < 0.9f ? Vector3f.Cross(v, Vector3f.UnitX) : Vector3f.Cross(v, Vector3f.UnitY)).Normalized();
}
