using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Tasks;

namespace OpenIGI.Editor.Core.Missions;

/// <summary>Where a task stands in the world and which way it faces, read from the parameters that say so.</summary>
public static class TaskPlacement
{
    /// <summary>Gets the parameter that places a task in the world, if it has one.</summary>
    /// <param name="task">The task.</param>
    /// <returns>The position parameter, or <see langword="null"/>.</returns>
    public static MissionParameter? Position(MissionTask task)
    {
        ArgumentNullException.ThrowIfNull(task);
        return task.FindParameter(ScriptParamType.ObjectPos) ?? task.FindParameter("Position");
    }

    /// <summary>Gets where a task stands in the world, in metres, if it has a constant position.</summary>
    /// <param name="task">The task.</param>
    /// <returns>The position, or <see langword="null"/>.</returns>
    public static Vector3d? PositionMetres(MissionTask task) =>
        Position(task) is { } position && position.TryGetNumbers(out double[] units) && units.Length == 3
            ? new Vector3d(WorldUnits.ToMetres(units[0]), WorldUnits.ToMetres(units[1]), WorldUnits.ToMetres(units[2]))
            : null;

    /// <summary>
    /// Gets the parameter that orients a task, if it has one: the three engine Euler angles, or for a type that only turns
    /// about the up axis (I.G.I. 2's cabinets), its one heading.
    /// </summary>
    /// <param name="task">The task.</param>
    /// <returns>The orientation parameter, or <see langword="null"/>.</returns>
    /// <remarks>
    /// A heading alone is an <c>Angle</c> under either name the levels give one: <c>Orientation</c>, or <c>Gamma</c> (a
    /// <c>Fence</c>'s, <c>Task_DeclareParameters("Fence", ..., "Gamma", "Angle", ...)</c>).
    /// </remarks>
    public static MissionParameter? Orientation(MissionTask task)
    {
        ArgumentNullException.ThrowIfNull(task);
        return task.FindParameter(ScriptParamType.Real32x9)
            ?? (task.FindParameter("Orientation") is { Declaration.Type: ScriptParamType.Angle } heading ? heading : null)
            ?? (task.FindParameter("Gamma") is { Declaration.Type: ScriptParamType.Angle } gamma ? gamma : null);
    }

    /// <summary>Gets whether a task's orientation is a heading alone, turning about the up axis and nothing else.</summary>
    /// <param name="task">The task.</param>
    /// <returns><see langword="true"/> for a heading.</returns>
    public static bool TurnsAboutUpOnly(MissionTask task) => Orientation(task) is { Declaration.Type: ScriptParamType.Angle };

    /// <summary>Gets a task's orientation as a rotation, identity when it has none.</summary>
    /// <param name="task">The task.</param>
    /// <returns>The rotation, composed as the engine composes it.</returns>
    public static Matrix3f OrientationMatrix(MissionTask task)
    {
        if (Orientation(task) is not { } orientation || !orientation.TryGetNumbers(out double[] angles))
        {
            return Matrix3f.Identity;
        }

        return angles.Length switch
        {
            3 => Matrix3f.FromEngineEulerAngles((float)angles[0], (float)angles[1], (float)angles[2]),
            1 => Matrix3f.FromEngineEulerAngles(0f, 0f, (float)angles[0]),
            _ => Matrix3f.Identity,
        };
    }
}
