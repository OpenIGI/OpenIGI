using System.Globalization;
using System.Text.RegularExpressions;
using OpenIGI.Editor.Core.Missions;

namespace OpenIGI.Editor.Automation;

/// <summary>
/// Checks the objects a piece of script text names (<c>Type_id.field</c>): that the mission has an object with that id, that
/// the name gives its type as the game knows it, and that a field read is one its type has. The game reads a field it does
/// not know as 0, so <c>!HumanSoldier_3.isAlive</c> holds from the first tick; this says so before the mission is played.
/// </summary>
internal static partial class ScriptReferences
{
    /// <summary>Gets what is wrong with the names in some script texts.</summary>
    /// <param name="context">The call's context.</param>
    /// <param name="texts">The texts: conditions and calls.</param>
    /// <returns>One message per problem, each once.</returns>
    public static IReadOnlyList<string> Problems(AutomationContext context, IEnumerable<string?> texts)
    {
        Dictionary<int, MissionTask>? byId = null;
        IReadOnlyDictionary<string, IReadOnlyList<Scripting.Vocabulary.NativeParameter>>? fields = context.Session.Vocabulary?.TaskFields;
        List<string> problems = [];
        foreach (string text in texts.OfType<string>())
        {
            foreach (Match match in Reference().Matches(text))
            {
                string type = match.Groups["type"].Value;
                int id = int.Parse(match.Groups["id"].Value, CultureInfo.InvariantCulture);
                string member = match.Groups["member"].Value;
                bool isCall = match.Groups["call"].Success;
                byId ??= context.Document.EnumerateTasks().Where(static t => t.Id >= 0).GroupBy(static t => t.Id).ToDictionary(static g => g.Key, static g => g.First());
                string problem;
                if (!byId.TryGetValue(id, out MissionTask? task))
                {
                    problem = $"'{type}_{id}' names no object: the mission has nothing with script id {id}.";
                }
                else if (!string.Equals(task.TypeName, type, StringComparison.Ordinal))
                {
                    problem = $"'{type}_{id}' names #{id} as a {type}, but it is a {task.TypeName}: write {task.TypeName}_{id}.";
                }
                else if (!isCall && fields is not null && fields.TryGetValue(type, out var known) && known.All(f => f.Name != member))
                {
                    problem = $"A {type} has no field '{member}' (the game reads it as 0); it has {string.Join(", ", known.Select(static f => f.Name))}.";
                }
                else
                {
                    continue;
                }

                if (!problems.Contains(problem))
                {
                    problems.Add(problem);
                }
            }
        }

        return problems;
    }

    [GeneratedRegex(@"\b(?<type>[A-Za-z][A-Za-z0-9]*)_(?<id>\d+)\.(?<member>[A-Za-z_][A-Za-z0-9_]*)\s*(?<call>\()?")]
    private static partial Regex Reference();
}
