using OpenIGI.Core.Numerics;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.Player;
using OpenIGI.Game.Replays;
using OpenIGI.Game.World;
using OpenIGI.Host.Replays;
using OpenIGI.Simulation.Composition;
using OpenIGI.TestSupport;
using OpenIGI.TestSupport.Scenarios;
using Xunit;

namespace OpenIGI.Simulation.Tests;

/// <summary>Exercises the public checker with a full mission driven only by keyboard and mouse input.</summary>
[Collection(WorldStateSettings.Name)]
public sealed class InputVerificationTests
{
    [RequiresTitleDataFact("igi1")]
    public void The_depot_run_finishes_and_verifies_without_any_console_commands()
    {
        string root = GameDataSource.Igi1.RequireRoot();
        ReplayFile run = InputRecording.Record(SimulationCatalog.Igi1, root, 1, 30 * 150, game =>
        {
            DepotRoute route = new(Assert.IsType<MissionWorld>(game.World));
            return (_, cutscene) => route.Next(cutscene);
        });

        ReplayVerdict verdict = InputRecording.Verify(SimulationCatalog.Igi1, root, run);
        Assert.Equal(checked((int)run.Result.Score!.Value.Ticks), Assert.Single(verdict.Splits));
    }

    // Metres relative to the spawn. The driver reads the body and interaction prompt, and can only emit input.
    private sealed class DepotRoute(MissionWorld world)
    {
        private enum Use { None, Ladder, Tap, Hold, Gate }

        private readonly record struct Target(double X, double Y, Use Action = Use.None, double Radius = .7);

        private static readonly Target[] Path =
        [
            // Climb onto the roof and take the wire down to the yard.
            new(-31.5, -4), new(-31.4, -9.3, Radius: .4), new(-28.7, -9.25, Use.Ladder),
            new(-28, -18), new(-26, -22, Use.Tap), new(-31, -40, Use.Hold),
            // Follow the track around the warehouses and climb the fence.
            new(-27, -50), new(-27, -85), new(-37, -88), new(-37, -103), new(-30, -104),
            new(-30, -118), new(-33, -133), new(-17, -134), new(-17, -117.8), new(-7, -117.8),
            new(8, -115), new(15.5, -108), new(22, -101, Use.Tap), new(32, -91), new(32, -76),
            // Use the gate switch and walk to the truck.
            new(62, -71.1), new(65.4, -71.1, Use.Gate, .3), new(64, -75), new(75, -75),
            new(87, -65), new(92.4, -61.1),
        ];

        private readonly Vector3d _start = world.Player!.Body.Position;
        private int _movingTicks;
        private PlayerAction _previous;

        public int Waypoint { get; private set; }

        public TitlePlayerInput Next(bool cutscene)
        {
            PlayerAction held = default;
            float mouse = 0;
            if (!cutscene && Waypoint < Path.Length)
            {
                var player = world.Player!;
                Target target = Path[Waypoint];
                Vector3d at = (player.Body.Position - _start) * (1 / WorldScene.UnitsPerMetre);
                double dx = target.X - at.X;
                double dy = target.Y - at.Y;
                if (dx * dx + dy * dy <= target.Radius * target.Radius)
                {
                    Waypoint++;
                }
                else
                {
                    double turn = Math.IEEERemainder(Math.Atan2(dx, dy) - player.Body.Yaw, Math.Tau);
                    mouse = (float)Math.Round(Math.Clamp(turn / MouseLookSettings.Default.RadiansPerCount, -250, 250));
                    if (Math.Abs(turn) < .58)
                    {
                        held = PlayerAction.MoveUp;
                    }

                    bool use = target.Action switch
                    {
                        Use.Ladder => player.ShowLadderAction,
                        Use.Tap => _movingTicks % 8 < 3,
                        Use.Hold => true,
                        Use.Gate => player.InteractionPrompt(0) is { Id: 506 },
                        _ => false,
                    };
                    if (use)
                    {
                        held |= PlayerAction.Activate;
                    }
                    _movingTicks++;
                }
            }

            TitlePlayerInput input = new(mouse, 0, held, held & ~_previous, MouseLookSettings.DefaultSensitivity,
                InvertMouse: false, BreakCutscene: cutscene, UnfilteredMouse: true);
            _previous = held;
            return input;
        }
    }
}
