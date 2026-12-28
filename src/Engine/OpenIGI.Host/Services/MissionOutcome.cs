using OpenIGI.Core.Configuration;
using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Events;
using OpenIGI.Engine.Titles;
using OpenIGI.Game.Config;
using OpenIGI.Game.Events;
using OpenIGI.Game.Modifiers;
using OpenIGI.Game.Player;
using OpenIGI.Game.Replays;
using OpenIGI.Game.Scoring;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.World;

namespace OpenIGI.Host.Services;

/// <summary>What deciding a mission reads of the host, and what it asks the host to do.</summary>
internal interface IMissionOutcomeHost
{
    /// <summary>Gets how the mission stands by its level, or null before its objectives are built.</summary>
    IMissionProgress? Objectives { get; }

    /// <summary>Tells the host a single player's mission is decided, so its run is finished with how it ended.</summary>
    /// <param name="completed">Whether it was completed.</param>
    void MissionDecided(bool completed);

    /// <summary>Gets the title's own player, which can decide a mission itself; null for a title without one.</summary>
    ITitlePlayer? TitlePlayer { get; }

    /// <summary>Gets where the menu stands, which the failed page and the campaign's end put up.</summary>
    MenuFlow Menu { get; }

    /// <summary>Gets the player profile in use, whose campaign a completion unlocks; null for none.</summary>
    PlayerProfile? ActiveProfile { get; }

    /// <summary>Gets the game being played, by title id: whose progress in the profile a completion moves.</summary>
    string TitleId { get; }

    /// <summary>Gets the title's missions, which say what follows a completed one.</summary>
    IMissionCatalogue<MissionDescriptor> Missions { get; }

    /// <summary>Gets the session's events, which are told the mission is decided; null before a session is up.</summary>
    GameEvents? Events { get; }

    /// <summary>Opens a shell page over the mission, its level still loaded under it: the failed page.</summary>
    void OpenOverMission(Frontend.Shell shell, Action<Frontend.Shell> page);

    /// <summary>Writes the player's settings and profiles.</summary>
    void SaveConfiguration();

    /// <summary>Starts a mission, releasing the one being played, once the load gate says its files can be read.</summary>
    /// <param name="id">The mission to start.</param>
    void StartMission(int id);

    // A co-op client's: the mission goes on, or again, where its server takes it.
    bool FollowsSession { get; }

    // A versus session's: the level is an arena, so its own objectives and failures end nothing; the mode does.
    bool PlaysArena { get; }

    // A dedicated server's: nobody sits at it to choose what a failed mission's page offers.
    bool RunsUnattended { get; }

    // No session with other players: a single player's mission, the only kind retail ranks.
    bool PlaysSolo { get; }

    /// <summary>Gets the co-op session's part in a mission's score, or <see langword="null"/> for a mission played alone.</summary>
    Multiplayer.ISessionMissionScore? ScoreSession { get; }

    /// <summary>Gets the host clock's time now, in milliseconds, which a co-op score's countdown runs on.</summary>
    long Milliseconds { get; }

    /// <summary>Builds a card where a player can see it. A remote squad supplies its own totals.</summary>
    MissionScoreCard? BuildScoreCard(MissionScoreSheet sheet, MissionPoints? points, SquadScore? squad);

    /// <summary>
    /// Takes a roguelite run on from a mission it just completed: the run counted and kept, and its choice put up in the
    /// shell. False where the mission was not the run's -- played outside it, or under other modifiers -- and the campaign goes on.
    /// </summary>
    /// <param name="state">The frame loop's state, whose shell the choice is put up in.</param>
    /// <param name="missionId">The mission completed.</param>
    /// <param name="points">The points it earned.</param>
    /// <returns>Whether the run took it on.</returns>
    bool ContinueRoguelikeRun(FrameLoopState state, int missionId, int points) => false;

    /// <summary>Ends a roguelite run at a mission it failed, saying how far it got; null where the mission was not the run's.</summary>
    /// <param name="missionId">The mission failed.</param>
    /// <returns>What the failed page says of the run, or null.</returns>
    string? EndRoguelikeRun(int missionId) => null;

    /// <summary>
    /// Takes a hardcore run on from a mission it just cleared: the kit and health it ended on carried into the run, and the run's
    /// page put up in the shell. False where the mission was not the run's.
    /// </summary>
    /// <param name="state">The frame loop's state, whose shell the page is put up in.</param>
    /// <param name="missionId">The mission cleared.</param>
    /// <returns>Whether the run took it on.</returns>
    bool ContinueHardcoreRun(FrameLoopState state, int missionId) => false;

