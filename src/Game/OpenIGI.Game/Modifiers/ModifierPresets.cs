namespace OpenIGI.Game.Modifiers;

/// <summary>A named set of modifiers the setup page offers in one choice.</summary>
/// <param name="Id">Its id.</param>
/// <param name="Name">Its name as a page shows it.</param>
/// <param name="Description">One line on what it is for.</param>
/// <param name="Modifiers">The set, its seed left to the run.</param>
public sealed record ModifierPreset(string Id, string Name, string Description, MissionModifiers Modifiers);

/// <summary>The named sets of modifiers: a quick way into the setup page's combinations.</summary>
public static class ModifierPresets
{
    /// <summary>Gets every preset, in the order the setup page offers them.</summary>
    public static IReadOnlyList<ModifierPreset> All { get; } =
    [
        new("ghost-protocol", "Ghost Protocol", "Be seen once and it is over. The guards are veterans.",
            new MissionModifiers { FailOn = FailRule.Spotted, SharpGuards = true }),
        new("reshuffle", "Reshuffle", "Same mission, new layout: guards, their guns, your kit and the caches all moved.",
            new MissionModifiers { GuardWeapons = true, GuardPosts = true, Loadout = LoadoutRandomizer.Random, Pickups = true }),
        new("iron-man", "Iron Man", "One hit, no medipacks, no HUD.",
            new MissionModifiers { OneHit = true, NoMedipacks = true, NoHud = true }),
        new("scavenger", "Scavenger", "A sidearm, scarce rounds and caches moved: live off what the guards drop.",
            new MissionModifiers { Loadout = LoadoutRandomizer.Scavenger, Ammo = AmmoSupply.Scarce, Pickups = true }),
        new("arcade", "Arcade", "Bottomless magazines, light feet and slow-motion headshots.",
            new MissionModifiers { InfiniteAmmo = true, Gravity = 0.5f, Speed = 1.3f, HeadshotSlowMotion = true }),
        new("chaos", "Chaos", "Everything shuffled, and every round a blast.",
            new MissionModifiers
            {
                GuardWeapons = true, GuardPosts = true, Loadout = LoadoutRandomizer.Random, Pickups = true, ExplosiveRounds = true,
                GuardHealth = 2f,
            }),
    ];

    /// <summary>Finds a preset by its id.</summary>
    /// <param name="id">The id.</param>
    /// <returns>The preset, or <see langword="null"/>.</returns>
    public static ModifierPreset? Find(string id) =>
        All.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase));

    /// <summary>The preset a set is, whatever its seed.</summary>
    /// <param name="modifiers">The set.</param>
    /// <returns>The preset it matches exactly, or <see langword="null"/> for a set of the player's own.</returns>
    public static ModifierPreset? Matching(MissionModifiers modifiers)
    {
        ArgumentNullException.ThrowIfNull(modifiers);
        return All.FirstOrDefault(p => p.Modifiers with { Seed = modifiers.Seed } == modifiers);
    }
}
