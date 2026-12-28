namespace OpenIGI.Game;

/// <summary>How I.G.I. 2's player moves this tick.</summary>
/// <param name="Movement">Whose movement.</param>
/// <param name="Weight">Whether its weapons slow Project I.G.I.'s walk.</param>
public readonly record struct Igi2MovementChoice(Igi2PlayerMovement Movement, bool Weight)
{
    /// <summary>Gets the choice the settings make now, the session's comparison standing in where one is set.</summary>
    public static Igi2MovementChoice Current =>
        From(Igi2GameplayCVars.Movement.Value, Igi2GameplayCVars.Igi1Weight.Value, Igi2GameplayCVars.MovementCompare.Value);

    /// <summary>Resolves the settings into a choice.</summary>
    /// <param name="movement">The chosen movement.</param>
    /// <param name="weight">Whether weapons slow Project I.G.I.'s walk.</param>
    /// <param name="compare">The session's comparison, which stands in for the movement where it is set.</param>
    /// <returns>The choice.</returns>
    public static Igi2MovementChoice From(Igi2PlayerMovement movement, bool weight, Igi2MovementCompare compare) => compare switch
    {
        Igi2MovementCompare.Igi2 => new(Igi2PlayerMovement.Igi2, weight),
        Igi2MovementCompare.Igi1 => new(Igi2PlayerMovement.Igi1, weight),
        _ => new(movement, weight),
    };

    /// <summary>The choice in words, for the line the player is shown when a comparison steps it.</summary>
    /// <returns>The text.</returns>
    public string Describe() => Movement == Igi2PlayerMovement.Igi2
        ? "Movement: I.G.I. 2"
        : $"Movement: Project I.G.I.{(Weight ? ", weapon weight" : string.Empty)}";
}
