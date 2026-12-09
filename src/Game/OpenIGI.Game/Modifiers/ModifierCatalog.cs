using OpenIGI.Core.Configuration;

namespace OpenIGI.Game.Modifiers;

/// <summary>Which group of the setup page a modifier is listed in.</summary>
public enum ModifierCategory
{
    /// <summary>Seeded shuffles of what the level holds.</summary>
    Randomizer,

    /// <summary>Rules that make the mission harder.</summary>
    Challenge,

    /// <summary>Rules that make the mission stranger, mostly easier.</summary>
    Mutator,
}

/// <summary>One modifier, as the setup page lists it and the score weighs it.</summary>
/// <param name="Id">Its short id, as a share code and a page name it.</param>
/// <param name="Name">Its name as a page shows it.</param>
/// <param name="Description">One line on what it does.</param>
/// <param name="Category">Which group it is listed in.</param>
/// <param name="Variable">The console variable that holds it.</param>
/// <param name="IsOn">Whether a set of modifiers has it changed from the game's own.</param>
/// <param name="Multiplier">What it multiplies a run's points by while on: above one for what makes the mission harder.</param>
public sealed record ModifierInfo(
    string Id,
    string Name,
    string Description,
    ModifierCategory Category,
    ICVar Variable,
    Func<MissionModifiers, bool> IsOn,
    Func<MissionModifiers, float> Multiplier)
{
    /// <summary>Gets a value indicating whether a multiplayer session may use it: slow motion stretches a clock every player
    /// shares.</summary>
    public bool InMultiplayer { get; init; } = true;

    /// <summary>Gets the name of its icon in the interface kit's atlas (<c>assets/ui-icons/mod-*.svg</c>).</summary>
    public string Icon => "mod-" + Id;

    /// <summary>Gets a value indicating whether the checker can confirm it was on: one only drawn earns nothing.</summary>
    public bool Scored => (Variable.Flags & CVarOptions.Simulation) != 0;

    /// <summary>Whether a game offers it.</summary>
    /// <param name="titleId">The game's id.</param>
    /// <returns>Whether the game's runs read it.</returns>
    public bool IsOfferedIn(string titleId) => Variable.IsReadIn([titleId]);
}

