using OpenIGI.Game.Config;
using OpenIGI.Core.Titles;
using OpenIGI.Game.Player;
using OpenIGI.Game.Replays;
using OpenIGI.Host.Replays;
using OpenIGI.Simulation.Composition;
using OpenIGI.Host;
using OpenIGI.Input;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using OpenIGI.TestSupport.Scenarios;
using Xunit;

namespace OpenIGI.Parity.Tests;

/// <summary>Checks IGI 2 input recordings against the client viewer, ghost race and standalone simulation.</summary>
[Collection(ParityGroup.Name)]
public sealed class ReplayTests : IDisposable
{
    private const int Ticks = 60 * 30;

    private readonly string _scratch = Path.Combine(Path.GetTempPath(), $"openigi-replays-{Guid.NewGuid():N}");

    public ReplayTests() => Directory.CreateDirectory(_scratch);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_scratch, recursive: true);
        }
        catch (IOException)
        {
            // Nothing to do: the failure is expected here and leaves nothing to undo.
        }
    }

    [RequiresTitleDataFact("igi2")]
    public void Ambush_earns_a_rank_from_keyboard_and_mouse_input_alone()
    {
        string root = GameDataSource.Igi2.RequireRoot();
        InputTape controls = AmbushControls();
        ReplayFile run = InputRecording.Record(SimulationCatalog.Igi2, root, 15, controls.Length,
            _ => (tick, _) => controls.InputAt(tick)!.Value);

        Assert.Equal(controls.Length, run.Tape.Length);
        Assert.Equal(15, run.Result.Score!.Value.MissionId);
        Assert.Equal(0, run.Result.Score.Value.GameLoads);
        Assert.True(run.Result.Score.Value.Shots > 0);
        Assert.Equal(Ruleset.Modern.Id, run.Header.Ruleset);
        ReplayVerdict verdict = InputRecording.Verify(SimulationCatalog.Igi2, root, run);
        Assert.InRange(verdict.Rank, 0, 2);
        Assert.Equal(2, verdict.Splits.Count);
        Assert.True(verdict.Splits[0] < verdict.Splits[1] && verdict.Splits[1] < verdict.EndTick);

        // Start the viewer on Hard to catch any use of startup settings instead of the run's Easy difficulty.
        string file = Write(run with { Ghost = verdict.Ghost }, "ambush-verified");
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        using GameHost host = ParityHost.Create(GameDataSource.Igi2, GameTitle.Igi2, 15, device, frames: 50000,
            simulationOnly: false, "-difficulty", "hard", "-playreplay", file);
        host.Start();
        while (!host.ReplayFinished && host.ReplayDivergedAt is null && host.Step())
        {
        }

        Assert.Null(host.ReplayDivergedAt);
        Assert.Equal(run.Tape.Digests.Count, host.ReplayFingerprintsMatched);
        Assert.True(host.ReplayFinished);
        Assert.Equal(verdict.EndTick, host.ReplayCompletedAt);
        Assert.Equal(verdict.Score, host.ReplayScore);
        Assert.Equal(verdict.Rank, host.ReplayRank);
        Assert.Equal(verdict.Ghost!.Splits(), host.ReplayGhost!.Splits());
        host.Stop();
    }

    // Fixed inputs from Ambush. The test has no targeting, pathfinding or interaction callbacks.
    // Reconstruct each press edge from the held keys and reject any additional input channels.
    private static InputTape AmbushControls()
    {
        using Stream resource = typeof(ReplayTests).Assembly.GetManifestResourceStream(
            typeof(ReplayTests), "Recordings.Ambush.tape") ?? throw new InvalidDataException("Missing Ambush inputs.");
        using BinaryReader reader = new(resource);
        InputTape controls = InputTapeCodec.Read(reader);
        Assert.Equal(resource.Length, resource.Position);
        Assert.Empty(controls.Commands);
        Assert.Empty(controls.Digests);
        Assert.Empty(controls.Marks);
        const PlayerAction allowed = PlayerAction.MoveUp | PlayerAction.Jump | PlayerAction.Fire
            | PlayerAction.NextWeapon | PlayerAction.Activate;
        PlayerAction previous = 0;
        PlayerAction used = 0;
        for (int tick = 0; tick < controls.Length; tick++)
        {
            TitlePlayerInput input = Assert.IsType<TitlePlayerInput>(controls.InputAt(tick));
            Assert.Equal(MathF.Round(input.MouseX), input.MouseX);
            Assert.Equal(MathF.Round(input.MouseY), input.MouseY);
            Assert.InRange(input.MouseX, -250f, 250f);
            Assert.InRange(input.MouseY, -250f, 250f);
            Assert.Equal(new TitlePlayerInput(input.MouseX, input.MouseY, input.Held, input.Held & ~previous,
                MouseLookSettings.DefaultSensitivity, InvertMouse: false, BreakCutscene: controls.BreaksAt(tick),
                UnfilteredMouse: true), input);
            used |= input.Held;
            previous = input.Held;
        }

        Assert.Equal(allowed, used);
        return controls;
    }

    [RequiresTitleDataTheory("igi2")]
    [InlineData(21)]
    [InlineData(31)]
    public void Igi2_minute_at_the_controls_plays_the_same_from_its_replay(int mission)
    {
        ReplayFile recorded = ReplayFile.Read(Record(mission).ToBytes());
        int withInput = Enumerable.Range(0, recorded.Tape.Length).Count(tick => recorded.Tape.InputAt(tick) is not null);

        // Its ghost runs the whole run, and goes where the player went.
        GhostTrack ghost = Assert.IsType<GhostTrack>(recorded.Ghost);
        Assert.Equal(recorded.Tape.Length, ghost.Length);
        int moved = Enumerable.Range(1, ghost.Length - 1).Count(tick => ghost.At(tick)!.Value.Position != ghost.At(tick - 1)!.Value.Position);
        Assert.True(moved > ghost.Length / 4, $"The ghost moved on only {moved} of {ghost.Length} ticks.");
        Assert.True(withInput > recorded.Tape.Length / 2, $"Only {withInput} of {recorded.Tape.Length} ticks took the player's input.");

        (int? partedAt, int matched, bool finished) = Play(Write(recorded, $"igi2-m{mission}"), mission);
        Assert.True(partedAt is null, $"I.G.I. 2 mission {mission}'s replay parted at tick {partedAt} ({partedAt / 30.0:0.0} s), after {matched} of {recorded.Tape.Digests.Count} seconds agreed.");
        Assert.True(finished, "The replay never reached its end.");
        Assert.Equal(recorded.Tape.Digests.Count, matched);
    }

    [RequiresTitleDataFact("igi2")]
    public void Igi2_replay_with_one_turn_of_the_mouse_changed_parts_from_its_recording()
    {
        ReplayFile recorded = ReplayFile.Read(Record(21).ToBytes());
        int changed = Enumerable.Range(recorded.Tape.Length / 2, recorded.Tape.Length / 2).First(tick => recorded.Tape.InputAt(tick) is not null);
        Game.Player.TitlePlayerInput input = recorded.Tape.InputAt(changed)!.Value;
        recorded.Tape.SetInput(changed, input with { MouseX = input.MouseX + 40f });

        (int? partedAt, _, _) = Play(Write(recorded, "igi2-changed"), 21);
        Assert.NotNull(partedAt);
        Assert.True(partedAt >= changed, $"It parted at tick {partedAt}, before the changed input at {changed}.");
    }

    [RequiresTitleDataFact("igi2")]
    public void Igi2_race_against_a_run_changes_nothing_of_the_level_and_draws_its_ghost()
    {
        ReplayFile first = ReplayFile.Read(Record(21).ToBytes());
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        using GameHost host = ParityHost.Create(GameDataSource.Igi2, GameTitle.Igi2, 21, device, frames: 400 * Ticks, simulationOnly: false, "-race", Write(first, "igi2-raced"));
        InputState input = new();
        host.ScriptedViewInput = input;
        ReplayFile? raced = null;
        host.ReplayMade = replay => raced ??= replay;
        int ticks = -1;
        host.TickDigested = (tick, _) => ticks = tick;
        host.Start();
        for (int step = 0; step < 400 * Ticks && ticks < first.Tape.Length - 1 && host.Step(); step++)
        {
            Steer(input, ticks);
        }

        Assert.NotNull(host.RacingAgainst);

        // The same inputs, the same way: level with the ghost all along.
        Assert.Equal(0.0, host.RaceDeltaSecondsForTesting);
        host.Stop();

        ReplayFile second = Assert.IsType<ReplayFile>(raced);
        int compared = Math.Min(first.Tape.Digests.Count, second.Tape.Digests.Count);
        Assert.True(compared >= first.Tape.Digests.Count - 1, $"Only {compared} of {first.Tape.Digests.Count} seconds were raced.");
        Assert.Equal(first.Tape.Digests.Take(compared), second.Tape.Digests.Take(compared));
        Assert.True(device.GhostDrawCount > 0, "The ghost was never drawn.");
    }

    [RequiresTitleDataFact("igi2")]
    public void A_normal_client_offers_sequel_runs_and_rejects_other_titles()
    {
        ReplayFile tape = Record(21);
        Assert.True(GameTitle.RunsOffered(tape.Header.Title));
        Assert.Equal(GameTitle.Igi2.Id, GameTitle.RunsOfferedFor(tape.Header.Title));
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        using GameHost host = ParityHost.Create(GameDataSource.Igi2, GameTitle.Igi2, 21, device, frames: 500);
        host.Start();
        ReplayFile foreign = tape with { Header = tape.Header with { Title = GameTitle.Igi1.Id } };
        Assert.NotNull(host.PlayReplay(foreign));
        Assert.NotNull(host.Race(foreign));
        Assert.Null(host.PlayingReplay);
        Assert.Null(host.RacingAgainst);
        Assert.Null(host.PlayReplay(tape));
        host.Stop();
    }

    private static ReplayFile Record(int mission)
    {
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        using GameHost host = ParityHost.Create(GameDataSource.Igi2, GameTitle.Igi2, mission, device, frames: 400 * Ticks);
        InputState input = new();
        host.ScriptedViewInput = input;
        ReplayFile? made = null;
        host.ReplayMade = replay => made ??= replay;
        int ticks = -1;
        host.TickDigested = (tick, _) => ticks = tick;
        host.Start();
        for (int step = 0; step < 400 * Ticks && ticks < Ticks && host.Step(); step++)
        {
            Steer(input, ticks);
        }

        host.Stop();
        return made ?? throw new Xunit.Sdk.XunitException($"A minute of I.G.I. 2 mission {mission} was played and no replay was made of it.");
    }

    // The controls as a player holds them: on, looking about, firing in bursts, ducking. Nothing before the level's first tick:
    // how many frames its warm-up takes is no part of the run, and a second level loaded in a process warms up faster.
    private static void Steer(InputState input, int tick)
    {
        input.BeginFrame();
        if (tick < 0)
        {
            return;
        }

        int phase = tick % 300;
        input.Keyboard.SetKey(DefaultControls.KeyFor("MoveUp"), phase < 200);
        input.Keyboard.SetKey(DefaultControls.KeyFor("Crouch"), phase is >= 200 and < 240);
        input.Mouse.SetButton(MouseButton.Left, phase % 60 is >= 40 and < 48);
        input.Mouse.AddMotion(phase < 100 ? 3f : phase < 150 ? -5f : 0.5f, phase % 90 < 10 ? 1f : 0f);
    }

    private string Write(ReplayFile replay, string name)
    {
        string file = Path.Combine(_scratch, name + ReplayFile.Extension);
        File.WriteAllBytes(file, replay.ToBytes());
        return file;
    }

    private static (int? PartedAt, int Matched, bool Finished) Play(string file, int mission) =>
        ReplayComparison.Play(GameDataSource.Igi2, file, device => ParityHost.Create(
            GameDataSource.Igi2, GameTitle.Igi2, mission, device, frames: 400 * Ticks, simulationOnly: true, "-playreplay", file));
}
