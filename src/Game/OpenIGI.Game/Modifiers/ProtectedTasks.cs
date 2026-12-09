using System.Text.RegularExpressions;
using OpenIGI.Engine.Tasks;

namespace OpenIGI.Game.Modifiers;

/// <summary>
/// The tasks of a level a randomizer leaves where the mission put them, because something the mission decides reads them.
/// </summary>
/// <remarks>
/// <para>
/// A level's expressions -- its <c>LevelFlow</c>'s complete and failed tests, its conditional containers, its status
/// messages, its objectives -- name the tasks they read as <c>Type_Id.field</c> (<c>HumanSoldierFemale_454.isDead</c>). Any
/// task so named is one the mission is built around: the guard an objective is to kill, the pickup it is to take. Every
/// text parameter of every task is searched for those names, so an expression in a task type this port has not met is
/// read as surely as one it has.
/// </para>
/// <para>
/// A human holding something besides its guns and its brain (a key card, an item an objective counts) is kept too, and
/// with it what it holds.
/// </para>
/// </remarks>
public sealed partial class ProtectedTasks
{
    private readonly HashSet<int> _named;

    private ProtectedTasks(HashSet<int> named) => _named = named;

    /// <summary>Gets how many task ids the level's expressions name.</summary>
    public int Count => _named.Count;

    /// <summary>Finds what a level's expressions name.</summary>
    /// <param name="root">The level's task tree.</param>
    /// <returns>The protected tasks.</returns>
    public static ProtectedTasks Find(GameTask root)
    {
        ArgumentNullException.ThrowIfNull(root);
        HashSet<int> named = [];
        Regex reference = Reference();
        foreach (GameTask task in root.DescendantsAndSelf())
        {
            if (!task.HasType)
            {
                continue;
            }

            foreach (TaskParameter parameter in task.Type.Parameters)
            {
                if (task.TryGetScriptValue(parameter.Name, out object? value) && value is string text && text.Length > 0)
                {
                    foreach (Match match in reference.Matches(text))
                    {
                        if (int.TryParse(match.Groups[1].ValueSpan, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int id))
                        {
                            named.Add(id);
                        }
                    }
                }
            }
        }

        return new ProtectedTasks(named);
    }

    /// <summary>Whether a task is one the mission reads, by its own id or one of its ancestors'.</summary>
    /// <param name="task">The task.</param>
    /// <returns>Whether a randomizer leaves it be.</returns>
    public bool IsNamed(GameTask task)
    {
        ArgumentNullException.ThrowIfNull(task);
        for (GameTask? at = task; at is not null; at = at.Parent)
        {
            if (at.Id != GameTask.NoId && _named.Contains(at.Id))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether a human holds something besides guns, ammunition and its brain: an item the mission may count.</summary>
    /// <param name="human">The human.</param>
    /// <param name="isBrain">Whether a child is the human's brain.</param>
    /// <returns>Whether it carries an item.</returns>
    public static bool CarriesItem(GameTask human, Func<GameTask, bool> isBrain)
    {
        ArgumentNullException.ThrowIfNull(human);
        ArgumentNullException.ThrowIfNull(isBrain);
        foreach (GameTask child in human.Children)
        {
            if (isBrain(child))
            {
                continue;
            }

            if (child.TryGetScriptValue("ID", out object? raw) && raw is string id
                && (id.StartsWith("WEAPON_ID_", StringComparison.Ordinal) || id.StartsWith("AMMO_ID_", StringComparison.Ordinal)))
            {
                continue;
            }

            return true;
        }

        return false;
    }

    // A type's name, an underscore and the task's id, then a field: HumanSoldier_454.isDead, Door_1203.isOpen.
    [GeneratedRegex(@"\b[A-Za-z][A-Za-z0-9]*_(\d+)\.[A-Za-z]")]
    private static partial Regex Reference();
}
