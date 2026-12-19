using OpenIGI.Core.Numerics;
using OpenIGI.Game.CloseCombat.Animation;
using OpenIGI.Game.World;

namespace OpenIGI.Game.CloseCombat;

/// <summary>Where a dragger is in a drag.</summary>
public enum BodyDragStage
{
    /// <summary>Stooping to take hold.</summary>
    PickUp,

    /// <summary>Walking backwards with the body.</summary>
    Dragging,

    /// <summary>Letting go and straightening.</summary>
    PutDown,

    /// <summary>Standing still with the body in hand.</summary>
    Holding,
}

/// <summary>Where a dragged body is taken hold of: in both hands, by one limb, or by the head.</summary>
public enum BodyGrip
{
    /// <summary>By the left wrist.</summary>
    LeftHand,

    /// <summary>By the right wrist.</summary>
    RightHand,

    /// <summary>By the left ankle.</summary>
    LeftFoot,

    /// <summary>By the right ankle.</summary>
    RightFoot,

    /// <summary>By the head, in both hands, the wire still round the neck: a garroted body dragged straight on, head first.</summary>
    Head,
}

/// <summary>A body on the ground that can be dragged: a dead one or one out cold, as each game presents its own.</summary>
public interface IDraggableBody
{
    /// <summary>Gets an id for the body, the same on every peer.</summary>
    int Id { get; }

    /// <summary>Gets where its hips are, in world units.</summary>
    Vector3d Hips { get; }

    /// <summary>Gets where the part of it a grip takes hold of is, in world units.</summary>
    /// <param name="grip">The grip.</param>
    /// <returns>Where its wrist, ankle or head lies.</returns>
    Vector3d GripPoint(BodyGrip grip);

    /// <summary>Gets whether it lies on the ground, dead or out cold, and is not being dragged by anyone.</summary>
    bool CanBeDragged { get; }

    /// <summary>Takes hold of it: from now its ragdoll is pinned at the grip and follows the anchor.</summary>
    /// <param name="grip">Where it is held.</param>
    void Grab(BodyGrip grip);

    /// <summary>Moves the grip's anchor this step: the ragdoll's gripped bone is pulled to it, and the rest follows.</summary>
    /// <param name="anchor">Where the gripped bone is pulled to, in world units.</param>
    void Pull(Vector3d anchor);

    /// <summary>Lets go of it: the ragdoll falls free from where it is.</summary>
    void Drop();
}

/// <summary>One person dragging bodies: offering one to take hold of, and pulling it along until it is let go.</summary>
/// <remarks>
/// <para>
/// A body is taken hold of in both hands by its nearest wrist or ankle that the dragger can reach in a clear line, and the
/// dragger turns to face it as they stoop. They walk backwards, and the gripped bone is held where their hands are,
/// <see cref="ReachMetres"/> in front of them and <see cref="HandHeightMetres"/> up. Their walk is capped at
/// <see cref="SpeedMetresPerSecond"/> and their turn at <see cref="TurnRadiansPerSecond"/> while they drag.
/// </para>
/// <para>
/// Taking hold and letting go both take a moment: <see cref="PickUpSeconds"/> to stoop, the grip closing
/// <see cref="GripFraction"/> of the way through, and <see cref="PutDownSeconds"/> to let go and straighten. The body is let go
/// and control is back <see cref="PutDownControlFraction"/> of the way through; the straightening plays on until it ends or the
/// dragger moves.
/// </para>
/// </remarks>
public sealed class BodyDrag
{
    /// <summary>How far a body's nearer end may be from the dragger's feet to be taken hold of, in metres.</summary>
    public const double GrabMetres = 1.4;

    /// <summary>How far in front of the dragger the gripped bone is held, in metres: in their hands.</summary>
    public const double ReachMetres = 0.2;

    /// <summary>How high above the dragger's feet the gripped bone is held, in metres: their hands' height as they drag.</summary>
    public const double HandHeightMetres = 0.5;

    // The limbs a body is taken hold of by, in the order they are tried when two are as near.
    private static readonly BodyGrip[] Limbs = [BodyGrip.RightFoot, BodyGrip.LeftFoot, BodyGrip.RightHand, BodyGrip.LeftHand];

