using OpenIGI.Core.Diagnostics;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Replays;
using OpenIGI.Host;
using OpenIGI.Rendering.Headless;
using OpenIGI.Simulation.Composition;
using Xunit;

namespace OpenIGI.TestSupport.Scenarios;

/// <summary>Compares the client's replay viewer to an independent run of the same input file.</summary>
internal static class ReplayComparison
{
    internal static (int? PartedAt, int Matched, bool Finished) Play(
        GameDataSource data,
        string path,
        Func<RecordingGraphicsDevice, GameHost> createViewer)
    {
        ReplayFile replay = ReplayFile.Read(File.ReadAllBytes(path));
        Assert.Equal(data.Title.Id, replay.Header.Title);
        Assert.True(SimulationCatalog.TryResolve(data.Title.Id, out SimulationPackage? package));
        (int? partedAt, int matched, bool finished) = View(replay.Tape.Length, createViewer);

        using SimulationPlayback playback = new(package, data.RequireRoot(), replay, NullLogger.Instance);
        SimulationPlayback.Result result = playback.Run();
        Assert.True(result.Finished);
        Assert.Equal(replay.Tape.Length, playback.Game.Ticks);
        Assert.Equal(partedAt, result.PartedAt);
        if (partedAt is null)
        {
            Assert.True(finished);
            Assert.Equal(matched, result.Matched);
        }

        return (partedAt, matched, finished);
    }

    private static (int? PartedAt, int Matched, bool Finished) View(
        int length,
        Func<RecordingGraphicsDevice, GameHost> createViewer)
    {
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        using GameHost host = createViewer(device);
        host.Start();
        for (int step = 0; step < 400 * length && host.Step(); step++)
        {
            if (host.ReplayFinished || host.ReplayDivergedAt is not null)
            {
                break;
            }
        }

        var outcome = (host.ReplayDivergedAt, host.ReplayFingerprintsMatched, host.ReplayFinished);
        host.Stop();
        return outcome;
    }
}
