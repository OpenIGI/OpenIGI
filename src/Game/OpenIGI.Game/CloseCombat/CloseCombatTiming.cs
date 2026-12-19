namespace OpenIGI.Game.CloseCombat;

/// <summary>How long a move's phases last, and where in them its moments fall.</summary>
/// <param name="AlignSeconds">How long the victim takes to be drawn into the attacker's hold.</param>
/// <param name="HoldSeconds">How long the hold itself lasts, from grab to limp.</param>
/// <param name="NoiseFraction">How far through the hold the struggle is loud enough for others to hear.</param>
/// <param name="ReleaseSeconds">How long letting go takes.</param>
/// <param name="ControlFraction">How far through letting go the attacker has their own control back.</param>
/// <remarks>
/// <para>
/// Each length is the length of the take that plays the phase (<see cref="Animation.CloseCombatChoreography.Segment"/>), so each
/// plays at its own pace, and each fraction is where in that take its moment falls. A new take comes with new numbers here.
/// </para>
/// <para>
/// Kept here rather than read from the takes as they load: the server's clock runs a move for both sides of a co-op game, and
/// two players with different takes on disk must still agree on when its moments fall.
/// </para>
/// </remarks>
public readonly record struct CloseCombatTiming(
    float AlignSeconds,
    float HoldSeconds,
    float NoiseFraction,
    float ReleaseSeconds,
    float ControlFraction)
{
    /// <summary>Gets the timing of a move.</summary>
    /// <param name="move">The move.</param>
    /// <returns>Its timing.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="move"/> is <see cref="CloseCombatMove.None"/> or unknown.</exception>
    public static CloseCombatTiming Of(CloseCombatMove move) => move switch
    {
        // The wire round the throat, close by or lunged; past the kill point the victim is lost, and the take plays the struggle
        // out to its end, where the body is in hand for the drag.
        CloseCombatMove.Garrote or CloseCombatMove.GarroteLunge => GarroteTake.Of(move).Timing,

        // Taken down to the ground from behind (choke_start, 2.0 s) and held there until they go out, then let go and stood up
        // from (choke_end_pacify, 2.12 s).
        CloseCombatMove.Choke => new(2.00f, 3.20f, 0.30f, 2.12f, 0.60f),

        // The same takedown to the ground, finished with a twist of the neck instead of the wait: the twist's take
        // (choke_finish_snap) runs 2.8 s, the neck going a fifth of the way in.
        CloseCombatMove.NeckSnap => new(2.00f, 1.40f, 0.50f, 2.80f, 0.50f),

        // Shorten the approach and recovery, preserving the five ticks from the apex to contact.
        // Finish the fall before returning control so turning or walking cannot carry the body away.
        CloseCombatMove.KnockOut => new(18f / 30f, 14f / 30f, 5f / 14f, 1f, 1f),

        _ => throw new ArgumentOutOfRangeException(nameof(move), move, "Not a move."),
    };

    /// <summary>Gets how far behind a victim a move can be started from, in metres.</summary>
    /// <param name="move">The move.</param>
    /// <returns>The distance across the ground.</returns>
    /// <remarks>
    /// The garrote starts from further back than the arm's length every other move starts from: as far back as its lunge's take
    /// starts the victim.
    /// </remarks>
    public static double ReachMetresOf(CloseCombatMove move) => move.IsGarrote() ? GarroteTake.Lunge.StartMetres : CloseCombatReach.ReachMetres;

    /// <summary>The farthest the garrote's close take is made from, in metres; from further back it is the lunge.</summary>
    public const double GarroteCloseMetres = 1.8;

    /// <summary>Gets how far behind a victim a move is staged from, in metres: where its take starts the victim, or arm's length.</summary>
    /// <param name="move">The move.</param>
    /// <returns>The distance across the ground.</returns>
    public static double StagingMetresOf(CloseCombatMove move) => move.IsGarrote() ? GarroteTake.Of(move).StartMetres : 0.9;

    /// <summary>Gets the garrote move made on a victim at a distance: close by, or lunged.</summary>
    /// <param name="metres">How far the victim stands from the attacker, across the ground, in metres.</param>
    /// <returns>The move.</returns>
    public static CloseCombatMove GarroteAt(double metres) => metres < GarroteCloseMetres ? CloseCombatMove.Garrote : CloseCombatMove.GarroteLunge;

    /// <summary>Gets how far a move's struggle carries, in metres: guards within it hear something and come to look.</summary>
    /// <param name="move">The move.</param>
    /// <returns>The distance.</returns>
    public static double NoiseMetresOf(CloseCombatMove move) => move switch
    {
        CloseCombatMove.Garrote or CloseCombatMove.GarroteLunge or CloseCombatMove.Choke => 6.0,
        CloseCombatMove.KnockOut => 4.0,
        _ => 3.0,
    };
}
