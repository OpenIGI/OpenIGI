using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;

namespace OpenIGI.Game.Animation.Ik;

/// <summary>
/// A body drawn turning as a person turns: however fast its facing changes -- a guard's mind turns him in a single tick -- its body
/// comes round after it, quickly at first and easing in, never faster than its manner has its hips turn, its trunk leading its
/// hips by up to <see cref="IkTuning.MostTrunkLead"/>, so its feet have a turn to step through.
/// </summary>
/// <remarks>
/// <para>
/// Stepped once a simulation tick (<see cref="Step(float, bool, float)"/>), laid on the pose before the feet are put on the ground
/// (<see cref="Apply"/>). Everything is turned about the body's up through its hips; whoever reads the body for its mind takes the
/// turn back out (<see cref="UpperYaw"/>).
/// </para>
/// <para>
/// In a manner of its own (<see cref="TurnManner"/>) a standing body leaves a small turn to its upper body: its hips stay where
/// they are until its facing is more than <see cref="TurnManner.Stays"/> from them, then come all the way round, to within
/// <see cref="IkTuning.TurnDone"/>; its trunk comes round at the manner's speed, not at once. On the move its hips follow the way
/// it goes as ever. Its head goes ahead of its trunk (<see cref="HeadCarry"/>): it keeps looking where it looked while the body
/// comes round under it, and turns to a new facing at the manner's own speed for a head.
/// </para>
/// </remarks>
public sealed class BodyTurn
{
    private float _lastYaw;
    private float _head;
    private bool _seen;

    /// <summary>Gets how far the drawn hips are turned from the body's facing, radians, positive anticlockwise about its up.</summary>
    public float Lag { get; private set; }

    /// <summary>Gets how far the trunk is turned from the hips, radians: toward the body's facing, once it has come round.</summary>
    public float Lead { get; private set; }

    /// <summary>Gets how far the drawn upper body -- trunk, arms and head -- is turned from the body's facing, radians.</summary>
    public float UpperYaw => Lag + Lead;

    /// <summary>Gets a value indicating whether the hips are coming round: not left where they are for the upper body to turn.</summary>
    public bool Turning { get; private set; }

    /// <summary>
    /// Gets how far the head is turned ahead of the upper body, toward the body's facing, radians: added to its look, and taken
    /// back out with it by whoever reads the body for its mind. Nought in the plain manner.
    /// </summary>
    public float HeadCarry { get; private set; }

    /// <summary>Catches the drawn body up with its facing at once, as at a cut.</summary>
    public void Reset()
    {
        Lag = 0f;
        Lead = 0f;
        HeadCarry = 0f;
        Turning = false;
        _seen = false;
    }

    /// <summary>Steps the turn one tick, in the plain manner.</summary>
    /// <param name="yaw">The body's facing now, radians anticlockwise about its up.</param>
    /// <param name="on">Whether the drawn body turns after its facing; off, it faces as the body does.</param>
    /// <param name="seconds">How long the tick is.</param>
    public void Step(float yaw, bool on, float seconds) => Step(yaw, on, seconds, TurnManner.Plain, moving: false, look: 0f);

    /// <summary>Steps the turn one tick.</summary>
    /// <param name="yaw">The body's facing now, radians anticlockwise about its up.</param>
    /// <param name="on">Whether the drawn body turns after its facing; off, it faces as the body does.</param>
    /// <param name="seconds">How long the tick is.</param>
    /// <param name="manner">The manner it turns in.</param>
    /// <param name="moving">Whether the body is going somewhere: its hips then follow its facing whatever the manner leaves standing.</param>
    /// <param name="look">How far its head is turned from its facing to look, radians anticlockwise about its up.</param>
    public void Step(float yaw, bool on, float seconds, in TurnManner manner, bool moving, float look)
    {
        if (!on || !_seen)
        {
            Lag = 0f;
            Lead = 0f;
            HeadCarry = 0f;
            Turning = false;
            _head = look;
        }
        else
        {
            TurnManner how = manner.OrPlain;
            float turned = Wrapped(yaw - _lastYaw);
            float lag = Wrapped(Lag - turned);
            float upper = lag + Lead;

            float caught = CatchHips(ref lag, seconds, how, moving);

            // The trunk: toward the facing, as near it as it can lead the hips, never slower than they come round under it.
            float most = Math.Clamp(-lag, -IkTuning.MostTrunkLead, IkTuning.MostTrunkLead);
            float step = Math.Max(how.TrunkSpeed * seconds, caught);
            float left = lag + most - upper;
            Lag = lag;
            Lead = MathF.Abs(left) <= step
                ? most
                : Math.Clamp(upper + MathF.CopySign(step, left) - lag, -IkTuning.MostTrunkLead, IkTuning.MostTrunkLead);
            HeadCarry = manner.IsPlain ? 0f : Carried(Wrapped(_head - turned), look, how.HeadSpeed * seconds);
            _head = UpperYaw + look + HeadCarry;
        }

        _lastYaw = yaw;
        _seen = true;
    }

