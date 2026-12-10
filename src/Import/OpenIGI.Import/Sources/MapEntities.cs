using System.Globalization;
using System.Text;
using OpenIGI.Core.Numerics;

namespace OpenIGI.Import.Sources;

/// <summary>One entity of a map's entity lump: its keys and values, as the map wrote them.</summary>
/// <param name="Keys">Its keys, case-insensitive; a repeated key keeps its first value, as the games do.</param>
public sealed record MapEntity(IReadOnlyDictionary<string, string> Keys)
{
    /// <summary>Gets the entity's class.</summary>
    public string ClassName => Get("classname") ?? string.Empty;

    /// <summary>Gets a key's value.</summary>
    /// <param name="key">The key.</param>
    /// <returns>Its value, or <see langword="null"/>.</returns>
    public string? Get(string key) => Keys.TryGetValue(key, out string? value) ? value : null;

    /// <summary>Gets a key's whole number.</summary>
    /// <param name="key">The key.</param>
    /// <param name="fallback">What an absent or unreadable value gives.</param>
    /// <returns>The number.</returns>
    public int Int(string key, int fallback = 0) =>
        Get(key) is { } text && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) ? (int)value : fallback;

    /// <summary>Gets a key's number.</summary>
    /// <param name="key">The key.</param>
    /// <param name="fallback">What an absent or unreadable value gives.</param>
    /// <returns>The number.</returns>
    public double Number(string key, double fallback = 0) => Numbers(key) is [double value, ..] ? value : fallback;

    /// <summary>Gets a key's numbers, separated by spaces.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The numbers; empty when absent.</returns>
    public double[] Numbers(string key) =>
        Get(key) is { } text
            ? [.. text.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(static t => double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : 0)]
            : [];

    /// <summary>Gets a key's three numbers as a point.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The point, or <see langword="null"/> when the key does not hold three numbers.</returns>
    public Vector3d? Point(string key) => Numbers(key) is [double x, double y, double z, ..] ? new Vector3d(x, y, z) : null;

    /// <summary>Gets which way the entity faces, in degrees about Z: its <c>angles</c> yaw, else its <c>angle</c>.</summary>
    public double Yaw => Numbers("angles") is [_, double yaw, ..] ? yaw : Numbers("angle") is [double angle, ..] ? angle : 0;
}

/// <summary>Reads a map's entity lump: the text both Half-Life's and Source's maps keep their entities in.</summary>
/// <remarks>
/// <c>{ "key" "value" ... }</c> blocks, one an entity. Values are quoted and may hold anything but a quote; a block may be cut
/// short by the end of the lump, as a damaged map's is, and is then kept as far as it got.
/// </remarks>
public static class MapEntityText
{
    /// <summary>Reads the entities.</summary>
    /// <param name="lump">The lump's bytes, Latin-1, maybe NUL-terminated.</param>
    /// <returns>The entities, in the lump's order.</returns>
    public static IReadOnlyList<MapEntity> Read(ReadOnlySpan<byte> lump)
    {
        string text = Encoding.Latin1.GetString(lump);
        List<MapEntity> entities = [];
        Dictionary<string, string>? current = null;
        string? key = null;
        int i = 0;
        while (i < text.Length)
        {
            char c = text[i];
            if (c == '{')
            {
                current = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                key = null;
                i++;
            }
            else if (c == '}')
            {
                if (current is not null)
                {
                    entities.Add(new MapEntity(current));
                }

                current = null;
                i++;
            }
            else if (c == '"')
            {
                int end = text.IndexOf('"', i + 1);
                if (end < 0)
                {
                    break;
                }

                string token = text[(i + 1)..end];
                i = end + 1;
                if (current is null)
                {
                    continue;
                }

                if (key is null)
                {
                    key = token;
                }
                else
                {
                    current.TryAdd(key, token);
                    key = null;
                }
            }
            else
            {
                i++;
            }
        }

        if (current is { Count: > 0 })
        {
            entities.Add(new MapEntity(current));
        }

        return entities;
    }
}
