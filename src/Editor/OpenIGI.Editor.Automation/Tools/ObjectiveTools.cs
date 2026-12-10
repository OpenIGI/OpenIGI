using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using OpenIGI.Editor.Core.Commands;
using OpenIGI.Editor.Core.Missions;
using OpenIGI.Scripting.Qsc;
using static OpenIGI.Editor.Automation.ToolSchema;

namespace OpenIGI.Editor.Automation.Tools;

/// <summary>
/// A mission's objective list: the rows of its <c>DefineComputerObjective</c> (six in the first game, eight in the second), each
/// latched once done the way the shipped levels latch (an <c>EditVariable</c> that adds one when its condition first holds), and the mission's end tied to them all.
/// </summary>
internal static partial class ObjectiveTools
{
    private const string Group = "logic";

    // The objective task; how many rows it has is what its declaration names.
    private const string ObjectiveType = "DefineComputerObjective";
    private const string LatchType = "EditVariable";

    /// <summary>Gets the tools.</summary>
    /// <returns>The tools.</returns>
    public static IEnumerable<AutomationTool> All()
    {
        yield return new FunctionTool(
            "objectives_set",
            Group,
            ToolEffect.Edits,
            "Sets the mission's objective list (up to 6 rows in I.G.I. 1, 8 in I.G.I. 2; shown in the map computer and on the HUD), replacing the rows it had, as one undoable step. "
            + "Each row: 'text' (the words; written to the objectives archive as M<id>_OBJ<n>) or 'key' (an existing key); 'at', an object the map marks; "
            + "'done', the script condition that completes it (e.g. \"HumanSoldier_40.isDead\", \"AreaActivate_12.nActive\", \"Terminal_9.isHacked\"); 'failed', one that fails it. "
            + "A row stays done once its condition has held (latched, so 'reached the area' counts after the player leaves). "
            + "With endsMission (default true) the mission is complete only when every row is done: its 'Mission Complete' message, or else its LevelFlow, waits for them all.",
            Object(
                null,
                ("objectives", Array("The rows, in order.", Object(
                    null,
                    ("text", String("The words."), false),
                    ("key", String("Or: a text key the objectives archive has."), false),
                    ("at", ObjectRef("An object the map points at for this row."), false),
                    ("done", String("The condition that completes it."), true),
                    ("failed", String("The condition that fails it."), false))), true),
                ("task", ObjectRef("Which objective list, when the mission has several (one per phase, each with its own 'Objectives Valid' condition); default the first, or a new one."), false),
                ("endsMission", Boolean("Complete the mission when every row is done (default true)."), false)),
            Set);

        yield return new FunctionTool(
            "objectives_get",
            Group,
            ToolEffect.Reads,
            "The mission's objective rows: each one's key and words, the object it points at, its done and failed conditions, and what the mission's completion waits on.",
            Object(null),
            (c, _) => Get(c));
    }