    // How far above the ground the line from a limb to the dragger is looked along, in metres, clear of the floor it lies on.
    private const double ReachLineMetres = 0.3;

    /// <summary>The fastest a dragger walks, in metres a second: the pace the drag walk's planted feet slide at.</summary>
    public const double SpeedMetresPerSecond = 1.35;

    /// <summary>The fastest a dragger turns, in radians a second.</summary>
    public const float TurnRadiansPerSecond = 7.0f;

    /// <summary>How long stooping and taking hold takes, in seconds.</summary>
    public const float PickUpSeconds = 1.04f;

    /// <summary>How far through stooping the hands close on the body: it is not pulled before then.</summary>
    public const float GripFraction = 0.269f;

    /// <summary>How long letting go and straightening takes, in seconds.</summary>
    public const float PutDownSeconds = 1.4f;

    /// <summary>How far through letting go the body is let go and the dragger has control again.</summary>
    public const float PutDownControlFraction = 0.171f;

    /// <summary>How long a dragger who has stopped walking and turning stays in the walk before standing still with the body, in seconds.</summary>
    public const float SettleSeconds = 0.2f;

    // How far the dragger may stray in a step, in metres, before the straightening after a put-down is given up for their walk.
    private const double StrayMetres = 0.01;

    // The slowest walk, in metres a second, and the slowest turn, in radians a second, that count as moving the body.
    private const double MovingMetresPerSecond = 0.1;
    private const double TurningRadiansPerSecond = 0.5;

    private Vector3d _lastDragger;
    private Vector3d? _handoff;

    private float _phaseSeconds;

    // Where the dragger stood and faced as the body was last pulled, and how long they have neither walked nor turned since.
    private Vector3d _pulledFrom = new(double.NaN, double.NaN, double.NaN);
    private float _pulledFacing = float.NaN;
    private float _stillSeconds = SettleSeconds;

    /// <summary>Gets the body being dragged, or <see langword="null"/>.</summary>
    public IDraggableBody? Body { get; private set; }

    /// <summary>Gets how it is held.</summary>
    public BodyGrip Grip { get; private set; }

    /// <summary>Gets whether the dragger is stooping to take hold.</summary>
    public bool PickingUp => Body is not null && _phaseSeconds < PickUpSeconds && !PuttingDown;

    /// <summary>Gets whether the dragger is letting go.</summary>
    public bool PuttingDown { get; private set; }

    /// <summary>Gets whether the dragger has a body in hand, or is still letting one go.</summary>
    public bool Active => Body is not null;

    /// <summary>Gets the stage the drag is in, or <see langword="null"/> with no body in hand and no straightening after one.</summary>
    public BodyDragStage? Stage =>
        PuttingDown ? BodyDragStage.PutDown
        : Body is null ? null
        : PickingUp ? BodyDragStage.PickUp
        : _stillSeconds < SettleSeconds ? BodyDragStage.Dragging
        : BodyDragStage.Holding;

    /// <summary>Gets whether the body is in hand and being pulled along, walking or standing: past the stoop, before letting go.</summary>
    public bool IsHauling => Stage is BodyDragStage.Dragging or BodyDragStage.Holding;

    /// <summary>
    /// Gets how far the dragger has turned to face the part they take hold of, 0 to 1: from nothing as they begin to stoop to all
    /// of it as their hands close on it, and all of it after.
    /// </summary>
    public float GripTurn => PickingUp ? Math.Clamp(_phaseSeconds / (PickUpSeconds * GripFraction), 0f, 1f) : 1f;

    /// <summary>Gets whether the dragger's own movement is held still: while stooping, and early in letting go.</summary>
    public bool HoldsDraggerStill => PickingUp || (PuttingDown && _phaseSeconds < PutDownSeconds * PutDownControlFraction);

