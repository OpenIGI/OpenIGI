namespace OpenIGI.Game.CloseCombat;

/// <summary>A move made on a victim from behind, chosen by what is in the attacker's hands.</summary>
public enum CloseCombatMove
{
    /// <summary>No move can be made.</summary>
    None = 0,

    /// <summary>The garrote, used from behind: always lethal, and the victim can be dragged straight off it.</summary>
    Garrote,

    /// <summary>An empty-handed choke-hold held until the victim goes limp: non-lethal.</summary>
    Choke,

    /// <summary>An empty-handed grab finished by breaking the neck: lethal.</summary>
    NeckSnap,

    /// <summary>A blow to the head with whatever is held: a gun's butt, a pistol's grip, a device. Non-lethal.</summary>
    KnockOut,

    /// <summary>
    /// The garrote from further back: a lunge onto the victim before the wire goes round. The garrote is made so from
    /// <see cref="CloseCombatTiming.GarroteCloseMetres"/> back or more.
    /// </summary>
    GarroteLunge = 6,
}

/// <summary>What the moves are like beyond their choreography.</summary>
public static class CloseCombatMoves
{
    /// <summary>Gets whether a move ends with the victim still in the attacker's hands, dragged on from where it died.</summary>
    /// <param name="move">The move.</param>
    /// <returns>Whether the drag follows on with no letting go: the garrote, whose wire stays round the neck.</returns>
    public static bool EndsInDrag(this CloseCombatMove move) => move.IsGarrote();

    /// <summary>Gets whether a move is the garrote's, from close by or lunged.</summary>
    /// <param name="move">The move.</param>
    /// <returns>Whether it is.</returns>
    public static bool IsGarrote(this CloseCombatMove move) => move is CloseCombatMove.Garrote or CloseCombatMove.GarroteLunge;
}

/// <summary>What a finished move leaves the victim as.</summary>
public enum CloseCombatOutcome
{
    /// <summary>Out cold: down and harmless, but alive, and a body for others to find.</summary>
    Unconscious,

    /// <summary>Killed.</summary>
    Dead,
}

/// <summary>Why a move cannot be started on a victim right now.</summary>
/// <remarks>The order is the order <see cref="CloseCombatReach.Check"/> runs its tests in: the first that fails is the one reported.</remarks>
public enum CloseCombatRefusal
{
    /// <summary>Nothing stands in the way.</summary>
    None = 0,

    /// <summary>The attacker is not free on their feet: climbing, on a ladder, in a vehicle, already in a move, or dead.</summary>
    AttackerBusy,

    /// <summary>The attacker's hands are busy: reloading, throwing, placing, healing.</summary>
    HandsBusy,

    /// <summary>The victim is already down, dead, or getting back up.</summary>
    VictimDown,

    /// <summary>The victim is not one that can be taken: a cutscene actor or a scripted body.</summary>
    VictimExempt,

    /// <summary>The victim is too far, or something stands between the two.</summary>
    OutOfReach,

    /// <summary>Their feet are at too different heights: a step, a stair, a ledge.</summary>
    UnevenGround,

    /// <summary>The victim is in a pose the move cannot start from: lying, crouched behind cover, seated in a vehicle.</summary>
    VictimPose,

    /// <summary>The attacker is not behind the victim.</summary>
    NotBehind,
}
