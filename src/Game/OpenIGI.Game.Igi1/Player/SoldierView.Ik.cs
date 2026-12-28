using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Animation;
using OpenIGI.Game.Animation.Ik;

namespace OpenIGI.Game.Igi1.Player;

/// <summary>
/// The body's IK: drawn coming round after its facing, leaning into its starts and stops, its feet put on the ground, held where
/// they plant and stepped as it turns, and its head's turn spread down its trunk.
/// </summary>
public sealed partial class SoldierView
{
    private readonly BodyIk _ik = new();
    private readonly BodyTurn _turn = new();
    private readonly BodyLean _lean = new();

    // The rig the pose built in code works on -- the peek, the IK -- found once for the skeleton it was found on.
    private HumanRig? _rig;
    private BoneSkeleton? _rigOf;

    // Whether the head's turn is spread down the trunk: the body's IK is on.
    private bool _spreadLook;

    /// <summary>Gets the body's IK, as the last tick stepped it.</summary>
    public BodyIk Ik => _ik;

    /// <summary>
    /// Gets how far the drawn upper body -- the trunk, the arms and the head -- is turned about the body's up from its facing, radians:
    /// what a reader of the body for its mind takes back out, so the drawn turn changes nothing the soldier sees or where he aims from.
    /// </summary>
    public float DrawnTurn => _turn.UpperYaw;

    /// <summary>
    /// Gets how far the drawn head is turned ahead of the drawn upper body, toward the body's facing, radians about its up: laid on
    /// with the look, and taken back out with it wherever the eye is read.
    /// </summary>
    public float DrawnHeadCarry => _turn.HeadCarry;

    /// <summary>Gets how far the drawn hips are turned about the body's up from its facing, radians: where its legs stand.</summary>
    public float DrawnHipsTurn => _turn.Lag;

    /// <summary>Gets how far the drawn trunk leans forward over the hips into a change of speed, radians; negative, back.</summary>
    public float DrawnLean => _lean.Pitch;

    /// <summary>Gets the manner the drawn body turns and sets off in -- see <see cref="TurnIn"/>.</summary>
    public TurnManner Turn { get; private set; }

    /// <summary>Sets the manner the drawn body turns after its facing and leans into its starts and stops in.</summary>
    /// <param name="manner">The manner; none of its own for the plain one.</param>
    /// <remarks><b>Not retail</b>: a guard's mind has him turn and set off as his state of mind would.</remarks>
    public void TurnIn(in TurnManner manner) => Turn = IsDead ? default : manner;

    /// <summary>Steps the drawn body's turn after its facing one tick. <b>Not retail</b>: the original draws the body as it faces.</summary>
    /// <param name="frame">The body's axes as its facing has them.</param>
    /// <param name="on">Whether the drawn body turns after its facing: the body's IK is on and holds its feet.</param>
    /// <param name="seconds">How long the tick is.</param>
    /// <returns>The axes of the drawn hips: what the feet are held in.</returns>
    public BodyFrame TurnAfterFacing(in BodyFrame frame, bool on, float seconds)
    {
        bool was = IsTurning || IsLeaning;
        if (on)
        {
            _lean.Step(Position, frame, Turn.OrPlain.Lean, seconds);
        }
        else
        {
            _lean.Reset();
        }

        _turn.Step(
            SimMathF.Atan2(frame.Ahead.Y, frame.Ahead.X),
            on,
            seconds,
            Turn,
            moving: _lean.Pace > IkTuning.MovingSpeed,
            look: _spreadLook ? HeadTurnSign * Look.Turn : 0f);
        if (was || IsTurning || IsLeaning)
        {
            _pose = null;
            _unrotatedPose = null;
        }

        return _turn.Turned(frame);
    }

    /// <summary>Gets the body's working bones, or <see langword="null"/> when its skeleton is not a human one.</summary>
    /// <returns>The rig.</returns>
    public HumanRig? Rig()
    {
        BoneSkeleton skeleton = _bones.Set.Skeleton;
        if (!ReferenceEquals(skeleton, _rigOf))
        {
            _rigOf = skeleton;
            _rig = HumanRigFinder.Find(skeleton);
        }

        return _rig;
    }

    /// <summary>Gets the pose the clips put the body in, unturned, with nothing laid on it: what the IK reads its feet from.</summary>
    /// <returns>The pose.</returns>
    public BonePose ClipPose() => _bones.Pose();

