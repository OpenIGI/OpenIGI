using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using OpenIGI.Core.Configuration;
using OpenIGI.Core.Configuration.Presets;

namespace OpenIGI.Game.Replays;

/// <summary>
/// The rules a run was played under, which the boards rank by separately: <see cref="Classic"/>, the original game's;
/// <see cref="Modern"/>, the remaster's additions on; a custom set (<see cref="IsCustom"/>), either with settings or mission
/// modifiers changed, ranked on boards of its own; or <see cref="Unranked"/>, a run with cheats on or settings this game does
/// not know.
/// </summary>
/// <remarks>
/// <para>
/// A ruleset is the value every setting that changes how the level plays (<see cref="CVarOptions.Simulation"/>) must hold: the
/// experience preset's value where the preset sets one (<see cref="ExperiencePresetRegistry"/>), and the setting's own default
/// everywhere else.
/// </para>
/// <para>
/// A run whose settings differ from both presets is not thrown out, as it once was for a single setting changed: it is ranked
/// against runs played under exactly the same settings. Its id is the preset it came nearer to and a fingerprint of what it
/// changed from it (<c>custom-modern-1a2b3c4d5e6f</c>), so two players who changed the same things meet on one board however
/// they got there, and a board's name says what was changed. A cheat still leaves every board: a run with one on is no
/// player's to rank.
/// </para>
/// </remarks>
/// <param name="Id">The id the boards and a replay's header name it by.</param>
/// <param name="Name">Its name as a page says it.</param>
public sealed record Ruleset(string Id, string Name)
{
    /// <summary>The prefix of a custom ruleset's id.</summary>
    public const string CustomPrefix = "custom-";

    /// <summary>The prefix of a hardcore run's ruleset id: <c>hardcore-classic</c>, <c>hardcore-modern</c>.</summary>
    public const string HardcorePrefix = "hardcore-";

    /// <summary>The original game's rules: every setting as the Vanilla experience has it.</summary>
    public static readonly Ruleset Classic = new("classic", "Classic");

    /// <summary>The remaster's rules: every setting as the Enhanced experience has it.</summary>
    public static readonly Ruleset Modern = new("modern", "Modern");

    /// <summary>Cheats, or settings this game does not know: kept and played back, never ranked.</summary>
    public static readonly Ruleset Unranked = new("unranked", "Unranked");

    /// <summary>Gets the presets' rulesets, in the order a page offers them; a custom one is ranked as well.</summary>
    public static IReadOnlyList<Ruleset> Ranked { get; } = [Classic, Modern];

    /// <summary>Gets whether runs under these rules are ranked.</summary>
    public bool IsRanked => !string.Equals(Id, Unranked.Id, StringComparison.Ordinal);

    /// <summary>Gets whether these are a day's challenge's rules.</summary>
    public bool IsDaily => IsDailyId(Id);

    /// <summary>Gets whether these are a custom set's rules: a preset with settings or modifiers changed.</summary>
    public bool IsCustom => IsCustomId(Id);

    /// <summary>Gets whether these are a hardcore run's rules: a preset's, played as a mission of a hardcore run.</summary>
    public bool IsHardcore => IsHardcoreId(Id);

    /// <summary>Gets the preset a custom set is changed from, or this ruleset itself for a preset's; <see cref="Unranked"/> for none.</summary>
    public Ruleset Base =>
        Id.StartsWith(CustomPrefix + Modern.Id + "-", StringComparison.Ordinal) || Id == HardcorePrefix + Modern.Id ? Modern
        : Id.StartsWith(CustomPrefix + Classic.Id + "-", StringComparison.Ordinal) || Id == HardcorePrefix + Classic.Id ? Classic
        : FromId(Id);

    /// <summary>Gets whether an id is a custom set's: <c>custom-</c>, a preset's id, and twelve hexadecimal digits.</summary>
    /// <param name="id">The id.</param>
    /// <returns>Whether it is.</returns>
    public static bool IsCustomId(string? id) =>
        id is not null
        && (id.StartsWith(CustomPrefix + Classic.Id + "-", StringComparison.Ordinal) || id.StartsWith(CustomPrefix + Modern.Id + "-", StringComparison.Ordinal))
        && id.Length - id.LastIndexOf('-') - 1 == FingerprintDigits
        && id[(id.LastIndexOf('-') + 1)..].All(static c => char.IsAsciiHexDigitLower(c) || char.IsAsciiDigit(c));

    /// <summary>Gets whether an id is a hardcore run's: <c>hardcore-</c> and a preset's id.</summary>
    /// <param name="id">The id.</param>
    /// <returns>Whether it is.</returns>
    public static bool IsHardcoreId(string? id) => id == HardcorePrefix + Classic.Id || id == HardcorePrefix + Modern.Id;

