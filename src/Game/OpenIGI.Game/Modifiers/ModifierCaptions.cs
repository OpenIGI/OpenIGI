using System.Globalization;

namespace OpenIGI.Game.Modifiers;

/// <summary>
/// How a modifier's setting reads wherever a player is told what a run is played under: the setup page's controls, a
/// challenge's briefing, the in-game list and the score card all name a choice or an amount the same way.
/// </summary>
public static class ModifierCaptions
{
    private static readonly Dictionary<string, string> LoadoutCaptions = new(StringComparer.Ordinal)
    {
        ["off"] = "Mission's own",
        ["random"] = "Random",
        ["scavenger"] = "Scavenger",
    };

    private static readonly Dictionary<string, string> AmmoCaptions = new(StringComparer.Ordinal)
    {
        ["normal"] = "Normal",
        ["lean"] = "Lean",
        ["scarce"] = "Scarce",
        ["starved"] = "Starved",
    };

    private static readonly Dictionary<string, string> DropCaptions = new(StringComparer.Ordinal)
    {
        ["normal"] = "Normal",
        ["half"] = "Half",
        ["empty"] = "Empty",
        ["extra"] = "+25%",
        ["plenty"] = "+50%",
    };

    private static readonly Dictionary<string, string> FailCaptions = new(StringComparer.Ordinal)
    {
        ["off"] = "Off",
        ["alarm"] = "On alarm",
        ["spotted"] = "When spotted",
    };

    // What a choice does, where the catalog's line covers every choice at once and would mislead about the one made: keyed by the
    // modifier's id and the text its variable holds.
    private static readonly Dictionary<(string Id, string Value), string> ChoiceDescriptions = new()
    {
        // A stepped modifier at the step it is at, rather than its size a step.
        [("frailty", "one")] = "Your maximum health is 15% lower.",
        [("frailty", "two")] = "Your maximum health is 30% lower.",
        [("damage-taken", "one")] = "You take 15% more damage.",
        [("damage-taken", "two")] = "You take 30% more damage.",
        [("guard-hearing", "one")] = "Guards hear your shots 20% further.",
        [("guard-hearing", "two")] = "Guards hear your shots 40% further.",
        [("waves", "one")] = "Guard generators send one more guard, and replace the dead sooner.",
        [("waves", "two")] = "Guard generators send two more guards, and replace the dead sooner.",
        [("regen", "one")] = "Heal 1% every two seconds, after five seconds unhurt.",
        [("regen", "two")] = "Heal 2% every two seconds, after five seconds unhurt.",
        [("steady-aim", "one")] = "Your recoil and spread are 15% lower.",
        [("steady-aim", "two")] = "Your recoil and spread are 30% lower.",
        [("bounty", "one")] = "Headshots and silent kills earn 20% more points. It pays out in those lines, not the multiplier.",
        [("bounty", "two")] = "Headshots and silent kills earn 40% more points. It pays out in those lines, not the multiplier.",
        [("fail-on", "alarm")] = "Fail the mission the moment an alarm sounds. Being seen is allowed, as long as nobody raises the alarm.",
        [("fail-on", "spotted")] = "Fail the mission the moment a guard sees you.",
        [("loadout", "random")] = "Start with a random kit in place of the mission's own.",
        [("loadout", "scavenger")] = "Start with only a sidearm, and scavenge the rest.",
        [("ammo", "lean")] = "Every round handed out is a quarter fewer.",
        [("ammo", "scarce")] = "Every round handed out is half as many.",
        [("ammo", "starved")] = "Every round handed out is a quarter as many.",
        [("drops", "half")] = "A dead guard's gun holds half its rounds.",
        [("drops", "empty")] = "A dead guard's gun holds no rounds.",
        [("drops", "extra")] = "A dead guard's gun holds a quarter more rounds.",
        [("drops", "plenty")] = "A dead guard's gun holds half as many rounds again.",
    };

