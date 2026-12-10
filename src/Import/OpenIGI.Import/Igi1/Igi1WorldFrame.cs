using OpenIGI.Core.Numerics;

namespace OpenIGI.Import.Igi1;

/// <summary>Where an imported map stands in a Project I.G.I. level: its metres turned into the level's world units.</summary>
/// <remarks>
/// <para>
/// Both frames are right-handed with Z up, so nothing is mirrored: a point is scaled to units and moved. Facings differ only in
/// where nought is -- a source map's yaw nought looks along +X, Project I.G.I.'s Gamma nought along +Y (a player of Gamma g
/// walks along <c>(-sin g, cos g)</c>) -- so a Gamma is the yaw less a right angle.
/// </para>
/// <para>
/// The map is lifted clear of the level's own ground: its lowest point stands <see cref="Igi1ImportOptions.ClearanceMetres"/>
/// above where the level starts its player, which is on that ground. Placement takes the highest floor under a spawn, object
/// or terrain alike, so players stand on the map; the ground far below is out of bounds and lies under fog.
/// </para>
/// </remarks>
/// <param name="OriginUnits">Where the map's frame origin lands, in world units.</param>
public readonly record struct Igi1WorldFrame(Vector3d OriginUnits)
{
    /// <summary>Engine units in a metre.</summary>
    public const double UnitsPerMetre = WorldUnits.PerMetre;

    /// <summary>Gets the frame that lifts a map clear of a level's ground.</summary>
    /// <param name="playerStartUnits">Where the level starts its player, in world units.</param>
    /// <param name="mapMin">The map's lowest corner, in metres.</param>
    /// <param name="mapMax">The map's highest corner, in metres.</param>
    /// <param name="clearanceMetres">How far above the player start the map's lowest point stands.</param>
    /// <returns>The frame, the map centred over the player start.</returns>
    public static Igi1WorldFrame Above(Vector3d playerStartUnits, Vector3d mapMin, Vector3d mapMax, double clearanceMetres)
    {
        Vector3d centre = (mapMin + mapMax) * 0.5;
        return new Igi1WorldFrame(new Vector3d(
            playerStartUnits.X - (centre.X * UnitsPerMetre),
            playerStartUnits.Y - (centre.Y * UnitsPerMetre),
            playerStartUnits.Z + ((clearanceMetres - mapMin.Z) * UnitsPerMetre)));
    }

    /// <summary>Gets a map point in world units.</summary>
    /// <param name="metres">The point, in the map's metres.</param>
    /// <returns>The point, in world units.</returns>
    public Vector3d ToUnits(Vector3d metres) => OriginUnits + (metres * UnitsPerMetre);

    /// <summary>Gets a Project I.G.I. Gamma from a source map's yaw.</summary>
    /// <param name="yawDegrees">The yaw: nought along +X, counter-clockwise seen from above.</param>
    /// <returns>The Gamma, in degrees in [0, 360).</returns>
    public static double GammaDegrees(double yawDegrees)
    {
        double gamma = (yawDegrees - 90.0) % 360.0;
        return gamma < 0 ? gamma + 360.0 : gamma;
    }
}