    /// <summary>A hardcore run's rules on a preset's.</summary>
    /// <param name="preset">The preset: <see cref="Classic"/> or <see cref="Modern"/>.</param>
    /// <returns>The ruleset.</returns>
    public static Ruleset Hardcore(Ruleset preset)
    {
        ArgumentNullException.ThrowIfNull(preset);
        return new Ruleset(HardcorePrefix + preset.Id, "Hardcore · " + preset.Name);
    }

    /// <summary>Gets whether an id is a day's challenge's: <c>daily-</c> and the day as <c>yyyyMMdd</c>.</summary>
    /// <param name="id">The id.</param>
    /// <returns>Whether it is.</returns>
    public static bool IsDailyId(string? id) => Modifiers.DailyChallenge.TryParseRuleset(id, out _);

    /// <summary>A ruleset by its id.</summary>
    /// <param name="id">The id.</param>
    /// <param name="name">A custom set's name, where the caller has it (a replay's header, a board); else "Custom".</param>
    /// <returns>The ruleset, or <see cref="Unranked"/> for an id that is none of the ranked ones.</returns>
    public static Ruleset FromId(string? id, string? name = null) =>
        Ranked.FirstOrDefault(r => string.Equals(r.Id, id, StringComparison.Ordinal))
        ?? (IsCustomId(id) ? new Ruleset(id!, string.IsNullOrEmpty(name) ? "Custom" : name)
            : Modifiers.DailyChallenge.TryParseRuleset(id, out DateOnly date) ? new Ruleset(id!, "Daily · " + date.ToString("d MMM yyyy", CultureInfo.InvariantCulture))
            : IsHardcoreId(id) ? Hardcore(id == HardcorePrefix + Classic.Id ? Classic : Modern)
            : Unranked);

    /// <summary>The rules a run recorded, named: a custom set's name is made again from its settings, which the id fingerprints.</summary>
    /// <param name="id">The id its header names.</param>
    /// <param name="settings">The settings its header keeps.</param>
    /// <param name="cvars">The registry that knows each setting.</param>
    /// <param name="presets">The experience presets.</param>
    /// <param name="title">The game it was played in, by id.</param>
    /// <returns>The ruleset; for a custom id its settings no longer make, the bare custom ruleset.</returns>
    public static Ruleset Recorded(
        string? id,
        IReadOnlyList<(string Name, string Value)> settings,
        CVarRegistry cvars,
        ExperiencePresetRegistry presets,
        string? title = null)
    {
        if (!IsCustomId(id))
        {
            return FromId(id);
        }

        (Ruleset made, _) = Of(settings, cvars, presets, title);
        return string.Equals(made.Id, id, StringComparison.Ordinal) ? made : FromId(id);
    }

    // A custom set's fingerprint: enough to tell its boards apart, short enough to read.
    private const int FingerprintDigits = 12;

    /// <summary>The settings that change how the level plays, as they stand: by name in ordinal order, each as the console writes it.</summary>
    /// <param name="cvars">The registry.</param>
    /// <returns>The settings, as a replay's header records them.</returns>
    public static IReadOnlyList<(string Name, string Value)> Snapshot(CVarRegistry cvars)
    {
        ArgumentNullException.ThrowIfNull(cvars);
        return
        [
            .. cvars.All
                .Where(static v => (v.Flags & CVarOptions.Simulation) != 0)
                .OrderBy(static v => v.Name, StringComparer.Ordinal)
                .Select(static v => (v.Name, v.EffectiveText)),
        ];
    }

    /// <summary>Works out which rules a run's settings make.</summary>
    /// <param name="settings">The settings, as <see cref="Snapshot"/> records them.</param>
    /// <param name="cvars">The registry that knows each setting, its default and how it reads a value.</param>
    /// <param name="presets">The experience presets the ranked rules are made from.</param>
    /// <param name="title">The game the run was played in, by id: only the settings read in its single player count
    /// (<see cref="CVarScope"/>); null holds it to every setting.</param>
    /// <returns>
    /// The rules: a preset's, a custom set's, or <see cref="Unranked"/> with the cheat or the unknown setting that kept the run
    /// from every board; for a custom set, what it changed from its preset.
    /// </returns>
    public static (Ruleset Rules, string Why) Of(
        IReadOnlyList<(string Name, string Value)> settings,
        CVarRegistry cvars,
        ExperiencePresetRegistry presets,
        string? title = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(cvars);
        ArgumentNullException.ThrowIfNull(presets);
        Func<ICVar, bool> read = title is null ? static _ => true : variable => variable.IsReadIn([title]);
        List<Mismatch> classic = Unseeded(Mismatches(settings, cvars, presets, ExperiencePreset.Vanilla, read));
        if (classic.Count == 0)
        {
            return (Classic, string.Empty);
        }

        List<Mismatch> modern = Unseeded(Mismatches(settings, cvars, presets, ExperiencePreset.Enhanced, read));
        if (modern.Count == 0)
        {
            return (Modern, string.Empty);
        }

        if ((HardcoreOf(classic, Classic) ?? HardcoreOf(modern, Modern)) is { } hardcore)
        {
            return (hardcore, string.Empty);
        }

        if (DailyOf(modern, title) is { } daily)
        {
            return (daily, string.Empty);
        }

        // Told by the rules the run came nearer to: a player who changed one setting of the original's is a custom classic run.
        bool nearerClassic = classic.Count <= modern.Count;
        List<Mismatch> changed = nearerClassic ? classic : modern;
        if (changed.FirstOrDefault(static m => m.Unknown || m.Cheat) is { Reason: not null } stop)
        {
            return (Unranked, stop.Reason);
        }

        Ruleset based = nearerClassic ? Classic : Modern;
        return (Custom(based, changed), string.Join("; ", changed.Select(static m => m.Reason)));
    }

