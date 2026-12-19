using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Animation.Ik;

namespace OpenIGI.Game.Animation;

/// <summary>
/// A man taken aback, built in code on any human rig (<see cref="HumanRigFinder"/>) and laid over whatever the body plays: drawn up
/// at something noticed, ducked at a start, recoiled when caught off his guard, flinched from a round past him, cowered under
/// fire. <b>Not retail</b>: neither game's guards start.
/// </summary>
/// <remarks>
/// <para>
/// The hips sink and step back over planted feet (<see cref="PoseOps.Planted"/>), and the trunk bends over them and turns to or
/// from the side it came from, all from the spine's joint -- so the arms and whatever the hands hold go with it as one. The head
/// is then laid back as the clip had it: his eye is moved by the start, and turned by none of it.
/// </para>
/// <para>
/// Hand-authored: no clip of either game's is sampled into it. How far in he is comes eased from <see cref="BodyReaction.AmountAt"/>.
/// </para>
/// </remarks>
public static class ReactionPose
{
    /// <summary>Lays a start over a pose.</summary>
    /// <param name="pose">The pose, as the body plays it.</param>
    /// <param name="rig">The body's working bones.</param>
    /// <param name="reaction">How far into which start he is.</param>
    /// <param name="frame">The body's axes in the pose's frame.</param>
    /// <returns>The pose taken aback; the one given for no start.</returns>
    public static BonePose Apply(BonePose pose, HumanRig rig, in BodyReaction reaction, in BodyFrame frame)
    {
        ArgumentNullException.ThrowIfNull(pose);
        ArgumentNullException.ThrowIfNull(rig);
        float amount = Math.Clamp(reaction.Amount, 0f, 1f);
        if (amount == 0f || ShapeOf(reaction.Kind) is not { } shape)
        {
            return pose;
        }

        float side = Math.Clamp(reaction.Side, -1f, 1f);
        Matrix3f head = pose.Rotations[rig.Head];
        Vector3f hips = ((frame.Up * -shape.Drop) + (frame.Ahead * -shape.Back) + (frame.Right * (side * shape.Shift))) * (amount * frame.Metre);
        BonePose moved = PoseOps.Planted(pose, rig, hips, frame.Up, frame.Ahead);

        // The trunk bends over the hips from the spine, forward for a positive bend, and turns there about the body's up, a
        // positive twist toward the side it came from (a turn to the right is a negative one about the up).
        float bend = amount * shape.Bend;
        Vector3f leaned = (frame.Up * SimMathF.Cos(bend)) + (frame.Ahead * SimMathF.Sin(bend));
        moved = PoseOps.Turned(moved, rig.Spine, frame.Up, leaned);
        moved = PoseOps.Turned(moved, rig.Spine, new AxisTurn(frame.Up, -side * amount * shape.Twist));
        return PoseOps.Laid(moved, rig.Head, head);
    }

    /// <summary>Gets a start's pose at its fullest, or <see langword="null"/> for none.</summary>
    /// <param name="kind">How hard he is taken aback.</param>
    /// <returns>The shape.</returns>
    public static ReactionShape? ShapeOf(ReactionKind kind) => kind switch
    {
        ReactionKind.Small => new ReactionShape(Drop: 0f, Back: 0f, Shift: 0.03f, Bend: -0.06f, Twist: 0.14f),
        ReactionKind.Big => new ReactionShape(Drop: 0.08f, Back: 0f, Shift: -0.02f, Bend: 0.2f, Twist: -0.08f),
        ReactionKind.Surprise => new ReactionShape(Drop: 0.05f, Back: 0.1f, Shift: 0f, Bend: -0.14f, Twist: 0f),
        ReactionKind.Flinch => new ReactionShape(Drop: 0.04f, Back: 0f, Shift: -0.03f, Bend: 0.14f, Twist: -0.1f),
        ReactionKind.Cower => new ReactionShape(Drop: 0.14f, Back: 0.03f, Shift: -0.05f, Bend: 0.36f, Twist: -0.14f),
        _ => null,
    };
}

/// <summary>A start's pose at its fullest.</summary>
/// <param name="Drop">How far the hips sink, in metres.</param>
/// <param name="Back">How far the hips step back, in metres.</param>
/// <param name="Shift">How far the hips go toward the side it came from, in metres; negative for away from it.</param>
/// <param name="Bend">How far the trunk bends forward over the hips, in radians; negative for back.</param>
/// <param name="Twist">How far the trunk turns toward the side it came from, in radians; negative for away from it.</param>
public readonly record struct ReactionShape(float Drop, float Back, float Shift, float Bend, float Twist);
