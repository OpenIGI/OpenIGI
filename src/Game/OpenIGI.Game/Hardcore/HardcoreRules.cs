using OpenIGI.Core.Configuration;
using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Game.Replays;

namespace OpenIGI.Game.Hardcore;

/// <summary>
/// Holds a hardcore run's missions to the preset it was started under: while one of its missions is played, every setting its
/// rules hold reads as they ask, by an override (<see cref="ICVar.TryOverrideText"/>) -- the player's own values stay stored,
/// and are what the settings screen shows and the settings file keeps. A run is ranked on its preset's board and each mission is
/// chained to the last by its rules, so a setting changed between missions, or in the middle of one, would otherwise break it.
/// </summary>
public static class HardcoreRules
{
    private static readonly List<ICVar> Held = [];
    private static readonly Lock Gate = new();

    /// <summary>Gets whether a run's rules are in force.</summary>
    public static bool IsHeld
    {
        get
        {
            lock (Gate)
            {
                return Held.Count > 0;
            }
        }
    }

    /// <summary>Puts the run's rules in force over the player's own settings.</summary>
    /// <param name="presetId">The rules, by ruleset id: <c>classic</c> or <c>modern</c>.</param>
    /// <param name="titleId">The game.</param>
    public static void Hold(string presetId, string titleId)
    {
        Ruleset preset = Ruleset.FromId(presetId) is { IsRanked: true } known ? known.Base : Ruleset.Modern;
        lock (Gate)
        {
            ReleaseHeld();
            foreach ((ICVar variable, string value) in Ruleset.Held(preset, CVarRegistry.Default, ExperiencePresetRegistry.Default, titleId))
            {
                if (!HardcoreCVars.IsHardcore(variable.Name) && variable.TryOverrideText(value))
                {
                    Held.Add(variable);
                }
            }
        }
    }

    /// <summary>Lets the player's own settings be read again; nothing while no run's rules are in force.</summary>
    public static void Release()
    {
        lock (Gate)
        {
            ReleaseHeld();
        }
    }

    private static void ReleaseHeld()
    {
        foreach (ICVar variable in Held)
        {
            variable.ClearOverride();
        }

        Held.Clear();
    }
}
