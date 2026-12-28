using OpenIGI.Engine.Events;
using OpenIGI.Engine.Titles;
using OpenIGI.Game.Config;
using OpenIGI.Game.Player;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Scoring;
using OpenIGI.Game.World;
using OpenIGI.Host.Configuration;
using OpenIGI.Host.Services;

namespace OpenIGI.Host;

public sealed partial class GameHost
{
    // What settles a mission at the end of each of its ticks: the failed page, or the next mission.
    private readonly MissionOutcome _outcome;

    // A shell page over a mission whose level stays loaded under it: the failed page, or a co-op room gone.
    private void OpenOverMission(Frontend.Shell shell, Action<Frontend.Shell> page)
    {
        _computerOpen = false;
        _computerFlight.Reset();
        _mission.SetPlayerComputerOpen(false);

        // The result is a shell page, not a drawn card, so its choices can be clicked and navigated like every other page
        // and the shell's own cursor is the one on screen. Menu mode hands it the frame's input and draw; the pause flag
        // holds the showcase off, because the level this is drawn over is still loaded -- the same pair the pause menu sets.
        _menuFlow.MenuMode = true;
        _menuFlow.PauseMenu = true;
        page(shell);

        // The platform cursor stays hidden: the shell draws its own, so revealing this one would put a second, unrelated
        // pointer beside it.
        _window.CursorVisible = false;
        (TitlePlayer as ITitleMatchPlayer)?.HoldStill();
        _window.CursorLocked = false;
    }

    /// <summary>The host as deciding a mission reads it.</summary>
    /// <param name="host">The host.</param>
    private sealed class MissionOutcomeHost(GameHost host) : IMissionOutcomeHost
    {
        public void MissionDecided(bool completed) => host.MissionDecided(completed);

        public bool WatchesReplay => host._playback is not null && host._editor is not { IsPlaying: true };

        public void ReplayDecided(bool completed) => host.PlaybackDecided(completed);

        public IMissionProgress? Objectives => host._mission.Progress;

        public ITitlePlayer? TitlePlayer => host.TitlePlayer;

        public MenuFlow Menu => host._menuFlow;

        public PlayerProfile? ActiveProfile => host._configuration.Active;

        public string TitleId => host._titleRuntime.Title.Id;

        public IMissionCatalogue<MissionDescriptor> Missions => host._missions;

        public GameEvents? Events => host._title is { } title && title.Services.TryGet(out GameEvents? events) ? events : null;

        public void OpenOverMission(Frontend.Shell shell, Action<Frontend.Shell> page) => host.OpenOverMission(shell, page);

        public void SaveConfiguration()
        {
            if (host._options.SavesUserFiles)
            {
                HostConfiguration.Save(host._configuration, host._logger);
            }

            host.ProfileSaved();
        }

        // Once its files are there: a browser reads the next level's large files only when it is first wanted, and loaded
        // before they arrive it came up without its terrain and models, the player falling out of the world. The desktop's
        // gate always says yes, so there this is the plain start.
        public void StartMission(int id) => host.StartMissionWhenReadable(id);

        public bool FollowsSession => host.TickObserver is Multiplayer.ISessionFollower;

        public bool PlaysArena => host.TickObserver is Multiplayer.ISessionMode { Mode: var mode } && Game.Multiplayer.Modes.ArenaLevel.IsVersus(mode);

        public bool RunsUnattended => host.TickObserver is Multiplayer.ISessionHold { Unattended: true };

        public bool PlaysSolo => host.TickObserver is null;

        public Multiplayer.ISessionMissionScore? ScoreSession => host.TickObserver as Multiplayer.ISessionMissionScore;

        public long Milliseconds => host._loop.TimeSource.Milliseconds;

        public MissionScoreCard? BuildScoreCard(MissionScoreSheet sheet, MissionPoints? points, SquadScore? squad)
        {
            if (host._options.SimulationOnly)
            {
                return null;
            }

            MissionScoreCard card = squad is null
                ? MissionScoreCardBuilder.Build(sheet.Requirements, sheet.Score, host.ScoreWords)
                : MissionScoreCardBuilder.BuildSquad(squad, ScoreSession?.LocalEntity, host.ScoreWords);
            return points is null ? card : card with { Flair = host.ScoreFlairFor(sheet, points) };
        }

        public bool ContinueRoguelikeRun(FrameLoopState state, int missionId, int points) => host.ContinueRoguelikeRun(state, missionId, points);

        public string? EndRoguelikeRun(int missionId) => host.EndRoguelikeRun(missionId);

        public bool ContinueHardcoreRun(FrameLoopState state, int missionId) => host.ContinueHardcoreRun(state, missionId);

        public string? EndHardcoreRun(int missionId) => host.EndHardcoreRun(missionId);

        public void ReleasePlayedMission() => host.ReleasePlayedMission();
    }
}
