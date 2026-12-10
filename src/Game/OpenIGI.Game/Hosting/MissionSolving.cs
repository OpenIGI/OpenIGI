using OpenIGI.Engine.Events;
using OpenIGI.Engine.Flow;
using OpenIGI.Input;

namespace OpenIGI.Game.Hosting;

/// <summary>What a mission solver is given by the host it plays in.</summary>
/// <param name="Loop">The script loop: its variables and its clock.</param>
/// <param name="Input">The input the solver presses keys on, which the host reads as the player's.</param>
/// <param name="Step">Runs one frame of the host; false once it has stopped. Used only when the solver plays on its own.</param>
public sealed record MissionSolveContext(GameLoop Loop, InputState Input, Func<bool> Step)
{
    /// <summary>Gets the title's event bus, which reports the mission's end; none to watch the objectives alone.</summary>
    public GameEvents? Events { get; init; }

    /// <summary>Gets what records a move the solver makes outside the player's input into the run being recorded, if one is.</summary>
    public Action<string>? Record { get; init; }

    /// <summary>Gets what reads a game file by its path relative to the installation (an AI script), or null when it is not there.</summary>
    public Func<string, byte[]?>? ReadFile { get; init; }
}

/// <summary>A solver at work on a mission: one decision a tick, as the host steps.</summary>
public interface IMissionSolveRun
{
    /// <summary>Gets how the mission ended: completed, failed, or not yet.</summary>
    bool? Outcome { get; }

    /// <summary>Gets what it is working on now.</summary>
    string Goal { get; }

    /// <summary>Gets what it did, tick by tick.</summary>
    string Log { get; }

    /// <summary>Decides and acts for the tick about to run. Call once before each tick the host steps.</summary>
    void Advance();
}

/// <summary>A mission that can be played to its end by a solver that works back from the mission's own completion logic.</summary>
public interface ISolvableMission
{
    /// <summary>Starts a solver on the mission that is up, its player already up.</summary>
    /// <param name="context">What the host gives it.</param>
    /// <returns>The solver, or null when there is no mission or player yet.</returns>
    IMissionSolveRun? StartSolve(MissionSolveContext context);
}
