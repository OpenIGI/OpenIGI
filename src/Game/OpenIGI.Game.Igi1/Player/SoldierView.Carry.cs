using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Animation;
using OpenIGI.Game.Animation.Ik;

namespace OpenIGI.Game.Igi1.Player;

/// <summary>
/// How the body carries itself over whatever it plays: its gun brought up to the shoulder and let down again, and the gestures a
/// guard makes of his own accord. <b>Not retail</b>: the original's soldiers raise their guns only to fire and make no gestures.
/// </summary>
public sealed partial class SoldierView
{
    // The gun-at-the-shoulder clip played beside the body's own, for its trunk, arms and head to be mixed toward; which clip it
    // is; and how far the mix has come, nought to one.
    private BoneObject? _shouldered;
    private int _shoulderedClip = -1;
    private float _gunUp;

    /// <summary>Gets the gesture the body makes -- see <see cref="GestureWith"/>.</summary>
    public BodyGesture Gesture { get; private set; }

    /// <summary>Gets or sets a value indicating whether he carries a torch lit, for the renderer to light with.</summary>
    public bool TorchLit { get; set; }

    /// <summary>Gets how far the gun is drawn up at the shoulder, nought to one -- see <see cref="CarryGun"/>.</summary>
    public float GunUp => _gunUp;

    /// <summary>Has the body make a gesture: a hand to the ear, the head cocked, the weight on one leg.</summary>
    /// <param name="gesture">How far into which gesture he is; none for none.</param>
    /// <remarks>
    /// Built in code on the rig (<see cref="GesturePose"/>) and laid on the pose after the look. The head is moved by it and
    /// turned by none of it but a listener's cock of the head, which a reader of the eye takes back out
    /// (<see cref="BodyGesture.HeadRoll"/>).
    /// </remarks>
    public void GestureWith(BodyGesture gesture)
    {
        if (IsDead || gesture == Gesture)
        {
            return;
        }

        Gesture = gesture;
        _pose = null;
        _unrotatedPose = null;
    }

    /// <summary>
    /// Steps how the gun is carried one tick: up at the shoulder, over legs that go on standing or walking as they were, or let
    /// down to how the body's own clip holds it.
    /// </summary>
    /// <param name="shoulderedAnimation">The clip that holds the gun at the shoulder, to carry it up; negative to let it down.</param>
    /// <param name="seconds">How long the tick is.</param>
    /// <remarks>
    /// The clip is the body's own standing aim. It plays beside the one the body is in, and the trunk and all it carries are
    /// mixed toward it joint by joint (<see cref="BonePose.MixSubtree"/>), eased up and down over a moment; the head stays
    /// as the body's own clip has it.
    /// </remarks>
    public void CarryGun(int shoulderedAnimation, float seconds)
    {
        bool up = !IsDead && shoulderedAnimation >= 0 && _bones.Set.TryGet(shoulderedAnimation, out _);
        if (up && shoulderedAnimation != _shoulderedClip)
        {
            _shouldered ??= new BoneObject(_bones.Set);
            _shouldered.Play(0, shoulderedAnimation, loops: true);
            _shoulderedClip = shoulderedAnimation;
        }

        float before = _gunUp;
        _gunUp = up
            ? Math.Min(1f, _gunUp + (seconds / IkTuning.GunRaiseSeconds))
            : Math.Max(0f, _gunUp - (seconds / IkTuning.GunLowerSeconds));
        if (_gunUp > 0f)
        {
            _shouldered?.Tick();
        }

        if (_gunUp > 0f || before > 0f)
        {
            _pose = null;
            _unrotatedPose = null;
        }
    }

    // The clip's pose with the gun as far up at the shoulder as it has come, before anything else is laid on it.
    private BonePose Shouldered(BonePose pose, Matrix3f? root)
    {
        if (_gunUp <= 0f || _shouldered is not { } aim)
        {
            return pose;
        }

        // Still at either end, quickest midway. The head is left as the body's own clip has it, up and looking where he looks,
        // not down on the stock as the aim has it: his eye is turned by none of this.
        float share = _gunUp * _gunUp * (3f - (2f * _gunUp));
        BonePose mixed = pose.MixSubtree(HumanUpperBody.Bone, aim.Pose(root), share);
        return Rig() is { } rig ? PoseOps.Laid(mixed, rig.Head, pose.Rotations[rig.Head]) : mixed;
    }

    // A listener's head cocked about the way the body faces, under the look's own nod and turn.
    private BonePose Cocked(BonePose pose, Vector3f ahead)
    {
        float roll = Gesture.HeadRoll;
        return roll == 0f ? pose
            : Rig() is { } rig ? LookChain.Nodded(pose, rig, ahead, roll)
            : pose.TurnSubtree(HumanUpperBody.NeckBone, ahead, roll);
    }

    // The gesture laid on a pose the look is already on: the hips' axes for what the body does, and the trunk's, turned as the
    // look turns the head, for where a hand goes by it.
    private BonePose Gestured(BonePose pose, in BodyFrame hips, in BodyFrame upper)
    {
        if (Gesture.IsNone || Rig() is not { } rig)
        {
            return pose;
        }

        float turned = (HeadTurnSign * Look.Turn) + (_spreadLook ? _turn.HeadCarry : 0f);
        return GesturePose.Apply(pose, rig, Gesture, hips, BodyTurn.Turned(upper, turned));
    }
}
