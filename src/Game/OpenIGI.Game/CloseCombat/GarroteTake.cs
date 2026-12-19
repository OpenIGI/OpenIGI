namespace OpenIGI.Game.CloseCombat;

/// <summary>
/// One of the garrote's takes, and its marks: the move runs at the take's own pace from start to end, in three phases cut at them.
/// </summary>
/// <param name="Name">The take.</param>
/// <param name="Seconds">How long it runs.</param>
/// <param name="GripFraction">How far through it the attacker is aligned on the victim: the pull-in's end.</param>
/// <param name="KillFraction">How far through it the victim is past saving: the hold's end, the struggle after it already lost.</param>
/// <param name="StartMetres">How far in front of the attacker the take starts the victim, in metres.</param>
public sealed record GarroteTake(string Name, float Seconds, float GripFraction, float KillFraction, double StartMetres)
{
    /// <summary>Gets the take made from close behind.</summary>
    public static GarroteTake Close { get; } = new("garrote_close", 91f / 30f, 12f / 91f, 18f / 91f, 1.24);

    /// <summary>Gets the take made from further back: a lunge and a jump onto the victim first.</summary>
    public static GarroteTake Lunge { get; } = new("garrote_distant", 94f / 30f, 27f / 94f, 33f / 94f, 2.59)
    {
        // The last 21 frames hold a nearly stationary crouch. Hand off to the drag there.
        End = 94f / 115f,
    };

    /// <summary>Gets the last sample used, as a fraction of the full recording.</summary>
    public float End { get; private init; } = 1f;

    /// <summary>Gets a garrote move's take.</summary>
    /// <param name="move">The move: <see cref="CloseCombatMove.Garrote"/> or <see cref="CloseCombatMove.GarroteLunge"/>.</param>
    /// <returns>The take.</returns>
    public static GarroteTake Of(CloseCombatMove move) => move == CloseCombatMove.GarroteLunge ? Lunge : Close;

    /// <summary>Gets the timing the move runs to: its phases cut at the take's marks.</summary>
    public CloseCombatTiming Timing => new(
        GripFraction * Seconds,
        (KillFraction - GripFraction) * Seconds,
        0f,
        (1f - KillFraction) * Seconds,
        1f);
}