    /// <summary>Finds the nearest wrist or ankle the dragger can take hold of, and the body it is on.</summary>
    /// <param name="dragger">The dragger's feet, in world units.</param>
    /// <param name="bodies">The bodies around.</param>
    /// <param name="walls">What stands between the dragger and a limb, or <see langword="null"/> to reach any in range.</param>
    /// <returns>The body and its grip, or <see langword="null"/>.</returns>
    /// <remarks>
    /// Nearest first: a limb with a wall, a rail or a crate between it and the dragger is passed over for the next nearest, so
    /// the hands never close on a wrist through the wall it lies against.
    /// </remarks>
    public (IDraggableBody Body, BodyGrip Grip)? Offer(Vector3d dragger, IEnumerable<IDraggableBody> bodies, WorldRayCast? walls = null)
    {
        ArgumentNullException.ThrowIfNull(bodies);
        if (Active)
        {
            return null;
        }

        double reach = WorldUnits.FromMetres(GrabMetres);
        List<(IDraggableBody Body, BodyGrip Grip, Vector3d At, double Distance)> limbs = [];
        foreach (IDraggableBody body in bodies)
        {
            if (!body.CanBeDragged)
            {
                continue;
            }

            foreach (BodyGrip grip in Limbs)
            {
                Vector3d at = body.GripPoint(grip);
                double dx = at.X - dragger.X;
                double dy = at.Y - dragger.Y;
                double distance = (dx * dx) + (dy * dy);
                if (distance <= reach * reach)
                {
                    limbs.Add((body, grip, at, distance));
                }
            }
        }

        double lift = WorldUnits.FromMetres(ReachLineMetres);
        foreach ((IDraggableBody body, BodyGrip grip, Vector3d at, _) in limbs.OrderBy(static limb => limb.Distance))
        {
            if (walls is null
                || !walls(new Vector3d(at.X, at.Y, at.Z + lift), new Vector3d(dragger.X, dragger.Y, dragger.Z + lift), out _))
            {
                return (body, grip);
            }
        }

        return null;
    }

    /// <summary>Takes hold of a body.</summary>
    /// <param name="body">The body.</param>
    /// <param name="grip">Where it is held.</param>
    public void Begin(IDraggableBody body, BodyGrip grip)
    {
        ArgumentNullException.ThrowIfNull(body);
        if (Active)
        {
            throw new InvalidOperationException("A body is already in hand.");
        }

        Body = body;
        Grip = grip;
        _handoff = null;
        PuttingDown = false;
        _phaseSeconds = 0f;
        _pulledFrom = new Vector3d(double.NaN, double.NaN, double.NaN);
        _pulledFacing = float.NaN;
        _stillSeconds = SettleSeconds;
        body.Grab(grip);
    }

    /// <summary>Goes on dragging a body already in hand, with no stooping to take hold: a garroted body, held as the kill ended.</summary>
    /// <param name="body">The body.</param>
    /// <param name="grip">Where it is held.</param>
    /// <param name="heldAt">The last animated position, when available, to blend into the drag along with the player's pose.</param>
    /// <exception cref="InvalidOperationException">A body is already in hand.</exception>
    public void Continue(IDraggableBody body, BodyGrip grip, Vector3d? heldAt = null)
    {
        Begin(body, grip);
        _handoff = heldAt;
        _phaseSeconds = PickUpSeconds;
    }

    /// <summary>Starts letting go of the body in hand.</summary>
    public void Release()
    {
        if (Body is null || PuttingDown)
        {
            return;
        }

        PuttingDown = true;
        _phaseSeconds = 0f;
        _lastDragger = new Vector3d(double.NaN, double.NaN, double.NaN);
    }

    /// <summary>Lets go at once: the dragger was hurt, killed or pulled away.</summary>
    public void DropNow()
    {
        Body?.Drop();
        Body = null;
        PuttingDown = false;
    }

    /// <summary>Stops the straightening after a put-down, as the dragger walks off.</summary>
    public void EndPutDown()
    {
        if (Body is null)
        {
            PuttingDown = false;
        }
    }

