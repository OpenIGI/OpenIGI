using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.World;

/// <summary>The opening position used by a free camera or by a map without an authored spawn.</summary>
public static class SceneOpening
{
    /// <summary>Finds the centre of the placements without allowing distant outliers to move it.</summary>
    /// <param name="scene">The resolved world.</param>
    /// <param name="height">Additional height above the opening position, in metres.</param>
    /// <returns>The fallback in the same coordinates as the placements.</returns>
    public static Vector3d Position(WorldScene scene, float height = 0)
    {
        ArgumentNullException.ThrowIfNull(scene);
        int count = scene.Placements.Count;
        if (count == 0)
        {
            return default;
        }

        double[] xs = new double[count];
        double[] ys = new double[count];
        for (int i = 0; i < count; i++)
        {
            xs[i] = scene.Placements[i].Position.X;
            ys[i] = scene.Placements[i].Position.Y;
        }

        Array.Sort(xs);
        Array.Sort(ys);
        return new Vector3d(xs[count / 2], ys[count / 2] - 100.0, scene.GroundHeight + 25.0 + height);
    }
}
