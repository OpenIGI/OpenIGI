using OpenIGI.Core.Diagnostics;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Replays;
using OpenIGI.Host.Content;
using OpenIGI.Simulation.Composition;

namespace OpenIGI.Host.Replays;

/// <summary>Verifies a ranked input tape on the same simulation used for normal play.</summary>
public static class ReplayVerification
{
    /// <summary>Checks an installation, plays at most the recorded number of ticks and returns the computed result.</summary>
    public static ReplayVerdict Run(SimulationPackage package, string gamePath, ReplayFile replay, IOpenIgiLogger logger) =>
        Verify(package, gamePath, replay, logger, null);

    // Tests can supply the scripted mission solver. Production verification accepts no tape commands.
    internal static ReplayVerdict Verify(
        SimulationPackage package,
        string gamePath,
        ReplayFile replay,
        IOpenIgiLogger logger,
        Action<SimulationSession, string[]>? solver)
    {
        ArgumentNullException.ThrowIfNull(package);
        ArgumentNullException.ThrowIfNull(replay);
        ReplayHeader header = replay.Header;
        if (package.Title.Id != header.Title)
        {
            return ReplayVerdict.Refused("the replay belongs to a different game", header.Ruleset);
        }
        if (package.Title.RunsHeld)
        {
            return ReplayVerdict.Refused($"{package.Title.ShortName}'s replays are coming soon", header.Ruleset);
        }

        using SimulationPlayback playback = new(package, gamePath, replay, logger);
        SimulationSession game = playback.Game;
        if (!SessionContent.CanHost(game.Resources, game.Missions, header.Mission))
        {
            return ReplayVerdict.Refused(ReplayVerifier.OtherFiles, header.Ruleset);
        }
        string fingerprint = ContentFingerprint.Of(SessionContent.Files(
            game.Resources.FileSystem, SessionContent.Rules(package.GameplayFiles, game.Missions), header.Mission));
        if (ReplayVerifier.Before(replay, SessionContent.BuildVersion, fingerprint, solver is not null) is { } refused)
        {
            return ReplayVerdict.Refused(refused, header.Ruleset);
        }

        SimulationPlayback.Result result = playback.Run(solver);
        if (!result.Finished)
        {
            return ReplayVerdict.Refused("the mission stopped before its tape ended", header.Ruleset);
        }

        return ReplayVerifier.After(
            replay, result.PartedAt, result.Finished, result.CompletedAt, result.Score, result.Ghost, result.Rank, result.EndKit);
    }
}
