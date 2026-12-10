using System.Text.Json.Nodes;
using OpenIGI.Editor.Core.Commands;
using OpenIGI.Editor.Core.Missions;
using static OpenIGI.Editor.Automation.ToolSchema;

namespace OpenIGI.Editor.Automation.Tools;

/// <summary>The mission's checks: what the retail rules say is wrong, and the fixes they offer.</summary>
public static class CheckTools
{
    private const string Group = "checks";

    /// <summary>Gets the tools.</summary>
    /// <returns>The tools.</returns>
    public static IEnumerable<AutomationTool> All()
    {
        yield return new FunctionTool(
            "mission_validate",
            Group,
            ToolEffect.Reads,
            "Runs every check on the open mission (ids, declarations, references, logic, models, ground, limits, target) and lists each problem with the object it is about and the fixes on offer. Run it before saving and after big changes.",
            Object(null, ("limit", Integer("At most this many problems (default 100)."), false)),
            static (c, a) =>
            {
                IReadOnlyList<MissionIssue> issues = MissionValidator.Validate(c.Document, c.Session.Facts);
                int errors = issues.Count(static i => i.Severity == IssueSeverity.Error);
                JsonArray listed = [.. issues.Take(a.OptionalInteger("limit") ?? 100).Select(i => (JsonNode)AutomationToolbox.IssueJson(c, i))];
                return new ToolOutcome(
                    issues.Count == 0 ? "No problems." : $"{errors} error(s), {issues.Count - errors} warning(s).",
                    new JsonObject { ["errors"] = errors, ["warnings"] = issues.Count - errors, ["issues"] = listed });
            });

        yield return new FunctionTool(
            "mission_fix",
            Group,
            ToolEffect.Edits,
            "Applies the checks' own fixes, as one undoable step: for every problem (or only those of one check, or about some objects), its first fix. Run mission_validate again after.",
            Object(
                null,
                ("check", String("Only problems found by this check, by name (from mission_validate)."), false),
                ("refs", Array("Only problems about these objects.", ObjectRef()), false)),
            static (c, a) =>
            {
                string? check = a.OptionalString("check");
                HashSet<MissionTask> only = [.. a.Strings("refs").Select(c.Resolve)];
                int applied = 0;
                foreach (MissionIssue issue in MissionValidator.Validate(c.Document, c.Session.Facts))
                {
                    if ((check is not null && !issue.Check.Equals(check, StringComparison.OrdinalIgnoreCase))
                        || (only.Count > 0 && (issue.Task is null || !only.Contains(issue.Task)))
                        || issue.Fixes.Count == 0
                        || issue.Fixes[0].Make() is not IEditorCommand fix)
                    {
                        continue;
                    }

                    c.History.Execute(fix);
                    applied++;
                }

                return new ToolOutcome(applied == 0 ? "Nothing had a fix to apply." : $"Applied {applied} fix(es).");
            });
    }
}
