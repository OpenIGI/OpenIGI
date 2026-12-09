using System.Globalization;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Hardcore;
using OpenIGI.Game.Modifiers;
using OpenIGI.UI.Kit.Widgets;

namespace OpenIGI.Frontend.Screens;

/// <summary>
/// A hardcore run as its briefing tells it, and the campaign page's tile that opens it: the rules for a new run, or where a run
/// under way stands with what it carries into its next mission; Start over in the quieter action under Play.
/// </summary>
public static class HardcoreBriefing
{
    /// <summary>Builds the tile, or <see langword="null"/> where the build keeps no runs.</summary>
    /// <param name="context">The shell context.</param>
    /// <param name="missions">The campaign's missions, in order.</param>
    /// <param name="difficulty">The difficulty chosen beside Play, which a new run is started at.</param>
    /// <param name="height">The tile's height.</param>
    /// <param name="shownMission">The mission the campaign page shows, which the briefing goes back to.</param>
    /// <returns>The tile.</returns>
    public static ModeTile? Tile(ShellContext context, IReadOnlyList<int> missions, Func<int> difficulty, float height, Func<int> shownMission)
    {
        if (context.Host.HardcoreRuns is not { } runs)
        {
            return null;
        }

        HardcoreRun? held = runs.Load(context.ActiveTitleId);
        var tile = new ModeTile(context.Theme, "Hardcore run", "mod-one-hit")
        {
            Value = held switch
            {
                null => "One life, kit carried",
                { IsLost: true } => string.Create(CultureInfo.InvariantCulture, $"Last run lost at mission {held.Index + 1} · start again"),
                _ => string.Create(CultureInfo.InvariantCulture, $"Resume · {held.Index + 1}/{held.Missions.Count} · {(held.Kit?.HealthFraction ?? 1f) * 100f:0}% health"),
            },
            IsLit = held is { IsLost: false },
            Height = height,
            Tooltip = "The whole campaign on one life. Your health, guns and rounds carry from each mission into the next; no saves, no restarts.",
        };
        tile.Activated += _ =>
        {
            HardcoreRun run = runs.Load(context.ActiveTitleId) is { IsLost: false } kept ? kept : New(context, missions, difficulty());
            if (For(context, runs, run, () => New(context, missions, difficulty())) is { } briefing)
            {
                context.Stack.Reset(new ChallengeBriefingScreen(context, briefing, shownMission()));
            }
        };
        return tile;
    }

    // A new run from the first mission, at the difficulty chosen, under the rules the player's settings make now.
    private static HardcoreRun New(ShellContext context, IReadOnlyList<int> missions, int difficulty) =>
        HardcoreRun.Start(context.ActiveTitleId, context.Host.HardcorePreset, missions, difficulty);

    /// <summary>A run's briefing: a new run's rules, or where one under way stands and what it carries in.</summary>
    /// <param name="context">The shell context.</param>
    /// <param name="runs">Where the run is kept.</param>
    /// <param name="run">The run.</param>
    /// <param name="fresh">Starts a new run, for Start over.</param>
    /// <returns>The briefing, or <see langword="null"/> where the run has no mission left this campaign offers.</returns>
    public static ChallengeBriefing? For(ShellContext context, HardcoreRunStore runs, HardcoreRun run, Func<HardcoreRun> fresh)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(runs);
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(fresh);
        if (run.Current is not { } missionId || context.Missions.FirstOrDefault(m => m.Id == missionId) is not { } mission)
        {
            return null;
        }

        IReadOnlyList<string> lines = run.IsFresh
            ?
            [
                "The whole campaign from its first mission, on one life: die or fail a mission and the run is over.",
                "Your health, guns and rounds carry into the next mission. A mission only hands over the tools it needs that you lack: no new guns, no new rounds.",
                "No saves, no restarts, no cheats. Leaving a mission ends the run; between missions you can stop and come back later.",
            ]
            :
            [
                string.Create(CultureInfo.InvariantCulture, $"Mission {run.Index + 1} of {run.Missions.Count}, {HardcoreRunScreen.Time(run.Ticks)} so far. Die or fail and the run is over."),
                "No saves, no restarts. Leaving the mission ends the run.",
            ];
        string[] difficulties = AiDifficultyNames.All;
        return new ChallengeBriefing(
            string.Create(CultureInfo.InvariantCulture, $"Hardcore run · {run.Index + 1}/{run.Missions.Count}"),
            "mod-one-hit",
            mission.Name,
            lines,
            MissionModifiers.None,
            run.IsFresh ? "Start run" : "Resume run",
            string.Create(CultureInfo.InvariantCulture, $"Mission {mission.Number} · {difficulties[Math.Clamp(run.Difficulty, 0, difficulties.Length - 1)]}"),
            () => context.Host.StartHardcore(run),
            run.IsFresh
                ? null
                : new BriefingAside(
                    "Start over",
                    "refresh",
                    "Abandon this run and begin a new one from the first mission, on the first mission's own kit.",
                    "Press again to abandon the run",
                    () =>
                    {
                        _ = runs.Clear();
                        return For(context, runs, fresh(), fresh);
                    }),
            theme => CarriedKitList.Build(theme, run.IsFresh ? "You start with" : "Carrying in", run.Kit, context.Host.Kit),
            new BriefingHeadline(
                "Missions cleared",
                string.Create(CultureInfo.InvariantCulture, $"{run.Index}/{run.Missions.Count}"),
                "Ranked on the hardcore board: furthest mission first, then the fastest time."),
            () => OffBoardsNote(context.Host, run));
    }

    /// <summary>What a run's pages say of it once it is off the boards; null while it is on them.</summary>
    /// <param name="host">The shell's host, which says why a run went off the boards while its page was open.</param>
    /// <param name="run">The run, as the page read it.</param>
    /// <returns>The words, or null.</returns>
    internal static string? OffBoardsNote(IShellHost host, HardcoreRun run) =>
        (host.HardcoreOffBoards(run.Id) ?? (run.IsOnBoards ? null : run.OffBoards)) is { } why
            ? $"Off the boards: {why}. The run plays on, unranked."
            : null;
}
