using System.Globalization;
using System.Text;
using OpenIGI.Composition;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Numerics;
using OpenIGI.Core.Threading;
using OpenIGI.Core.Titles;
using OpenIGI.Engine.Configuration;
using OpenIGI.Engine.Tasks;
using OpenIGI.Engine.Titles;
using OpenIGI.Engine.Vfs;
using OpenIGI.Game.Config;
using OpenIGI.Game.Events;
using OpenIGI.Game.Igi2.Interaction;
using OpenIGI.Game.Igi2.Player;
using OpenIGI.Game.Igi2.World;
using OpenIGI.Game.Player;
using OpenIGI.Host;
using OpenIGI.Host.Configuration;
using OpenIGI.Host.Infrastructure;
using OpenIGI.Input;
using OpenIGI.Platform.Headless;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Parity.Tests;

/// <summary>
/// I.G.I. 2's last mission played through in the real game: each objective's code pad or switch reached by putting the player in
/// front of it and worked with the activate key, in the order the level's script chains them, until the host reports the mission
/// completed.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class Igi2LastMissionPlayTests
{
    private const int LastMission = 36;

    /// <summary>The steps, each a pad or a switch, in the order the script lets them be done.</summary>
    private static readonly (int Id, string What)[] Steps =
    [
        (2615, "fuel valve 1"),
        (2616, "fuel valve 2"),
        (1402, "2A attach the transmitter"),
        (1401, "2B move the gantry, top"),
        (1400, "2C move the gantry, middle"),
        (1403, "2D move the gantry, bottom"),
        (3924, "3A open the bunker doors (outer pad)"),
        (4062, "3B seal the bunker (inner pad)"),
        (3740, "the inner pad's door switch, where the doors were still opening as it was worked and stayed open"),
        (1407, "3C the shutter switch"),
        (2541, "3D the launch computer"),
        (3444, "3E first ignition button"),
        (3593, "3E second ignition button"),
    ];

    [RequiresTitleDataFact("igi2")]
    public void The_last_mission_is_played_to_its_end()
    {
        Core.Configuration.CVarRegistry.Default.ResetAll();
        PlayerCheatCVars.CheatsEnabled.Override(true);
        PlayerCheatCVars.InfiniteHealth.Override(true);
        PlayerCheatCVars.Unseen.Override(true);
        StringBuilder log = new();
        string logFile = Path.Combine(Path.GetTempPath(), "openigi-igi2-m36-play.txt");
        try
        {
            using RecordingGraphicsDevice device = new() { IsRecording = false };
            GameHost host = Make(device, "-mission", LastMission.ToString(CultureInfo.InvariantCulture), "-skipcutscene", "-lockstep", "-frames", "100000000");
            bool? outcome = null;
            host.Start();
            host.EventsForTesting!.Subscribe((in MissionEnded ended) => outcome ??= ended.Completed);
            InputState input = new();
            host.ScriptedViewInput = input;

            Igi2TitlePlayer? player = null;
            for (int i = 0; i < 20_000 && player?.Level is null; i++)
            {
                Assert.True(host.Step(), "The host stopped before the player came up.");
                player = host.TitlePlayerForTesting as Igi2TitlePlayer;
            }

            Assert.NotNull(player?.Level);
            Igi2TitlePlayer p = player!;
            Dictionary<int, GameTask> byId = [];
            foreach (GameTask task in Walk(p.Level!.Root))
            {
                if (task.Id >= 0)
                {
                    byId.TryAdd(task.Id, task);
                }
            }

            int tick = 0;
            bool Step(int ticks)
            {
                for (int i = 0; i < ticks; i++, tick++)
                {
                    if (outcome is not null || !host.Step())
                    {
                        return false;
                    }
                }

                return true;
            }

            void Note(string line)
            {
                log.AppendLine(CultureInfo.InvariantCulture, $"{tick,6} {line}");
                File.WriteAllText(logFile, log.ToString());
            }

            string Doors()
            {
                StringBuilder s = new();
                foreach (int door in (int[])[2708, 2709, 1708])
                {
                    Igi2DoorTask d = (Igi2DoorTask)byId[door];
                    s.Append(CultureInfo.InvariantCulture, $"Door_{door} open={d.IsOpen} closed={d.IsClosed} slider={d.Slider:0.###} openCmd={d.IsOpenDoor}; ");
                }

                Igi2SwitchTask inner = (Igi2SwitchTask)byId[3740];
                s.Append(CultureInfo.InvariantCulture, $"Switch_3740 active={inner.IsActive}");
                return s.ToString();
            }

            // Let the opening settle: the intro is skipped, the player stands.
            Step(150);
            Note($"player up at {p.Human.Position}, flow tick {p.Level.LevelFlow?.Tick}");

            foreach ((int id, string what) in Steps)
            {
                IIgi2Activatable target = (IIgi2Activatable)byId[id];
                Note($"-- {what} ({byId[id].Name})");

                // Wait for the script to let it be done.
                int waited = 0;
                while (!IsActive(target) && waited < 900 && Step(1))
                {
                    waited++;
                    if (waited % 150 == 0)
                    {
                        Note($"   waiting: {Doors()}");
                    }
                }

                Note($"   active={IsActive(target)} after {waited} ticks; {Doors()}");

                // The inner pad's switch only answers once the pad is done and a door stands open: a door takes its Close
                // expression only while fully open (Door_RunHandler), so a pad worked while the doors were still opening left
                // them open. Doors that shut as told need nothing more.
                if (id == 3740)
                {
                    Step(250);
                    if (!IsActive(target))
                    {
                        Note($"   not needed: {Doors()}");
                        continue;
                    }
                }

                bool done = false;
                foreach (double reach in (double[])[1400.0, 2200.0, 900.0, 3000.0])
                {
                    (Vector3d vertex, Vector3d ahead) = Front(target);
                    Vector3d at = new(vertex.X + (ahead.X * reach), vertex.Y + (ahead.Y * reach), vertex.Z + 4000.0);
                    float gamma = MathF.Atan2((float)ahead.X, (float)-ahead.Y);
                    bool placed = p.TryPlace(at, -gamma);
                    input.Keyboard.SetKey(DefaultControls.Use, down: false);
                    Step(20);
                    Note($"   reach {reach}: placed={placed} feet={p.Human.Position} found={(p.Human.EvaluateTarget is { } f ? f.GetType().Name + (ReferenceEquals(f, target) ? " (it)" : " (other)") : "nothing")}");
                    if (!ReferenceEquals(p.Human.EvaluateTarget, target))
                    {
                        continue;
                    }

                    for (int hold = 0; hold < 600 && !(done = IsDone(target)); hold++)
                    {
                        input.Keyboard.SetKey(DefaultControls.Use, down: true);
                        if (!Step(1))
                        {
                            break;
                        }
                    }

                    input.Keyboard.SetKey(DefaultControls.Use, down: false);
                    Step(10);
                    done |= IsDone(target);
                    Note($"   worked: done={done}");
                    if (done)
                    {
                        break;
                    }
                }

                Assert.True(done, $"Could not do '{what}'.\n{log}");
            }

            Note("-- all done; waiting for the outro and the mission's end");
            int left = 30 * 60 * 15;
            while (outcome is null && left-- > 0 && Step(1))
            {
                if (tick % 900 == 0)
                {
                    Note($"   waiting: flow complete={p.Level?.LevelFlow?.IsComplete} failed={p.Level?.LevelFlow?.IsFailed}");
                }
            }

            Note($"outcome: {(outcome is null ? "never ended" : outcome.Value ? "COMPLETED" : "FAILED")}");
            host.Stop();
            Assert.True(outcome == true, log.ToString());
        }
        finally
        {
            File.WriteAllText(logFile, log.ToString());
            PlayerCheatCVars.Unseen.ClearOverride();
            PlayerCheatCVars.InfiniteHealth.ClearOverride();
            PlayerCheatCVars.CheatsEnabled.ClearOverride();
        }
    }

    private static bool IsActive(IIgi2Activatable target) => target switch
    {
        Igi2GenericTbaTask pad => pad.IsActive && OpenIGI.Game.World.ConditionalContainerGate.IsTaskActive(pad),
        Igi2SwitchTask button => button.IsActive && OpenIGI.Game.World.ConditionalContainerGate.IsTaskActive(button),
        _ => true,
    };

    private static bool IsDone(IIgi2Activatable target) => target switch
    {
        Igi2GenericTbaTask pad => pad.IsFinished,
        Igi2SwitchTask button => button.IsPressed || button.IsOn,
        _ => false,
    };

    // The spot a target is found from and the way out in front of it, along its frame's Y.
    private static (Vector3d Vertex, Vector3d Ahead) Front(IIgi2Activatable target)
    {
        switch (target)
        {
            case Igi2GenericTbaTask pad:
            {
                IReadOnlyList<float> f = pad.CurrentOrientation;
                return (pad.MagicVertex, new Vector3d(f[1], f[4], f[7]));
            }

            case Igi2SwitchTask button:
            {
                float[] f = OpenIGI.Game.EngineEuler.Rotation(button.Orientation.X, button.Orientation.Y, button.Orientation.Z);
                Vector3d vertex = button.Position;
                return (vertex, new Vector3d(f[1], f[4], f[7]));
            }

            default:
                return (target.Centre, new Vector3d(0, 1, 0));
        }
    }

    private static IEnumerable<GameTask> Walk(GameTask task)
    {
        yield return task;
        foreach (GameTask child in task.Children)
        {
            foreach (GameTask inner in Walk(child))
            {
                yield return inner;
            }
        }
    }

    private static GameHost Make(RecordingGraphicsDevice device, params string[] args)
    {
        string root = GameDataSource.Igi2.RequireRoot();
        IGameTitleRuntime runtime = TitleCatalog.For(GameTitle.Igi2);
        VirtualFileSystem files = new(NullLogger.Instance);
        files.RegisterDevice(new LocalFileDevice(root));
        FileSystemConfig.LoadOrDefault(Path.Combine(root, FileSystemConfig.DefaultFileName), runtime.Layout).ApplyTo(files);
        return new GameHost(new HeadlessPlatformHost(), new HeadlessGameWindow(), device, Audio.NullAudioDeviceFactory.Instance,
            InlineWorkScheduler.Instance, AlwaysReadyLoadGate.Instance, TitleCatalog.Catalog, runtime.Title, files,
            HostOptions.Parse([.. args, "-nosave"]), root, NullLogger.Instance);
    }
}
