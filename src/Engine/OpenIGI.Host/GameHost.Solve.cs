using OpenIGI.Game.Hosting;
using OpenIGI.Host.Editor;
using OpenIGI.Input;

namespace OpenIGI.Host;

/// <summary>
/// The editor's solve mode: a solver plays the running mission to its end the way its own logic says it ends, deciding once
/// before each tick, with the player's keys its own while it runs.
/// </summary>
public sealed partial class GameHost
{
    private IMissionSolveRun? _solve;
    private InputState? _solveInput;

    /// <summary>Gets how the solver stands, or none when none was started.</summary>
    internal EditorSolve? Solve => _solve is { } run ? new EditorSolve(_solveInput is not null, run.Outcome, run.Goal, run.Log) : null;

    /// <summary>Starts a solver on the running mission.</summary>
    /// <returns>What happened, to say.</returns>
    internal string StartSolve()
    {
        if (_hosted is not ISolvableMission solvable)
        {
            return "This title's missions have no solver yet: play-test them instead (play the mission and watch its objectives).";
        }

        StopSolve();
        InputState input = new();
        IMissionSolveRun? run = solvable.StartSolve(new MissionSolveContext(_loop, input, static () => false)
        {
            Events = EventsForTesting,
            ReadFile = ReadSolveFile,
        });
        if (run is null)
        {
            return "The mission and its player are not up yet.";
        }

        _solve = run;
        _solveInput = input;
        ScriptedViewInput = input;
        return "The solver is playing the mission.";
    }

    /// <summary>Stops the solver, giving the player's keys back; what it found stays readable.</summary>
    internal void StopSolve()
    {
        if (_solveInput is not null && ReferenceEquals(ScriptedViewInput, _solveInput))
        {
            ScriptedViewInput = null;
        }

        _solveInput = null;
    }

    // Before a tick of the mission: the solver decides, while it runs and the mission has not ended.
    private void AdvanceSolve()
    {
        if (_solve is { Outcome: null } run && _solveInput is not null)
        {
            run.Advance();
        }
        else if (_solveInput is not null)
        {
            StopSolve();
        }
    }

    private byte[]? ReadSolveFile(string path)
    {
        if (!_fileSystem.TryOpenRead(Core.ResourcePath.LocalDrive + path.Replace('\\', '/').TrimStart('/'), out Stream? stream))
        {
            return null;
        }

        using (stream)
        using (MemoryStream copy = new())
        {
            stream.CopyTo(copy);
            return copy.ToArray();
        }
    }
}
