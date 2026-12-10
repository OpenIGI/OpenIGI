using System.Text.Json.Nodes;
using OpenIGI.Editor.Core.Graphs;
using OpenIGI.Editor.Core.Graphs.Exec;
using OpenIGI.Editor.Core.Missions;
using OpenIGI.Editor.Core.Rules;
using static OpenIGI.Editor.Automation.ToolSchema;

namespace OpenIGI.Editor.Automation.Tools;

/// <summary>
/// The mission's logic as rules: when a condition becomes true, do steps in order. Rules are kept beside the mission and written
/// into it as the game's own tasks when it is saved.
/// </summary>
internal static class RuleTools
{
    private const string Group = "logic";

    private const string StepHelp =
        "A step is one of: {\"call\": \"<script call>\"} (e.g. \"Objective_12.complete()\" or a native call); {\"wait\": <seconds>}; "
        + "{\"if\": \"<condition>\", \"then\": [steps], \"else\": [steps]}; {\"drive\": \"<object ref>\", \"pin\": \"<condition parameter>\"} which makes that task's condition hold (e.g. a cutscene's Run, an alarm's trigger).";

    /// <summary>Gets the tools.</summary>
    /// <returns>The tools.</returns>
    public static IEnumerable<AutomationTool> All()
    {
        yield return new FunctionTool(
            "rules_list",
            Group,
            ToolEffect.Reads,
            "The mission's rules: each one's id, name, group, its 'when' condition (script text and plain words), extra conditions, whether it is on, and its steps (as JSON and in words).",
            Object(null, ("group", String("Only rules in this group."), false)),
            List);

        yield return new FunctionTool(
            "rule_set",
            Group,
            ToolEffect.Edits,
            "Adds a rule, or replaces the rule with the same 'id'. 'when' is a script condition, e.g. \"Objective_12.isCompleted\", \"HumanPlayer_0.isInArea(...)\", \"HumanSoldier_40.isDead\". " + StepHelp
            + " Check the result with rules_check before saving.",
            Object(
                null,
                ("id", String("The rule to replace (from rules_list); omit for a new rule."), false),
                ("name", String("Its name."), false),
                ("group", String("A group it is listed under."), false),
                ("when", String("The condition that starts it, as script text."), true),
                ("conditions", Array("Further conditions that must also hold.", String("A condition.")), false),
                ("enabled", Boolean("Whether it is on (default true)."), false),
                ("steps", Array("Its steps, in order.", Any("A step.")), true)),
            Set);

        yield return new FunctionTool(
            "rule_delete",
            Group,
            ToolEffect.Edits,
            "Deletes rules by id.",
            Object(null, ("ids", Array("The rules' ids.", String("An id.")), true)),
            Delete);

        yield return new FunctionTool(
            "rules_check",
            Group,
            ToolEffect.Reads,
            "Compiles the rules as saving would, without changing anything, and says what would not compile and why.",
            Object(null),
            Check);
    }

    private static GraphLayout Layout(AutomationContext context)
    {
        _ = context.Document;
        return context.Session.Logic ?? throw new ToolException("This host keeps no rules for the open mission.");
    }

    private static MissionGraph Graph(AutomationContext context) =>
        context.Session.Graph ?? throw new ToolException("The open mission's graph could not be built.");

    private static ToolOutcome List(AutomationContext context, ToolArguments arguments)
    {
        ExecLayer layer = Layout(context).Actions;
        MissionGraph graph = Graph(context);
        RuleText? words = context.Session.Vocabulary is { } vocabulary ? new RuleText(context.Document, graph, vocabulary, context.Session.MissionText) : null;
        string? only = arguments.OptionalString("group");
        JsonArray rules = [];
        foreach (Rule rule in RuleBook.Read(layer).Where(r => only is null || string.Equals(r.Group, only, StringComparison.OrdinalIgnoreCase)))
        {
            rules.Add((JsonNode)new JsonObject
            {
                ["id"] = rule.Id,
                ["name"] = rule.Name,
                ["group"] = rule.Group,
                ["when"] = rule.When,
                ["whenWords"] = words?.Condition(rule.When),
                ["conditions"] = new JsonArray([.. rule.Conditions.Select(static c => (JsonNode)JsonValue.Create(c)!)]),
                ["enabled"] = rule.IsEnabled,
                ["freeform"] = rule.IsFreeform ? true : null,
                ["steps"] = StepsJson(context, graph, words, rule.Steps),
            });
        }

        return new ToolOutcome($"{rules.Count} rule(s).", new JsonObject { ["rules"] = rules });
    }

