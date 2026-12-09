using OpenIGI.Core.Configuration;
using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Game.Modifiers;
using OpenIGI.Game.Replays;
using OpenIGI.Game.Scoring;
using OpenIGI.Host.Replays;

namespace OpenIGI.Host;

/// <content>
/// What the remaster's score card shows beside retail's figures: the run's points under the modifiers it was played with, its
/// feats and playstyle, and how it compares with the player's best kept run under the same rules and difficulty.
/// </content>
public sealed partial class GameHost
{
    // The flair for a mission just scored. The best compared with is the replays kept, which every rules' runs are -- a custom
    // set's included, which the profile's one best is not -- this run's own recording left out.
    private MissionScoreFlair? ScoreFlairFor(MissionScoreSheet sheet, int rank)
    {
        string title = _titleRuntime.Title.Id;
        (Ruleset rules, _) = Ruleset.Of(Ruleset.Snapshot(CVarRegistry.Default), CVarRegistry.Default, ExperiencePresetRegistry.Default, title);
        MissionModifiers modifiers = MissionModifiers.Current;
        float multiplier = ModifierCatalog.ScoreMultiplier(modifiers, title);
        string[] names = [.. ModifierCatalog.On(modifiers).Where(m => m.IsOfferedIn(title)).Select(static m => m.Name)];
        MissionScore? best = null;
        if (_options.SavesUserFiles && !_options.SimulationOnly && rules.IsRanked)
        {
            try
            {
                best = PreviousBest(title, sheet, rules.Id, multiplier, modifiers.BountyScale);
            }
            catch (IOException exception)
            {
                _logger.Warning("Replays", $"The best kept run could not be read for the score card: {exception.Message}");
            }
        }

        return MissionScoreFlair.For(sheet, rank, multiplier, names, rules.Name, best, modifiers.BountyScale);
    }

    // The best by points among the completed runs kept of the mission at its difficulty under these rules, this run's left out.
    private MissionScore? PreviousBest(string title, MissionScoreSheet sheet, string ruleset, float multiplier, float bounty)
    {
        MissionScore? best = null;
        int bestPoints = int.MinValue;
        foreach (LibraryReplay kept in Replays.Of(title, sheet.Score.MissionId))
        {
            if (kept.Result is not { Outcome: ReplayOutcome.Completed, Score: { } score }
                || kept.Header.Difficulty != sheet.Score.Difficulty
                || kept.Header.RecordedAt == _runStartedAt
                || !string.Equals(kept.Header.Ruleset, ruleset, StringComparison.Ordinal))
            {
                continue;
            }

            int points = MissionPoints.Of(score, sheet.Requirements, sheet.Requirements.GetRank(score), multiplier, bounty).Total;
            if (points > bestPoints)
            {
                bestPoints = points;
                best = score;
            }
        }

        return best;
    }
}
