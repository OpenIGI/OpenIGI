using System.Text.Json.Nodes;
using OpenIGI.Core.Numerics;
using OpenIGI.Editor.Core.Missions;
using OpenIGI.Engine.Tasks;
using OpenIGI.Scripting.Qsc;

namespace OpenIGI.Editor.Automation;

/// <summary>
/// A task parameter as JSON a model reads and writes, in the units a person thinks in: positions in metres, rotations and
/// headings in degrees, colours as three numbers 0–1, flags as true/false, text as strings. A value the script writes as an
/// expression rather than a constant is given as <c>{"expr": "..."}</c> in QSC, and may be set the same way.
/// </summary>
public static class ParameterCodec
{
    private const double DegreesPerRadian = 180.0 / Math.PI;

    // Parameters that hold a size in the world (an area's or a sound zone's box), read and written in metres like a position.
    private static bool IsSize(TaskParameterDeclaration declaration) =>
        declaration.Type is ScriptParamType.Real32x3 or ScriptParamType.Real64x3 && declaration.Name == "Dimensions";

    /// <summary>Gets the unit a parameter is read and written in, for a model to know what the numbers mean.</summary>
    /// <param name="declaration">The parameter's declaration.</param>
    /// <returns>The unit, such as <c>metres [x east, y north, z up]</c>.</returns>
    public static string UnitOf(TaskParameterDeclaration declaration)
    {
        ArgumentNullException.ThrowIfNull(declaration);
        if (IsSize(declaration))
        {
            return "metres [x, y, z]: the size of its box";
        }

        return declaration.Type switch
        {
            ScriptParamType.ObjectPos => "metres [x east, y north, z up]",
            ScriptParamType.Real32x9 => "degrees [about x, about y, about z]",
            ScriptParamType.Angle => "degrees (stored as radians)",
            ScriptParamType.Degrees => "degrees",
            ScriptParamType.Rgb => "colour [r, g, b] 0..1",
            ScriptParamType.Bool8 or ScriptParamType.PushButton => "true/false",
            ScriptParamType.Int32 or ScriptParamType.Int16 or ScriptParamType.EnumInt32 or ScriptParamType.Bitfield => "integer",
            ScriptParamType.Real32 or ScriptParamType.Real64 or ScriptParamType.EnumReal32 or ScriptParamType.RangeReal32 => "number (a length is in world units, 4096 a metre)",
            ScriptParamType.Real32x3 or ScriptParamType.Real64x3 => "three numbers (lengths are in world units, 4096 a metre)",
            ScriptParamType.Quat32 => "quaternion [x, y, z, w]",
            ScriptParamType.LevelExpression => "level expression text",
            _ when IsText(declaration.Type) => "text",
            _ => "values",
        };
    }

    /// <summary>Reads a parameter.</summary>
    /// <param name="parameter">The parameter.</param>
    /// <returns>Its value.</returns>
    public static JsonNode? Read(MissionParameter parameter)
    {
        ArgumentNullException.ThrowIfNull(parameter);
        ScriptParamType? type = parameter.Declaration.Type;
        if (parameter.Arguments.Count == 1 && parameter.Arguments[0] is QscStringLiteral literal)
        {
            return literal.Value;
        }

        if (type is ScriptParamType.Bool8 or ScriptParamType.PushButton && parameter.Arguments.Count == 1 && ScriptValues.TryGetBool(parameter.Arguments[0], out bool flag))
        {
            return flag;
        }

        if (!parameter.TryGetNumbers(out double[] values))
        {
            return new JsonObject { ["expr"] = string.Join(", ", parameter.Arguments.Select(QscPrinter.Print)) };
        }

        double[] shown = type switch
        {
            _ when IsSize(parameter.Declaration) => [.. values.Select(WorldUnits.ToMetres)],
            ScriptParamType.ObjectPos => [.. values.Select(WorldUnits.ToMetres)],
            ScriptParamType.Real32x9 or ScriptParamType.Angle => [.. values.Select(static r => r * DegreesPerRadian)],
            _ => values,
        };
        return shown.Length == 1 ? Round(shown[0]) : new JsonArray([.. shown.Select(static v => (JsonNode)Round(v))]);
    }

    /// <summary>Makes a parameter's new arguments from a value, without changing the parameter.</summary>
    /// <param name="parameter">The parameter.</param>
    /// <param name="value">The value, in the units <see cref="UnitOf"/> gives.</param>
    /// <returns>The arguments.</returns>
    /// <exception cref="ToolException">The value does not fit the parameter.</exception>
    public static IReadOnlyList<QscExpression> Write(MissionParameter parameter, JsonNode? value)
    {
        ArgumentNullException.ThrowIfNull(parameter);
        string name = parameter.Name;
        if (value is JsonObject { } expression && expression["expr"]?.GetValue<string>() is { } source)
        {
            return ParseExpressions(name, source, parameter.Arguments.Count);
        }

        if (value is JsonValue text && text.TryGetValue(out string? s) && (IsText(parameter.Declaration.Type) || parameter.Arguments is [QscStringLiteral]))
        {
            return [new QscStringLiteral(s)];
        }

        double[] given = ToolArguments.Numbers(value, name);
        double[] stored = parameter.Declaration.Type switch
        {
            _ when IsSize(parameter.Declaration) => [.. given.Select(WorldUnits.FromMetres)],
            ScriptParamType.ObjectPos => [.. given.Select(WorldUnits.FromMetres)],
            ScriptParamType.Real32x9 or ScriptParamType.Angle => [.. given.Select(static d => d / DegreesPerRadian)],
            _ => given,
        };
        if (stored.Length != parameter.Arguments.Count)
        {
            throw new ToolException($"'{name}' takes {parameter.Arguments.Count} value(s) ({UnitOf(parameter.Declaration)}), not {stored.Length}.");
        }

        return parameter.WithNumbers(stored);
    }

    private static QscExpression[] ParseExpressions(string name, string source, int count)
    {
        try
        {
            QscExpression[] parsed = count == 1 ? [QscParser.ParseExpression(source)] : [.. SplitTopLevel(source).Select(QscParser.ParseExpression)];
            return parsed.Length == count ? parsed : throw new ToolException($"'{name}' takes {count} expression(s), separated by commas.");
        }
        catch (QscParseException error)
        {
            throw new ToolException($"'{name}': {error.Message}");
        }
    }

    // Commas outside brackets and quotes separate a multi-value parameter's expressions.
    private static IEnumerable<string> SplitTopLevel(string source)
    {
        int depth = 0;
        bool quoted = false;
        int start = 0;
        for (int i = 0; i < source.Length; i++)
        {
            char c = source[i];
            if (c == '"' && (i == 0 || source[i - 1] != '\\'))
            {
                quoted = !quoted;
            }
            else if (!quoted && c is '(' or '[')
            {
                depth++;
            }
            else if (!quoted && c is ')' or ']')
            {
                depth--;
            }
            else if (!quoted && depth == 0 && c == ',')
            {
                yield return source[start..i];
                start = i + 1;
            }
        }

        yield return source[start..];
    }

    private static bool IsText(ScriptParamType? type) => type is ScriptParamType.VarString or ScriptParamType.String16 or ScriptParamType.String32
        or ScriptParamType.String256 or ScriptParamType.EnumString16 or ScriptParamType.EnumString32 or ScriptParamType.EnumString256
        or ScriptParamType.ScriptFile or ScriptParamType.LevelExpression or ScriptParamType.QTaskNote or ScriptParamType.DropDownCombo;

    private static double Round(double value) => Math.Round(value, 4);
}
