using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Events;
using OpenIGI.Engine.Titles;
using OpenIGI.Game.Config;
using OpenIGI.Game.Events;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Player;
using OpenIGI.Game.Scoring;
using OpenIGI.Game.World;
using OpenIGI.Host;
using OpenIGI.Host.Multiplayer;
using OpenIGI.Host.Services;
using OpenIGI.Platform.Headless;
using Xunit;

namespace OpenIGI.Desktop.Tests;

public sealed class MissionDecisionTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_run_earns_its_points_with_or_without_a_score_card(bool showCard)
    {
        // The title player wins on the tick a level expression fails. Completion takes priority.
        using Mission mission = new() { Outcome = TitleMissionOutcome.Completed, Failing = true, ShowCard = showCard };
        mission.Tick();
        if (showCard)
        {
            Assert.NotNull(mission.Session.Score?.Card);
            Assert.Null(mission.Session.Score.Card.Flair);
            Assert.Null(mission.Awarded);
            mission.Continue();
        }

        mission.Tick();
        Assert.Null(mission.Session.Score);
        Assert.True(mission.Awarded > 0);
        Assert.Equal(mission.Points?.Total, mission.Awarded);
        Assert.Equal(["completed", "recorded", "scored", "advanced"], mission.Actions);
    }

    [Fact]
    public void A_shellless_failure_is_announced_once_after_the_grace_period()
    {
        using Mission mission = new() { Failing = true };
        mission.Tick(MissionDecision.FailureGraceTicks);
        Assert.Empty(mission.Actions);
        mission.Failing = false;
        mission.Tick();
        mission.Failing = true;
        mission.Tick(MissionDecision.FailureGraceTicks);
        Assert.Empty(mission.Actions);
        mission.Tick();
        Assert.Equal(["failed", "recorded"], mission.Actions);
        mission.Tick(3);
        Assert.Equal(["failed", "recorded"], mission.Actions);
        Assert.False(mission.Session.FailedMenu);
    }

    [Theory]
    [InlineData(TitleMissionOutcome.Completed, "watched completion")]
    [InlineData(TitleMissionOutcome.Failed, "watched failure")]
    public void Watching_a_replay_only_tells_the_viewer(TitleMissionOutcome result, string expected)
    {
        using Mission mission = new() { Outcome = result, WatchesReplay = true };
        mission.Tick(2);
        Assert.Equal(expected, Assert.Single(mission.Actions));
    }

    [Fact]
    public void Arena_levels_run_their_scripts_but_leave_the_decision_to_the_mode()
    {
        using Mission mission = new() { Outcome = TitleMissionOutcome.Completed, Failing = true, PlaysArena = true };
        mission.Tick(2);
        Assert.Equal(2, mission.Ticks);
        Assert.True(mission.Silenced);
        Assert.Empty(mission.Actions);
    }

    private sealed class Mission : IMissionOutcomeHost, IMissionProgress, ITitlePlayer, IDisposable
    {
        private readonly HeadlessGameWindow _window = new();
        private readonly FrameLoopState _state;
        private readonly MissionOutcome _outcome;

        public Mission()
        {
            _state = new FrameLoopState(_window, static (_, _) => { });
            _outcome = new MissionOutcome(Session, NullLogger.Instance, this);
            Events.Subscribe((in MissionEnded end) => Actions.Add(end.Completed ? "completed" : "failed"));
        }

        internal MissionSession Session { get; } = new()
        {
            Mission = new MissionDescriptor(1, "level", "", "", MissionDescriptor.NextMissionUndefined, "level", "", "", "", "", ""),
        };

        internal List<string> Actions { get; } = [];
        internal int Ticks { get; private set; }
        internal bool ShowCard { get; init; }
        internal bool Failing { get; set; }
        internal int? Awarded { get; private set; }
        internal MissionPoints? Points { get; private set; }

        internal void Tick(int count = 1)
        {
            for (int tick = 0; tick < count; tick++)
            {
                _outcome.Settle(_state);
            }
        }

        internal void Continue() => _outcome.ContinueFromScore(_state);

        public GameEvents Events { get; } = new();
        public IMissionProgress Objectives => this;
        public ITitlePlayer TitlePlayer => this;
        public bool IsComplete => false;
        public bool IsFailed => Failing;
        public bool Silenced { get; set; }
        public void TickAfterLevelState() => Ticks++;
        public TitleMissionOutcome Outcome { get; init; }
        public bool PlaysArena { get; init; }
        public bool WatchesReplay { get; init; }
        public string TitleId => "igi1";
        public PlayerProfile? ActiveProfile => null;
        public bool FollowsSession => false;
        public bool RunsUnattended => false;
        public bool PlaysSolo => true;
        public ISessionMissionScore? ScoreSession => null;
        public long Milliseconds => 0;
        public Vector3d Position => default;
        public Vector3d EyePosition => default;
        public Matrix3f ViewOrientation => Matrix3f.Identity;
        public void Tick(in TitlePlayerInput input) => throw new NotSupportedException();
        public MenuFlow Menu => throw new NotSupportedException();
        public IMissionCatalogue<MissionDescriptor> Missions => throw new NotSupportedException();
        public void OpenOverMission(Frontend.Shell shell, Action<Frontend.Shell> page) => throw new NotSupportedException();
        public void SaveConfiguration() => throw new NotSupportedException();
        public void StartMission(int id) => throw new NotSupportedException();
        public void ReleasePlayedMission() => throw new NotSupportedException();
        public void MissionDecided(bool completed) => Actions.Add("recorded");
        public void ReplayDecided(bool completed) => Actions.Add(completed ? "watched completion" : "watched failure");

        public MissionScoreSheet ScoreSheet(int missionId) =>
            new(new MissionScore(300, 0, 100, 10, 9) { MissionId = missionId },
                MissionRankRequirements.FromRows([900, 5, 3, 20, 10], [600, 2, 1, 50, 30], [300, 0, 0, 80, 60]));

        public MissionScoreCard? BuildScoreCard(MissionScoreSheet sheet, MissionPoints? points, SquadScore? squad)
        {
            Points = points;
            Actions.Add("scored");
            return ShowCard ? MissionScoreCardBuilder.Build(sheet.Requirements, sheet.Score, MissionScoreWords.InEnglish) : null;
        }

        public bool ContinueRoguelikeRun(FrameLoopState state, int missionId, int points)
        {
            Awarded = points;
            Actions.Add("advanced");
            return true;
        }

        public void Dispose()
        {
            _outcome.Dispose();
            Session.Dispose();
            _state.Dispose();
            _window.Dispose();
        }
    }
}
