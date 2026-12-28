using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Animation.Ik;

namespace OpenIGI.Game.Animation;

/// <summary>A body's own axes in a pose's frame, and how many of the pose's units make a metre.</summary>
/// <param name="Right">The body's right.</param>
/// <param name="Ahead">Where the body faces.</param>
/// <param name="Up">The body's up.</param>
/// <param name="Metre">The pose's units in a metre.</param>
public readonly record struct BodyFrame(Vector3f Right, Vector3f Ahead, Vector3f Up, float Metre)
{
    /// <summary>Reads the body's world axes from the columns of its orientation.</summary>
    /// <param name="orientation">The orientation used by the simulation.</param>
    /// <returns>A frame in world units.</returns>
    public static BodyFrame FromWorld(Matrix3f orientation) =>
        new(orientation.Column1, orientation.Column2, orientation.Column3, (float)WorldUnits.PerMetre);
}

/// <summary>
/// The peek from cover, built in code on any human rig (<see cref="HumanRigFinder"/>) and laid over whatever the body plays: a
/// crouch down behind low cover, and a lean out past a wall's edge. <b>Not retail</b>: neither game's guards peek.
/// </summary>
/// <remarks>
/// <para>
/// <b>Crouched</b>, the hips drop <see cref="DuckDrop"/> and the trunk bends <see cref="DuckBend"/> forward over them;
/// <b>leaned</b>, the hips step <see cref="LeanShift"/> to the side and the trunk rolls <see cref="LeanRoll"/> out over them. Either
/// way the feet stay planted: the hips sink as far as the legs need to reach them, each leg is bent onto its own foot again, the
/// knee forward, and the foot kept turned as it was. The
/// arms, the head and the gun ride on the trunk, so the eye, the muzzle and every part a round is tested against go where the body
/// is drawn.
/// </para>
/// <para>
/// Hand-authored, eased in and out (a smoothstep on the amount): no clip of either game's is sampled into it.
/// </para>
/// </remarks>
public static class PeekPose
{
    /// <summary>How far the hips drop, crouched behind low cover, in metres.</summary>
    public const float DuckDrop = 0.6f;

    /// <summary>How far the trunk bends forward over the hips, crouched, in radians.</summary>
    public const float DuckBend = 0.5f;

    /// <summary>How far the hips step aside, leaned out, in metres.</summary>
    public const float LeanShift = 0.3f;

    /// <summary>How far the trunk rolls out over the hips, leaned out, in radians.</summary>
    public const float LeanRoll = 0.35f;

    // How high the eye stands over the joint the trunk rolls about, in metres, for where the lean puts it.
    private const float TrunkToEye = 0.75f;


    /// <summary>Gets how far the lean puts the eye to the side of where it stood, in metres.</summary>
    public static float LeanEyeReach { get; } = LeanShift + (SimMathF.Sin(LeanRoll) * TrunkToEye);

    /// <summary>Lays a peek over a pose.</summary>
    /// <param name="pose">The pose, as the body plays it.</param>
    /// <param name="rig">The body's working bones.</param>
    /// <param name="peek">How far out of his cover he is, and which way.</param>
    /// <param name="frame">The body's axes in the pose's frame.</param>
    /// <returns>The pose peeking; the one given when he is all the way out or not peeking at all.</returns>
    public static BonePose Apply(BonePose pose, HumanRig rig, in BodyPeek peek, in BodyFrame frame)
    {
        ArgumentNullException.ThrowIfNull(pose);
        ArgumentNullException.ThrowIfNull(rig);
        float duck = Ease(peek.Duck);
        float lean = MathF.CopySign(Ease(MathF.Abs(peek.Lean)), peek.Lean);
        if (duck == 0f && lean == 0f)
        {
            return pose;
        }

        // The hips move, sinking as far as the legs need to reach the feet; the feet are put back where they stood.
        Vector3f hips = (frame.Up * (-duck * DuckDrop * frame.Metre)) + (frame.Right * (lean * LeanShift * frame.Metre));
        BonePose moved = PoseOps.Planted(pose, rig, hips, frame.Up, frame.Ahead);

        // The trunk bends forward over the hips and rolls out to the side, from the spine's joint.
        float bend = duck * DuckBend;
        float roll = lean * LeanRoll;
        Vector3f leaned = ((frame.Up * (SimMathF.Cos(bend) * SimMathF.Cos(roll))) + (frame.Ahead * SimMathF.Sin(bend)) + (frame.Right * (SimMathF.Sin(roll) * SimMathF.Cos(bend)))).Normalized();
        return PoseOps.Turned(moved, rig.Spine, frame.Up, leaned);
    }

    // A smoothstep: still at either end, quickest midway.
    private static float Ease(float amount)
    {
        float t = Math.Clamp(amount, 0f, 1f);
        return t * t * (3f - (2f * t));
    }
}