    /// <summary>Ends a hardcore run at a mission it failed, saying how far it got; null where the mission was not the run's.</summary>
    /// <param name="missionId">The mission failed.</param>
    /// <returns>What the failed page says of the run, or null.</returns>
    string? EndHardcoreRun(int missionId) => null;

    /// <summary>Lets go of the mission being played.</summary>
    void ReleasePlayedMission();

    /// <summary>
    /// Gets a value indicating whether the mission is a replay being watched: someone's run played again, which decides nothing of
    /// the viewer's -- no campaign opened, no rank kept, no page put up, nothing told.
    /// </summary>
    bool WatchesReplay { get; }

    /// <summary>Tells the replay viewer how the watched run's level decided its mission.</summary>
    /// <param name="completed">Whether it was completed.</param>
    void ReplayDecided(bool completed);
}

/// <summary>
/// Observes the mission's decision at the end of a tick and updates the client and campaign.
/// </summary>
/// <param name="session">The mission being played, which counts the failure's grace and holds the result.</param>
/// <param name="logger">The log the decision is reported to.</param>
/// <param name="host">What deciding a mission reads of the host.</param>
internal sealed class MissionOutcome(MissionSession session, IOpenIgiLogger logger, IMissionOutcomeHost host) : IHostService
{
    /// <inheritdoc/>
    public string Name => "Mission outcome";

    /// <summary>Updates objectives, then opens the failure menu or moves on once the mission is decided.</summary>
    /// <param name="state">The frame loop's state, whose shell the failed page and the campaign's end open on.</param>
    public void Settle(FrameLoopState state)
    {
        TitleMissionOutcome result = MissionDecision.Settle(host.Objectives, host.TitlePlayer, host.PlaysArena);
        if (host.WatchesReplay)
        {
            SettleWatched(result);
            return;
        }

        if (result == TitleMissionOutcome.Failed)
        {
            if (!session.ResultHandled && session.CountFailure() && session.Mission is { } mission)
            {
                Fail(state, mission);
            }

            return;
        }

        session.ClearFailure();
        if (!session.ResultHandled && result == TitleMissionOutcome.Completed
            && session.Mission is { } completedMission)
        {
            session.ResultHandled = true;
            host.Events?.Raise(new MissionEnded(completedMission.Id, Completed: true));
            host.MissionDecided(completed: true);
            bool recorded = KeepScore(completedMission);

            // A successor the catalogue does not offer ends the campaign the way the last mission
            // does -- in a build cut to the opening missions, the last one offered is its finale.
            int nextMissionId = completedMission.NextMissionId;
            if (HasNext(completedMission))
            {
                if (host.ActiveProfile is { } activeProfile)
                {
                    MissionProgression.UnlockNext(activeProfile, host.TitleId, host.Missions, nextMissionId);
                    // Retail writes config.qsc to the LOCAL device after every non-final completion, even when
                    // replaying an earlier mission leaves the frontier unchanged.
                    host.SaveConfiguration();
                }

                host.TitlePlayer?.MissionCompleted(nextMissionId);
            }
            else
            {
                bool finished = FinishCampaign(completedMission);
                if (finished || recorded)
                {
                    host.SaveConfiguration();
                }
            }

            // The rank screen holds the level until the player goes on (MissionScoreScreen_RunHandler: Space), or a co-op squad's
            // countdown runs out.
            if (session.Score is not null)
            {
                logger.Information("Mission", $"Completed mission {completedMission.Id}; its rank screen is up until the squad goes on.");
                return;
            }

            GoOn(state, completedMission);
        }
    }

    private void Fail(FrameLoopState state, MissionDescriptor mission)
    {
        if (host.FollowsSession)
        {
            logger.Information("Mission", $"Mission {mission.Id} failed. Waiting for the server to continue.");
            return;
        }

        // A missing shell must not suppress the decision or leave a recording running.
        session.FailedMenu = !host.RunsUnattended && state.Shell is not null;
        host.Events?.Raise(new MissionEnded(mission.Id, Completed: false));
        if (host.RunsUnattended)
        {
            logger.Information("Mission", $"Mission {mission.Id} failed. Starting it again.");
            session.ClearFailure();
            host.StartMission(mission.Id);
            return;
        }

        host.MissionDecided(completed: false);
        logger.Information("Mission", $"Mission {mission.Id} failed.");
        string? reason = host.Objectives?.FailureReason;
        if ((host.EndHardcoreRun(mission.Id) ?? host.EndRoguelikeRun(mission.Id)) is { } runOver)
        {
            reason = reason is null ? runOver : $"{reason} {runOver}";
        }

        if (state.Shell is { } shell)
        {
            host.OpenOverMission(shell, page => page.OpenMissionFailed(reason));
        }
    }