    private static readonly Dictionary<string, string> MinusFifteen = Steps("-15%", "-30%");
    private static readonly Dictionary<string, string> PlusFifteen = Steps("+15%", "+30%");
    private static readonly Dictionary<string, string> PlusTwenty = Steps("+20%", "+40%");
    private static readonly Dictionary<string, string> WaveCaptions = Steps("+1 guard", "+2 guards");
    private static readonly Dictionary<string, string> RegenCaptions = Steps("1%", "2%");

    // A randomizer's settings that take something from the player rather than only rearranging: listed as harder, not reshuffled.
    private static readonly HashSet<(string Id, string Value)> HarderSettings = [("loadout", "scavenger")];

    /// <summary>The words a modifier's choices are shown by, keyed by the text its variable holds; none for a switch or an amount.</summary>
    /// <param name="modifier">The modifier.</param>
    /// <returns>The captions, or <see langword="null"/>.</returns>
    public static IReadOnlyDictionary<string, string>? For(ModifierInfo modifier)
    {
        ArgumentNullException.ThrowIfNull(modifier);
        return modifier.Variable == ModifierCVars.Loadout ? LoadoutCaptions
            : modifier.Variable == ModifierCVars.Ammo ? AmmoCaptions
            : modifier.Variable == ModifierCVars.FailOn ? FailCaptions
            : modifier.Variable == ModifierCVars.Drops ? DropCaptions
            : modifier.Variable == ModifierCVars.Frailty || modifier.Variable == ModifierCVars.SteadyAim ? MinusFifteen
            : modifier.Variable == ModifierCVars.DamageTaken ? PlusFifteen
            : modifier.Variable == ModifierCVars.GuardHearing || modifier.Variable == ModifierCVars.Bounty ? PlusTwenty
            : modifier.Variable == ModifierCVars.Waves ? WaveCaptions
            : modifier.Variable == ModifierCVars.Regeneration ? RegenCaptions
            : null;
    }

    /// <summary>A modifier as a list names it in a set: a switch by its name, a choice or an amount by its name and its setting.</summary>
    /// <param name="modifier">The modifier.</param>
    /// <param name="modifiers">The set it is on in.</param>
    /// <returns>As <c>One hit</c>, <c>Ammunition: Scarce</c> or <c>Fast feet: 130%</c>: an amount as a share, so it is never read as points.</returns>
    public static string Label(ModifierInfo modifier, MissionModifiers modifiers)
    {
        ArgumentNullException.ThrowIfNull(modifier);
        ArgumentNullException.ThrowIfNull(modifiers);
        return Label(modifier, ValueOf(modifier, modifiers));
    }

    /// <summary>What a modifier does at the setting a set has it at: the catalog's line, or the chosen setting's own where the
    /// line covers several.</summary>
    /// <param name="modifier">The modifier.</param>
    /// <param name="modifiers">The set it is on in.</param>
    /// <returns>One line.</returns>
    public static string Describe(ModifierInfo modifier, MissionModifiers modifiers)
    {
        ArgumentNullException.ThrowIfNull(modifier);
        ArgumentNullException.ThrowIfNull(modifiers);
        string value = ValueOf(modifier, modifiers);
        return ChoiceDescriptions.TryGetValue((modifier.Id, value), out string? line) ? line : modifier.Description;
    }

