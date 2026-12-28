using System.Globalization;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Titles;
using OpenIGI.Engine.Tasks;
using OpenIGI.Engine.Time;
using OpenIGI.Engine.Titles;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Igi2.Player;
using OpenIGI.Game.Level;
using OpenIGI.Game.Player;
using OpenIGI.Game.Saves;
using OpenIGI.Host.Dedicated;
using OpenIGI.Host.Multiplayer;
using OpenIGI.Net;
using OpenIGI.Simulation.Composition;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Simulation.Tests;

[Collection(WorldStateSettings.Name)]
public sealed class DedicatedCampaignTests
{
    [Fact]
    public void Rejected_map_or_mode_leaves_the_authority_unchanged()
    {
        LoopbackNetwork network = new();
        using HostedSession authority = new(network.Open(26002),
            new HostedSessionOptions("test", 4, string.Empty, "coop", "1", "test", IncludesHost: false),
            "igi1", GameClock.DefaultTickRate, NullLogger.Instance);
        List<int> attempts = [];
        bool Request(int mission)
        {
            attempts.Add(mission);
            return mission == 2;
        }

        Assert.NotNull(authority.ScheduleMap(2, "invalid", Request));
        Assert.Empty(attempts);
        Assert.NotNull(authority.ScheduleMap(100, "ffa", Request));
        Assert.Equal("coop", authority.Mode);
        Assert.Null(authority.ScheduleMap(2, "TDM", Request));
        Assert.Equal("tdm", authority.Mode);
        Assert.Null(authority.ScheduleMap(2, null, Request));
        Assert.Equal("tdm", authority.Mode);
        Assert.Equal([100, 2, 2], attempts);
    }

    [RequiresTitleDataFact("igi1")]
    public void First_game_hosts_every_campaign_mission_without_a_client() => Host(SimulationCatalog.Igi1);

    [Fact]
    public void Rotation_skips_unavailable_maps_and_only_reports_success_after_scheduling()
    {
        LoopbackNetwork network = new();
        using HostedSession authority = new(network.Open(26002),
            new HostedSessionOptions("test", 4, string.Empty, "coop", "1", "test", IncludesHost: false),
            "igi1", GameClock.DefaultTickRate, NullLogger.Instance);
        ServerConfig config = new() { Rotation = [new(1, "coop"), new(99, "sd"), new(3, "ffa")] };
        List<int> attempts = [];
        bool available = true;
        using DedicatedServer server = new(authority, config, new BanList("unused"), id =>
        {
            attempts.Add(id);
            return available && id == 3;
        }, NullLogger.Instance);
        Assert.Equal(config.Rotation[2], server.NextMap());
        Assert.Equal([99, 3], attempts);
        Assert.Equal("ffa", authority.Mode);
        available = false;
        Assert.Null(server.NextMap());
        Assert.Equal([99, 3, 1, 99, 3], attempts);
        Assert.Equal("ffa", authority.Mode);
    }

    [RequiresTitleDataFact("igi2")]
    public void Campaign_keeps_its_guards_and_rejects_arena_rules_before_travel()
    {
        using SimulationSession game = SimulationInstallation.Open(
            SimulationCatalog.Igi2, GameDataSource.Igi2.RequireRoot(), NullLogger.Instance, online: true);
        ServerConfig config = new() { Rotation = [new(1, "sd"), new(11, "elim"), new(5, "objective"), new(100, "ffa")] };
        var empty = new ServerConfig();
        Assert.Throws<ArgumentException>(() => empty.SelectMaps(game, 0, null, NullLogger.Instance));
        var unavailable = config with { Rotation = [new(11, "elim")] };
        Assert.Throws<ArgumentException>(() => unavailable.SelectMaps(game, 0, null, NullLogger.Instance));
        Assert.Equal(new RotationEntry(5, MatchModes.Objective), config.SelectMaps(game, 0, null, NullLogger.Instance).First);

        var (valid, campaign) = config.SelectMaps(game, 11, null, NullLogger.Instance);
        Assert.Equal(new RotationEntry(11, MatchModes.Coop), campaign);
        Assert.Contains(new RotationEntry(5, MatchModes.Objective), valid.Rotation);
        Assert.DoesNotContain(valid.Rotation, entry => entry.Mode is "sd" or "elim");
        Assert.Throws<ArgumentException>(() => config.SelectMaps(game, 11, "SD", NullLogger.Instance));
        Assert.Equal("tdm", config.SelectMaps(game, 5, "TDM", NullLogger.Instance).First.Mode);

        LoopbackNetwork network = new();
        using HostedSession authority = new(network.Open(26002),
            new HostedSessionOptions("test", 4, string.Empty, "sd", "11", "test", IncludesHost: false),
            game.Package.Title.Id, GameClock.DefaultTickRate, NullLogger.Instance);
        using DedicatedSimulation host = new(game, authority, NullLogger.Instance);
        Assert.True(host.GoToMission(campaign.Mission));
        host.Pump(0);
        host.Pump(1);
        host.Pump(1.034, 1);
        Assert.Equal(MatchModes.Coop, authority.Mode);
        var player = Assert.IsType<Igi2TitlePlayer>(game.Player);
        Assert.NotEmpty(player.Soldiers!.Bodies);
        Assert.True(authority.CanReplayMap(11, "coop"));
        Assert.False(authority.CanReplayMap(11, "sd"));
        Assert.False(authority.UseMode("sd"));
        Assert.NotNull(authority.ScheduleMap(11, "sd", host.GoToMission));
        Assert.Throws<ArgumentException>(() => game.StartMission(11, "TDM"));
        host.Pump(1.07, 1);
        Assert.Same(player, game.Player);
        Assert.Equal(MatchModes.Coop, authority.Session!.Mode.Id);
    }