    private static ToolOutcome Set(AutomationContext context, ToolArguments arguments)
    {
        MissionDocument document = context.Document;
        MissionTask holder = arguments.OptionalString("task") is { } chosen ? Chosen(context, chosen) : Holder(context, create: true)!;
        int capacity = Rows(holder);
        IReadOnlyList<ToolArguments> rows = arguments.Objects("objectives");
        if (rows.Count == 0 || rows.Count > capacity)
        {
            throw new ToolException($"This objective list has room for one to {capacity} rows.");
        }

        int mission = context.Session.OpenMission?.Id ?? 0;
        Dictionary<string, string> words = [];
        List<string> conditions = [];
        List<string> latches = [];
        JsonArray made = [];
        for (int n = 1; n <= capacity; n++)
        {
            string slot = string.Create(CultureInfo.InvariantCulture, $"Objective {n} ");
            if (n > rows.Count)
            {
                // A row with no text is not shown.
                Write(context, holder, slot + "Text Resource", string.Empty);
                context.History.Execute(SetParameterCommand.Numbers(document, holder, slot + "Link To Position", [-1]));
                Write(context, holder, slot + "Complete Expression", string.Empty);
                Write(context, holder, slot + "Failed Expression", string.Empty);
                continue;
            }

            ToolArguments row = rows[n - 1];
            string key;
            if (row.OptionalString("text") is { } text)
            {
                key = string.Create(CultureInfo.InvariantCulture, $"M{mission}_OBJ{n}");
                words[key] = text;
            }
            else
            {
                key = TextTools.CheckKey(row.OptionalString("key") ?? throw new ToolException($"Objective {n} needs 'text' or 'key'."));
            }

            int link = -1;
            if (row.OptionalString("at") is { } at)
            {
                MissionTask target = context.Resolve(at);
                link = target.Id >= 0 ? target.Id : throw new ToolException($"{context.RefOf(target)} has no script id for the map to point at; give it one (objects_set id).");
            }

            string done = row.String("done");
            string failed = row.OptionalString("failed") ?? string.Empty;
            conditions.Add(done);
            conditions.Add(failed);
            MissionTask latch = Latch(context, holder, n, done);
            string latched = string.Create(CultureInfo.InvariantCulture, $"EditVariable_{latch.Id}.nValue");
            latches.Add(latched);

            Write(context, holder, slot + "Text Resource", key);
            context.History.Execute(SetParameterCommand.Numbers(document, holder, slot + "Link To Position", [link]));
            Write(context, holder, slot + "Complete Expression", latched);
            Write(context, holder, slot + "Failed Expression", failed);
            made.Add((JsonNode)new JsonObject { ["row"] = n, ["key"] = key, ["at"] = link >= 0 ? $"#{link}" : null, ["done"] = done, ["latch"] = context.RefOf(latch) });
        }

        if (words.Count > 0)
        {
            TextTools.WriteTexts(context, "objectives", words);
        }

        string? ends = arguments.Boolean("endsMission", fallback: true) ? EndOnAll(context, string.Join(" && ", latches)) : null;
        IReadOnlyList<string> problems = ScriptReferences.Problems(context, conditions);
        JsonObject result = new() { ["task"] = context.RefOf(holder), ["objectives"] = made, ["missionEnds"] = ends };
        if (problems.Count > 0)
        {
            result["warnings"] = new JsonArray([.. problems.Select(static p => (JsonNode)JsonValue.Create(p)!)]);
        }

        return new ToolOutcome(
            $"Set {rows.Count} objective(s) in {context.RefOf(holder)}."
            + (ends is not null ? $" The mission completes when they are all done ({ends})." : string.Empty)
            + (problems.Count > 0 ? $" Check the conditions: {string.Join(" ", problems)}" : string.Empty),
            result);
    }

    private static ToolOutcome Get(AutomationContext context)
    {
        if (Holder(context, create: false) is not { } holder)
        {
            return new ToolOutcome("The mission has no objective list.", new JsonObject { ["objectives"] = new JsonArray() });
        }

        Dictionary<int, MissionTask> latches = context.Document.EnumerateTasks().Where(static t => t.TypeName == LatchType && t.Id >= 0)
            .GroupBy(static t => t.Id).ToDictionary(static g => g.Key, static g => g.First());
        JsonArray rows = [];
        for (int n = 1; n <= Rows(holder); n++)
        {
            string slot = string.Create(CultureInfo.InvariantCulture, $"Objective {n} ");
            string key = Read(holder, slot + "Text Resource");
            if (key.Trim().Length == 0)
            {
                continue;
            }

            string complete = Read(holder, slot + "Complete Expression");

            // A latched row reads its latch; what completes it is the latch's own condition.
            string done = LatchRead().Match(complete) is { Success: true } m
                && latches.TryGetValue(int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), out MissionTask? latch)
                && Condition(latch) is { } condition
                    ? condition
                    : complete;
            int link = holder.FindParameter(slot + "Link To Position") is { } p && p.TryGetNumbers(out double[] v) && v.Length > 0 ? (int)v[0] : -1;
            rows.Add((JsonNode)new JsonObject
            {
                ["row"] = n,
                ["key"] = key,
                ["words"] = context.Session.MissionText(key),
                ["at"] = link >= 0 ? $"#{link}" : null,
                ["done"] = done,
                ["failed"] = Read(holder, slot + "Failed Expression") is { Length: > 0 } f ? f : null,
            });
        }

