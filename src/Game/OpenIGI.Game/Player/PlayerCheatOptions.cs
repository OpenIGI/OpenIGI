namespace OpenIGI.Game.Player;

/// <summary>The cheats in force for one player, as one immutable value.</summary>
/// <param name="SpeedMultiplier">Scales root-motion movement, air control and horizontal jump carry.</param>
/// <param name="JumpMultiplier">Scales the vertical jump launch speed.</param>
/// <param name="HealthMultiplier">Scales the maximum health humanplayer.qvm's argument 7 sets.</param>
/// <param name="InfiniteHealth">Whether hits, falls and fences leave the player's health untouched.</param>
/// <param name="InfiniteAmmo">Whether firing takes nothing: magazines stay full and reserves untouched.</param>
/// <param name="AllWeapons">Whether the player carries every weapon the mission loaded.</param>
/// <param name="UnlockAllLevels">Whether every campaign mission may be played.</param>
/// <param name="NoRecoil">Whether fired rounds leave the view where it was.</param>
/// <param name="NoReload">Whether the magazine refills from the reserve without a reload, until the reserve runs out.</param>
public readonly record struct PlayerCheatOptions(
    float SpeedMultiplier,
    float JumpMultiplier,
    float HealthMultiplier,
    bool InfiniteHealth,
    bool InfiniteAmmo,
    bool AllWeapons,
    bool UnlockAllLevels,
    bool NoRecoil,
    bool NoReload)
{
    /// <summary>Gets a value indicating whether guards and cameras do not see the player.</summary>
    public bool Unseen { get; init; }

    /// <summary>Gets the multiplier on gravity's pull on the player while airborne: one is the game's own.</summary>
    /// <remarks>No cheat sets it; the mission modifiers' low gravity does (<see cref="Modifiers.MissionModifiers.Gravity"/>).</remarks>
    public float GravityMultiplier { get; init; } = 1f;

    /// <summary>Gets a value indicating whether any damage kills the player: the mission modifiers' one hit.</summary>
    public bool OneHit { get; init; }

    /// <summary>Gets the multiplier on the player's recoil and spread: steady aim's, below one. Not a cheat of its own.</summary>
    public float AimScale { get; init; } = 1f;

    /// <summary>Gets the share of its health the player is held to under <see cref="OneHit"/>: too little for any hit to leave.</summary>
    public const float OneHitHealthShare = 0.001f;

    /// <summary>Gets the set with every cheat off: the unmodified game.</summary>
    public static PlayerCheatOptions Retail { get; } = new(
        SpeedMultiplier: 1f,
        JumpMultiplier: 1f,
        HealthMultiplier: 1f,
        InfiniteHealth: false,
        InfiniteAmmo: false,
        AllWeapons: false,
        UnlockAllLevels: false,
        NoRecoil: false,
        NoReload: false);

    /// <summary>
    /// Gets the cheats the variables ask for, or <see cref="Retail"/> while cheats are not enabled or a multiplayer
    /// session holds them off (<see cref="PlayerCheatLock"/>), with the mission modifiers that work through the same
    /// paths folded in (<see cref="WithModifiers"/>).
    /// </summary>
    /// <remarks>
    /// The modifiers are not cheats: they take effect without the gate and through a session's lock, because a run's rules,
    /// not a player's console, put them in force, and the replay and its board record them.
    /// </remarks>
    public static PlayerCheatOptions Current => WithModifiers(Configured, Modifiers.MissionModifiers.Current);

    /// <summary>Folds the mission modifiers that act through the cheats' paths into a set: speed, infinite ammunition, gravity, one hit,
    /// thin skin's health and steady aim.</summary>
    /// <param name="cheats">The cheats in force.</param>
    /// <param name="modifiers">The modifiers in force.</param>
    /// <returns>The set the player is held to.</returns>
    public static PlayerCheatOptions WithModifiers(PlayerCheatOptions cheats, Modifiers.MissionModifiers modifiers)
    {
        ArgumentNullException.ThrowIfNull(modifiers);
        return cheats with
        {
            SpeedMultiplier = cheats.SpeedMultiplier * modifiers.Speed,
            InfiniteAmmo = cheats.InfiniteAmmo || modifiers.InfiniteAmmo,
            GravityMultiplier = cheats.GravityMultiplier * modifiers.Gravity,
            OneHit = cheats.OneHit || modifiers.OneHit,
            HealthMultiplier = cheats.HealthMultiplier * modifiers.MaxHealthScale,
            AimScale = cheats.AimScale * modifiers.AimScale,
        };
    }

    // The cheats alone, behind their gate.
    private static PlayerCheatOptions Configured => Activate(
        new PlayerCheatOptions(
            PlayerCheatCVars.Speed.Value,
            PlayerCheatCVars.Jump.Value,
            PlayerCheatCVars.HealthScale.Value,
            PlayerCheatCVars.InfiniteHealth.Value,
            PlayerCheatCVars.InfiniteAmmo.Value,
            PlayerCheatCVars.AllWeapons.Value,
            PlayerCheatCVars.UnlockAllLevels.Value,
            PlayerCheatCVars.NoRecoil.Value,
            PlayerCheatCVars.NoReload.Value)
        {
            Unseen = PlayerCheatCVars.Unseen.Value,
        },
        PlayerCheatCVars.CheatsEnabled.Value && !PlayerCheatLock.IsHeld);

    /// <summary>Applies the session's gate to a configured set.</summary>
    /// <param name="configured">The cheats the variables ask for.</param>
    /// <param name="cheatsEnabled">Whether cheats are enabled.</param>
    /// <returns><paramref name="configured"/> when cheats are enabled; otherwise <see cref="Retail"/>.</returns>
    public static PlayerCheatOptions Activate(PlayerCheatOptions configured, bool cheatsEnabled) =>
        cheatsEnabled ? configured : Retail;
}