/// <summary>Every mission modifier, in the order the setup page lists them, and what each is worth on the score.</summary>
/// <remarks>
/// The multipliers are this port's own: a challenge raises a run's points, a mutator that makes the mission easier lowers
/// them, and one that only changes what is drawn leaves them alone because nothing can confirm it was on.
/// </remarks>
public static class ModifierCatalog
{
    /// <summary>Gets every modifier.</summary>
    public static IReadOnlyList<ModifierInfo> All { get; } =
    [
        new("guard-weapons", "Armed differently", "Every guard carries another gun of its kind.", ModifierCategory.Randomizer,
            ModifierCVars.GuardWeapons, static m => m.GuardWeapons, static _ => 1.05f),
        new("guard-posts", "Shifted posts", "Guards on the same patrol graph trade their starting posts.", ModifierCategory.Randomizer,
            ModifierCVars.GuardPosts, static m => m.GuardPosts, static _ => 1.1f),
        new("loadout", "Kit", "Start with a random kit, or scavenge with only a sidearm.", ModifierCategory.Randomizer,
            ModifierCVars.Loadout, static m => m.Loadout != LoadoutRandomizer.Off,
            static m => m.Loadout == LoadoutRandomizer.Scavenger ? 1.25f : 1.05f),
        new("pickups", "Moved caches", "The level's guns, medipacks and ammunition trade places.", ModifierCategory.Randomizer,
            ModifierCVars.Pickups, static m => m.Pickups, static _ => 1.05f),

        new("one-hit", "One hit", "Any damage is fatal.", ModifierCategory.Challenge,
            ModifierCVars.OneHit, static m => m.OneHit, static _ => 1.5f),
        new("no-medipacks", "No medipacks", "None carried, none found.", ModifierCategory.Challenge,
            ModifierCVars.NoMedipacks, static m => m.NoMedipacks, static _ => 1.2f),
        new("ammo", "Ammunition", "Lean takes a quarter of every round handed out, scarce half, starved three quarters.", ModifierCategory.Challenge,
            ModifierCVars.Ammo, static m => m.Ammo != AmmoSupply.Normal,
            static m => m.Ammo switch { AmmoSupply.Starved => 1.3f, AmmoSupply.Scarce => 1.15f, _ => 1.07f }),
        new("fail-on", "Zero tolerance", "Fail the mission on any alarm, or the moment you are seen.", ModifierCategory.Challenge,
            ModifierCVars.FailOn, static m => m.FailOn != FailRule.Off,
            static m => m.FailOn == FailRule.Spotted ? 1.5f : 1.25f),
        new("sharp-guards", "Veterans", "Guards aim and react better than on hard.", ModifierCategory.Challenge,
            ModifierCVars.SharpGuards, static m => m.SharpGuards, static _ => 1.3f),
        new("guard-health", "Guard toughness", "How much it takes to bring a guard down.", ModifierCategory.Challenge,
            ModifierCVars.GuardHealth, static m => m.GuardHealth != 1f,
            static m => m.GuardHealth > 1f ? 1f + ((m.GuardHealth - 1f) * 0.15f) : MathF.Sqrt(m.GuardHealth)),
        new("frailty", "Thin skin", "Your maximum health is 15% lower a step.", ModifierCategory.Challenge,
            ModifierCVars.Frailty, static m => m.Frailty != RuleStep.Off, static m => 1f + (0.1f * (int)m.Frailty)),
        new("damage-taken", "Glass bones", "You take 15% more damage a step.", ModifierCategory.Challenge,
            ModifierCVars.DamageTaken, static m => m.DamageTaken != RuleStep.Off, static m => 1f + (0.1f * (int)m.DamageTaken)),
        new("guard-hearing", "Sharp ears", "Guards hear your shots 20% further a step.", ModifierCategory.Challenge,
            ModifierCVars.GuardHearing, static m => m.GuardHearing != RuleStep.Off, static m => 1f + (0.08f * (int)m.GuardHearing)),
        new("time-limit", "Against the clock", "Fail once the mission runs past one and a half times its top rank's time.", ModifierCategory.Challenge,
            ModifierCVars.TimeLimit, static m => m.TimeLimit, static _ => 1.2f),
        new("waves", "Endless waves", "Guard generators send one more guard a step, and replace the dead sooner.", ModifierCategory.Challenge,
            ModifierCVars.Waves, static m => m.Waves != RuleStep.Off, static m => 1f + (0.08f * (int)m.Waves)),
        new("no-hud", "No HUD", "Nothing drawn over the view. A challenge for its own sake: it earns nothing.", ModifierCategory.Challenge,
            ModifierCVars.NoHud, static m => m.NoHud, static _ => 1f),

        new("infinite-ammo", "Bottomless", "Firing never empties a magazine.", ModifierCategory.Mutator,
            ModifierCVars.InfiniteAmmo, static m => m.InfiniteAmmo, static _ => 0.5f),
        new("gravity", "Low gravity", "Jump higher and fall slower.", ModifierCategory.Mutator,
            ModifierCVars.Gravity, static m => m.Gravity != 1f, static _ => 0.9f),
        new("speed", "Fast feet", "Move faster.", ModifierCategory.Mutator,
            ModifierCVars.Speed, static m => m.Speed != 1f, static m => 1f / MathF.Sqrt(m.Speed)),
        new("explosive-rounds", "Explosive rounds", "Your rounds burst where they land.", ModifierCategory.Mutator,
            ModifierCVars.ExplosiveRounds, static m => m.ExplosiveRounds, static _ => 0.6f),
        new("drops", "Guard drops", "What a dead guard's gun holds: half or nothing is harder, more is easier.", ModifierCategory.Mutator,
            ModifierCVars.Drops, static m => m.Drops != DropSupply.Normal,
            static m => m.Drops switch { DropSupply.Half => 1.05f, DropSupply.Empty => 1.1f, DropSupply.Extra => 0.95f, DropSupply.Plenty => 0.9f, _ => 1f }),
        new("regen", "Second wind", "Heal 1% every two seconds a step, after five seconds unhurt.", ModifierCategory.Mutator,
            ModifierCVars.Regeneration, static m => m.Regeneration != RuleStep.Off, static m => 1f - (0.08f * (int)m.Regeneration)),
        new("steady-aim", "Steady aim", "Your recoil and spread are 15% lower a step.", ModifierCategory.Mutator,
            ModifierCVars.SteadyAim, static m => m.SteadyAim != RuleStep.Off, static m => 1f - (0.06f * (int)m.SteadyAim)),
        new("bounty", "Bounty", "Headshots and silent kills earn 20% more points a step. It pays out in those lines, not the multiplier.",
            ModifierCategory.Mutator, ModifierCVars.Bounty, static m => m.Bounty != RuleStep.Off, static _ => 1f),
        new("headshot-slowmo", "Headshot slow motion", "A headshot slows time for a moment. Single player only; earns nothing.",
            ModifierCategory.Mutator, ModifierCVars.HeadshotSlowMotion, static m => m.HeadshotSlowMotion, static _ => 1f)
        {
            InMultiplayer = false,
        },
    ];