    // A watched recording reports the decision only to its viewer.
    private void SettleWatched(TitleMissionOutcome result)
    {
        session.ClearFailure();
        if (session.ResultHandled)
        {
            return;
        }

        if (result != TitleMissionOutcome.Running)
        {
            bool completed = result == TitleMissionOutcome.Completed;
            session.ResultHandled = true;
            logger.Information("Replays", completed ? "The watched run completes its mission." : "The watched run fails its mission.");
            host.ReplayDecided(completed);
        }
    }

    /// <summary>Takes the rank screen down and goes on to what follows the mission it scored.</summary>
    /// <param name="state">The frame loop's state, whose shell the campaign's end opens on.</param>
    public void ContinueFromScore(FrameLoopState state)
    {
        if (session.Score is null)
        {
            return;
        }

        session.Score = null;
        if (session.ResultHandled && session.Mission is { } mission)
        {
            GoOn(state, mission);
        }
    }

    /// <summary>
    /// Puts up the score a co-op client's server told at the mission's end: this player's own card with the squad's table, held
    /// until the server goes on -- which the client then follows -- and kept as this player's best where it improves on it.
    /// </summary>
    /// <param name="squad">The squad's score.</param>
    public void HearSquadScore(SquadScore squad)
    {
        ArgumentNullException.ThrowIfNull(squad);
        if (session.Mission is not { } mission || host.ScoreSession?.LocalEntity is not { } own)
        {
            return;
        }

        if (MissionScoring.SquadSheet(squad, own) is { } sheet
            && Keep(mission, sheet, points: null, squad))
        {
            host.SaveConfiguration();
        }
    }

    /// <summary>
    /// Keeps the campaign as finished in the profile once the mission it has reached, its last, is completed. Retail records
    /// nothing here (<c>Game_RunHandler</c>, 0x416260, goes to the outro with no successor to unlock), so the menu went on
    /// showing the last mission as still to do and the campaign one short of complete.
    /// </summary>
    /// <param name="mission">The mission completed, which has no successor.</param>
    /// <returns>Whether the profile changed.</returns>
    private bool FinishCampaign(MissionDescriptor mission)
    {
        // A mission reached by the unlock-all cheat, past the profile's own progress, finishes nothing.
        if (host.ActiveProfile is not { } profile || profile.MissionOf(host.TitleId) != mission.Id || !profile.SetFinale(host.TitleId, mission.Id))
        {
            return false;
        }

        logger.Information("Mission", $"The profile '{profile.Name}' has finished the campaign of {host.TitleId} with mission {mission.Id}.");
        return true;
    }

    private bool HasNext(MissionDescriptor mission) =>
        mission.NextMissionId != MissionDescriptor.NextMissionUndefined && host.Missions.TryGet(mission.NextMissionId, out _);

    /// <summary>
    /// Scores the mission just completed: a single player's alone, as retail does (<c>Game_CreateMissionScoreScreen</c>); a co-op
    /// squad's, which a server scores player by player and tells them all, each held for <see cref="SquadScore.AutoAdvanceSeconds"/>
    /// unless the host goes on sooner. The record this end's player keeps, and its rank screen where somebody is there to read it.
    /// A co-op client's score comes from its server (<see cref="HearSquadScore"/>).
    /// </summary>
    /// <param name="mission">The mission.</param>
    /// <returns>Whether the profile's record changed.</returns>
    private bool KeepScore(MissionDescriptor mission)
    {
        if (host.FollowsSession)
        {
            return false;
        }

        session.Score = null;
        if (host.TitlePlayer?.ScoreSheet(mission.Id) is not { } sheet)
        {
            return false;
        }

        if (host.PlaysSolo)
        {
            MissionPoints points = MissionScoring.PointsFor(sheet, MissionModifiers.Current, host.TitleId);
            session.CompletionPoints = points.Total;
            return Keep(mission, sheet, points, squad: null);
        }

        if (host.ScoreSession?.AnnounceMissionScore(sheet) is not { } squad)
        {
            return false;
        }

        logger.Information("Mission", $"Mission {mission.Id} scored for {squad.Members.Count} player(s). The squad continues in {squad.SecondsLeft} s.");
        if (MissionScoring.SquadSheet(squad, host.ScoreSession.LocalEntity) is not { } shared)
        {
            session.Score = SquadHold(squad, card: null, canContinue: false);
            return false;
        }

        return Keep(mission, shared, MissionScoring.PointsFor(shared, MissionModifiers.Current, host.TitleId), squad);
    }