    /// <summary>Gets the body's axes as its drawn hips have them.</summary>
    /// <param name="frame">The body's axes as its facing has them.</param>
    /// <returns>The axes turned by <see cref="Lag"/> about the body's up.</returns>
    public BodyFrame Turned(in BodyFrame frame) => Turned(frame, Lag);

    /// <summary>Gets the body's axes turned about its up.</summary>
    /// <param name="frame">The axes.</param>
    /// <param name="angle">The turn, radians.</param>
    /// <returns>The axes turned.</returns>
    public static BodyFrame Turned(in BodyFrame frame, float angle)
    {
        if (angle == 0f)
        {
            return frame;
        }

        AxisTurn turn = new(frame.Up, angle);
        return new BodyFrame(turn.Rotate(frame.Right), turn.Rotate(frame.Ahead), frame.Up, frame.Metre);
    }

    /// <summary>Lays the turn on a pose: the whole body turned by <see cref="Lag"/>, the trunk back by <see cref="Lead"/>.</summary>
    /// <param name="pose">The pose, its hips over its origin.</param>
    /// <param name="rig">The body's working bones.</param>
    /// <param name="up">The body's up in the pose's frame.</param>
    /// <returns>The pose turned; the one given when the body faces as it is drawn.</returns>
    public BonePose Apply(BonePose pose, HumanRig rig, Vector3f up)
    {
        ArgumentNullException.ThrowIfNull(pose);
        ArgumentNullException.ThrowIfNull(rig);
        if (Lag == 0f && UpperYaw == 0f)
        {
            return pose;
        }

        // About the body's up through its origin, not through wherever the clip sways its hips: the feet are held in that frame.
        Vector3f hips = pose.Positions[rig.Pelvis];
        Vector3f swayed = hips - (up * Vector3f.Dot(hips, up));
        BonePose turned = Lag == 0f
            ? pose
            : PoseOps.Shifted(pose.TurnSubtree(rig.Pelvis, up, Lag), new AxisTurn(up, Lag).Rotate(swayed) - swayed);

        // The trunk leads, half from the lower back and half from the chest.
        float lead = Lead * 0.5f;
        return lead == 0f ? turned : turned.TurnSubtree(rig.Spine, up, lead).TurnSubtree(rig.Chest, up, lead);
    }

    // How far ahead of the upper body the head is: it turns from where it was drawn to where it looks, and so goes ahead of a trunk
    // slower than it -- toward the facing only, no further than the trunk is behind, nor than a head turns.
    private float Carried(float head, float look, float step)
    {
        float left = Wrapped(look - head);
        head = MathF.Abs(left) <= step ? look : head + MathF.CopySign(step, left);
        float most = Math.Min(MathF.Abs(UpperYaw), IkTuning.MostHeadCarry);
        float carry = head - UpperYaw - look;
        return UpperYaw < 0f ? Math.Clamp(carry, 0f, most) : Math.Clamp(carry, -most, 0f);
    }

    // The hips: left where they are while the turn is small enough to be the upper body's, else brought all the way round.
    // Returns how far they came round this tick.
    private float CatchHips(ref float lag, float seconds, in TurnManner how, bool moving)
    {
        float size = MathF.Abs(lag);
        Turning = size > TurnThreshold(how, moving);
        if (!Turning)
        {
            return 0f;
        }

        float eased = size * (1f - SimMathF.Exp(-seconds / IkTuning.TurnEaseSeconds));
        float caught = Math.Min(eased, (moving ? IkTuning.MostTurnSpeed : how.HipsSpeed) * seconds);
        lag -= MathF.CopySign(caught, lag);
        if (MathF.Abs(lag) < IkTuning.SettledTurn)
        {
            lag = 0f;
            Turning = false;
        }

        return caught;
    }

    // How far the hips may be left behind before they turn: none while moving or in a manner that leaves nothing standing; less
    // once a turn is under way, so it carries through.
    private float TurnThreshold(in TurnManner how, bool moving)
    {
        if (moving || how.Stays <= 0f)
        {
            return 0f;
        }

        return Turning ? IkTuning.TurnDone : how.Stays;
    }

    private static float Wrapped(float angle) => MathF.IEEERemainder(angle, MathF.Tau);
}
