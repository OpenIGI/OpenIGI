using OpenIGI.Engine.Tasks;

namespace OpenIGI.Editor.Core.Missions;

/// <summary>The script ids of a mission: which are taken, and the free ones a new object may have.</summary>
public static class MissionIds
{
    /// <summary>Gets every id the mission's objects hold.</summary>
    /// <param name="document">The mission.</param>
    /// <returns>The ids.</returns>
    public static HashSet<int> Used(MissionDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return [.. document.EnumerateTasks().Select(static t => t.Id).Where(static id => id >= 0)];
    }

    /// <summary>Gets the lowest id in the game's table no object holds, or null when the table is full.</summary>
    /// <param name="used">The ids taken; the one returned is not added.</param>
    /// <returns>The id.</returns>
    public static int? Free(IReadOnlySet<int> used)
    {
        ArgumentNullException.ThrowIfNull(used);
        for (int id = 1; id < TaskTree.IdCapacity; id++)
        {
            if (!used.Contains(id))
            {
                return id;
            }
        }

        return null;
    }
}
