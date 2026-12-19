using OpenIGI.Game.Weapons;

namespace OpenIGI.Game.CloseCombat;

/// <summary>Which move what is in the attacker's hands makes.</summary>
/// <remarks>
/// <para>
/// One grab resolves into a non-lethal or a lethal finish. Which one depends on what is held and which the player asked
/// for. The garrote is a move of its own, possible only with the garrote in hand, and it only kills.
/// </para>
/// <para>
/// Empty hands choke out, or break the neck if a kill is asked for. A knife keeps its regular attack. A garrote only garrotes. Anything
/// else held, whether gun, pistol or device, knocks out with a blow; asking that grab for a kill breaks the neck instead,
/// as an empty-handed kill would. A grenade, mine, medipack or bomb in hand is not let go of for a move, so they refuse.
/// </para>
/// </remarks>
public static class CloseCombatSelection
{
    /// <summary>Selects the move.</summary>
    /// <param name="held">The category of what is in hand, or <see langword="null"/> for empty hands.</param>
    /// <param name="lethal">Whether the attacker asked for the lethal finish.</param>
    /// <returns>The move, or <see cref="CloseCombatMove.None"/> if what is held makes none.</returns>
    public static CloseCombatMove Select(WeaponCategory? held, bool lethal) => held switch
    {
        null => lethal ? CloseCombatMove.NeckSnap : CloseCombatMove.Choke,
        WeaponCategory.Garrote => CloseCombatMove.Garrote,
        WeaponCategory.Gun or WeaponCategory.Pistol or WeaponCategory.Shotgun or WeaponCategory.Binocular
            => lethal ? CloseCombatMove.NeckSnap : CloseCombatMove.KnockOut,
        _ => CloseCombatMove.None,
    };

    /// <summary>Gets what a move leaves its victim as.</summary>
    /// <param name="move">The move.</param>
    /// <returns>The outcome.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="move"/> is <see cref="CloseCombatMove.None"/> or unknown.</exception>
    public static CloseCombatOutcome OutcomeOf(CloseCombatMove move) => move switch
    {
        CloseCombatMove.Choke or CloseCombatMove.KnockOut => CloseCombatOutcome.Unconscious,
        CloseCombatMove.Garrote or CloseCombatMove.GarroteLunge or CloseCombatMove.NeckSnap => CloseCombatOutcome.Dead,
        _ => throw new ArgumentOutOfRangeException(nameof(move), move, "Not a move."),
    };
}
