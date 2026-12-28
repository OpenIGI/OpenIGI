using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Time;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Igi1.Multiplayer;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.Multiplayer;
using OpenIGI.Game.Weapons;
using OpenIGI.Host.Multiplayer;
using OpenIGI.Net;
using OpenIGI.Simulation.Composition;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Simulation.Tests;

[Collection(WorldStateSettings.Name)]
public sealed class Igi1DedicatedPlayerTests
{
    [RequiresTitleDataFact("igi1")]
    public void Both_rigs_enforce_the_lift_jump_rule_before_any_tick_or_frame()
    {
        using SimulationSession game = new(SimulationCatalog.Igi1, GameDataSource.Igi1.RequireRoot());
        game.StartMission(3);
        var gameplay = Assert.IsType<Igi1Gameplay>(game.Gameplay);
        var listen = Assert.IsType<Igi1ReplicatedWorld>(gameplay.CreateReplicatedWorld(includesHost: true));
        Assert.NotNull(listen.AddPlayer(0, "partner"));
        var partner = Assert.IsType<Igi1NetworkPlayer>(listen.PlayerOf(0));
        Vector3d platform = gameplay.World.Elevators!.Elevators.First(lift => lift.State.FloorCount > 1).State.Position;
        foreach (PlayerCamera rig in new[] { gameplay.World.Player!, partner.Player })
        {
            Func<bool>? allowed = rig.CanJump;
            Assert.NotNull(allowed);
            rig.Body.Position = platform;
            Assert.False(allowed());
            rig.Body.Position = platform + new Vector3d(50000, 50000, 0);
            Assert.True(allowed());
        }

        Assert.Equal(0, game.Ticks);
        Assert.Equal(0, game.Loop.Clock.FrameCount);
    }

    [RequiresTitleDataFact("igi1")]
    public void Empty_dedicated_mission_has_no_local_body_but_advances_guard_grenades_once()
    {
        using SimulationSession game = new(SimulationCatalog.Igi1, GameDataSource.Igi1.RequireRoot());
        LoopbackNetwork network = new();
        using HostedSession authority = new(network.Open(26001),
            new HostedSessionOptions("test", 4, string.Empty, "coop", "1", "test", IncludesHost: false),
            "igi1", GameClock.DefaultTickRate, NullLogger.Instance);
        game.Observer = authority;
        game.StartMission(1);
        var gameplay = Assert.IsType<Igi1Gameplay>(game.Gameplay);
        var template = Assert.IsType<Igi1TitlePlayer>(game.Player);
        GrenadeSimulation pool = template.Human.Rig.Grenades;
        Assert.True(pool.Spawn(template.Human.Rig.EyeUnits, new Vector3f(0, 1, 0), 15f, GrenadeExplosionType.Normal));
        LiveGrenade grenade = Assert.Single(pool.Grenades);
        int fuse = grenade.FuseTicks;

        game.Step();

        Assert.NotNull(authority.Session);
        Assert.Equal(fuse - 1, grenade.FuseTicks);
        Assert.Equal(0, template.Ticks);
        Assert.False(gameplay.World.HasOwnPlayer);
        Assert.NotNull(gameplay.World.PlayerTask);
        Assert.False(gameplay.World.PlayerTask.Body!.IsActive);
        Assert.False(gameplay.World.PlayerTask.IsDead);
        Assert.Empty(gameplay.Harm.Players);
        Assert.False(gameplay.Tick.SoldierEnemyNow().Alive);
        Assert.False(gameplay.Tick.AreaPlayerNow().Alive);
        Assert.Null(gameplay.Tick.AreaPlayerNow().Position);
        Assert.Empty(gameplay.Tick.PartnerAreaPlayers());
        var sheet = template.ScoreSheet(1);
        Assert.NotNull(sheet);
        var squad = authority.AnnounceMissionScore(sheet);
        Assert.NotNull(squad);
        Assert.Empty(squad.Members);
        Assert.False(squad.HostCanContinue);
        Assert.Equal(0, game.Loop.Clock.FrameCount);
    }

    [RequiresTitleDataFact("igi1")]
    public void Only_joined_players_participate_until_a_fresh_listen_mission()
    {
        using SimulationSession game = new(SimulationCatalog.Igi1, GameDataSource.Igi1.RequireRoot());
        game.StartMission(1);
        var gameplay = Assert.IsType<Igi1Gameplay>(game.Gameplay);
        var dedicated = Assert.IsType<Igi1ReplicatedWorld>(gameplay.CreateReplicatedWorld(includesHost: false));
        SkipIntro(game, gameplay);
        Assert.NotNull(dedicated.AddPlayer(0, "partner"));
        var partner = Assert.IsType<Igi1NetworkPlayer>(dedicated.PlayerOf(0));
        int updates = 0;
        gameplay.World.PartnerRan += _ => updates++;
        partner.Commands.Push(new UserCommand(1, new float[dedicated.ChannelCount]));
        long before = dedicated.CurrentTick;
        game.Step();

        Assert.Equal(before + 1, dedicated.CurrentTick);
        Assert.Equal(1, updates);
        Assert.Equal(1, partner.Commands.LastTakenTick);
        Assert.True(partner.Player.ProjectilesRunByLevel);
        Assert.Same(partner, Assert.Single(gameplay.Harm.Players));
        Assert.Same(partner, gameplay.Tick.SoldierEnemyNow().Player);
        Assert.Null(gameplay.Tick.AreaPlayerNow().Position);
        Assert.Equal(partner.Player.Body.Origin, Assert.Single(gameplay.Tick.PartnerAreaPlayers()).Position);
        Assert.DoesNotContain(dedicated.Capture(1).Humans, h => h.Id == Igi1ReplicatedWorld.HostEntity);
        partner.IsDead = true;
        Assert.False(gameplay.Tick.SoldierEnemyNow().Alive);
        dedicated.RemovePlayer(0);
        Assert.Empty(gameplay.Harm.Players);

        game.StartMission(1);
        Assert.True(gameplay.World.HasOwnPlayer);
        var listen = Assert.IsType<Igi1ReplicatedWorld>(gameplay.CreateReplicatedWorld(includesHost: true));
        SkipIntro(game, gameplay);
        game.Step();
        Assert.Same(gameplay.Harm.Own, Assert.Single(gameplay.Harm.Players));
        Assert.True(gameplay.Tick.SoldierEnemyNow().Alive);
        Assert.Equal(gameplay.World.Player!.Body.Origin, gameplay.Tick.AreaPlayerNow().Position);
        Assert.Contains(listen.Capture(1).Humans, h => h.Id == Igi1ReplicatedWorld.HostEntity);
        Assert.Equal(0, game.Loop.Clock.FrameCount);
    }

    private static void SkipIntro(SimulationSession game, Igi1Gameplay gameplay)
    {
        for (int tick = 0; tick < 30 && gameplay.World.Cutscenes?.IsPlaying == true; tick++)
        {
            game.Step();
        }

        Assert.False(gameplay.World.Cutscenes?.IsPlaying == true);
    }
}
