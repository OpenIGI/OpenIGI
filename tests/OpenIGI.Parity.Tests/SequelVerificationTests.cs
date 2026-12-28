using System.Globalization;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Titles;
using OpenIGI.Game.Igi2.Interaction;
using OpenIGI.Game.Igi2.Player;
using OpenIGI.Game.Replays;
using OpenIGI.Host;
using OpenIGI.Host.Replays;
using OpenIGI.Input;
using OpenIGI.Rendering.Headless;
using OpenIGI.Simulation.Composition;
using OpenIGI.TestSupport;
using OpenIGI.TestSupport.Scenarios;
using Xunit;

namespace OpenIGI.Parity.Tests;

[Collection(ParityGroup.Name)]
public sealed class SequelVerificationTests
{
    [RequiresTitleDataFact("igi2")]
    public void The_checker_reproduces_island_assault_and_refuses_assistance_on_public_runs()
    {
        ReplayFile recorded = Record();
        // Clients submit the inputs and claimed result. Only the checker supplies a board ghost.
        ReplayFile run = ReplayFile.Read((recorded with { Ghost = null }).ToBytes());
        Assert.Equal(ReplayOutcome.Completed, run.Result.Outcome);
        Assert.Equal(31, run.Result.Score!.Value.MissionId);
        Assert.Empty(run.Result.Unranked);
        Assert.NotEmpty(run.Tape.Commands);
        Assert.NotEmpty(run.Tape.Digests);

        var package = SimulationCatalog.Igi2;
        string root = GameDataSource.Igi2.RequireRoot();
        ReplayVerdict refusal = ReplayVerification.Run(package, root, run, NullLogger.Instance);
        Assert.False(refusal.Verified);
        Assert.Contains("solver-press", refusal.Reason, StringComparison.Ordinal);

        // Also check a claimed victory with just the controller input. The public verifier must
        // simulate it and reject the false result even when no command is present.
        InputTape controls = new();
        for (int tick = 0; tick < run.Tape.Length; tick++)
        {
            controls.Ran(tick);
            controls.SetBreak(tick, run.Tape.BreaksAt(tick));
            if (run.Tape.InputAt(tick) is { } input)
            {
                controls.SetInput(tick, input);
            }
        }

        ReplayVerdict incomplete = ReplayVerification.Run(package, root, run with { Tape = controls }, NullLogger.Instance);
        Assert.False(incomplete.Verified);
        Assert.Contains("inputs do not complete", incomplete.Reason, StringComparison.Ordinal);

        // Only the test verifier can replay the interactions that were logged alongside the inputs.
        ReplayVerdict result = ReplayVerification.Verify(package, root, run, NullLogger.Instance,
            (game, words) => Apply(Assert.IsType<Igi2TitlePlayer>(game.Player), words));
        Assert.True(result.Verified, result.Reason);
        Assert.Null(result.PartedAt);
        Assert.Equal(run.Result.EndTick, result.EndTick);
        Assert.Equal(run.Result.Score, result.Score);
        Assert.NotNull(result.Ghost);
        Assert.Equal(run.Tape.Length, result.Ghost.Length);
        Assert.True(result.Rank >= 0);
        Assert.NotEmpty(result.Splits);
        Assert.Equal(recorded.Ghost!.Splits(), result.Ghost.Splits());
    }

    private static ReplayFile Record()
    {
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        using GameHost host = ParityHost.CreateForRecording(GameDataSource.Igi2, GameTitle.Igi2, 31, device, 20000);
        ReplayFile? made = null;
        host.ReplayMade = replay => made ??= replay;
        host.ScriptedViewInput = new InputState();
        host.Start();
        while (host.TitlePlayerForTesting is not Igi2TitlePlayer { Level: not null } || host.TickOfLevel < 90)
        {
            Assert.True(host.Step());
        }

        Igi2TitlePlayer player = Assert.IsType<Igi2TitlePlayer>(host.TitlePlayerForTesting);
        SequelCampaign.IslandAssault(id => Interact("solver-press", id), id => Interact("solver-work", id));
        while (made is null && host.TickOfLevel < 4500)
        {
            Assert.True(host.Step());
        }

        host.Stop();
        return Assert.IsType<ReplayFile>(made);

        void Interact(string verb, int id)
        {
            string command = verb + " " + id.ToString(CultureInfo.InvariantCulture);
            host.RecordRunCommandForTesting(command);
            Apply(player, command.Split(' '));
            for (int tick = 0; tick < 6; tick++)
            {
                Assert.True(host.Step());
            }
        }
    }

    private static void Apply(Igi2TitlePlayer player, string[] words)
    {
        int id = int.Parse(words[1], CultureInfo.InvariantCulture);
        var task = player.LevelTasks().Single(t => t.Id == id);
        switch (words[0])
        {
            case "solver-press":
                Assert.IsType<Igi2SwitchTask>(task).Press(0);
                break;
            case "solver-work":
                var work = Assert.IsType<Igi2GenericTbaTask>(task);
                work.Activate(0);
                work.Finish();
                break;
            default:
                throw new InvalidOperationException(words[0]);
        }
    }
}