    /// <summary>Steps the body's IK one tick. <b>Not retail</b>: the original lays nothing on its clips but the look.</summary>
    /// <param name="on">Whether the body's IK is on at all (the setting).</param>
    /// <param name="grounded">Whether the feet should be on the ground now: alive, standing on it and near enough to be seen.</param>
    /// <param name="placement">Where the body stands.</param>
    /// <param name="left">The ground under the left foot.</param>
    /// <param name="right">The ground under the right foot.</param>
    /// <param name="seconds">How long the tick is.</param>
    public void StepIk(bool on, bool grounded, in BodyPlacement placement, in FootGround left, in FootGround right, float seconds) =>
        StepIk(on, grounded, placement, left, right, seconds, clip: null);

    // Reuse the exact sample just used for the two ground queries.
    internal void StepIk(bool on, bool grounded, in BodyPlacement placement, in FootGround left, in FootGround right, float seconds, BonePose? clip)
    {
        float weight = _ik.Weight;
        bool spread = _spreadLook;
        _spreadLook = on;
        if (Rig() is { } rig && (on || weight > 0f))
        {
            _ik.Step(clip ?? _bones.Pose(), rig, placement, left, right, on && grounded, seconds);
        }

        if (_ik.Weight > 0f || weight > 0f || (spread != on && !Look.IsNone))
        {
            _pose = null;
            _unrotatedPose = null;
        }
    }

    /// <summary>
    /// Lets go at once of everything laid on the body's clips but the original's own look: its feet's holds, its turn after its
    /// facing and its lean, the look, peek, start and gesture its mind gave it, its gun at the shoulder and its torch.
    /// </summary>
    /// <remarks>
    /// A dead body is stepped as a corpse, which never steps any of these again: what a guard was doing as he died would stay laid
    /// on his fall for good -- his feet held where he stood while the death clip throws him down, his hips turned from a facing
    /// the death has turned him off.
    /// </remarks>
    private void LetGoOfBearing()
    {
        _ik.Reset();
        _turn.Reset();
        _lean.Reset();
        _spreadLook = false;
        Turn = default;
        Look = default;
        CoverPeek = default;
        Reaction = default;
        Gesture = default;
        _gunUp = 0f;
        _shoulderedClip = -1;
        _shouldered = null;
        TorchLit = false;
        _pose = null;
        _unrotatedPose = null;
    }

    // Whether the IK lays anything on the pose.
    private bool IsGrounding => _ik.Weight > 0f;

    // Whether the drawn body is still coming round after its facing.
    private bool IsTurning => _turn.Lag != 0f || _turn.UpperYaw != 0f;

    // Whether the drawn body leans into a change of speed.
    private bool IsLeaning => _lean.Pitch != 0f;

    // The pose turned as the drawn body is, and the axes of its hips and of its upper body.
    private (BonePose Pose, BodyFrame Hips, BodyFrame Upper) TurnedAfterFacing(BonePose pose, in BodyFrame frame) =>
        IsTurning && Rig() is { } rig
            ? (_turn.Apply(pose, rig, frame.Up), BodyTurn.Turned(frame, _turn.Lag), BodyTurn.Turned(frame, _turn.UpperYaw))
            : (pose, frame, frame);

    // The feet laid on the ground, before anything else is laid on the pose.
    private BonePose Grounded(BonePose pose, in BodyFrame frame) =>
        IsGrounding && Rig() is { } rig ? _ik.Apply(pose, rig, frame) : pose;

    // The trunk leaned over the hips into a start or back from a stop, over feet already on the ground.
    private BonePose Leaned(BonePose pose, in BodyFrame frame) =>
        IsLeaning && Rig() is { } rig ? _lean.Apply(pose, rig, frame) : pose;

    // The look: the head's nod about the body's side, then its turn about the body's up -- spread down the trunk with the IK on,
    // else both on the neck alone.
    private BonePose Glanced(BonePose pose, Vector3f up, Vector3f side, ReadOnlySpan<(int, Vector3f, float)> torso)
    {
        float carry = _spreadLook ? _turn.HeadCarry : 0f;
        if (Look.IsNone && carry == 0f)
        {
            return pose.TurnSubtrees(torso);
        }

        // Keep the torso, nod and glance in order, copying the palette once for the whole look.
        Span<(int, Vector3f, float)> turns = stackalloc (int, Vector3f, float)[torso.Length + 2];
        torso.CopyTo(turns);
        if (_spreadLook && Rig() is { } rig)
        {
            turns[^2] = (rig.Neck, side, Look.Nod * IkTuning.NeckNodShare);
            turns[^1] = (rig.Head, side, Look.Nod * (1f - IkTuning.NeckNodShare));
            return LookChain.Apply(pose, rig, up, (HeadTurnSign * Look.Turn) + carry, HeadTurnSign * Look.Trunk, turns);
        }

        turns[^2] = (HumanUpperBody.NeckBone, side, Look.Nod);
        turns[^1] = (HumanUpperBody.NeckBone, up, HeadTurnSign * Look.Turn);
        return pose.TurnSubtrees(turns);
    }
}