    private static JsonArray StepsJson(AutomationContext context, MissionGraph graph, RuleText? words, IReadOnlyList<RuleStep> steps) =>
        [.. steps.Select(step =>
        {
            JsonObject json = step switch
            {
                CallStep call => new JsonObject { ["call"] = call.Call },
                WaitStep wait => new JsonObject { ["wait"] = wait.Seconds },
                IfStep block => new JsonObject
                {
                    ["if"] = block.Condition,
                    ["then"] = StepsJson(context, graph, words, block.Then),
                    ["else"] = StepsJson(context, graph, words, block.Otherwise),
                },
                DriveStep drive => new JsonObject
                {
                    ["drive"] = graph.Nodes.GetValueOrDefault(drive.Target) is TaskGraphNode node ? context.RefOf(node.Task) : drive.Target.Value,
                    ["pin"] = drive.Pin,
                },
                MacroStep macro => new JsonObject { ["macro"] = macro.Macro },
                _ => new JsonObject(),
            };
            json["id"] = step.Id;
            if (words is not null)
            {
                json["words"] = words.Step(step);
            }

            return (JsonNode)json;
        })];

    private static ToolOutcome Set(AutomationContext context, ToolArguments arguments)
    {
        GraphLayout layout = Layout(context);
        ExecLayer layer = layout.Actions;
        MissionGraph graph = Graph(context);
        IReadOnlyList<Rule> existing = RuleBook.Read(layer);
        string? id = arguments.OptionalString("id");
        Rule? old = id is null ? null : existing.FirstOrDefault(r => r.Id == id) ?? throw new ToolException($"No rule '{id}'.");

        // Ids every step can take: none of a node outside the rule (its own old steps' ids may be used again).
        HashSet<string> taken = [.. layer.Nodes.Select(static n => n.Id)];
        if (old is not null)
        {
            taken.ExceptWith(old.AllSteps().Select(static s => s.Id));
        }

        string NewId()
        {
            string next = RuleBook.NewId(layer, taken);
            taken.Add(next);
            return next;
        }

        id ??= NewId();
        IReadOnlyList<RuleStep> steps = Steps(context, graph, arguments.Json["steps"], "steps", NewId);
        Rule rule = new(id, arguments.String("when"), steps)
        {
            Name = arguments.OptionalString("name") ?? old?.Name ?? string.Empty,
            Group = arguments.OptionalString("group") ?? old?.Group,
            IsEnabled = !arguments.Has("enabled") || arguments.Boolean("enabled"),
            Conditions = arguments.Has("conditions") ? arguments.Strings("conditions") : old?.Conditions ?? [],
        };
        ExecLayerState after;
        try
        {
            after = RuleBook.With(layer, rule);
        }
        catch (ArgumentException error)
        {
            throw new ToolException($"The rule could not be written: {error.Message}");
        }

        context.History.Execute(new SetActionsCommand(old is null ? "Add Rule" : "Change Rule", layout, ExecLayerState.Of(layer), after));
        IReadOnlyList<string> problems = ScriptReferences.Problems(context, Texts(context, graph, rule));
        JsonObject result = new() { ["id"] = id };
        if (problems.Count > 0)
        {
            result["warnings"] = new JsonArray([.. problems.Select(static p => (JsonNode)JsonValue.Create(p)!)]);
        }

        return new ToolOutcome(
            $"{(old is null ? "Added" : "Changed")} the rule {id}." + (problems.Count > 0 ? $" Check its names: {string.Join(" ", problems)}" : string.Empty),
            result);
    }

    // A rule's script texts: its conditions, and its steps' calls and conditions (read off their JSON).
    private static IEnumerable<string> Texts(AutomationContext context, MissionGraph graph, Rule rule) =>
        [rule.When, .. rule.Conditions, StepsJson(context, graph, null, rule.Steps).ToJsonString()];