    [RequiresTitleDataFact("igi2")]
    public void Completing_the_last_campaign_mission_releases_the_level_and_stops_the_server_loop()
    {
        using SimulationSession game = SimulationInstallation.Open(
            SimulationCatalog.Igi2, GameDataSource.Igi2.RequireRoot(), NullLogger.Instance, online: true);
        LoopbackNetwork network = new();
        double now = 0;
        using HostedSession authority = new(network.Open(26002),
            new HostedSessionOptions("test", 4, string.Empty, "coop", "36", "test", IncludesHost: false),
            game.Package.Title.Id, GameClock.DefaultTickRate, NullLogger.Instance) { TimeSource = () => now };
        using DedicatedSimulation host = new(game, authority, NullLogger.Instance);
        Assert.True(host.GoToMission(36));
        host.Pump(now);
        var player = Assert.IsType<Igi2TitlePlayer>(game.Player);
        var flow = player.Level!.LevelFlow!;
        flow.CompleteScript = "1";
        flow.Complete = 1;
        flow.FailedScript = "0";
        for (int step = 0; host.HasMission && step < 100; step++)
        {
            host.Pump(now += 1, 1);
        }
        Assert.False(host.HasMission);
        Assert.Null(game.World.LevelRoot);
        Assert.Null(game.Player);
        Assert.Null(game.Mission);
    }

    [RequiresTitleDataFact("igi2")]
    public void Second_game_hosts_every_campaign_mission_without_a_client() => Host(SimulationCatalog.Igi2);

    [RequiresTitleDataFact("igi1")]
    public void A_failed_map_load_stops_ticks_and_allows_explicit_recovery()
    {
        ServiceCatalog seed = new();
        int loads = 0;
        var edits = new LevelSystemEdits();
        edits.Add<MissionLevelBuild>(steps => steps.InsertBefore(MissionSystemNames.Player,
            new LevelSystem<MissionLevelBuild>("Fault", _ =>
            {
                if (++loads == 2)
                {
                    throw new InvalidDataException("Failure while changing maps.");
                }
            })));
        seed.Provide(edits);
        using SimulationSession game = SimulationInstallation.Open(SimulationCatalog.Igi1,
            GameDataSource.Igi1.RequireRoot(), NullLogger.Instance, new SimulationSettings { Services = seed }, online: true);
        LoopbackNetwork network = new();
        using HostedSession authority = new(network.Open(26002),
            new HostedSessionOptions("test", 4, string.Empty, "coop", "1", "test", IncludesHost: false),
            game.Package.Title.Id, GameClock.DefaultTickRate, NullLogger.Instance);
        using DedicatedSimulation host = new(game, authority, NullLogger.Instance);
        Assert.True(host.GoToMission(1));
        host.Pump(0);
        host.Pump(1);
        host.Pump(1.034, 1);
        Assert.Equal(1, game.Ticks);
        Assert.True(host.GoToMission(2));
        Assert.Throws<InvalidDataException>(() => host.Pump(2));
        Assert.False(host.HasMission);
        Assert.Null(game.World.LevelRoot);
        host.Pump(3);
        Assert.Equal(1, host.ScheduledSteps);
        Assert.True(host.GoToMission(1));
        host.Pump(4);
        Assert.True(host.HasMission);
        Assert.Equal(2, game.PlaythroughId);
        Assert.Equal(0, game.Ticks);
    }

