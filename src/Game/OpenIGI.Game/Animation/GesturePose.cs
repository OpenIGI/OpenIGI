using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Animation.Ik;

namespace OpenIGI.Game.Animation;

/// <summary>
/// A gesture built in code on any human rig (<see cref="HumanRigFinder"/>) and laid over whatever the body plays: a hand up to the
/// ear, a hand to the back of the neck, the weight on one leg, the back stretched. <b>Not retail</b>: neither game's guards make
/// any.
/// </summary>
/// <remarks>
/// <para>
/// The hips move over planted feet (<see cref="PoseOps.Planted"/>) and the trunk bends over them from the spine's joint, so the
/// arms and whatever the hands hold go with it; the head is then laid back as it was, so his eye is moved by a gesture and turned
/// by none. The left arm, the one a rifle's grip does not need, is bent onto a mark by the head with the two-bone solve, the
/// hand carried on the forearm.
/// </para>
/// <para>
/// A head cocked to listen is not laid on here: it is the look's to lay on, under its own turn (<see cref="BodyGesture.HeadRoll"/>).
/// Hand-authored: no clip of either game's is sampled into it.
/// </para>
/// </remarks>
public static class GesturePose
{
    /// <summary>How far a head is cocked to listen, in radians.</summary>
    public const float ListenRoll = 0.2094395f;

    /// <summary>Lays a gesture over a pose.</summary>
    /// <param name="pose">The pose, as the body plays it, the look already on it.</param>
    /// <param name="rig">The body's working bones.</param>
    /// <param name="gesture">How far into which gesture he is.</param>
    /// <param name="frame">The trunk's axes in the pose's frame.</param>
    /// <param name="head">The head's axes there: the trunk's, turned as the look turns it.</param>
    /// <returns>The pose with the gesture on it; the one given for none.</returns>
    public static BonePose Apply(BonePose pose, HumanRig rig, in BodyGesture gesture, in BodyFrame frame, in BodyFrame head)
    {
        ArgumentNullException.ThrowIfNull(pose);
        ArgumentNullException.ThrowIfNull(rig);
        float amount = Math.Clamp(gesture.Amount, 0f, 1f);
        if (amount == 0f || ShapeOf(gesture.Kind) is not { } shape)
        {
            return pose;
        }

        float side = gesture.Side < 0f ? -1f : 1f;
        BonePose moved = pose;
        if (shape.MovesTrunk)
        {
            Matrix3f faced = pose.Rotations[rig.Head];
            Vector3f hips = ((frame.Up * -shape.Drop) + (frame.Ahead * shape.Forward) + (frame.Right * (side * shape.Shift))) * (amount * frame.Metre);
            moved = PoseOps.Planted(pose, rig, hips, frame.Up, frame.Ahead);

            // The trunk bends over the hips from the spine: forward for a positive bend, and for a positive tilt away from the
            // side the hips went to, so the shoulders stay over the feet.
            float bend = amount * shape.Bend, tilt = amount * shape.Tilt;
            Vector3f leaned = (frame.Up * SimMathF.Cos(bend)) + (frame.Ahead * SimMathF.Sin(bend));
            moved = PoseOps.Turned(moved, rig.Spine, frame.Up, leaned);
            Vector3f tilted = (frame.Up * SimMathF.Cos(tilt)) + (frame.Right * (-side * SimMathF.Sin(tilt)));
            moved = PoseOps.Turned(moved, rig.Spine, frame.Up, tilted);
            moved = PoseOps.Laid(moved, rig.Head, faced);
        }

        return shape.Hand is { } hand ? Raised(moved, rig, hand, head, amount) : moved;
    }

    /// <summary>Gets a gesture's pose at its fullest, or <see langword="null"/> for one that lays nothing on the body here.</summary>
    /// <param name="kind">Which gesture.</param>
    /// <returns>The shape.</returns>
    public static GestureShape? ShapeOf(GestureKind kind) => kind switch
    {
        GestureKind.Radio => new GestureShape(0f, 0f, 0f, 0f, 0f, new HandMark(Out: 0.115f, Ahead: 0.02f, Up: 0.07f, ElbowUp: -0.5f, ElbowAhead: 0.35f)),
        GestureKind.RubNeck => new GestureShape(0f, 0f, 0f, 0.05f, 0f, new HandMark(Out: 0.05f, Ahead: -0.1f, Up: 0.02f, ElbowUp: 0.45f, ElbowAhead: 0.1f)),
        GestureKind.ShiftWeight => new GestureShape(Drop: 0.012f, Forward: 0f, Shift: 0.055f, Bend: 0f, Tilt: 0.06f, Hand: null),
        GestureKind.Stretch => new GestureShape(Drop: 0f, Forward: 0.035f, Shift: 0f, Bend: -0.13f, Tilt: 0f, Hand: null),
        _ => null,
    };

    // The left arm bent to bring its hand part of the way from where the pose has it onto a mark by the head, the elbow out to
    // the left; the hand is carried on the forearm, not kept turned as it was on what it held.
    private static BonePose Raised(BonePose pose, HumanRig rig, in HandMark hand, in BodyFrame head, float amount)
    {
        LimbChain arm = rig.LeftArm;
        Vector3f left = head.Right * -1f;
        Vector3f mark = pose.Positions[rig.Head] + (((left * hand.Out) + (head.Ahead * hand.Ahead) + (head.Up * hand.Up)) * head.Metre);
        Vector3f from = pose.Positions[arm.End];
        Vector3f toward = from + ((mark - from) * amount);
        Vector3f pole = left + (head.Up * hand.ElbowUp) + (head.Ahead * hand.ElbowAhead);
        TwoBoneSolution solved = TwoBoneIk.Solve(pose.Positions[arm.Upper], pose.Positions[arm.Lower], from, toward, pole);
        return PoseOps.Turned(PoseOps.Turned(pose, arm.Upper, solved.Upper), arm.Lower, solved.Lower);
    }
}

/// <summary>A gesture's pose at its fullest.</summary>
/// <param name="Drop">How far the hips sink, in metres.</param>
/// <param name="Forward">How far the hips go forward, in metres.</param>
/// <param name="Shift">How far the hips go toward the gesture's side, in metres.</param>
/// <param name="Bend">How far the trunk bends forward over the hips, in radians; negative for back.</param>
/// <param name="Tilt">How far the trunk tilts away from the gesture's side, in radians.</param>
/// <param name="Hand">Where the left hand goes by the head; <see langword="null"/> for a gesture that leaves the arms alone.</param>
public readonly record struct GestureShape(float Drop, float Forward, float Shift, float Bend, float Tilt, HandMark? Hand)
{
    /// <summary>Gets whether the gesture moves the hips or the trunk at all.</summary>
    public bool MovesTrunk => Drop != 0f || Forward != 0f || Shift != 0f || Bend != 0f || Tilt != 0f;
}

/// <summary>Where a raised hand goes, from the head's joint along the head's own axes, and which way its elbow points.</summary>
/// <param name="Out">How far out to the left, in metres.</param>
/// <param name="Ahead">How far forward, in metres; negative for behind.</param>
/// <param name="Up">How far up, in metres.</param>
/// <param name="ElbowUp">How far up the elbow points, against one to the left.</param>
/// <param name="ElbowAhead">How far forward the elbow points, against one to the left.</param>
public readonly record struct HandMark(float Out, float Ahead, float Up, float ElbowUp, float ElbowAhead);
