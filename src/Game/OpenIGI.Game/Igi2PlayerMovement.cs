namespace OpenIGI.Game;

/// <summary>Whose movement and look I.G.I. 2's player has (<see cref="Igi2GameplayCVars.Movement"/>).</summary>
public enum Igi2PlayerMovement
{
    /// <summary>I.G.I. 2's own: its gaits, its jump and its filtered mouse, as the game shipped.</summary>
    Igi2,

    /// <summary>Project I.G.I.'s: its body's walk, run, strafe, crouch, jump and fall, and the remaster's one-to-one mouse look.</summary>
    Igi1,
}

/// <summary>What <see cref="Igi2GameplayCVars.MovementCompare"/> stands in for the chosen movement with.</summary>
public enum Igi2MovementCompare
{
    /// <summary>Nothing: the chosen movement.</summary>
    Off,

    /// <summary>I.G.I. 2's own movement.</summary>
    Igi2,

    /// <summary>Project I.G.I.'s movement.</summary>
    Igi1,
}