        MissionTask? flow = context.Document.EnumerateTasks().FirstOrDefault(static t => t.TypeName == "LevelFlow");
        return new ToolOutcome(
            $"{rows.Count} objective(s) in {context.RefOf(holder)}.",
            new JsonObject { ["task"] = context.RefOf(holder), ["objectives"] = rows, ["missionCompletes"] = flow is null ? null : Read(flow, "Complete") });
    }

    // The latch of a row: an EditVariable labelled for it (kept from an earlier call, or made), adding one the first time the
    // condition holds, as the shipped levels write theirs.
    private static MissionTask Latch(AutomationContext context, MissionTask holder, int row, string condition)
    {
        MissionDocument document = context.Document;
        if (!document.Declarations.ContainsKey(LatchType))
        {
            throw new ToolException($"This level declares no {LatchType} to keep an objective done.");
        }

        string label = string.Create(CultureInfo.InvariantCulture, $"Objective {row} done");
        MissionTask? latch = document.EnumerateTasks().FirstOrDefault(t => t.TypeName == LatchType && t.Label == label && t.Id >= 0);
        if (latch is null)
        {
            int id = MissionIds.Free(MissionIds.Used(document)) ?? throw new ToolException("Every script id is in use.");
            latch = new MissionTask(LatchType, label, id);
            document.ApplyDeclaration(latch);
            MissionTask? parent = holder.Parent;
            context.History.Execute(new InsertTaskCommand(document, latch, new TaskLocation(parent, parent is null ? document.RootTasks.Count() : parent.Children.Count)));
        }

        Write(context, latch, "Add", string.Create(CultureInfo.InvariantCulture, $"EditVariable_{latch.Id}.nValue == 0 && ({condition})"));
        Write(context, latch, "Sub", string.Empty);
        return latch;
    }

    // What a latch adds on, without the latch's own guard; null for one not written this way.
    private static string? Condition(MissionTask latch)
    {
        string add = Read(latch, "Add");
        string guard = string.Create(CultureInfo.InvariantCulture, $"EditVariable_{latch.Id}.nValue == 0 && (");
        return add.StartsWith(guard, StringComparison.Ordinal) && add.EndsWith(')') ? add[guard.Length..^1] : null;
    }

    // Makes the mission complete when all rows are done: its "Mission Complete" message is sent then (the level flow waits for
    // it to have shown), or, with no such message, the level flow completes. Returns what was changed.
    private static string EndOnAll(AutomationContext context, string all)
    {
        MissionDocument document = context.Document;
        MissionTask flow = document.EnumerateTasks().FirstOrDefault(static t => t.TypeName == "LevelFlow")
            ?? throw new ToolException("The mission has no LevelFlow to end it; give endsMission false and end it another way.");
        if (MessageShown().Match(Read(flow, "Complete")) is { Success: true } shown
            && document.EnumerateTasks().FirstOrDefault(t => t.TypeName == "StatusMessage" && t.Id == int.Parse(shown.Groups[1].Value, CultureInfo.InvariantCulture)) is { } message)
        {
            Write(context, message, "Send", all);
            return $"{context.RefOf(message)} '{message.Label}' is sent, then the level flow completes";
        }

        Write(context, flow, "Complete", all);
        return $"{context.RefOf(flow)} completes";
    }

    // The mission's objective task; with create, one is added beside the level flow when it has none.
    private static MissionTask? Holder(AutomationContext context, bool create)
    {
        MissionDocument document = context.Document;
        MissionTask? found = document.EnumerateTasks().FirstOrDefault(static t => t.TypeName == ObjectiveType);
        if (found is not null || !create)
        {
            return found;
        }

        if (!document.Declarations.ContainsKey(ObjectiveType))
        {
            throw new ToolException($"This level declares no {ObjectiveType}, so it cannot have an objective list.");
        }

        int id = MissionIds.Free(MissionIds.Used(document)) ?? throw new ToolException("Every script id is in use.");
        MissionTask task = new(ObjectiveType, "Objectives", id);
        document.ApplyDeclaration(task);
        MissionTask? parent = document.EnumerateTasks().FirstOrDefault(static t => t.TypeName == "LevelFlow")?.Parent;
        context.History.Execute(new InsertTaskCommand(document, task, new TaskLocation(parent, parent is null ? document.RootTasks.Count() : parent.Children.Count)));
        return task;
    }

    // How many rows an objective list has: the rows its declaration names.
    private static int Rows(MissionTask holder) =>
        holder.Parameters.Count(static p => p.Name.StartsWith("Objective ", StringComparison.Ordinal) && p.Name.EndsWith(" Text Resource", StringComparison.Ordinal));

    private static MissionTask Chosen(AutomationContext context, string reference)
    {
        MissionTask task = context.Resolve(reference);
        return task.TypeName == ObjectiveType ? task : throw new ToolException($"{context.RefOf(task)} is a {task.TypeName}, not an objective list ({ObjectiveType}).");
    }

    private static void Write(AutomationContext context, MissionTask task, string parameter, string text)
    {
        if (task.FindParameter(parameter) is not null)
        {
            context.History.Execute(new SetParameterCommand(context.Document, task, parameter, [new QscStringLiteral(text)]));
        }
    }

    private static string Read(MissionTask task, string parameter) =>
        task.FindParameter(parameter) is { Arguments: [QscStringLiteral { Value: var text }] } ? text : string.Empty;

    [GeneratedRegex(@"^\s*EditVariable_(\d+)\.nValue\s*$")]
    private static partial Regex LatchRead();

    [GeneratedRegex(@"StatusMessage_(\d+)\.nTicksSinceFinishedDisplay")]
    private static partial Regex MessageShown();
}
