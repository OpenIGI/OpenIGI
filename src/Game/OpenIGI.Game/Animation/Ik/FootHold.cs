using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Animation.Ik;

/// <summary>
/// One foot held where it was planted, so it does not slide over the ground while the clip and the body move above it. Planted when
/// the clip's foot is near still and near the ground, it is held still and facing the way it faced. When the body turns or drifts
/// too far over it, it steps -- lifted, carried and set down under the clip's foot -- and plants there; when the clip moves it, as a
/// walk does, the clip takes it back, eased.
/// </summary>
/// <remarks>
/// A foot steps only when its body lets it (<see cref="Step"/>'s <c>mayStep</c>), so a body turning on the spot steps one foot at a
/// time; one left waiting pivots where it stands rather than twist past <see cref="IkTuning.UnplantTurn"/>. The thresholds are in
/// <see cref="IkTuning"/>.
/// </remarks>
public sealed class FootHold
{
    private Vector3d _heldAt;
    private float _heldFacing;
    private Vector3d _lastFoot;
    private Vector3f _lastOnBody;
    private bool _seen;
    private Vector3f _fromSlide;
    private float _fromTwist;
    private float _left;

    /// <summary>Gets a value indicating whether the foot is planted and held.</summary>
    public bool Planted { get; private set; }

    /// <summary>Gets a value indicating whether the foot is stepping: lifted and carried to under the clip's foot.</summary>
    public bool Stepping { get; private set; }

    /// <summary>Gets how far the foot is drawn from the clip's, in pose units, in the body's frame (right, ahead; no up).</summary>
    public Vector3f Slide { get; private set; }

    /// <summary>Gets how far the foot is turned about the body's up from the clip's, radians.</summary>
    public float Twist { get; private set; }

    /// <summary>Gets how high a stepping foot is lifted, in pose units.</summary>
    public float Lift { get; private set; }

    /// <summary>Gets how badly a planted foot wants to step: one or more once it is left far enough behind or turned.</summary>
    public float Need { get; private set; }

    /// <summary>Lets go of the foot at once, as at a cut.</summary>
    public void Reset()
    {
        Planted = false;
        Stepping = false;
        _seen = false;
        _left = 0f;
        Slide = Vector3f.Zero;
        Twist = 0f;
        Lift = 0f;
        Need = 0f;
    }

    /// <summary>Steps the hold one tick.</summary>
    /// <param name="foot">Where the clip has the foot this tick, in world units.</param>
    /// <param name="height">How high the clip has it over its ground, in metres.</param>
    /// <param name="placement">Where the body stands, and its axes.</param>
    /// <param name="seconds">How long the tick is.</param>
    /// <param name="mayStep">Whether the foot may start a step: not while the other is stepping.</param>
    public void Step(Vector3d foot, float height, in BodyPlacement placement, float seconds, bool mayStep = true)
    {
        float metre = placement.Frame.Metre;
        float facing = SimMathF.Atan2(placement.Frame.Ahead.Y, placement.Frame.Ahead.X);

        // Still in the world -- the foot a walk stands on as the body goes over it -- or still on the body -- a turn or a shove on
        // the spot, which carries a foot the clip does not move through the world with the body.
        Vector3f onBody = Body(placement.Frame, foot - placement.Origin);
        float moved = _seen ? Math.Min((float)Flat(foot - _lastFoot).Length, (onBody - _lastOnBody).Length) : float.MaxValue;
        float speed = seconds > 0f ? moved / metre / seconds : float.MaxValue;
        _lastFoot = foot;
        _lastOnBody = onBody;
        _seen = true;
        bool still = speed < IkTuning.PlantSpeed && height < IkTuning.PlantHeight;
        Need = 0f;

        if (Planted && Hold(foot, facing, placement, still, mayStep))
        {
            return;
        }

        if (Stepping)
        {
            Carry(foot, facing, placement, still, seconds);
            return;
        }

        Follow(foot, facing, placement, still, seconds);
    }

