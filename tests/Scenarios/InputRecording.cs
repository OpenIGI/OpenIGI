using OpenIGI.Core.Configuration;
using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Player;
using OpenIGI.Game.Replays;
using OpenIGI.Host.Content;
using OpenIGI.Host.Replays;
using OpenIGI.Simulation.Composition;
using Xunit;

namespace OpenIGI.TestSupport.Scenarios;

/// <summary>Records a mission from controls alone and verifies its serialized result in a new simulation.</summary>
internal static class InputRecording
{
    internal static ReplayVerdict Verify(SimulationPackage package, string root, ReplayFile recorded)
    {
        ReplayFile run = ReplayFile.Read(recorded.ToBytes());
        Assert.Empty(run.Tape.Commands);
        Assert.NotEmpty(run.Tape.Digests);
        Assert.Null(run.Ghost);

        ReplayVerdict verdict = ReplayVerification.Run(package, root, run, NullLogger.Instance);
        Assert.True(verdict.Verified, verdict.Reason);
        Assert.Null(verdict.PartedAt);
        Assert.Equal(run.Tape.Length - 1, verdict.EndTick);
        Assert.Equal(run.Result.Score, verdict.Score);
        Assert.NotNull(verdict.Ghost);
        Assert.Equal(run.Tape.Length, verdict.Ghost.Length);
        return verdict;
    }

    internal delegate TitlePlayerInput Controls(int tick, bool cutscene);

    internal static ReplayFile Record(SimulationPackage package, string root, int mission, int limit,
        Func<SimulationSession, Controls> start)
    {
        SimulationSettings settings = new() { Difficulty = AiDifficulty.Easy, PlayCutscenes = true };
        using SimulationSession game = SimulationInstallation.Open(package, root, NullLogger.Instance, settings);
        using ReplaySettingLease preset = new(NullLogger.Instance);
        foreach (var (variable, value) in ExperiencePresetRegistry.Default.ValuesOf(ExperiencePreset.Enhanced))
        {
            if ((variable.Flags & CVarOptions.Simulation) != 0)
            {
                preset.Apply(variable.Name, value);
            }
        }

        string fingerprint = ContentFingerprint.Of(SessionContent.Files(
            game.Resources.FileSystem, SessionContent.Rules(package.GameplayFiles, game.Missions), mission));
        ReplayHeader header = new(SessionContent.BuildVersion, package.Title.Id, mission, (int)settings.Difficulty,
            Ruleset.Modern.Id, Ruleset.Snapshot(CVarRegistry.Default), fingerprint, "test", "Local test", 0);
        game.StartMission(mission);
        Controls controls = start(game);
        var world = game.World;
        InputTape tape = new();
        for (int tick = 0; tick < limit; tick++)
        {
            bool cutscene = world.Scenes?.IsPlaying == true || game.Player?.IsCutscenePlaying == true;
            TitlePlayerInput input = controls(tick, cutscene);
            tape.SetInput(tick, input);
            tape.SetBreak(tick, input.BreakCutscene);
            tape.Ran(tick);
            ReplayTimeline.BreakAt(tape, tick, world);
            game.Step(input);

            if (tick % 30 == 0)
            {
                tape.SetDigest(tick, PlaythroughDigest.Of(game.Ticks, game.Loop.Variables, game.Gameplay, game.Player));
            }

            if (game.Outcome != TitleMissionOutcome.Running)
            {
                Assert.Equal(TitleMissionOutcome.Completed, game.Outcome);
                Assert.Equal(0, game.Loop.Clock.FrameCount);
                var result = ReplayCompletion.Capture(tick, mission, game.Gameplay, game.Player);
                return new ReplayFile(header, new ReplayResult(ReplayOutcome.Completed, tick, result.Score, string.Empty), tape);
            }
        }

        throw new InvalidOperationException($"Mission {mission} did not finish in {limit} ticks.");
    }
}