    /// <summary>A modifier as a list names it, by the text its variable holds.</summary>
    /// <param name="modifier">The modifier.</param>
    /// <param name="value">Its variable's text.</param>
    /// <returns>As <see cref="Label(ModifierInfo, MissionModifiers)"/>.</returns>
    public static string Label(ModifierInfo modifier, string value)
    {
        ArgumentNullException.ThrowIfNull(modifier);
        if (value is "1" or "true" or "True")
        {
            return modifier.Name;
        }

        if (For(modifier) is { } captions && captions.TryGetValue(value, out string? caption))
        {
            return $"{modifier.Name}: {caption}";
        }

        return float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float amount)
            ? string.Create(CultureInfo.InvariantCulture, $"{modifier.Name}: {amount * 100f:0}%")
            : $"{modifier.Name}: {value}";
    }

    /// <summary>The modifiers a set has on that a game reads, each with its label: what a player is told a run is played under.</summary>
    /// <param name="modifiers">The set.</param>
    /// <param name="titleId">The game, by title id.</param>
    /// <returns>The modifiers in the catalog's order.</returns>
    public static IReadOnlyList<ModifierInForce> InForce(MissionModifiers modifiers, string titleId)
    {
        ArgumentNullException.ThrowIfNull(modifiers);
        ArgumentException.ThrowIfNullOrEmpty(titleId);
        return [.. ModifierCatalog.On(modifiers).Where(m => m.IsOfferedIn(titleId)).Select(m => new ModifierInForce(m, Label(m, modifiers), Describe(m, modifiers), m.Multiplier(modifiers))
            {
                Takes = HarderSettings.Contains((m.Id, ValueOf(m, modifiers))),
            })];
    }

    // The text a set has a modifier's variable at.
    private static string ValueOf(ModifierInfo modifier, MissionModifiers modifiers)
    {
        string name = modifier.Variable.Name;
        return modifiers.Settings().FirstOrDefault(s => s.Name == name).Value ?? modifier.Variable.ValueText;
    }

    // A stepped modifier's steps by what each does: off, and its step's size once and twice.
    private static Dictionary<string, string> Steps(string one, string two) => new(StringComparer.Ordinal)
    {
        ["off"] = "Off",
        ["one"] = one,
        ["two"] = two,
    };
}

/// <summary>A modifier on in a set, as a player is told of it.</summary>
/// <param name="Modifier">The modifier.</param>
/// <param name="Label">Its name and setting (<see cref="ModifierCaptions.Label(ModifierInfo, MissionModifiers)"/>).</param>
/// <param name="Description">What it does at that setting (<see cref="ModifierCaptions.Describe"/>).</param>
/// <param name="Multiplier">What it multiplies the run's points by at that setting.</param>
public sealed record ModifierInForce(ModifierInfo Modifier, string Label, string Description, float Multiplier = 1f)
{
    /// <summary>Gets whether a randomizer is set to take something from the player -- a scavenger's sidearm-only start -- rather
    /// than only rearrange, so it is listed as harder.</summary>
    public bool Takes { get; init; }

    /// <summary>Gets whether it works against the player, for the player, or only rearranges the level.</summary>
    /// <remarks>
    /// A randomizer is a shuffle whatever it is worth; anything else that raises the points makes the run harder -- a challenge,
    /// a roguelite run's curse -- and anything that lowers them makes it easier -- a mutator that helps, a boon. One worth
    /// nothing goes by its group: a challenge for its own sake (no HUD) is harder, a mutator (bounty, slow motion) easier.
    /// </remarks>
    public ModifierEffect Effect =>
        Takes ? ModifierEffect.Harder
        : Modifier.Category == ModifierCategory.Randomizer ? ModifierEffect.Shuffle
        : Multiplier > 1f ? ModifierEffect.Harder
        : Multiplier < 1f ? ModifierEffect.Easier
        : Modifier.Category == ModifierCategory.Challenge ? ModifierEffect.Harder
        : ModifierEffect.Easier;

    /// <summary>Gets what it is worth, as a list shows it beside its name: <c>×1.10</c>; empty where it moves nothing.</summary>
    public string Tag => MathF.Abs(Multiplier - 1f) < 0.005f ? string.Empty : string.Create(CultureInfo.InvariantCulture, $"×{Multiplier:0.00}");

    /// <summary>Gets the name of its icon in the interface kit's atlas.</summary>
    public string Icon => Modifier.Icon;
}

/// <summary>What a modifier does to a run, as a list colours it.</summary>
public enum ModifierEffect
{
    /// <summary>Rearranges the level: neither for nor against the player.</summary>
    Shuffle,

    /// <summary>Works against the player: a challenge, a curse.</summary>
    Harder,

    /// <summary>Works for the player: a mutator that helps, a boon.</summary>
    Easier,
}
