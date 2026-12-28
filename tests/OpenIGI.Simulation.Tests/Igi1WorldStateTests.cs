using OpenIGI.Core.Numerics;
using OpenIGI.Core.Simulation;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Igi1.Multiplayer;
using OpenIGI.Game.Igi1.Saves;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.Multiplayer;
using OpenIGI.Game.Saves;
using OpenIGI.Game.World;
using OpenIGI.Simulation.Composition;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Simulation.Tests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class WorldStateSettings
{
    public const string Name = "mission world state";
}

[Collection(WorldStateSettings.Name)]
public sealed class Igi1WorldStateTests
{
    [RequiresTitleDataFact("igi1")]
    public void Repeated_restarts_leave_the_real_tank_dormant_after_triggering_its_area()
    {
        using SimulationSession game = new(SimulationCatalog.Igi1, GameDataSource.Igi1.RequireRoot());
        for (int run = 0; run < 3; run++)
        {
            game.StartMission(7);
            MissionWorld world = Assert.IsType<MissionWorld>(game.World);
            LevelTask level = Assert.IsType<LevelTask>(world.LevelRoot);
            Assert.False(Assert.IsType<ConditionalContainerTask>(level.Tree.FromId(700)).IsRun);
            Assert.True(Assert.IsType<ConditionalContainerTask>(level.Tree.FromId(701)).IsRun);

            GameTask area = Assert.IsAssignableFrom<GameTask>(level.Tree.FromId(175));
            Assert.True(area.TryGetScriptValue("Position", out object? centre));
            world.Player!.StandAt(Assert.IsType<Vector3d>(centre), 0f);
            game.Step();
            Assert.True(game.Loop.Variables.TryRead("AreaActivate_175.nActive", out var count));
            Assert.Equal(1, count.ToInt32());
            game.Step();
            Assert.True(Assert.IsType<ConditionalContainerTask>(level.Tree.FromId(700)).IsRun);

            SaveContext context = Igi1SaveFormat.Context(world);
            string save = SaveScript.Create(level, context.Info(7, 0), context)!;
            List<string> failures = [];
            Assert.True(SaveScript.Load(save, level, context, failures).IsValid);
            Assert.Empty(failures);
            Assert.True(Assert.IsType<ConditionalContainerTask>(level.Tree.FromId(700)).IsRun);
        }

        Assert.Equal(0, game.Loop.Clock.FrameCount);
    }

    [RequiresTitleDataFact("igi1")]
    public void Broken_fittings_round_trip_on_a_server_and_a_legacy_save_restores_intact_glass()
    {
        using SimulationSession game = new(SimulationCatalog.Igi1, GameDataSource.Igi1.RequireRoot());
        game.StartMission(1);
        MissionWorld world = Assert.IsType<MissionWorld>(game.World);
        WorldPlacement lamp = FindLamp(game, world);
        SaveContext context = Igi1SaveFormat.Context(world);
        string intact = SaveScript.Create(world.LevelRoot!, context.Info(1, 0), context)!;
        Assert.DoesNotContain("Igi1LampGlass(", intact, StringComparison.Ordinal);

        StateCheckpoint? checkpoint = StateCheckpoint.IsSupported ? StateCheckpoint.Capture([world], SimulationBoundary.Level) : null;
        BreakGlass(world, lamp);
        string broken = SaveScript.Create(world.LevelRoot!, context.Info(1, 0), context)!;
        Assert.Contains("Igi1LampGlass(", broken, StringComparison.Ordinal);
        if (checkpoint is not null)
        {
            checkpoint.Restore();
            Assert.False(world.Solids!.IsOutOfWorld(lamp));
            BreakGlass(world, lamp);
        }

        foreach (string save in new[] { intact, broken, intact })
        {
            List<string> failures = [];
            Assert.True(SaveScript.Load(save, world.LevelRoot!, context, failures).IsValid);
            Assert.Empty(failures);
            Assert.Equal(save == broken, world.Solids!.IsOutOfWorld(lamp));
            Assert.Equal(save == broken, world.Placements.IsLightGone(lamp));
        }

        Assert.Equal(0, game.Loop.Clock.FrameCount);
    }