    /// <summary>Finds a modifier by its id.</summary>
    /// <param name="id">The id.</param>
    /// <returns>The modifier, or <see langword="null"/>.</returns>
    public static ModifierInfo? Find(string id) =>
        All.FirstOrDefault(m => string.Equals(m.Id, id, StringComparison.OrdinalIgnoreCase));

    /// <summary>The modifiers a set has on.</summary>
    /// <param name="modifiers">The set.</param>
    /// <returns>The ones on, in the catalog's order.</returns>
    public static IReadOnlyList<ModifierInfo> On(MissionModifiers modifiers)
    {
        ArgumentNullException.ThrowIfNull(modifiers);
        return [.. All.Where(m => m.IsOn(modifiers))];
    }

    /// <summary>What a set of modifiers multiplies a run's points by: the product of every scored one that is on.</summary>
    /// <param name="modifiers">The set.</param>
    /// <param name="titleId">The game the run is played in: a modifier it does not read counts for nothing.</param>
    /// <returns>The multiplier; one with nothing on.</returns>
    public static float ScoreMultiplier(MissionModifiers modifiers, string? titleId = null)
    {
        ArgumentNullException.ThrowIfNull(modifiers);
        float product = 1f;
        foreach (ModifierInfo modifier in All)
        {
            if (modifier.Scored && modifier.IsOn(modifiers) && (titleId is null || modifier.IsOfferedIn(titleId)))
            {
                product *= modifier.Multiplier(modifiers);
            }
        }

        // Kept to two places, so what a page shows is what the score used.
        return MathF.Round(product, 2);
    }

    /// <summary>A short line naming what is on, for the campaign page and a board's name.</summary>
    /// <param name="modifiers">The set.</param>
    /// <returns>"Off", or the names of what is on, with the seed where a randomizer reads it.</returns>
    public static string Summary(MissionModifiers modifiers)
    {
        ArgumentNullException.ThrowIfNull(modifiers);
        IReadOnlyList<ModifierInfo> on = On(modifiers);
        if (on.Count == 0)
        {
            return "Off";
        }

        string names = ModifierPresets.Matching(modifiers) is { } preset
            ? preset.Name
            : on.Count <= 2 ? string.Join(" + ", on.Select(m => m.Name)) : $"{on.Count} modifiers";
        return modifiers.Randomizes ? $"{names} · seed {modifiers.Seed}" : names;
    }
}