    [RequiresTitleDataFact("igi1")]
    public void An_empty_or_incomplete_directory_cannot_hide_a_later_playable_installation()
    {
        DirectoryInfo temporary = Directory.CreateTempSubdirectory("openigi-roots-");
        try
        {
            string empty = temporary.CreateSubdirectory("empty").FullName;
            string incomplete = temporary.CreateSubdirectory("partial").FullName;
            Directory.CreateDirectory(Path.Combine(incomplete, "missions"));
            File.WriteAllBytes(Path.Combine(incomplete, SimulationCatalog.Igi1.Title.SignatureFile), []);
            string valid = GameDataSource.Igi1.RequireRoot();
            using SimulationSession? game = SimulationInstallation.OpenPlayable(
                SimulationCatalog.Igi1, [empty, incomplete, valid], NullLogger.Instance, 1);
            Assert.NotNull(game);
            Assert.Equal(valid, game.GamePath);
            Assert.Null(SimulationInstallation.OpenPlayable(SimulationCatalog.Igi1, [empty], NullLogger.Instance));
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    private static void Host(SimulationPackage package)
    {
        string path = GameDataSource.For(package.Title.Id).RequireRoot();
        using SimulationSession game = SimulationInstallation.Open(package, path, NullLogger.Instance, online: true);
        LoopbackNetwork network = new();
        double now = 0;
        string first = package.Runtime.Layout.FirstMissionId.ToString(CultureInfo.InvariantCulture);
        using HostedSession authority = new(network.Open(26001),
            new HostedSessionOptions("test", 4, string.Empty, "coop", first, "test", IncludesHost: false),
            package.Title.Id, GameClock.DefaultTickRate, NullLogger.Instance) { TimeSource = () => now };

        bool saved = SaveGameLock.IsHeld;
        bool cheats = PlayerCheatLock.IsHeld;
        using (DedicatedSimulation server = new(game, authority, NullLogger.Instance))
        {
            Assert.True(SaveGameLock.IsHeld);
            Assert.True(PlayerCheatLock.IsHeld);
            Assert.False(server.GoToMission(-1));
            IReadOnlyList<(int Id, string Name)> missions = server.MissionList;
            int[] campaign = [.. game.Missions.InProgressionOrder().Select(m => m.Id)];
            Assert.Equal(package.Title.MissionCount, campaign.Length);
            Assert.Equal(package.Title.CampaignMissions.Select(m => m.Id), campaign);
            Assert.Equal(campaign, missions.Take(campaign.Length).Select(m => m.Id));
            Assert.Equal(package.Runtime.Layout.FirstMissionId, campaign[0]);
            long count = 0;
            long waiting = 0;
            foreach ((int id, _) in missions)
            {
                LevelTask? previous = game.World.LevelRoot as LevelTask;
                Assert.True(server.GoToMission(id));
                server.Pump(now);
                Assert.True(previous is null || previous.IsDeleted);
                Assert.Equal(id, game.Mission!.Descriptor.Id);
                Assert.Equal(++count, game.PlaythroughId);
                Assert.NotNull(game.Player);
                Assert.NotNull(game.ReplicatedTitle);
                Assert.NotNull(game.Prepared);
                Assert.Equal(0, game.Ticks);
                Assert.Single(game.Loop.Tasks.Root!.Children.OfType<LevelTask>());

                // No simulation debt for time spent loading. A later stall must respect the ten-tick cap.
                server.Pump(now += 5);
                Assert.Equal(0, game.Ticks);
                // The loopback demo recorder is a real watcher. Service it until it acknowledges travel.
                for (int attempt = 0; authority.HoldsLevel && attempt < 30; attempt++)
                {
                    server.Pump(now += 0.034, stepBudget: 1);
                    waiting++;
                    Assert.Equal(0, game.Ticks);
                }
                Assert.False(authority.HoldsLevel, $"A watcher did not acknowledge map {id}.");
                server.Pump(now += 0.034, stepBudget: 1);
                Assert.Equal(1, game.Ticks);
                Assert.Equal(id.ToString(CultureInfo.InvariantCulture), authority.Session!.Map);
                server.Pump(now += 1);
                Assert.Equal(1 + GameClock.MaxCatchUpTicks, game.Ticks);
                server.Pump(now, stepBudget: 2);
                Assert.Equal(3 + GameClock.MaxCatchUpTicks, game.Ticks);
                Assert.Equal(0, game.Loop.Clock.FrameCount);
                Assert.Equal(0, game.Loop.Clock.CatchUpCount);
            }

            Assert.Equal(waiting + (count * (3 + GameClock.MaxCatchUpTicks)), server.ScheduledSteps);

            // Some installations include source-only sample maps. Finding a descriptor alone is not enough.
            foreach (var descriptor in game.Missions.InCampaignOrder())
            {
                if (game.Resources.FileSystem.Exists(descriptor.MissionAliasTarget + Engine.Level.LevelLoader.ObjectsScriptName))
                {
                    Assert.Contains(missions, map => map.Id == descriptor.Id);
                }
                else
                {
                    Assert.DoesNotContain(missions, map => map.Id == descriptor.Id);
                    Assert.False(server.GoToMission(descriptor.Id));
                    Assert.Equal(count, game.PlaythroughId);
                }
            }
        }

        Assert.Null(game.Observer);
        Assert.Equal(saved, SaveGameLock.IsHeld);
        Assert.Equal(cheats, PlayerCheatLock.IsHeld);
    }
}
