using OpenIGI.Core.Numerics;
using OpenIGI.Game.Igi2.Collision;

namespace OpenIGI.Game.Igi2.Vehicles;

/// <summary>A train as a co-op server has it: how far along its rail, how fast, and how hard it pulls.</summary>
/// <param name="Distance">Its distance along the spline.</param>
/// <param name="Speed">Its speed, world units a tick.</param>
/// <param name="Thrust">Its thrust.</param>
public readonly record struct Igi2TrainLeg(float Distance, float Speed, float Thrust);

/// <content>A co-op client's copy of the train: running on the rail where the server's runs, killing nobody of itself.</content>
public sealed partial class Igi2TrainTask
{
    /// <summary>
    /// Gets or sets a value indicating whether it is a co-op client's copy of the server's: its program does not drive it, nor its
    /// kill boxes kill, but it runs where the server's runs (<see cref="Hold"/>).
    /// </summary>
    public bool IsPuppet { get; set; }

    // The level tick a client's copy last ran on by itself (RunOnAsPuppet).
    private int _reckonedTick = int.MinValue;

    /// <summary>Gets the train as it is now, as a server sends it.</summary>
    /// <returns>Its run.</returns>
    public Igi2TrainLeg Leg() => new(_position, _speed, _realThrust);

    /// <summary>Runs it where the server's runs, on a co-op client, its carriages behind it.</summary>
    /// <param name="leg">The server's train.</param>
    /// <param name="leadTicks">The ticks this client's own player runs ahead of the snapshot: the train it may ride is that far on.</param>
    /// <param name="flowTick">The level's tick, which keeps where it stood as the tick began.</param>
    /// <returns>Whether it was put there; left to run on, it was near enough already.</returns>
    /// <remarks>
    /// As a lift's car is (<see cref="Interaction.Igi2LiftTask.Follow"/>): one near enough is left to run on at the server's speed
    /// (<see cref="RunOnAsPuppet"/>). Put back every snapshot, it jumped by a tick's travel each time the lead came a tick longer or
    /// shorter -- the commands' queue on the server fills and drains -- and on mission 12's train that is most of a metre.
    /// </remarks>
    public bool Hold(in Igi2TrainLeg leg, int leadTicks, int flowTick)
    {
        foreach (Igi2TrainTask car in _rake)
        {
            car.IsPuppet = true;
        }

        _speed = leg.Speed;
        _realThrust = leg.Thrust;
        _idealThrust = leg.Thrust;
        float led = leg.Distance + (Signed(leg.Speed) * Math.Max(0, leadTicks));
        if (_isValidPosition && Math.Abs(led - _position) <= Math.Max(StrayUnits, Math.Abs(leg.Speed) * StrayTicks))
        {
            return false;
        }

        _position = led;
        Move(flowTick);
        return true;
    }

    // How far a client's train may stray from where the server's leads it before it is put there: a tick and a half of its travel,
    // and never less than a sixteenth of a metre (a train standing or barely moving).
    private const float StrayTicks = 1.5f;
    private const float StrayUnits = 256f;

    /// <summary>
    /// Runs a client's copy on a tick at the speed the server last gave it, as the server's own runs, until the server's next word.
    /// </summary>
    /// <param name="flowTick">The level's tick.</param>
    /// <remarks>
    /// <para>
    /// Held still between snapshots, the train stood through the rider's tick and then leapt the tick's travel as the snapshot came,
    /// outside any tick of the rider's; a snapshot late or lost held it two or three ticks and leapt them all. The rider is carried
    /// by the car's move in its own tick, so it was left behind, and the car's walls came through it.
    /// </para>
    /// </remarks>
    /// <para>
    /// Once a level tick at most: its anim task, its tick mirrored from the server's, may run many of its commands in one tick to
    /// catch up, and each would have carried the train a tick further.
    /// </para>
    private void RunOnAsPuppet(int flowTick)
    {
        if (_speed == 0f || flowTick == _reckonedTick)
        {
            return;
        }

        _reckonedTick = flowTick;
        _position = ((Fpu)Signed(_speed) + _position).F;
        Move(flowTick);
    }

    private float Signed(float speed) => FlipDirection ? -speed : speed;

    /// <summary>Gets a value indicating whether a player standing on a collider stands on this car: the collider is one of its solids.</summary>
    /// <param name="ground">What the player stands on.</param>
    /// <returns><see langword="true"/> when it is this car's.</returns>
    public bool Carries(OpenIGI.Game.Physics.IWorldCollider? ground)
    {
        if (ground is not Igi2RigidObject solid)
        {
            return false;
        }

        foreach (Igi2RigidObject own in _solids)
        {
            if (ReferenceEquals(own, solid))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Where each car of this locomotive's rake would stand at a distance along its rail, without moving any.</summary>
    /// <param name="distance">The locomotive's distance along its spline.</param>
    /// <returns>Each car's origin, the locomotive first, or <see langword="null"/> for a carriage or a distance off the spline.</returns>
    public Vector3d[]? CarOriginsAt(float distance)
    {
        if (_path is null || _rake.Length == 0 || !_path.TryWalk(distance, CouplingSteps(), out Vector3d[] points))
        {
            return null;
        }

        Vector3d[] origins = new Vector3d[_rake.Length];
        for (int i = 0; i < _rake.Length; i++)
        {
            origins[i] = _rake[i].OriginBetween(points[i], points[i + 1]);
        }

        return origins;
    }
}