    // A day's challenge: the Modern rules with the day said and exactly that day's modifiers, nothing else changed. A day said
    // beside anything else is only one more setting of a custom set.
    private static Ruleset? DailyOf(List<Mismatch> changed, string? title)
    {
        if (changed.FirstOrDefault(static m => string.Equals(m.Name, Modifiers.ModifierCVars.Daily.Name, StringComparison.Ordinal)) is not { Reason: not null } said
            || !int.TryParse(said.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int day)
            || !Modifiers.DailyChallenge.TryDay(day, out DateOnly date)
            || changed.Any(static m => m.Cheat || m.Unknown || !Modifiers.MissionModifiers.IsModifier(m.Name)))
        {
            return null;
        }

        Modifiers.DailyChallenge challenge = Modifiers.DailyChallenge.For(date, title ?? Core.Titles.GameTitle.Igi1.Id);
        Modifiers.MissionModifiers played = Modifiers.MissionModifiers.FromSettings(changed.Select(static m => (m.Name, m.Value)));
        Modifiers.MissionModifiers asked = challenge.Modifiers.Randomizes ? challenge.Modifiers : challenge.Modifiers with { Seed = played.Seed };
        return played == asked ? new Ruleset(challenge.RulesetId, challenge.Name) : null;
    }

    // A hardcore run's mission: a preset's rules exactly, with only the run's own settings said and the run on. A hardcore setting
    // beside anything else changed is only one more setting of a custom set.
    private static Ruleset? HardcoreOf(List<Mismatch> changed, Ruleset preset) =>
        changed.Count > 0
        && changed.All(static m => !m.Cheat && !m.Unknown && OpenIGI.Game.Hardcore.HardcoreCVars.IsHardcore(m.Name))
        && changed.Any(static m => m.Name == OpenIGI.Game.Hardcore.HardcoreCVars.Enabled.Name && m.Value is "1" or "true" or "True")
            ? Hardcore(preset)
            : null;

    // The modifiers' seed counts only where a randomizer draws from it: a seed rolled with nothing to lay out changes nothing.
    private static List<Mismatch> Unseeded(List<Mismatch> changed)
    {
        if (!Modifiers.MissionModifiers.FromSettings(changed.Select(static m => (m.Name, m.Value))).Randomizes)
        {
            changed.RemoveAll(static m => string.Equals(m.Name, Modifiers.ModifierCVars.Seed.Name, StringComparison.Ordinal));
        }

        return changed;
    }