    // Planted: held where it stands, pivoting there past the most a foot turns. False once it is let go -- to step, or to the clip.
    private bool Hold(Vector3d foot, float facing, in BodyPlacement placement, bool still, bool mayStep)
    {
        float metre = placement.Frame.Metre;
        Vector3f slide = Body(placement.Frame, _heldAt - foot);
        float twist = Wrapped(_heldFacing - facing);
        if (!still)
        {
            // The clip is moving the foot itself: it is the clip's again.
            Planted = false;
            Start(slide, twist, IkTuning.ReleaseSeconds);
            return false;
        }

        if (MathF.Abs(twist) > IkTuning.UnplantTurn)
        {
            twist = MathF.CopySign(IkTuning.UnplantTurn, twist);
            _heldFacing = Wrapped(facing + twist);
        }

        Need = Math.Max(slide.Length / (IkTuning.StepReach * metre), MathF.Abs(twist) / IkTuning.StepTurn);
        if ((Need >= 1f && mayStep) || slide.Length > IkTuning.UnplantReach * metre)
        {
            Planted = false;
            Stepping = true;
            Start(slide, twist, IkTuning.StepSeconds);
            return false;
        }

        Slide = slide;
        Twist = twist;
        return true;
    }

    // Stepping: carried from where it stood to under the clip's foot along an arc, eased at both ends, and planted there.
    private void Carry(Vector3d foot, float facing, in BodyPlacement placement, bool still, float seconds)
    {
        _left = Math.Max(0f, _left - seconds);
        float done = 1f - (_left / IkTuning.StepSeconds);
        float eased = done * done * (3f - (2f * done));
        Slide = _fromSlide * (1f - eased);
        Twist = _fromTwist * (1f - eased);
        Lift = IkTuning.StepHeight * placement.Frame.Metre * SimMathF.Sin(MathF.PI * done);
        if (done < 1f)
        {
            return;
        }

        Stepping = false;
        Lift = 0f;
        if (still)
        {
            Plant(foot, facing, placement);
        }
    }

    // The clip's: easing back to its foot, linearly, and planted again once most of the way back.
    private void Follow(Vector3d foot, float facing, in BodyPlacement placement, bool still, float seconds)
    {
        float share = Math.Clamp(_left / IkTuning.ReleaseSeconds, 0f, 1f);
        Slide = _fromSlide * share;
        Twist = _fromTwist * share;
        _left = Math.Max(0f, _left - seconds);

        // Most of the way back in where it is and in how it is turned, or a foot let go turned too far would plant still turned
        // too far.
        float metre = placement.Frame.Metre;
        if (still
            && Slide.Length <= IkTuning.ReplantShare * IkTuning.UnplantReach * metre
            && MathF.Abs(Twist) <= IkTuning.ReplantShare * IkTuning.UnplantTurn)
        {
            Plant(foot, facing, placement);
        }
    }

    // Planted where it is drawn now, so it does not jump.
    private void Plant(Vector3d foot, float facing, in BodyPlacement placement)
    {
        Planted = true;
        _heldAt = foot + World(placement.Frame, Slide);
        _heldFacing = Wrapped(facing + Twist);
    }

    private void Start(Vector3f slide, float twist, float seconds)
    {
        _fromSlide = slide;
        _fromTwist = twist;
        _left = seconds;
        Slide = slide;
        Twist = twist;
    }

    private static Vector3d Flat(Vector3d v) => new(v.X, v.Y, 0.0);

    // A world offset in the body's frame, flattened onto its ground.
    private static Vector3f Body(in BodyFrame frame, Vector3d world)
    {
        Vector3f w = new((float)world.X, (float)world.Y, (float)world.Z);
        return new Vector3f(Vector3f.Dot(w, frame.Right), Vector3f.Dot(w, frame.Ahead), 0f);
    }

    private static Vector3d World(in BodyFrame frame, Vector3f body)
    {
        Vector3f w = FootPlacement.Into(frame, body);
        return new Vector3d(w.X, w.Y, w.Z);
    }

    private static float Wrapped(float angle) => MathF.IEEERemainder(angle, MathF.Tau);
}
