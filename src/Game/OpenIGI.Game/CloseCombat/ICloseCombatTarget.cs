using OpenIGI.Core.Numerics;
using OpenIGI.Game.CloseCombat.Front;

namespace OpenIGI.Game.CloseCombat;

/// <summary>A body a move can be made on, as each game's soldiers present one.</summary>
/// <remarks>
/// The driver only reads a target and tells it what happens to it. Each game keeps its own soldiers' minds, animation
/// and death, and does what it is told in its own way.
/// </remarks>
public interface ICloseCombatTarget
{
    /// <summary>Gets an id for the target, the same on every peer: a co-op snapshot names a victim by it.</summary>
    int Id { get; }

    /// <summary>Gets where its feet are, in world units.</summary>
    Vector3d Position { get; }

    /// <summary>Gets which way it faces, in radians about the up axis: forward is <c>(-sin, cos)</c> across the ground.</summary>
    float Facing { get; }

    /// <summary>Gets whether it is dead, out cold, or already in someone's hold.</summary>
    bool IsDown { get; }

    /// <summary>Gets whether it may not be taken at all: a cutscene actor, a scripted body, an ally.</summary>
    bool IsExempt { get; }

    /// <summary>Gets whether it stands in a pose a move can start from.</summary>
    bool PoseAllows { get; }

    /// <summary>Takes it out of its own control: its mind stops, its movement stops, it plays the victim's side of the move.</summary>
    /// <param name="move">The move being made on it.</param>
    void Seize(CloseCombatMove move);

    /// <summary>Puts it where the hold has it this step.</summary>
    /// <param name="hold">Where the hold has it, and where the attacker is.</param>
    void Hold(in CloseCombatHold hold);

    /// <summary>Applies the move's outcome, the moment it goes limp.</summary>
    /// <param name="outcome">What the move leaves it as.</param>
    /// <param name="move">The move.</param>
    /// <param name="attacker">Where the attacker stands, in world units: the direction the blow or the pull came from.</param>
    void Finish(CloseCombatOutcome outcome, CloseCombatMove move, Vector3d attacker);

    /// <summary>Lets go of it before the move finished: the attacker was hurt, killed or pulled away. It is its own again.</summary>
    void Free();

    /// <summary>Gets how hard it is to put down face to face.</summary>
    FrontFoe Foe => FrontFoe.Guard;

    /// <summary>Is taken on face to face: its own mind and movement stop for the fight, but it keeps what it holds.</summary>
    void Confront() => Seize(CloseCombatMove.KnockOut);

    /// <summary>Gets whether it knows the attacker for an enemy and would swing at them in arm's reach.</summary>
    bool FightsBack => false;

    /// <summary>Gets where a move's take starts this body against its attacker: its feet, in world units, in the attacker's frame.</summary>
    /// <param name="move">The move.</param>
    /// <returns>
    /// The start, or <see langword="null"/> for a body not posed by the takes: then it is drawn into the hold, where a body posed by
    /// them stays where it stood and its attacker is carried onto it (<see cref="CloseCombatDriver.Carry"/>).
    /// </returns>
    Vector3f? TakeStart(CloseCombatMove move) => null;

    /// <summary>Gets the attacker's horizontal travel in the same local units as the victim's pose.</summary>
    /// <param name="clock">The move's current sample.</param>
    /// <returns>The displacement from the start of the take.</returns>
    Vector3f TakeTravel(CloseCombatClock clock) => Vector3f.Zero;
}

/// <summary>One step of a hold, as a victim is told it.</summary>
/// <param name="Move">The move.</param>
/// <param name="Phase">Its phase.</param>
/// <param name="Progress">How far through the phase, 0 to 1.</param>
/// <param name="Position">Where the hold puts the victim's feet, eased from where they stood, in world units.</param>
/// <param name="Facing">Which way the hold turns the victim, in radians.</param>
/// <param name="Attacker">Where the attacker's feet are, in world units: the frame a contact pose is solved in.</param>
/// <param name="AttackerFacing">Which way the attacker faces, in radians.</param>
/// <param name="AlignWeight">How far into the hold the victim has been drawn, 0 to 1.</param>
/// <param name="VictimStart">Where the victim's feet were as the move began, in world units.</param>
/// <param name="Take">The take the victim is posed by, or <see langword="null"/> for a move from behind's phases.</param>
/// <param name="TakeAt">How far through <paramref name="Take"/>, 0 to 1.</param>
public readonly record struct CloseCombatHold(
    CloseCombatMove Move,
    CloseCombatPhase Phase,
    float Progress,
    Vector3d Position,
    float Facing,
    Vector3d Attacker,
    float AttackerFacing,
    float AlignWeight,
    Vector3d VictimStart,
    string? Take = null,
    float TakeAt = 0f);
