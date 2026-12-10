using System.Text.Json.Nodes;
using OpenIGI.Core.Numerics;
using OpenIGI.Editor.Core.Missions;

namespace OpenIGI.Editor.Automation.Tools;

/// <summary>How the tools write a mission object: one shape everywhere, so a model learns it once.</summary>
public static class ObjectJson
{
    /// <summary>Writes an object in brief: what it is, where it is, what it belongs to.</summary>
    /// <param name="context">What names the objects.</param>
    /// <param name="task">The object.</param>
    /// <returns>The JSON.</returns>
    public static JsonObject Brief(AutomationContext context, MissionTask task)
    {
        JsonObject json = new()
        {
            ["ref"] = context.RefOf(task),
            ["type"] = task.TypeName,
            ["label"] = task.Label,
        };
        if (task.Id >= 0)
        {
            json["id"] = task.Id;
        }

        if (TaskPlacement.PositionMetres(task) is { } at)
        {
            json["position"] = Metres(at);
        }

        if (task.Parent is { } parent)
        {
            json["parent"] = context.RefOf(parent);
        }

        if (task.Children.Count > 0)
        {
            json["children"] = task.Children.Count;
        }

        return json;
    }

    /// <summary>Writes an object in full: its brief, every parameter with its unit, and its children in brief.</summary>
    /// <param name="context">What names the objects.</param>
    /// <param name="task">The object.</param>
    /// <returns>The JSON.</returns>
    public static JsonObject Full(AutomationContext context, MissionTask task)
    {
        JsonObject json = Brief(context, task);
        JsonObject parameters = [];
        foreach (MissionParameter parameter in task.Parameters)
        {
            parameters[parameter.Name] = new JsonObject
            {
                ["value"] = ParameterCodec.Read(parameter),
                ["unit"] = ParameterCodec.UnitOf(parameter.Declaration),
                ["type"] = parameter.Declaration.TypeName,
            };
        }

        json["parameters"] = parameters;
        if (task.UnnamedArguments is { } raw)
        {
            json["rawValues"] = string.Join(", ", raw.Select(Scripting.Qsc.QscPrinter.Print));
            json["note"] = "This type is not declared to fit its values, so they are kept as written and cannot be set by name.";
        }

        if (task.Children.Count > 0)
        {
            json["childList"] = new JsonArray([.. task.Children.Take(50).Select(c => (JsonNode)Brief(context, c))]);
        }

        return json;
    }

    /// <summary>Writes a point in metres, rounded to the millimetre.</summary>
    /// <param name="at">The point.</param>
    /// <returns>The JSON.</returns>
    public static JsonArray Metres(Vector3d at) => [Math.Round(at.X, 3), Math.Round(at.Y, 3), Math.Round(at.Z, 3)];
}
