using OpenIGI.Core.Numerics;
using OpenIGI.Formats.World;

namespace OpenIGI.Editor.Viewport;

/// <summary>How far a model reaches from its origin, read from its vertices.</summary>
internal static class ModelExtent
{
    /// <summary>Gets a model's smallest and largest corner, in metres from its origin.</summary>
    /// <param name="model">The model.</param>
    /// <returns>The corners, or null for a model with no vertices.</returns>
    public static (Vector3d Min, Vector3d Max)? Of(MefModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (model.Vertices.Length == 0)
        {
            return null;
        }

        Vector3f min = new(float.MaxValue, float.MaxValue, float.MaxValue);
        Vector3f max = new(float.MinValue, float.MinValue, float.MinValue);
        foreach (MefVertex vertex in model.Vertices)
        {
            Vector3f p = vertex.Position;
            min = new Vector3f(MathF.Min(min.X, p.X), MathF.Min(min.Y, p.Y), MathF.Min(min.Z, p.Z));
            max = new Vector3f(MathF.Max(max.X, p.X), MathF.Max(max.Y, p.Y), MathF.Max(max.Z, p.Z));
        }

        return (Metres(min), Metres(max));
    }

    private static Vector3d Metres(Vector3f units) =>
        new(WorldUnits.ToMetres(units.X), WorldUnits.ToMetres(units.Y), WorldUnits.ToMetres(units.Z));
}
