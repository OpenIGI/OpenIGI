using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.Igi2.Player;
using OpenIGI.Game.Player;
using OpenIGI.Game.Replays;
using OpenIGI.Game.World;
using OpenIGI.Presentation.Igi1;
using OpenIGI.Presentation.Igi2.ViewModel;
using OpenIGI.Rendering;
using OpenIGI.Rendering.Headless;
using OpenIGI.Simulation.Composition;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Desktop.Tests;

/// <summary>Compares a session without presentation to the same commands with repeated, rejected and reattached draws.</summary>
[Collection(AiScenarioSupport.CollectionName)]
public sealed class PresentationRecoveryTests
{
    private static readonly Matrix4f Projection = Matrix4f.CreatePerspective(MathF.PI / 3, 16f / 9f, .05f, 4000f);
    private static readonly int[] Reads = [0, 1, 3, 1, 0, 3];

    [RequiresTitleDataFact("igi1")]
    public void Soldier_upload_retry_and_reattachment_do_not_change_mission_one()
    {
        ulong[] reference = Reference(SimulationCatalog.Igi1, GameDataSource.Igi1, 1);
        using SimulationSession game = Open(SimulationCatalog.Igi1, GameDataSource.Igi1, 1);
        var gameplay = Assert.IsType<Igi1Gameplay>(game.Gameplay);
        var simulation = Assert.IsType<SoldierSimulation>(gameplay.World.Soldiers);
        var guard = simulation.SoldierViews.First(view => !view.IsDead);
        var brain = simulation.BrainOf(guard);
        Assert.NotNull(brain);
        int count = simulation.LoadedGroups.Sum(group => group.Roster.Agents.Count);
        Assert.True(count > 0);

        for (int pass = 0; pass < 2; pass++)
        {
            using RecordingGraphicsDevice device = new();
            bool fail = pass == 0;
            device.UploadingAnimatedMesh += _ =>
            {
                if (fail)
                {
                    throw new GraphicsDeviceException("Soldier transfer rejected.");
                }
            };
            using (SoldierRenderer renderer = new(device, game.Resources, simulation: simulation))
            {
                Assert.Equal(fail ? 0 : count, renderer.Present(game.Mission!, simulation.LoadedGroups));
                Assert.Equal(reference[pass * 3], Digest(game));
                fail = false;
                for (int tick = pass * 3; tick < (pass + 1) * 3; tick++)
                {
                    game.Step(Command(tick));
                    Assert.Equal(reference[tick + 1], Digest(game));
                    for (int read = 0; read < Reads[tick]; read++)
                    {
                        renderer.BeginFrame(.25f * read, smooth: true);
                        renderer.Draw(Camera(guard.Position), Projection);
                        Assert.Equal(count, renderer.Count);
                        Assert.Equal(reference[tick + 1], Digest(game));
                    }
                }

                Assert.NotEmpty(device.MeshDraws);
            }

            Assert.Empty(device.PreviousPoseStreams);
            Assert.Same(simulation, gameplay.World.Soldiers);
            Assert.Same(brain, simulation.BrainOf(guard));
            Assert.Equal(reference[(pass + 1) * 3], Digest(game));
        }
    }

    [RequiresTitleDataFact("igi2")]
    public void Weapon_and_body_upload_retry_and_reattachment_do_not_change_mission_eleven()
    {
        ulong[] reference = Reference(SimulationCatalog.Igi2, GameDataSource.Igi2, 11);
        using SimulationSession game = Open(SimulationCatalog.Igi2, GameDataSource.Igi2, 11);
        Igi2TitlePlayer player = Assert.IsType<Igi2TitlePlayer>(game.Player);
        for (int pass = 0; pass < 2; pass++)
        {
            using RecordingGraphicsDevice device = new();
            bool fail = pass == 0;
            int rejected = 0;
            int rejectedUpdates = 0;
            HashSet<MeshHandle> pendingUpdates = [];
            device.UploadingAnimatedMesh += mesh =>
            {
                if (fail)
                {
                    rejected++;
                    if (mesh.IsValid)
                    {
                        rejectedUpdates++;
                        pendingUpdates.Add(mesh);
                    }

                    throw new GraphicsDeviceException("Skin transfer rejected.");
                }

                pendingUpdates.Remove(mesh);
            };
            using (Igi2ViewModelRenderer renderer = new(device, game.Resources))
            {
                Assert.True(renderer.Load(game.Mission!));
                Draw(renderer, player);
                Assert.Equal(reference[pass * 3], Digest(game));
                if (fail)
                {
                    Assert.True(rejected >= 2);
                    Assert.Empty(device.PreviousPoseStreams);
                    fail = false;
                    Draw(renderer, player);
                }

                Assert.True(device.PreviousPoseStreams.Count >= 2);
                for (int tick = pass * 3; tick < (pass + 1) * 3; tick++)
                {
                    game.Step(Command(tick));
                    Assert.Equal(reference[tick + 1], Digest(game));
                    for (int read = 0; read < Reads[tick]; read++)
                    {
                        fail = tick == 2 && read == 0;
                        Draw(renderer, player);
                        Assert.Equal(reference[tick + 1], Digest(game));
                    }
                }

                Assert.NotEmpty(device.MeshDraws);
            }

            Assert.Equal(pass == 0, rejectedUpdates > 0);
            Assert.Empty(pendingUpdates);
            Assert.Empty(device.PreviousPoseStreams);
            Assert.Equal(reference[(pass + 1) * 3], Digest(game));
        }
    }

    private static void Draw(Igi2ViewModelRenderer renderer, Igi2TitlePlayer player)
    {
        var first = Assert.IsType<TitleFirstPersonView>(player.FirstPerson);
        renderer.Draw(first, new Camera3D(WorldScene.ToMetres(player.EyePosition), player.ViewOrientation), Projection);
        TitleWorldModel body = player.WorldModels.First(model => model.Pose is not null && model.Instance is not null);
        renderer.DrawWorld([body], Camera(body.Position), Projection, blend: .5f);
    }

    private static Camera3D Camera(Vector3d target) =>
        new(WorldScene.ToMetres(target) + new Vector3d(0, -8, 1), Camera3D.LookRotation(0, 0));

    private static ulong Digest(SimulationSession game) =>
        PlaythroughDigest.Of(game.Ticks, game.Loop.Variables, game.Gameplay, game.Player);

    private static ulong[] Reference(SimulationPackage title, GameDataSource source, int mission)
    {
        using SimulationSession game = Open(title, source, mission);
        List<ulong> result = [Digest(game)];
        for (int tick = 0; tick < Reads.Length; tick++)
        {
            game.Step(Command(tick));
            result.Add(Digest(game));
        }

        return [.. result];
    }

    private static SimulationSession Open(SimulationPackage title, GameDataSource source, int mission)
    {
        SimulationSession session = new(title, source.RequireRoot());
        try
        {
            session.StartMission(mission);
            for (int tick = 0; tick < 90; tick++)
            {
                session.Step(Command(-1));
            }

            return session;
        }
        catch
        {
            session.Dispose();
            throw;
        }
    }

    private static TitlePlayerInput Command(int tick) => new(
        tick >= 0 ? 2 : 0, 0, tick >= 0 ? PlayerAction.MoveUp : default, tick == 0 ? PlayerAction.MoveUp : default,
        .4f, false, BreakCutscene: true);
}