    private static List<RuleStep> Steps(AutomationContext context, MissionGraph graph, JsonNode? node, string where, Func<string> newId)
    {
        if (node is null)
        {
            return [];
        }

        if (node is not JsonArray list)
        {
            throw new ToolException($"'{where}' is a list of steps. {StepHelp}");
        }

        List<RuleStep> steps = [];
        int i = 0;
        foreach (JsonNode? item in list)
        {
            string here = $"{where}[{i++}]";
            if (item is not JsonObject spec)
            {
                throw new ToolException($"'{here}' is not a step. {StepHelp}");
            }

            ToolArguments step = new(spec);
            steps.Add(
                step.Has("call") ? new CallStep(newId(), step.String("call"))
                : step.Has("wait") ? new WaitStep(newId(), Math.Max(0, step.Number("wait")))
                : step.Has("if") ? new IfStep(newId(), step.String("if"), Steps(context, graph, spec["then"], here + ".then", newId), Steps(context, graph, spec["else"], here + ".else", newId))
                : step.Has("drive") ? Drive(context, graph, step, newId)
                : throw new ToolException($"'{here}' is no step this knows. {StepHelp}"));
        }

        return steps;
    }

    private static DriveStep Drive(AutomationContext context, MissionGraph graph, ToolArguments step, Func<string> newId)
    {
        MissionTask task = context.Resolve(step.String("drive"));
        string pin = step.String("pin");
        GraphNodeKey key = graph.Nodes.FirstOrDefault(n => n.Value is TaskGraphNode node && ReferenceEquals(node.Task, task)).Key;
        if (key.Value is null)
        {
            throw new ToolException($"{context.RefOf(task)} is not in the mission's graph.");
        }

        if (task.FindParameter(pin) is null)
        {
            throw new ToolException($"{context.RefOf(task)} ({task.TypeName}) has no parameter '{pin}'; task_type lists its parameters.");
        }

        return new DriveStep(newId(), key, pin);
    }

    private static ToolOutcome Delete(AutomationContext context, ToolArguments arguments)
    {
        GraphLayout layout = Layout(context);
        ExecLayer layer = layout.Actions;
        ExecLayerState before = ExecLayerState.Of(layer);
        ExecLayer working = new();
        before.Into(working);
        int removed = 0;
        foreach (string id in arguments.Strings("ids"))
        {
            if (RuleBook.Read(working).All(r => r.Id != id))
            {
                throw new ToolException($"No rule '{id}'.");
            }

            RuleBook.Without(working, id).Into(working);
            removed++;
        }

        context.History.Execute(new SetActionsCommand("Delete Rules", layout, before, ExecLayerState.Of(working)));
        return new ToolOutcome($"Deleted {removed} rule(s).");
    }

    private static ToolOutcome Check(AutomationContext context, ToolArguments arguments)
    {
        ExecLayer layer = Layout(context).Actions;
        if (layer.Nodes.Count == 0)
        {
            return new ToolOutcome("There are no rules to compile.", new JsonObject { ["ok"] = true });
        }

        try
        {
            ExecLayer flat = ExecMacroExpander.Expand(layer, new Dictionary<string, ExecMacro>(StringComparer.Ordinal));
            MissionGraph graph = Graph(context);
            LoweredLayer lowered = ExecLayerCompiler.Lower(flat, context.Document, graph, context.Session.Vocabulary);
            IReadOnlyList<string> problems = ScriptReferences.Problems(context, RuleBook.Read(layer).SelectMany(r => Texts(context, graph, r)));
            return problems.Count == 0
                ? new ToolOutcome($"The rules compile into {lowered.Tasks.Count} task(s).", new JsonObject { ["ok"] = true })
                : new ToolOutcome(
                    $"The rules compile into {lowered.Tasks.Count} task(s), but name things wrongly: {string.Join(" ", problems)}",
                    new JsonObject { ["ok"] = false, ["problems"] = new JsonArray([.. problems.Select(static p => (JsonNode)JsonValue.Create(p)!)]) });
        }
        catch (ExecLayerException error)
        {
            return new ToolOutcome($"The rules do not compile: {error.Message}", new JsonObject { ["ok"] = false, ["error"] = error.Message });
        }
    }
}