    [RequiresTitleDataFact("igi1")]
    public void Rewinding_a_remote_shot_restores_the_guard_and_the_line_of_fire_together()
    {
        using SimulationSession game = new(SimulationCatalog.Igi1, GameDataSource.Igi1.RequireRoot());
        game.StartMission(1);
        Igi1Gameplay gameplay = Assert.IsType<Igi1Gameplay>(game.Gameplay);
        MissionWorld world = gameplay.World;
        WorldPlacement lamp = FindLamp(game, world);
        var server = Assert.IsType<Igi1ReplicatedWorld>(gameplay.CreateReplicatedWorld(includesHost: false));
        SnapshotInterpolator history = new();
        server.LagCompensation = new LagCompensation(history, 30);
        Assert.NotNull(server.AddPlayer(0, "shooter"));
        Igi1NetworkPlayer shooter = Assert.IsType<Igi1NetworkPlayer>(server.PlayerOf(0));
        var guards = world.Soldiers!;
        var guard = guards.SoldierViews.First(static soldier => !soldier.IsDead);
        Vector3d then = guard.Position;
        Vector3d now = then + (Vector3d.UnitX * WorldScene.UnitsPerMetre);
        Matrix3f facing = guard.Orientation;
        history.Add(server.Capture(10));
        byte[] intact = Assert.IsType<byte[]>(server.CaptureLevel());
        guard.PlaceAt(now, facing);
        BreakGlass(world, lamp);
        history.Add(server.Capture(11));
        byte[] broken = Assert.IsType<byte[]>(server.CaptureLevel());
        Assert.NotEqual(intact, broken);

        shooter.BeforeCommand!(shooter, 11, 10, 0.5f);
        try
        {
            Assert.True(guards.Rewound);
            Assert.True((guard.Position - ((then + now) * 0.5)).Length < 2);
            Assert.False(world.Solids!.IsOutOfWorld(lamp));
        }
        finally
        {
            shooter.AfterCommand!();
        }

        Assert.False(guards.Rewound);
        Assert.Equal(now, guard.Position);
        Assert.Equal(facing, guard.Orientation);
        Assert.True(world.Solids!.IsOutOfWorld(lamp));

        game.StartMission(1);
        lamp = FindLamp(game, world);
        var client = gameplay.CreateClientWorld();
        client.ApplyLevel(broken);
        Assert.True(world.Solids!.IsOutOfWorld(lamp));
        client.ApplyLevel(intact);
        Assert.False(world.Solids.IsOutOfWorld(lamp));
        Assert.Equal(0, game.Loop.Clock.FrameCount);
    }

    private static WorldPlacement FindLamp(SimulationSession game, MissionWorld world)
    {
        Assert.NotNull(world.LampDamage);
        return game.Prepared!.Result.Scene.Placements.First(p =>
            p.Instance.Name == "207_01_1" && !world.Solids!.IsOutOfWorld(p));
    }

    private static void BreakGlass(MissionWorld world, WorldPlacement lamp)
    {
        Igi1GameplayCVars.LampDamage.Override(true);
        try
        {
            WorldRayHit contact = new(lamp.Position * WorldScene.UnitsPerMetre, -Vector3f.UnitZ, 0);
            for (int i = 0; i < 4 && !world.LampDamage!.IsFrameRemoved(lamp); i++)
            {
                Assert.True(world.LampDamage.TryShoot(lamp, contact, out _));
            }

            Assert.True(world.Solids!.IsOutOfWorld(lamp));
            Assert.True(world.Placements.IsLightGone(lamp));
        }
        finally
        {
            Igi1GameplayCVars.LampDamage.ClearOverride();
        }
    }
}
