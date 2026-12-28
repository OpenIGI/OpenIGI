using OpenIGI.Core.Configuration;
using OpenIGI.Core.Titles;

namespace OpenIGI.Game.Replays;

/// <summary>Restores simulation inputs that older replay headers did not record.</summary>
public static class ReplaySettings
{
    /// <summary>Returns the settings to apply for playback without changing the saved header.</summary>
    /// <param name="header">The recorded settings, title and ruleset.</param>
    /// <returns>Recorded values followed by any missing defaults for this title.</returns>
    public static IReadOnlyList<(string Name, string Value)> ForPlayback(ReplayHeader header)
    {
        ArgumentNullException.ThrowIfNull(header);
        HashSet<string> present = new(header.Settings.Select(static setting => setting.Name), StringComparer.OrdinalIgnoreCase);
        List<(string Name, string Value)>? completed = null;
        Add(MissionTimeCVars.TimeOfDay);
        Add(MissionTimeCVars.DayNightCycle);
        Add(MissionTimeCVars.DayLength);
        if (header.Title == GameTitle.Igi1.Id)
        {
            // A fresh control used to report a trigger at tick zero. The timestamp is part of the digest
            // even in a level where the player never raises an alarm. Only older recordings need this.
            Add(Igi1GameplayCVars.LegacyAlarmControl, "1");
            Add(Igi1GameplayCVars.Ragdoll);
            Add(Igi1GameplayCVars.RagdollForce);
            Add(Igi1GameplayCVars.RagdollGravity);
            Add(Igi1GameplayCVars.RagdollMuscle);
            Add(Igi1GameplayCVars.RagdollMuscleClip);
            Add(Igi1GameplayCVars.RagdollSubsteps);
            bool original = Ruleset.FromId(header.Ruleset).Base == Ruleset.Classic;
            string? legacy = original && PredatesCombatSettings(header.Settings) ? "0" : null;
            Add(Igi1GameplayCVars.CorpseImpacts, legacy);
            Add(Igi1GameplayCVars.LampDamage, legacy);
        }

        return completed ?? header.Settings;

        void Add(ICVar variable, string? fallback = null)
        {
            if (!present.Contains(variable.Name))
            {
                completed ??= [.. header.Settings];
                completed.Add((variable.Name, fallback ?? variable.DefaultText));
            }
        }
    }

    // Older tapes omitted both body physics and lamp damage. Use the recorded experience for those
    // runs and the ordinary missing-value defaults for a partial modern header.
    internal static bool PredatesCombatSettings(IReadOnlyList<(string Name, string Value)> settings) =>
        !settings.Any(static setting => setting.Name is Igi1GameplayCVars.CorpseImpactsName or Igi1GameplayCVars.LampDamageName
            || setting.Name.StartsWith("g_ragdoll", StringComparison.Ordinal));
}
