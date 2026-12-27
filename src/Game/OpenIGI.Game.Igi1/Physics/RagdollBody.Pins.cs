using System.Runtime.InteropServices;
using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Igi1.Physics;

/// <content>Pins: a body held by a hand, pulled to a point in the world while the rest of it hangs and drags behind.</content>
public sealed partial class RagdollBody
{
    /// <summary>How hard a grip pulls its bone towards the hands, in newtons a metre.</summary>
    /// <remarks>
    /// A spring, not a stop: a body yanked hard stretches out from the hands a little and comes after them, rather than
    /// being snapped to them and dragging its shoulder up with it.
    /// </remarks>
    public const double GripStiffness = 50000.0;

    /// <summary>How hard a grip's spring resists its bone moving, in newton-seconds a metre.</summary>
    /// <remarks>Well under critical for a limb: the held hand or foot bounces a little in the grip before it settles.</remarks>
    public const double GripDamping = 180.0;

    /// <summary>The most a grip on a wrist or an ankle lifts by, in newtons.</summary>
    /// <remarks>
    /// About a man's weight and a quarter: enough to raise the limb into the hands, not to hoist the body up by it. A body
    /// too heavy to lift by an arm lets the hand sag below the hands' height instead of being torn up off the floor.
    /// Across the ground the pull has no such limit.
    /// </remarks>
    public const double LimbGripLift = 1000.0;

    /// <summary>The most a grip on the head lifts by, in newtons: ten times a limb's, held up under the arms in both hands.</summary>
    public const double HeadGripLift = 10000.0;

    private readonly List<Grip> _pins = [];
    private int _wokenAt;

    /// <summary>Gets whether anything holds the body.</summary>
    /// <remarks>A held body is dragged: its contacts slide (<see cref="DraggedFriction"/>) and it trails heavily (<see cref="DraggedLinearDamping"/>).</remarks>
    public bool IsPinned => _pins.Count > 0;

    /// <summary>Gets whether the body has no muscle at all: it follows no clip and holds no pose, from the moment it dies or is taken hold of.</summary>
    public bool IsLimp { get; private set; }

    /// <summary>Lets every muscle go at once: a body killed in someone's hands hangs from them as it is.</summary>
    public void GoLimp() => IsLimp = true;

    /// <summary>Gets whether the muscles hold the pose the body died in whatever it is told to follow, as one let down from someone's hands does.</summary>
    public bool HoldsOwnPose { get; private set; }

    /// <summary>Gets how strong the muscles are against a body shot dead, which is 1.</summary>
    public double MuscleScale { get; private set; } = 1.0;

    /// <summary>Has the muscles hold the pose the body died in, at a share of a dead body's strength, as their tone fades.</summary>
    /// <param name="scale">Their strength against a body shot dead: 1, or <see cref="KnockedOutMuscle"/> for one put out cold.</param>
    public void HoldOwnPose(double scale)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(scale);
        HoldsOwnPose = true;
        MuscleScale = scale;
    }

    /// <summary>Holds a bone's body at a point from now on, until <see cref="Unpin"/>; wakes the body if it had come to rest.</summary>
    /// <param name="bone">The skeleton bone held; the body that moves it is the one pulled.</param>
    /// <param name="target">Where it is pulled to, in world units.</param>
    /// <param name="lift">The most the grip lifts by, in newtons: <see cref="LimbGripLift"/> or <see cref="HeadGripLift"/>.</param>
    /// <remarks>
    /// A bone already held is moved to the new point, so a drag calls this every tick with the hand's new place. The bone
    /// is pulled by a spring (<see cref="GripStiffness"/>, <see cref="GripDamping"/>) whose lift is limited, and while
    /// anything is held every joint limit gives a little (<see cref="DraggedLimitStiffness"/>).
    /// </remarks>
    public void Pin(int bone, Vector3d target, double lift = LimbGripLift)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(lift);
        int body = _rig.BodyOf(bone);
        if (body < 0)
        {
            return;
        }

        int at = _pins.FindIndex(pin => pin.Body == body);
        if (at >= 0)
        {
            _pins[at] = _pins[at] with { Target = target, Lift = lift };
        }
        else
        {
            _pins.Add(new Grip(body, target, lift));
        }

        Wake();
    }

    /// <summary>Lets go of every pin: the body falls free from where it is and settles again.</summary>
    public void Unpin()
    {
        _pins.Clear();
        Wake();
    }

    /// <summary>Starts a body that had come to rest moving again: it was touched, taken hold of or let go of.</summary>
    /// <remarks>Its muscles do not come back: it is only allowed to move and to come to rest again, from now.</remarks>
    public void Wake()
    {
        if (!IsValid)
        {
            return;
        }

        IsAtRest = false;
        _activeLimbs = 0;
        _stillTicks = 0;
        _restingTicks = 0;
        _wokenAt = _age;
    }

    // A new substep's springs start from nothing: XPBD sums each constraint's push over the passes of one substep only.
    private void BeginHeldSubstep()
    {
        foreach (ref Grip grip in CollectionsMarshal.AsSpan(_pins))
        {
            grip.Across = 0.0;
            grip.Up = 0.0;
        }

        Array.Clear(_limitPush);
    }

    // Each held body pulled toward its point by the grip's spring, against the world, which takes none of it: across the
    // ground without limit, and upwards no harder than the grip can lift.
    private void SolvePins()
    {
        foreach (ref Grip grip in CollectionsMarshal.AsSpan(_pins))
        {
            Vector3d gap = _position[grip.Body] - grip.Target;
            double across = Math.Sqrt((gap.X * gap.X) + (gap.Y * gap.Y));
            if (across > 1e-6)
            {
                Vector3d way = new(gap.X / across, gap.Y / across, 0.0);
                grip.Across = PullGrip(grip.Body, way, across, grip.Across, double.PositiveInfinity);
            }

            double lift = grip.Lift * RagdollImpulse.UnitsPerMetre * _substepSeconds * _substepSeconds;
            grip.Up = PullGrip(grip.Body, Vector3d.UnitZ, _position[grip.Body].Z - grip.Target.Z, grip.Up, lift);
        }
    }

    // One pass of the grip's spring along one direction, as an XPBD constraint with compliance and damping (Macklin et
    // al., XPBD, 2016): returns the push so far this substep, which is held to a limit on the force it stands for.
    private double PullGrip(int body, Vector3d way, double gap, double pushed, double limit)
    {
        double weight = _inverseMass[body];
        if (weight <= 0.0)
        {
            return pushed;
        }

        double compliance = 1.0 / (GripStiffness * _substepSeconds * _substepSeconds);
        double damping = GripDamping / (GripStiffness * _substepSeconds);
        double moved = Vector3d.Dot(_position[body] - _priorPosition[body], way);
        double push = -(gap + (compliance * pushed) + (damping * moved)) / (((1.0 + damping) * weight) + compliance);
        double total = Math.Clamp(pushed + push, -limit, limit);
        ApplyPositional(body, -1, Vector3d.Zero, Vector3d.Zero, way, -(total - pushed) * weight);
        return total;
    }

    // A held bone's body, where it is pulled to, how hard it may be lifted, and its spring's push so far this substep
    // across the ground and upwards (in kilogram world units).
    private record struct Grip(int Body, Vector3d Target, double Lift)
    {
        public double Across { get; set; }

        public double Up { get; set; }
    }
}
