using System.Globalization;
using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.MapLogic;

/// <summary>A map-logic task's volume: boxes, each relative to the task's position, in level units.</summary>
/// <remarks>
/// Kept as text, box by box split by <c>|</c>, each its lowest corner then its highest: <c>-64 -64 0 64 64 72 | …</c>. A
/// trigger made of a brush that is not a box keeps the box round it.
/// </remarks>
public sealed class MapVolume
{
    private readonly (Vector3d Min, Vector3d Max)[] _boxes;

    /// <summary>Initializes a new instance of the <see cref="MapVolume"/> class.</summary>
    /// <param name="boxes">The boxes, relative to the task's position.</param>
    public MapVolume(IEnumerable<(Vector3d Min, Vector3d Max)> boxes)
    {
        ArgumentNullException.ThrowIfNull(boxes);
        _boxes = [.. boxes.Select(static b => (
            new Vector3d(Math.Min(b.Min.X, b.Max.X), Math.Min(b.Min.Y, b.Max.Y), Math.Min(b.Min.Z, b.Max.Z)),
            new Vector3d(Math.Max(b.Min.X, b.Max.X), Math.Max(b.Min.Y, b.Max.Y), Math.Max(b.Min.Z, b.Max.Z))))];
    }

    /// <summary>Gets a volume with no boxes, which nothing is ever in.</summary>
    public static MapVolume Empty { get; } = new([]);

    /// <summary>Gets the boxes.</summary>
    public IReadOnlyList<(Vector3d Min, Vector3d Max)> Boxes => _boxes;

    /// <summary>Gets whether it has no boxes.</summary>
    public bool IsEmpty => _boxes.Length == 0;

    /// <summary>Reads a volume as a task keeps it.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The volume; boxes that do not read are skipped.</returns>
    public static MapVolume Parse(string? text)
    {
        List<(Vector3d, Vector3d)> boxes = [];
        foreach (string entry in (text ?? string.Empty).Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string[] parts = entry.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            double[] values = new double[6];
            if (parts.Length == 6 && parts.Select((p, i) => double.TryParse(p, NumberStyles.Float, CultureInfo.InvariantCulture, out values[i])).All(static ok => ok))
            {
                boxes.Add((new Vector3d(values[0], values[1], values[2]), new Vector3d(values[3], values[4], values[5])));
            }
        }

        return new MapVolume(boxes);
    }

    /// <summary>Writes it as a task keeps it.</summary>
    /// <returns>The text.</returns>
    public string Format() => string.Join(" | ", _boxes.Select(static b => string.Join(' ', new[] { b.Min.X, b.Min.Y, b.Min.Z, b.Max.X, b.Max.Y, b.Max.Z }
        .Select(static v => v.ToString("0.###", CultureInfo.InvariantCulture)))));

    /// <summary>Gets whether a standing body touches it.</summary>
    /// <param name="origin">The task's position, in the units the boxes are in.</param>
    /// <param name="feet">The body's feet, in the same units.</param>
    /// <param name="height">How tall the body is.</param>
    /// <param name="radius">How wide round its middle.</param>
    /// <returns><see langword="true"/> when any box overlaps the body's upright column.</returns>
    public bool Touches(Vector3d origin, Vector3d feet, double height, double radius)
    {
        foreach ((Vector3d min, Vector3d max) in _boxes)
        {
            Vector3d lo = origin + min, hi = origin + max;
            if (feet.X + radius >= lo.X && feet.X - radius <= hi.X
                && feet.Y + radius >= lo.Y && feet.Y - radius <= hi.Y
                && feet.Z + height >= lo.Z && feet.Z <= hi.Z)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets how far along a ray it is first met, or <see langword="null"/>.</summary>
    /// <param name="origin">The task's position.</param>
    /// <param name="from">Where the ray starts.</param>
    /// <param name="direction">Which way it goes, unit length.</param>
    /// <param name="reach">How far it goes.</param>
    /// <returns>The distance, or <see langword="null"/> when the ray misses every box within its reach.</returns>
    public double? Hit(Vector3d origin, Vector3d from, Vector3d direction, double reach)
    {
        double? best = null;
        foreach ((Vector3d min, Vector3d max) in _boxes)
        {
            double near = 0, far = reach;
            bool hit = true;
            for (int axis = 0; axis < 3 && hit; axis++)
            {
                double o = Component(from, axis), d = Component(direction, axis);
                double lo = Component(origin + min, axis), hi = Component(origin + max, axis);
                if (Math.Abs(d) < 1e-12)
                {
                    hit = o >= lo && o <= hi;
                    continue;
                }

                double t1 = (lo - o) / d, t2 = (hi - o) / d;
                near = Math.Max(near, Math.Min(t1, t2));
                far = Math.Min(far, Math.Max(t1, t2));
                hit = near <= far;
            }

            if (hit && (best is null || near < best))
            {
                best = near;
            }
        }

        return best;
    }

    private static double Component(Vector3d v, int axis) => axis == 0 ? v.X : axis == 1 ? v.Y : v.Z;
}