    /// <summary>Runs one step: pulls the body to the dragger's hands, or finishes letting it go.</summary>
    /// <param name="seconds">The step, in seconds.</param>
    /// <param name="dragger">The dragger's feet, in world units.</param>
    /// <param name="draggerFacing">Which way the dragger faces, in radians.</param>
    public void Tick(float seconds, Vector3d dragger, float draggerFacing)
    {
        if (Body is not { } body)
        {
            // Let go: the straightening plays on until it ends, or until the dragger walks off.
            if (PuttingDown)
            {
                _phaseSeconds += seconds;
                bool strayed = Vector3d.Distance(dragger, _lastDragger) > WorldUnits.FromMetres(StrayMetres);
                PuttingDown = _phaseSeconds < PutDownSeconds && !strayed;
                _lastDragger = dragger;
            }

            return;
        }

        _phaseSeconds += seconds;
        if (PuttingDown)
        {
            if (_phaseSeconds >= PutDownSeconds * PutDownControlFraction)
            {
                body.Drop();
                Body = null;
                _lastDragger = dragger;
            }

            return;
        }

        // Stooping, the hands have not closed on the body yet.
        if (PickingUp && _phaseSeconds < PickUpSeconds * GripFraction)
        {
            return;
        }

        TrackWalk(seconds, dragger, draggerFacing);
        Vector3d anchor = Anchor(dragger, draggerFacing);
        if (_handoff is { } held)
        {
            float blend = CloseCombatBlends.Of(CloseCombatBlendKind.Drag).Change;
            float t = blend > 0f ? Math.Clamp((_phaseSeconds - PickUpSeconds) / blend, 0f, 1f) : 1f;
            anchor = Vector3d.Lerp(held, anchor, t * t * (3f - (2f * t)));
            if (t >= 1f)
            {
                _handoff = null;
            }
        }

        body.Pull(anchor);
    }

    // Walking or turning keeps the drag walk going; standing a moment with neither settles into holding the body still.
    private void TrackWalk(float seconds, Vector3d dragger, float draggerFacing)
    {
        double walked = Vector3d.Distance(dragger, _pulledFrom);
        double turned = Math.Abs(Math.IEEERemainder(draggerFacing - _pulledFacing, Math.Tau));
        bool moving = seconds > 0f
            && ((walked > WorldUnits.FromMetres(MovingMetresPerSecond) * seconds) || (turned > TurningRadiansPerSecond * seconds));
        _stillSeconds = moving ? 0f : Math.Min(_stillSeconds + seconds, SettleSeconds);
        _pulledFrom = dragger;
        _pulledFacing = draggerFacing;
    }

    /// <summary>Gets where the gripped bone is held.</summary>
    /// <param name="dragger">The dragger's feet, in world units.</param>
    /// <param name="draggerFacing">Which way the dragger faces, in radians.</param>
    /// <returns>The anchor.</returns>
    public static Vector3d Anchor(Vector3d dragger, float draggerFacing) => AnchorAt(dragger, draggerFacing, ReachMetres, HandHeightMetres);

    private static Vector3d AnchorAt(Vector3d dragger, float draggerFacing, double aheadMetres, double heightMetres)
    {
        double reach = WorldUnits.FromMetres(aheadMetres);
        return new Vector3d(
            dragger.X - (SimMath.Sin(draggerFacing) * reach),
            dragger.Y + (SimMath.Cos(draggerFacing) * reach),
            dragger.Z + WorldUnits.FromMetres(heightMetres));
    }

    /// <summary>Caps a dragger's step and turn to what dragging allows.</summary>
    /// <param name="step">The step the dragger's own movement asked for, in world units.</param>
    /// <param name="turn">The turn it asked for, in radians.</param>
    /// <param name="seconds">The step's length, in seconds.</param>
    /// <returns>The capped step and turn.</returns>
    public static (Vector3d Step, float Turn) Limit(Vector3d step, float turn, float seconds)
    {
        double most = WorldUnits.FromMetres(SpeedMetresPerSecond) * seconds;
        double across = Math.Sqrt((step.X * step.X) + (step.Y * step.Y));
        Vector3d capped = across > most && across > 0.0
            ? new Vector3d(step.X * most / across, step.Y * most / across, step.Z)
            : step;
        float turnMost = TurnRadiansPerSecond * seconds;
        return (capped, Math.Clamp(turn, -turnMost, turnMost));
    }
}