    private ScoreHold SquadHold(SquadScore squad, MissionScoreCard? card, bool canContinue) =>
        new(card, host.Milliseconds + (squad.SecondsLeft * 1000L), canContinue, host.FollowsSession && squad.HostCanContinue);

    private bool Keep(MissionDescriptor mission, MissionScoreSheet sheet, MissionPoints? points, SquadScore? squad)
    {
        PlayerProfile? profile = host.ActiveProfile;
        TitleMissionRecord? record = MissionScoring.RecordFor(sheet, profile?.MissionRecordOf(host.TitleId, mission.Id));
        MissionScoreCard? card = host.BuildScoreCard(sheet, points, squad);
        if (squad is not null)
        {
            // A network countdown also holds a host that has no screen.
            session.Score = SquadHold(squad, card, !host.FollowsSession && !host.RunsUnattended);
        }
        else if (card is not null)
        {
            session.Score = new ScoreHold(card, DeadlineMilliseconds: null, CanContinue: true);
        }

        if (card is not null)
        {
            logger.Information("Mission", $"Mission {mission.Id} earned the rank '{card.RankName}'.");
        }

        if (record is null || profile is null || !PlaysPresetRules())
        {
            return false;
        }

        profile.SetMissionRecord(host.TitleId, mission.Id, record);
        return true;
    }

    private bool PlaysPresetRules()
    {
        (Ruleset rules, _) = Ruleset.Of(Ruleset.Snapshot(CVarRegistry.Default), CVarRegistry.Default, ExperiencePresetRegistry.Default, host.TitleId);
        return rules.IsRanked && !rules.IsCustom && !rules.IsDaily && !rules.IsHardcore;
    }

    /// <summary>
    /// Keeps a record of a mission -- a single player's or a co-op player's -- from the moment it is first played, as retail's level load does
    /// (<c>Game_LoadHandler</c> calls <c>MissionScoreSettings_UpdateMissionStats</c>): nothing played yet, beside the mission's
    /// requirements, so the menu can show what its ranks ask before it is ever completed.
    /// </summary>
    /// <remarks>
    /// Only where the profile keeps none. Retail also weighs a loaded save's score here, which would keep a mission half played
    /// -- taken in a fraction of the time it allows -- as earning its top rank; the remaster ranks completed missions only.
    /// </remarks>
    public void MissionBegun()
    {
        if (host.PlaysArena
            || host.WatchesReplay
            || host.RunsUnattended
            || session.Mission is not { } mission
            || host.ActiveProfile is not { } profile
            || profile.MissionRecordOf(host.TitleId, mission.Id) is not null
            || host.TitlePlayer?.ScoreSheet(mission.Id) is not { } sheet)
        {
            return;
        }

        profile.SetMissionRecord(host.TitleId, mission.Id, MissionScoring.FreshRecord(sheet));
        host.SaveConfiguration();
    }

    // On from a completed mission: the next one, or the campaign's end.
    private void GoOn(FrameLoopState state, MissionDescriptor completedMission)
    {
        int points = session.CompletionPoints;
        if (!host.FollowsSession && (host.ContinueHardcoreRun(state, completedMission.Id) || host.ContinueRoguelikeRun(state, completedMission.Id, points)))
        {
            return;
        }

        int nextMissionId = completedMission.NextMissionId;
        if (HasNext(completedMission))
        {
            if (host.FollowsSession)
            {
                // The server loads the next one, and this client follows it there.
                logger.Information("Mission", $"Completed mission {completedMission.Id}; following the room's host to {nextMissionId}.");
            }
            else
            {
                logger.Information("Mission", $"Completed mission {completedMission.Id}; loading {nextMissionId}.");
                host.StartMission(nextMissionId);
            }
        }
        else
        {
            logger.Information("Mission", $"Completed final mission {completedMission.Id}; campaign complete.");
            host.ReleasePlayedMission();
            if (state.Shell is not null)
            {
                // Event 7 is the retail outro-screen path. The authored final cutscene has
                // completed before LevelFlow reaches here, so the shell now continues to its
                // campaign-complete destination: the credits, saying the campaign is done.
                state.Shell.OpenCampaignComplete();
                host.Menu.MenuMode = true;
                host.Menu.ShowcasePending = true;
            }
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
    }
}
