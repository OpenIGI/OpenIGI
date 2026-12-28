using System.Text.Json.Nodes;
using OpenIGI.Editor.Core.Missions;
using static OpenIGI.Editor.Automation.ToolSchema;

namespace OpenIGI.Editor.Automation.Tools;

/// <summary>What can be built with: the task types the mission declares and the models the level has.</summary>
public static class CatalogueTools
{
    private const string Group = "catalogue";

    /// <summary>Gets the tools.</summary>
    /// <returns>The tools.</returns>
    public static IEnumerable<AutomationTool> All()
    {
        yield return new FunctionTool(
            "task_types",
            Group,
            ToolEffect.Reads,
            "Every task type the open mission declares (only these can be made in it), how many of each it has, and whether each is placed in the world. Use task_type for one type's parameters.",
            Object(null, ("filter", String("Only types whose name contains this."), false)),
            static (c, a) =>
            {
                MissionDocument document = c.Document;
                string? filter = a.OptionalString("filter");
                Dictionary<string, int> counts = document.EnumerateTasks().GroupBy(static t => t.TypeName).ToDictionary(static g => g.Key, static g => g.Count());
                JsonArray types = [.. document.Declarations.Values
                    .Where(d => filter is null || d.TypeName.Contains(filter, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(static d => d.TypeName, StringComparer.Ordinal)
                    .Select(d => (JsonNode)new JsonObject
                    {
                        ["type"] = d.TypeName,
                        ["count"] = counts.GetValueOrDefault(d.TypeName),
                        ["placed"] = d.Parameters.Any(static p => p.Type == Engine.Tasks.ScriptParamType.ObjectPos || p.Name == "Position"),
                        ["parameters"] = d.Parameters.Count,
                    })];
                return new ToolOutcome($"{types.Count} declared type(s).", new JsonObject { ["types"] = types });
            });

        yield return new FunctionTool(
            "task_type",
            Group,
            ToolEffect.Reads,
            "Describes a task, its parameters and units, the fields this game exports to scripts, and up to three examples from the mission.",
            Object(null, ("type", String("The type's name."), true)),
            static (c, a) =>
            {
                MissionDocument document = c.Document;
                string name = a.String("type");
                TaskDeclaration declaration = document.Declarations.GetValueOrDefault(name)
                    ?? document.Declarations.Values.FirstOrDefault(d => d.TypeName.Equals(name, StringComparison.OrdinalIgnoreCase))
                    ?? throw new ToolException($"This mission declares no type '{name}'; see task_types.");
                TaskNodeDefinition definition = TaskCatalogue.Describe(declaration, c.Session.Vocabulary ?? new());
                JsonArray parameters = [.. declaration.Parameters.Select((p, index) => (JsonNode)new JsonObject
                {
                    ["name"] = p.Name,
                    ["type"] = p.TypeName,
                    ["unit"] = ParameterCodec.UnitOf(p),
                    ["help"] = definition.Inputs[index].Help,
                })];
                JsonArray fields = [.. definition.Outputs.Select(static field => (JsonNode)new JsonObject
                {
                    ["name"] = field.Name,
                    ["type"] = field.Type.ToString(),
                    ["help"] = field.Help,
                })];
                JsonArray examples = [.. document.EnumerateTasks().Where(t => t.TypeName == declaration.TypeName).Take(3).Select(t => (JsonNode)ObjectJson.Full(c, t))];
                return new ToolOutcome(
                    $"{declaration.TypeName}: {parameters.Count} parameter(s).",
                    new JsonObject
                    {
                        ["type"] = declaration.TypeName,
                        ["help"] = definition.Help,
                        ["parameters"] = parameters,
                        ["fields"] = fields,
                        ["examples"] = examples,
                    });
            });

        yield return new FunctionTool(
            "models_find",
            Group,
            ToolEffect.Reads,
            "Models the level can place, by a part of their name (the 'Model' parameter of a building or prop takes one of these names), with their size in metres where known.",
            Object(
                null,
                ("filter", String("A part of the name (any case); leave out for all."), false),
                ("limit", Integer("At most this many (default 200)."), false)),
            static (c, a) =>
            {
                string? filter = a.OptionalString("filter");
                int limit = a.OptionalInteger("limit") ?? 200;
                List<string> names = [.. c.World.ModelNames.Where(n => filter is null || n.Contains(filter, StringComparison.OrdinalIgnoreCase))];
                JsonArray models = [.. names.Take(limit).Select(n => (JsonNode)ModelJson(c, n))];
                return new ToolOutcome(
                    names.Count == 0 && c.World.ModelNames.Count == 0 ? "This host cannot list the level's models." : $"{names.Count} model(s).",
                    new JsonObject { ["total"] = names.Count, ["models"] = models });
            });
    }

    private static JsonObject ModelJson(AutomationContext context, string name)
    {
        JsonObject json = new() { ["name"] = name };
        if (context.World.ModelBounds(name) is { } bounds)
        {
            json["size"] = ObjectJson.Metres(bounds.Max - bounds.Min);
            json["min"] = ObjectJson.Metres(bounds.Min);
            json["max"] = ObjectJson.Metres(bounds.Max);
        }

        return json;
    }
}
