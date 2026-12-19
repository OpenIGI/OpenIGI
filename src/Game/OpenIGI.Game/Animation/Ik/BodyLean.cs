using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;

namespace OpenIGI.Game.Animation.Ik;

/// <summary>
/// A body drawn with its weight in its starts and stops: however suddenly its speed changes -- a guard is at his full walk on the
/// tick he sets off, and still on the tick he stops -- its trunk leans into the change and comes back up as it gets used to the
/// speed. It leans forward into a start and is set back, less far, by a stop.
/// </summary>
/// <remarks>
/// Stepped once a simulation tick from where the body stands (<see cref="Step"/>), laid on the pose after its feet are on the
/// ground (<see cref="Apply"/>). Only the trunk leans: the neck, and the arms and the head that hang from it, are laid back as
/// they were, so the body looks and points its gun where it did.
/// </remarks>
public sealed class BodyLean
{
    private Vector3d _last;
    private float _usedTo;
    private bool _seen;

    /// <summary>Gets how far the trunk leans forward over the hips, radians; negative, back.</summary>
    public float Pitch { get; private set; }

    /// <summary>Gets how fast the body went ahead over the ground the last tick, in metres a second; negative, backwards.</summary>
    public float Speed { get; private set; }

    /// <summary>Gets how fast the body went over the ground the last tick whichever way, in metres a second.</summary>
    public float Pace { get; private set; }

    /// <summary>Stands the body up straight at once, as at a cut.</summary>
    public void Reset()
    {
        Pitch = 0f;
        Speed = 0f;
        Pace = 0f;
        _usedTo = 0f;
        _seen = false;
    }

    /// <summary>Steps the lean one tick.</summary>
    /// <param name="at">Where the body stands, in world units.</param>
    /// <param name="frame">The body's axes, and how many world units a metre is.</param>
    /// <param name="gain">How far it leans for each metre a second its speed has just changed by, radians; nought for no lean.</param>
    /// <param name="seconds">How long the tick is.</param>
    public void Step(Vector3d at, in BodyFrame frame, float gain, float seconds)
    {
        Vector3d moved = at - _last;
        float perSecond = seconds > 0f ? 1f / (frame.Metre * seconds) : 0f;
        float ahead = (float)((moved.X * frame.Ahead.X) + (moved.Y * frame.Ahead.Y) + (moved.Z * frame.Ahead.Z)) * perSecond;
        float aside = (float)((moved.X * frame.Right.X) + (moved.Y * frame.Right.Y) + (moved.Z * frame.Right.Z)) * perSecond;
        float pace = MathF.Sqrt((ahead * ahead) + (aside * aside));
        _last = at;

        // Put somewhere else, not gone there: it goes on as it went.
        if (!_seen || pace > IkTuning.CarriedSpeed)
        {
            _seen = true;
            (ahead, pace) = (Speed, Pace);
        }

        Speed = ahead;
        Pace = pace;
        _usedTo += (ahead - _usedTo) * Eased(seconds, IkTuning.LeanSeconds);
        float change = ahead - _usedTo;
        float wanted = gain * (change < 0f ? change * IkTuning.StopLeanShare : change);
        wanted = Math.Clamp(wanted, -IkTuning.MostLean * IkTuning.StopLeanShare, IkTuning.MostLean);
        float pitch = Pitch + ((wanted - Pitch) * Eased(seconds, IkTuning.LeanEaseSeconds));
        Pitch = MathF.Abs(pitch) < IkTuning.SettledLean && MathF.Abs(wanted) < IkTuning.SettledLean ? 0f : pitch;
    }

    /// <summary>Lays the lean on a pose.</summary>
    /// <param name="pose">The pose, its feet on the ground.</param>
    /// <param name="rig">The body's working bones.</param>
    /// <param name="frame">The axes of the body's hips in the pose's frame.</param>
    /// <returns>The pose leaning; the one given when the body stands straight.</returns>
    public BonePose Apply(BonePose pose, HumanRig rig, in BodyFrame frame)
    {
        ArgumentNullException.ThrowIfNull(pose);
        ArgumentNullException.ThrowIfNull(rig);
        if (Pitch == 0f)
        {
            return pose;
        }

        Matrix3f neck = pose.Rotations[rig.Neck];
        Vector3f leaned = (frame.Up * SimMathF.Cos(Pitch)) + (frame.Ahead * SimMathF.Sin(Pitch));
        return PoseOps.Laid(PoseOps.Turned(pose, rig.Spine, frame.Up, leaned), rig.Neck, neck);
    }

    private static float Eased(float seconds, float constant) => constant > 0f ? 1f - SimMathF.Exp(-seconds / constant) : 1f;
}
