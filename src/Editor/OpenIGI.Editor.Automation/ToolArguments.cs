using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using OpenIGI.Core.Numerics;

namespace OpenIGI.Editor.Automation;

/// <summary>A failure a model made and can correct: a missing argument, an unknown object, a value of the wrong shape.</summary>
/// <param name="message">What was wrong and, where it helps, what to do instead.</param>
public sealed class ToolException(string message) : Exception(message);

/// <summary>A tool's arguments, read by name and type, each misuse a <see cref="ToolException"/> that says what was expected.</summary>
/// <param name="json">The arguments object.</param>
public sealed class ToolArguments(JsonObject json)
{
    /// <summary>Gets the arguments as given.</summary>
    public JsonObject Json { get; } = json ?? throw new ArgumentNullException(nameof(json));

    /// <summary>Gets whether an argument was given (and is not null).</summary>
    /// <param name="name">Its name.</param>
    /// <returns>Whether it was.</returns>
    public bool Has(string name) => Json[name] is not null;

    /// <summary>Reads a required string.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The string.</returns>
    public string String(string name) => OptionalString(name) ?? throw Missing(name, "a string");

    /// <summary>Reads a string, if given.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The string, or <see langword="null"/>.</returns>
    public string? OptionalString(string name) => Json[name] switch
    {
        null => null,
        JsonValue value when value.TryGetValue(out string? text) => text,
        JsonValue value => value.ToJsonString(),
        _ => throw Wrong(name, "a string"),
    };

    /// <summary>Reads a required number.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The number.</returns>
    public double Number(string name) => OptionalNumber(name) ?? throw Missing(name, "a number");

    /// <summary>Reads a number, if given.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The number, or <see langword="null"/>.</returns>
    public double? OptionalNumber(string name) => Json[name] is null ? null : AsNumber(Json[name], name);

    /// <summary>Reads a whole number, if given.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The number, or <see langword="null"/>.</returns>
    public int? OptionalInteger(string name) => OptionalNumber(name) is { } value
        ? value == Math.Floor(value) && value is >= int.MinValue and <= int.MaxValue ? (int)value : throw Wrong(name, "a whole number")
        : null;

    /// <summary>Reads a true or false, if given.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="fallback">What it is when not given.</param>
    /// <returns>The value.</returns>
    public bool Boolean(string name, bool fallback = false) => Json[name] switch
    {
        null => fallback,
        JsonValue value when value.TryGetValue(out bool flag) => flag,
        _ => throw Wrong(name, "true or false"),
    };

    /// <summary>Reads three numbers, if given.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The vector, or <see langword="null"/>.</returns>
    public Vector3d? OptionalVector(string name)
    {
        if (Json[name] is null)
        {
            return null;
        }

        double[] values = Numbers(Json[name], name);
        return values.Length == 3 ? new Vector3d(values[0], values[1], values[2]) : throw Wrong(name, "three numbers [x, y, z]");
    }

    /// <summary>Reads a required vector of three numbers.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The vector.</returns>
    public Vector3d Vector(string name) => OptionalVector(name) ?? throw Missing(name, "three numbers [x, y, z]");

    /// <summary>Reads a list of points [x, y] in metres, if given; a third number in each is ignored.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The points, or empty.</returns>
    public IReadOnlyList<(double X, double Y)> Points(string name) => Json[name] switch
    {
        null => [],
        JsonArray list => [.. list.Select((item, i) => Point(item, $"{name}[{i}]"))],
        _ => throw Wrong(name, "a list of points [x, y]"),
    };

    /// <summary>Reads one point [x, y] in metres, if given.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The point, or <see langword="null"/>.</returns>
    public (double X, double Y)? OptionalPoint(string name) => Json[name] is { } node ? Point(node, name) : null;

    private static (double X, double Y) Point(JsonNode? node, string name)
    {
        double[] p = Numbers(node, name);
        return p.Length >= 2 ? (p[0], p[1]) : throw Wrong(name, "a point [x, y]");
    }

    /// <summary>Reads a list of strings, if given; a single string counts as a list of one.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The strings, or empty.</returns>
    public IReadOnlyList<string> Strings(string name) => Json[name] switch
    {
        null => [],
        JsonArray array => [.. array.Select((item, i) => item is JsonValue v && v.TryGetValue(out string? s) ? s : throw Wrong($"{name}[{i}]", "a string"))],
        JsonValue value when value.TryGetValue(out string? one) => [one],
        _ => throw Wrong(name, "a list of strings"),
    };

    /// <summary>Reads a list of objects, if given.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>Each object's arguments, or empty.</returns>
    public IReadOnlyList<ToolArguments> Objects(string name) => Json[name] switch
    {
        null => [],
        JsonArray array => [.. array.Select((item, i) => item is JsonObject o ? new ToolArguments(o) : throw Wrong($"{name}[{i}]", "an object"))],
        _ => throw Wrong(name, "a list of objects"),
    };

    /// <summary>Reads an object, if given.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>Its properties, or <see langword="null"/>.</returns>
    public JsonObject? OptionalObject(string name) => Json[name] switch
    {
        null => null,
        JsonObject o => o,
        _ => throw Wrong(name, "an object"),
    };

    /// <summary>Reads a value as a number.</summary>
    /// <param name="node">The value.</param>
    /// <param name="name">Its name, for the message.</param>
    /// <returns>The number.</returns>
    public static double AsNumber(JsonNode? node, string name)
    {
        if (node is JsonValue value)
        {
            if (value.TryGetValue(out double number))
            {
                return number;
            }

            if (value.TryGetValue(out bool flag))
            {
                return flag ? 1 : 0;
            }

            if (value.TryGetValue(out string? text) && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number))
            {
                return number;
            }

            if (value.GetValueKind() == JsonValueKind.Number)
            {
                return value.GetValue<double>();
            }
        }

        throw Wrong(name, "a number");
    }

    /// <summary>Reads a value as a list of numbers; a single number counts as a list of one.</summary>
    /// <param name="node">The value.</param>
    /// <param name="name">Its name, for the message.</param>
    /// <returns>The numbers.</returns>
    public static double[] Numbers(JsonNode? node, string name) => node switch
    {
        JsonArray array => [.. array.Select((item, i) => AsNumber(item, $"{name}[{i}]"))],
        JsonValue => [AsNumber(node, name)],
        _ => throw Wrong(name, "a number or a list of numbers"),
    };

    private static ToolException Missing(string name, string what) => new($"'{name}' is required: give {what}.");

    private static ToolException Wrong(string name, string what) => new($"'{name}' must be {what}.");

    /// <summary>Gets the bytes of a file given as 'path' (a file on this machine) or as 'data' (its bytes in base64).</summary>
    /// <param name="what">What the file is, for the message when neither is given (<c>a .wav file</c>).</param>
    /// <returns>The bytes.</returns>
    /// <exception cref="ToolException">Neither is given, the file is not there, or 'data' is not base64.</exception>
    public byte[] FileBytes(string what)
    {
        if (OptionalString("data") is { } base64)
        {
            try
            {
                return Convert.FromBase64String(base64);
            }
            catch (FormatException)
            {
                throw new ToolException("'data' is not base64.");
            }
        }

        return OptionalString("path") is { } path && File.Exists(path)
            ? File.ReadAllBytes(path)
            : throw new ToolException($"Give 'path' ({what}) or 'data' (its bytes in base64).");
    }
}
