using System.Globalization;
using OpenIGI.Core.Configuration;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Game.Modifiers;

namespace OpenIGI.Host;

/// <content>
/// A roguelite run's turns between missions: a mission of the run completed is counted and its choice put up over it; one
/// failed ends the run. A mission counts as the run's only when it was played under the run's own modifiers -- the same mission
/// started from the campaign, or with the modifiers changed since, is not.
/// </content>
public sealed partial class GameHost
{
    private RoguelikeRunStore? _roguelikeRuns;

    // Where a roguelite run is kept: the user directory, where this build keeps the player's files.
    private RoguelikeRunStore? RoguelikeRuns =>
        !_options.SavesUserFiles || _options.SimulationOnly
            ? null
            : _roguelikeRuns ??= new RoguelikeRunStore(Path.Combine(SettingsPaths.GetUserDirectory(), RoguelikeRun.FileName));

    // The run the mission just played belongs to, or null.
    private RoguelikeRun? RunOf(int missionId) =>
        RoguelikeRuns?.Load(_titleRuntime.Title.Id) is { } run && run.Current == missionId && run.ModifiersFor() == MissionModifiers.Current
            ? run
            : null;

    private bool ContinueRoguelikeRun(FrameLoopState state, int missionId, int points)
    {
        if (state.Shell is null || RunOf(missionId) is not { } run || RoguelikeRuns is not { } store)
        {
            return false;
        }

        run = run.Advance(points);
        if (!(run.IsFinished ? store.Clear() : store.Save(run)))
        {
            _logger.Warning("Run", $"The roguelite run could not be kept in {store.Path}.");
        }

        _logger.Information("Run", string.Create(CultureInfo.InvariantCulture, $"Roguelite run: mission {missionId} done, {run.Index} of {run.Missions.Count}, {run.Points} points."));
        // Put up over the mission just cleared, paused under it as the failed page is, rather than out on the menu: the next
        // mission is started from it, and only leaving it for later lets the level go.
        OpenOverMission(state.Shell, shell => shell.OpenRoguelikeRun(run));
        return true;
    }

    private string? EndRoguelikeRun(int missionId)
    {
        if (RunOf(missionId) is not { } run || RoguelikeRuns is not { } store)
        {
            return null;
        }

        if (!store.Clear())
        {
            _logger.Warning("Run", $"The roguelite run could not be let go from {store.Path}.");
        }

        _logger.Information("Run", string.Create(CultureInfo.InvariantCulture, $"Roguelite run over at mission {missionId}: {run.Index} done, {run.Points} points."));
        return string.Create(CultureInfo.InvariantCulture, $"Run over: {run.Index} of {run.Missions.Count} missions, {run.Points:N0} points.");
    }
}
