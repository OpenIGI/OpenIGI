using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Tasks;

namespace OpenIGI.Game.World;

/// <summary>
/// Reads placement geometry in script units from registered and data-only task types.
/// </summary>
public static class TaskGeometry
{
    /// <summary>Finds a task by id and reads one of its named parameters.</summary>
    /// <param name="root">The tree to search.</param>
    /// <param name="taskId">The task's id.</param>
    /// <param name="name">The parameter's declared name.</param>
    /// <param name="value">Receives the value.</param>
    /// <returns><see langword="true"/> when the task exists and declares the parameter.</returns>
    public static bool TryFindValue(GameTask root, int taskId, string name, out object? value)
    {
        ArgumentNullException.ThrowIfNull(root);
        value = null;
        return root.FindInSubtree(taskId)?.TryGetScriptValue(name, out value) == true;
    }

    /// <summary>Finds a task by id and returns its graph or world position, or the origin when not found.</summary>
    /// <param name="root">The task tree to search.</param>
    /// <param name="taskId">The id of the task whose position is wanted.</param>
    /// <returns>The task's "Graph position" or "Position", or <see langword="default"/> when neither is present.</returns>
    public static Vector3d FindPosition(GameTask root, int taskId)
    {
        return TryFindPosition(root, taskId, out Vector3d position) ? position : default;
    }

    /// <summary>Finds a task's authored position without treating the world origin as “not found”.</summary>
    /// <param name="root">The task tree to search.</param>
    /// <param name="taskId">The id of the task whose position is wanted.</param>
    /// <param name="position">Receives the task's "Graph position" or "Position".</param>
    /// <returns><see langword="true"/> when the task exists and declares either.</returns>
    public static bool TryFindPosition(GameTask root, int taskId, out Vector3d position)
    {
        ArgumentNullException.ThrowIfNull(root);
        position = default;
        return root.FindInSubtree(taskId) is { } task &&
            (task.TryGetScriptValue("Graph position", out position) || task.TryGetScriptValue("Position", out position));
    }
}
