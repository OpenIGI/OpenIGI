using OpenIGI.Core.Numerics;

namespace OpenIGI.Import.Scene;

/// <summary>What a map stands in once it is out of its own game: the sky over it, and a floor under it that ends a fall.</summary>
/// <remarks>
/// <para>
/// A map is carried over without ground of its own: nothing is drawn, lit or collided under it. A level with no ground is
/// otherwise taken to be underground and lit without a sun, so a map open to the sky says so with a sky part.
/// </para>
/// <para>
/// Its own game never lets a player leave the map; here a body that slips through a crack would fall for ever. A volume
/// a little under the lowest point of the map, wide of it all round and deep enough that no fall steps over it in a tick,
/// takes a body's whole health on touching it, as a fall does.
/// </para>
/// </remarks>
public static class SceneEdges
{
    /// <summary>How far under the map's lowest point the floor that ends a fall lies, in metres.</summary>
    public const double FloorDropMetres = 8;

    /// <summary>How deep that floor is, in metres.</summary>
    public const double FloorDepthMetres = 200;

    /// <summary>How far past the map's sides it reaches, in metres.</summary>
    public const double FloorMarginMetres = 50;

    /// <summary>What it takes a second, in points of a hundred: far past a whole body's health.</summary>
    public const double LethalPerSecond = 100000;

    private const int FallKind = 4;

    /// <summary>Adds the sky part, for a map with a sky, and the floor that ends a fall.</summary>
    /// <param name="scene">The scene, its world and parts read.</param>
    public static void AddSkyAndFloor(this ImportedScene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        (Vector3d min, Vector3d max) = scene.Bounds();
        Vector3d middle = (min + max) * 0.5;
        if (!string.IsNullOrEmpty(scene.Sky))
        {
            scene.Logic.Add(new ImportedLogic { Kind = LogicKind.Sky, ClassName = "sky", Name = "sky", Origin = middle });
        }

        ImportedLogic floor = new()
        {
            Kind = LogicKind.Hurt,
            ClassName = "out of bounds",
            Name = "out_of_bounds",
            Origin = new Vector3d(middle.X, middle.Y, min.Z - FloorDropMetres),
        };
        Vector3d half = ((max - min) * 0.5) + new Vector3d(FloorMarginMetres, FloorMarginMetres, 0);
        floor.Volume.Add((new Vector3d(-half.X, -half.Y, -FloorDepthMetres), new Vector3d(half.X, half.Y, 0)));
        floor.Values["Damage per second"] = LethalPerSecond;
        floor.Values["Kind"] = FallKind;
        scene.Logic.Add(floor);
    }
}
