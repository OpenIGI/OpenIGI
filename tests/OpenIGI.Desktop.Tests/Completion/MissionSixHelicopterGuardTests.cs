using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.World;
using OpenIGI.Host;
using OpenIGI.Platform.Headless;
using OpenIGI.Presentation.Igi1;
using OpenIGI.Rendering.Headless;
using OpenIGI.Scripting.Runtime;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Desktop.Tests.Completion;

/// <summary>Mission 6's Uzi guard 435, who stands on helicopter 802's graph 25 (issue #84).</summary>
/// <remarks>
/// His graph is laid out in the helicopter's frame, so the original makes him its passenger (<c>0x462390</c>'s AI branch,
/// <c>Human_SetParent</c> <c>0x463310</c>) and he leaves with it when its take-off (<c>AnimTask_852</c>) runs. Left on the
/// pad, he stood in the air where its cabin had been, unseen, and kept shooting.
/// </remarks>
[Collection(AiScenarioSupport.CollectionName)]
public sealed class MissionSixHelicopterGuardTests : IDisposable
{
    private const int GuardId = 435;
    private const int HelicopterId = 802;
    private const double Metre = 4096.0;

    private readonly AiScenarioSupport _support = new();

    /// <inheritdoc/>
    public void Dispose() => _support.Dispose();

    [RequiresGameDataFact]
    public void The_helicopter_guard_rides_the_helicopter_away()
    {
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        using GameHost host = _support.Host(device, new HeadlessGameWindow(), "-mission", "6", "-skipcutscene", "-lockstep", "-frames", "100000000");
        host.Start();
        try
        {
            SoldierRenderer? soldiers = null;
            for (int i = 0; i < 20_000 && (soldiers is null || soldiers.Simulation.TickCount < 30); i++)
            {
                Assert.True(host.Step());
                soldiers = host.Soldiers();
            }

            Assert.NotNull(soldiers);
            Igi1HumanAi guard = Assert.Single(
                soldiers.Simulation.BrainPairsForTesting, pair => pair.Key.Soldier.Id == GuardId).Value;
            TaskTree tree = host.Mission().LevelRoot!.Tree;
            GameTask helicopter = tree.FromId(HelicopterId)!;
            CutsceneRuntime cutscenes = host.Mission().Cutscenes!;

            // On the pad he is the helicopter's passenger, where the level put him.
            Vector3d onThePad = guard.Position;
            Assert.True(cutscenes.TryGetDrawTransform(helicopter, out Vector3d parked, out _));
            Assert.True(cutscenes.TryGetAttachmentParent(tree.FromId(GuardId)!, out GameTask? parent));
            Assert.Same(helicopter, parent);

            // The take-off runs once started (its Run slot ends "|| this.isRun"); forty seconds of it, the rotors' run-up and
            // the climb away.
            Assert.True(host.Loop().Variables.TryWrite("AnimTask_852.isRun", QvmValue.FromInt32(1)));
            for (int tick = 0; tick < 30 * 40; tick++)
            {
                Assert.True(host.Step());
            }

            Assert.True(cutscenes.TryGetDrawTransform(helicopter, out Vector3d flying, out _));
            double flown = Vector3d.Distance(flying, parked);
            Assert.True(flown > 20.0, $"the helicopter flew only {flown:0.0} m");
            // He keeps his seat: as far from the helicopter as on the pad, not where it left him.
            double seat = Vector3d.Distance(onThePad / Metre, parked);
            double held = Vector3d.Distance(guard.Position / Metre, flying);
            Assert.True(Math.Abs(held - seat) < 0.5, $"the guard sat {seat:0.00} m from the helicopter's origin and is {held:0.00} m from it after {flown:0.0} m of flight");
            Assert.True(cutscenes.TryGetAttachedDrawTransform(tree.FromId(GuardId)!, out Vector3d carried, out _));
            Assert.True(Vector3d.Distance(carried * WorldScene.UnitsPerMetre, guard.Position) < 0.01 * Metre);
        }
        finally
        {
            host.Stop();
        }
    }
}
