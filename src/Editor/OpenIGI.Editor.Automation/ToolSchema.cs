using System.Text.Json.Nodes;

namespace OpenIGI.Editor.Automation;

/// <summary>Builds the JSON Schemas tools describe their arguments with, so each tool states its shape in a few lines.</summary>
public static class ToolSchema
{
    /// <summary>A string.</summary>
    /// <param name="description">What to give.</param>
    /// <param name="choices">The only values allowed, or none for any.</param>
    /// <returns>The schema.</returns>
    public static JsonObject String(string description, params string[] choices)
    {
        JsonObject schema = new() { ["type"] = "string", ["description"] = description };
        if (choices.Length > 0)
        {
            schema["enum"] = new JsonArray([.. choices.Select(static c => (JsonNode)c)]);
        }

        return schema;
    }

    /// <summary>A number.</summary>
    /// <param name="description">What to give, with its unit.</param>
    /// <returns>The schema.</returns>
    public static JsonObject Number(string description) => new() { ["type"] = "number", ["description"] = description };

    /// <summary>A whole number.</summary>
    /// <param name="description">What to give.</param>
    /// <returns>The schema.</returns>
    public static JsonObject Integer(string description) => new() { ["type"] = "integer", ["description"] = description };

    /// <summary>A true or false.</summary>
    /// <param name="description">What it switches.</param>
    /// <returns>The schema.</returns>
    public static JsonObject Boolean(string description) => new() { ["type"] = "boolean", ["description"] = description };

    /// <summary>Three numbers: a point or a set of angles.</summary>
    /// <param name="description">What to give, with its unit and axes.</param>
    /// <returns>The schema.</returns>
    public static JsonObject Vector3(string description) => new()
    {
        ["type"] = "array",
        ["description"] = description,
        ["items"] = new JsonObject { ["type"] = "number" },
        ["minItems"] = 3,
        ["maxItems"] = 3,
    };

    /// <summary>A list.</summary>
    /// <param name="description">What to give.</param>
    /// <param name="items">Each item's schema.</param>
    /// <returns>The schema.</returns>
    public static JsonObject Array(string description, JsonObject items) => new() { ["type"] = "array", ["description"] = description, ["items"] = Own(items) };

    /// <summary>Any JSON value: a parameter's value, whose shape depends on its type.</summary>
    /// <param name="description">What to give.</param>
    /// <returns>The schema.</returns>
    public static JsonObject Any(string description) => new() { ["description"] = description };

    /// <summary>An object of named properties.</summary>
    /// <param name="description">What it is, or <see langword="null"/>.</param>
    /// <param name="properties">Each property: its name, its schema and whether it must be given.</param>
    /// <returns>The schema.</returns>
    public static JsonObject Object(string? description, params (string Name, JsonObject Schema, bool Required)[] properties)
    {
        JsonObject props = [];
        JsonArray required = [];
        foreach ((string name, JsonObject schema, bool isRequired) in properties)
        {
            props[name] = Own(schema);
            if (isRequired)
            {
                required.Add((JsonNode)name);
            }
        }

        JsonObject result = new() { ["type"] = "object", ["properties"] = props };
        if (description is not null)
        {
            result["description"] = description;
        }

        if (required.Count > 0)
        {
            result["required"] = required;
        }

        return result;
    }

    /// <summary>An object whose properties are any names, each of one schema: a map of parameter names to values.</summary>
    /// <param name="description">What it is.</param>
    /// <param name="values">Each value's schema.</param>
    /// <returns>The schema.</returns>
    public static JsonObject Map(string description, JsonObject values) => new()
    {
        ["type"] = "object",
        ["description"] = description,
        ["additionalProperties"] = values,
    };

    /// <summary>The usual way to name one object of the mission.</summary>
    /// <param name="description">Which object, in the tool's terms.</param>
    /// <returns>The schema.</returns>
    public static JsonObject ObjectRef(string description = "The object: \"#<script id>\", \"@<handle>\" as listed by objects_find, or its exact label when that is unique.") =>
        String(description);

    // A schema shared between tools is copied where it is used again: a JSON node has one parent.
    private static JsonObject Own(JsonObject schema) => schema.Parent is null ? schema : (JsonObject)schema.DeepClone();
}
