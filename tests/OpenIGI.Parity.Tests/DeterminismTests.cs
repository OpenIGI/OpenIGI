using OpenIGI.Core.Configuration;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Titles;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Replays;
using OpenIGI.Presentation.Cameras;
using OpenIGI.Simulation.Composition;
using OpenIGI.Game.Player;
using OpenIGI.Host;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Parity.Tests;

/// <summary>Compares a drawing client, a client skipping its draws and the standalone server runtime.</summary>
/// <remarks>Input edges and aim samples come from the client that drew the frame. The standalone runtime must
/// reproduce its state at the end of every tick, including after views detach and reconnect.</remarks>
[Collection(ParityGroup.Name)]
public sealed class DeterminismTests
{
    // Fifteen seconds of play.
    private const int Ticks = 450;

    // What the player holds from each level tick on: walk, walk and fire, stand and fire, crouch, then walk off to one side.
    private static readonly (int From, PlayerAction Held)[] Script =
    [
        (0, default),
        (30, PlayerAction.MoveUp),
        (120, PlayerAction.MoveUp | PlayerAction.Fire),
        (180, PlayerAction.Fire),
        (240, PlayerAction.Crouch),
        (300, PlayerAction.MoveLeft | PlayerAction.MoveUp),
        (390, PlayerAction.Fire),
    ];

    [RequiresGameDataTheory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(14)]
    public void Igi1_mission_plays_the_same_drawn_or_only_simulated(int mission) =>
        Compare(GameDataSource.Igi1, GameTitle.Igi1, mission);

    [RequiresTitleDataTheory("igi2")]
    [InlineData(11)]
    [InlineData(21)]
    [InlineData(31)]
    public void Igi2_mission_plays_the_same_drawn_or_only_simulated(int mission) =>
        Compare(GameDataSource.Igi2, GameTitle.Igi2, mission);

    private static void Compare(GameDataSource data, GameTitle title, int mission)
    {
        List<TitlePlayerInput> commands = [];
        ulong[] drawn = Play(data, title, mission, simulationOnly: false, commands);
        IReadOnlyList<(string Name, string Value)> settings = Ruleset.Snapshot(CVarRegistry.Default);
        ulong[] simulated = Play(data, title, mission, simulationOnly: true);

        Assert.True(drawn.Length >= Ticks, $"The drawn run ran {drawn.Length} ticks of {Ticks}.");
        Assert.True(simulated.Length >= Ticks, $"The simulated run ran {simulated.Length} ticks of {Ticks}.");

        // A fingerprint that never moved would agree with anything: the level must be seen to change as it is played.
        int distinct = drawn.Take(Ticks).Distinct().Count();
        Assert.True(distinct > Ticks / 2, $"The level's fingerprint took only {distinct} values in {Ticks} ticks: it does not see the level move.");
        for (int tick = 0; tick < Ticks; tick++)
        {
            Assert.True(
                drawn[tick] == simulated[tick],
                $"{title.Id} m{mission}: the level drawn and the level only simulated part on tick {tick + 1}: "
                + $"{drawn[tick]:x16} drawn, {simulated[tick]:x16} simulated.");
        }

        Assert.True(SimulationCatalog.TryResolve(title.Id, out SimulationPackage? package));
        using ReplaySettingLease restore = new(NullLogger.Instance);
        restore.Apply(settings);
        using SimulationSession game = SimulationInstallation.Open(package, data.RequireRoot(), NullLogger.Instance,
            new SimulationSettings { Difficulty = AiDifficulty.Normal, PlayCutscenes = false });
        game.StartMission(mission);
        TitlePlayerFeatures player = new(Assert.IsAssignableFrom<ITitlePlayer>(game.Player));
        TitlePlayerPresentation? view = null;
        for (int tick = 0; tick < Ticks; tick++)
        {
            game.Step(commands[tick]);
            if (tick is 70 or 300)
            {
                view = new TitlePlayerPresentation();
                view.Reset(player);
            }
            if (tick == 210)
            {
                view = null;
            }
            ulong actual = PlaythroughDigest.Of(game.Ticks, game.Loop.Variables, game.Gameplay, game.Player);
            Assert.True(actual == drawn[tick],
                $"{title.Id} m{mission} tick {tick + 1} has {drawn[tick]:x16} drawn, {actual:x16} standalone.");

            if (view is not null)
            {
                view.CaptureTick(player);
                int reads = tick % 5;
                for (int i = 0; i < reads; i++)
                {
                    float blend = (float)i / reads;
                    _ = view.Camera(blend);
                    _ = view.FieldOfView(blend);
                    _ = view.FirstPerson(blend);
                }

                ulong afterView = PlaythroughDigest.Of(game.Ticks, game.Loop.Variables, game.Gameplay, game.Player);
                Assert.True(actual == afterView,
                    $"{title.Id} m{mission} tick {tick + 1} changed after {reads} view samples.");
            }
        }
    }

    // The level's fingerprint after each of its first ticks, the script's controls held as each tick comes.
    private static ulong[] Play(GameDataSource data, GameTitle title, int mission, bool simulationOnly, List<TitlePlayerInput>? commands = null)
    {
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        using GameHost host = ParityHost.Create(data, title, mission, device, frames: 400 * Ticks, simulationOnly, "-difficulty", "normal");
        List<ulong> digests = [];
        OpenIGI.Input.InputState input = new();
        host.ScriptedViewInput = input;
        host.TickDigested = (tick, digest) =>
        {
            commands?.Add(host.LastCommandForTesting);
            digests.Add(digest);
            host.TitleHeldForTesting = HeldAfter(tick);
            input.Keyboard.SetKey(OpenIGI.Input.KeyCode.D7, tick is >= 46 and < 49);
        };

        host.Start();
        while (digests.Count < Ticks && host.Step())
        {
        }

        host.Stop();
        if (commands is not null)
        {
            Assert.Contains(commands, command => (command.Raw & TitleRawKeys.Digit7) != 0);
        }

        return [.. digests];
    }

    private static PlayerAction HeldAfter(int tick)
    {
        PlayerAction held = default(PlayerAction);
        foreach ((int from, PlayerAction action) in Script)
        {
            if (tick >= from)
            {
                held = action;
            }
        }

        return held;
    }
}