    // A custom set: its preset and a fingerprint of the values it changed, its name what they are.
    private static Ruleset Custom(Ruleset based, List<Mismatch> changed)
    {
        StringBuilder text = new(based.Id);
        foreach (Mismatch mismatch in changed.OrderBy(static m => m.Name, StringComparer.Ordinal))
        {
            text.Append('\n').Append(mismatch.Name).Append('=').Append(mismatch.Value);
        }

        string hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())))[..FingerprintDigits];
        return new Ruleset($"{CustomPrefix}{based.Id}-{hash}", NameOf(based, changed));
    }

    // "Modern + Chaos · seed 4821", "Classic + g_grenade_cook": the preset, then the modifiers by their names or the preset that
    // matches them, then any other setting by its own, held to what a replay's header keeps.
    private static string NameOf(Ruleset based, List<Mismatch> changed)
    {
        HashSet<string> names = [.. changed.Select(static m => m.Name)];
        Modifiers.MissionModifiers modifiers = Modifiers.MissionModifiers.FromSettings(changed.Select(static m => (m.Name, m.Value)));
        List<string> parts = [];
        if (Modifiers.ModifierPresets.Matching(modifiers) is { } preset)
        {
            parts.Add(preset.Name);
        }
        else
        {
            parts.AddRange(Modifiers.ModifierCatalog.On(modifiers).Select(static m => m.Name));
        }

        parts.AddRange(changed
            .Where(static m => !Modifiers.MissionModifiers.IsModifier(m.Name))
            .Select(static m => m.Name));
        string name = parts.Count == 0 ? $"{based.Name} custom" : $"{based.Name} + {string.Join(" + ", parts)}";
        if (modifiers.Randomizes)
        {
            name += string.Create(CultureInfo.InvariantCulture, $" · seed {modifiers.Seed}");
        }

        return name.Length <= MaximumNameLength ? name : string.Concat(name.AsSpan(0, MaximumNameLength - 1), "…");
    }

    /// <summary>Every setting a preset's rules hold in a game, at the value those rules ask: what a run held to them is set to.</summary>
    /// <param name="preset">The rules, <see cref="Classic"/> or <see cref="Modern"/>.</param>
    /// <param name="cvars">The registry.</param>
    /// <param name="presets">The experience presets.</param>
    /// <param name="title">The game, by id: only the settings its single player reads.</param>
    /// <returns>Each setting and its value.</returns>
    public static IReadOnlyList<(ICVar Variable, string Value)> Held(Ruleset preset, CVarRegistry cvars, ExperiencePresetRegistry presets, string title)
    {
        ArgumentNullException.ThrowIfNull(preset);
        ArgumentNullException.ThrowIfNull(cvars);
        ArgumentNullException.ThrowIfNull(presets);
        Dictionary<ICVar, string> asked = presets.ValuesOf(preset.Base == Classic ? ExperiencePreset.Vanilla : ExperiencePreset.Enhanced)
            .ToDictionary(static p => p.Variable, static p => p.Value);
        return [.. cvars.All
            .Where(v => (v.Flags & CVarOptions.Simulation) != 0 && v.IsReadIn([title]))
            .Select(v => (v, asked.TryGetValue(v, out string? value) ? value : v.DefaultText))];
    }

    // What a replay's header keeps of a text.
    private const int MaximumNameLength = 120;

    // One setting held other than a preset asks: by its name, at its value, why, and whether it keeps a run off every board.
    private readonly record struct Mismatch(string Name, string Value, string Reason, bool Cheat, bool Unknown);

    // Every setting that holds other than an experience's rules ask, in the registry's order; a setting the registry knows and the
    // record leaves out counts as held at its default, one the registry does not know stops the run.
    private static List<Mismatch> Mismatches(
        IReadOnlyList<(string Name, string Value)> settings,
        CVarRegistry cvars,
        ExperiencePresetRegistry presets,
        ExperiencePreset preset,
        Func<ICVar, bool> read)
    {
        Dictionary<ICVar, string> asked = presets.ValuesOf(preset).ToDictionary(static p => p.Variable, static p => p.Value);
        Dictionary<string, string> held = new(StringComparer.Ordinal);
        List<Mismatch> found = [];
        foreach ((string name, string value) in settings)
        {
            held[name] = value;
        }

        foreach (ICVar variable in cvars.All.Where(static v => (v.Flags & CVarOptions.Simulation) != 0))
        {
            // Recorded all the same, and played again as recorded; only not held to where the run's game does not read it.
            if (!read(variable))
            {
                held.Remove(variable.Name);
                continue;
            }

            string expected = asked.TryGetValue(variable, out string? value) ? value : variable.DefaultText;
            // Legacy runs did not record corpse or lamp damage. Preserve their original board and custom id.
            string actual = held.Remove(variable.Name, out string? recorded) ? recorded
                : variable.Name is Igi1GameplayCVars.CorpseImpactsName or Igi1GameplayCVars.LampDamageName
                    && ReplaySettings.PredatesCombatSettings(settings) ? expected
                : variable.DefaultText;
            if (!SameValue(variable, expected, actual))
            {
                string normal = variable.TryNormalizeText(actual, out string normalized) ? normalized.ToLowerInvariant() : actual;
                found.Add(new Mismatch(
                    variable.Name,
                    normal,
                    $"{variable.Name} is {actual}, where these rules have {expected}",
                    Cheat: (variable.Flags & CVarOptions.Cheat) != 0,
                    Unknown: false));
            }
        }

        found.AddRange(held.Keys.Order(StringComparer.Ordinal).Select(static unknown =>
            new Mismatch(unknown, string.Empty, $"{unknown} is a setting this game does not know", Cheat: false, Unknown: true)));
        return found;
    }

    private static bool SameValue(ICVar variable, string expected, string actual) =>
        variable.TryNormalizeText(expected, out string a) && variable.TryNormalizeText(actual, out string b)
            ? string.Equals(a, b, StringComparison.OrdinalIgnoreCase)
            : string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase);
}
