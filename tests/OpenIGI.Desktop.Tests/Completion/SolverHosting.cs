using OpenIGI.Game.Hosting;
using OpenIGI.Game.Igi1.Completion;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Host;
using OpenIGI.Input;

namespace OpenIGI.Desktop.Tests.Completion;

/// <summary>Stands the game's <see cref="MissionSolver"/> over a test's headless host.</summary>
internal static class SolverHosting
{
    /// <summary>Starts a solver once the player is up, playing on its own through the host's frames.</summary>
    /// <param name="host">The host, started.</param>
    /// <returns>The solver.</returns>
    public static MissionSolver Over(GameHost host)
    {
        InputState input = new();
        host.ScriptedViewInput = input;
        PlayerCamera? player = null;
        for (int i = 0; i < 20_000 && player is null; i++)
        {
            if (!host.Step())
            {
                throw new InvalidOperationException("The host stopped before the player came up.");
            }

            player = host.Player();
        }

        return new MissionSolver(
            host.Gameplay(),
            player ?? throw new InvalidOperationException("No player came up."),
            new MissionSolveContext(host.Loop(), input, host.Step)
            {
                Events = host.EventsForTesting,
                Record = host.RecordRunCommandForTesting,
                ReadFile = ReadInstalled,
            });
    }

    /// <summary>Gives a replay the solver's own move it recorded, on the tick it came before.</summary>
    /// <param name="host">The host playing the replay.</param>
    /// <param name="words">The command's words.</param>
    public static void ApplyRecorded(GameHost host, string[] words) => MissionSolver.ApplyRecorded(host.Player(), host.Gameplay(), words);

    /// <summary>Applies the same move on an independent simulation, including the verifier's test harness.</summary>
    /// <param name="session">The simulation playing the recording.</param>
    /// <param name="words">The command's words.</param>
    public static void ApplyRecorded(SimulationSession session, string[] words)
    {
        Igi1Gameplay game = (Igi1Gameplay)session.Gameplay;
        MissionSolver.ApplyRecorded(game.World.Player, game, words);
    }

    // A game file from the installation the suites play.
    private static byte[]? ReadInstalled(string path) =>
        Environment.GetEnvironmentVariable("IGI_GAME_PATH") is { Length: > 0 } root && Path.Combine(root, path) is var full && File.Exists(full)
            ? File.ReadAllBytes(full)
            : null;
}
