using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;
using OpenIGI.Host;
using OpenIGI.Platform.Headless;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Desktop.Tests.Completion;

[Collection(AiScenarioSupport.CollectionName)]
public sealed class MissionTwelveGondolaTests : IDisposable
{
    private readonly AiScenarioSupport _support = new();

    public void Dispose() => _support.Dispose();

    [RequiresGameDataFact]
    public void RiderStandsOnGondolaFloor()
    {
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        using GameHost host = _support.Host(device, new HeadlessGameWindow(), "-mission", "12", "-lockstep", "-frames", "2000");
        host.Start();
        try
        {
            const double metre = WorldScene.UnitsPerMetre;
            int samples = 0;
            for (int i = 0; i < 1000 && samples < 4; i++)
            {
                Assert.True(host.Step());
                var soldiers = host.Soldiers();
                if (soldiers is null || soldiers.Simulation.TickCount is not (2 or 180 or 250 or 360))
                {
                    continue;
                }

                var mission = host.Mission();
                var scene = mission.Cutscenes!;
                var car = Assert.Single(mission.Elevators!.Elevators, e => e.Task.Id == 1667);
                var rider = Assert.Single(soldiers.GroupsForTesting.SelectMany(group => group.Soldiers),
                    member => member.Agent.IsCutsceneActor
                        && scene.TryGetAttachmentParent(member.Agent.View.Soldier, out var parent)
                        && parent == car.Task);

                // Cast from the rendered pelvis to the real deck, independently of the AI graph.
                Vector3d origin = soldiers.TickPlacementOfForTesting(rider).Where * metre;
                WorldTraceRequest down = new(origin, origin - new Vector3d(0, 0, 2 * metre), WorldTraceMask.DynamicObjects);
                Assert.True(mission.Solids!.TryTrace(down, out WorldTraceHit floor));
                Assert.Same(car.Task, floor.Owner);
                double feet = origin.Z - rider.Agent.View.RootSample.Z;
                Assert.InRange(Math.Abs(feet - floor.Position.Z) / metre, 0, 0.05);
                samples++;
            }

            Assert.Equal(4, samples);
        }
        finally
        {
            host.Stop();
        }
    }

    [RequiresGameDataTheory]
    [InlineData(0)] // Let the entire intro play.
    [InlineData(1)]
    [InlineData(1400)] // The moving car has reached the player's position.
    public void PlayerStartsInTheParkedCabAfterIntro(int skipAt)
    {
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        using GameHost host = _support.Host(device, new HeadlessGameWindow(), "-mission", "12", "-lockstep", "-frames", "2200");
        host.Start();
        try
        {
            Vector3d? spawn = null;
            int? breakFrame = null;
            int gameplayTicks = 0;
            for (int i = 0; i < 2100 && gameplayTicks < 30; i++)
            {
                Assert.True(host.Step());
                var mission = host.Mission();
                if (mission.Player is not { } player || mission.Cutscenes is not { } scenes)
                {
                    continue;
                }

                if (scenes.ActiveScene is { Id: 1700 } intro)
                {
                    spawn ??= player.Body.Position;
                    if (skipAt > 0 && breakFrame is null && intro.Ticks >= skipAt)
                    {
                        scenes.RequestBreak();
                        breakFrame = i;
                    }

                    if (breakFrame is { } requested)
                    {
                        Assert.True(i - requested < 10, "The intro did not end after the skip request.");
                    }
                }
                else if (spawn.HasValue && !scenes.IsPlaying && mission.PlayerTicked)
                {
                    gameplayTicks++;
                }

                if (spawn is { } start)
                {
                    double drift = (player.Body.Position - start).Length / WorldScene.UnitsPerMetre;
                    Assert.True(drift < 0.05, $"Frame {i}: waiting player moved {drift:F3} m from the parked cab.");
                }
            }

            Assert.Equal(skipAt > 0, breakFrame.HasValue);
            Assert.Equal(30, gameplayTicks);
        }
        finally
        {
            host.Stop();
        }
    }
}
