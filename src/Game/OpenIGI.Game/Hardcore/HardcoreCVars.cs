using OpenIGI.Core.Configuration;
using OpenIGI.Core.Titles;

namespace OpenIGI.Game.Hardcore;

/// <summary>
/// What tells a mission it is played as part of a hardcore run: that it is, which run, the mission's place in it, and the kit the
/// run carries in. Set only as a run starts its next mission (<see cref="Apply"/>) and let go by any other start (<see cref="Clear"/>).
/// </summary>
/// <remarks>
/// Every one is a rule of the simulation: a replay records them, so the checker plays a hardcore mission again from the kit it
/// really began with, and the boards chain the run's missions by them (<see cref="Replays.Ruleset"/> names such a run
/// <c>hardcore-classic</c> or <c>hardcore-modern</c>). Project I.G.I.'s alone for now.
/// </remarks>
[CVarContainer]
public static class HardcoreCVars
{
    private const CVarOptions Rule = CVarOptions.Simulation;

    /// <summary>Whether the game can carry a kit between missions under the recorded hardcore rules.</summary>
    /// <param name="titleId">The game's id.</param>
    /// <returns>True when this game's runs use the hardcore setting.</returns>
    public static bool IsOfferedIn(string titleId) => Enabled.IsReadIn([titleId]);

    /// <summary>Whether the mission is played as part of a hardcore run.</summary>
    public static readonly BoolCVar Enabled = CVar.Bool(
        "g_hc", false, Rule,
        "The mission is part of a hardcore run: one life, kit and health carried on, no saves.").ReadIn(GameTitle.Igi1.Id);

    /// <summary>The run the mission belongs to, by its id.</summary>
    public static readonly StringCVar Run = CVar.Text(
        "g_hc_run", string.Empty, Rule,
        "The hardcore run the mission belongs to.").ReadIn(GameTitle.Igi1.Id);

    /// <summary>The mission's place in the run, from nought.</summary>
    public static readonly NumericCVar<int> Index = CVar.Int(
        "g_hc_index", 0, 0, 99, Rule,
        "The mission's place in its hardcore run, from 0.").ReadIn(GameTitle.Igi1.Id);

    /// <summary>The kit the mission starts with (<see cref="CarriedKit.ToCode"/>); empty for the run's first, which starts with the level's own.</summary>
    public static readonly StringCVar Kit = CVar.Text(
        "g_hc_kit", string.Empty, Rule,
        "The kit a hardcore mission starts with, as its code; empty for the level's own.").ReadIn(GameTitle.Igi1.Id);

    /// <summary>Gets whether the mission is played as part of a hardcore run.</summary>
    public static bool IsOn => Enabled.Value;

    /// <summary>Gets the kit the mission starts with, or <see langword="null"/> for the level's own.</summary>
    public static CarriedKit? StartingKit => IsOn && CarriedKit.TryParse(Kit.Value, out CarriedKit kit) ? kit : null;

    /// <summary>Puts a run's next mission in force.</summary>
    /// <param name="run">The run.</param>
    public static void Apply(HardcoreRun run)
    {
        ArgumentNullException.ThrowIfNull(run);
        Enabled.Value = true;
        Run.Value = run.Id;
        Index.Value = run.Index;
        Kit.Value = run.Kit?.ToCode() ?? string.Empty;
    }

    /// <summary>Lets any run go: the mission started next is not one.</summary>
    public static void Clear()
    {
        HardcoreRules.Release();
        Enabled.Value = false;
        Run.Value = string.Empty;
        Index.Value = 0;
        Kit.Value = string.Empty;
    }

    /// <summary>Gets whether a setting is one of these, by name.</summary>
    /// <param name="name">The setting's name.</param>
    /// <returns>Whether it is.</returns>
    public static bool IsHardcore(string? name) => name is "g_hc" or "g_hc_run" or "g_hc_index" or "g_hc_kit";
}
