using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Textures;

namespace OpenIGI.Import.Scene;

/// <summary>How a material lets what is behind it show.</summary>
public enum MaterialBlend
{
    /// <summary>Solid.</summary>
    Opaque,

    /// <summary>Holes where its alpha is clear: fences, grates, leaves.</summary>
    CutOut,

    /// <summary>Blended over what is behind it by its alpha: glass, smoke.</summary>
    Translucent,

    /// <summary>Added to what is behind it: glows, flames.</summary>
    Additive,
}

/// <summary>What a collision triangle stops.</summary>
public enum CollisionRole
{
    /// <summary>Bodies and rounds alike: a wall, a floor.</summary>
    Solid,

    /// <summary>Bodies only: an invisible wall that keeps players off a ledge but lets rounds through.</summary>
    PlayerClip,

    /// <summary>Neither; it is water, which rounds splash in and bodies wade through.</summary>
    Water,

    /// <summary>A ladder's climbable face.</summary>
    Ladder,
}

/// <summary>Which side a spawn or a zone belongs to, in the round modes' terms.</summary>
public enum TeamSide
{
    /// <summary>Either side.</summary>
    Anyone,

    /// <summary>The side that plants the bomb (Counter-Strike's terrorists).</summary>
    Attackers,

    /// <summary>The side that defends the sites (Counter-Strike's counter-terrorists).</summary>
    Defenders,
}

/// <summary>What a zone of a map is for.</summary>
public enum ZoneKind
{
    /// <summary>Where the bomb is planted.</summary>
    BombSite,

    /// <summary>Where a side may buy.</summary>
    BuyZone,

    /// <summary>Where hostages are brought.</summary>
    HostageRescue,
}

/// <summary>A picture a map's materials are drawn with.</summary>
/// <param name="Name">Its name in the source game, as a material names it.</param>
/// <param name="Image">The pixels, or <see langword="null"/> when the source game's files did not hold it.</param>
/// <param name="Normal">
/// An authored tangent-space normal map for it (red +X, green +Y up the image), or <see langword="null"/>.
/// </param>
public sealed record ImportedTexture(string Name, TextureImage? Image, TextureImage? Normal = null)
{
    /// <summary>Gets whether the source game's files did not hold the picture.</summary>
    public bool IsMissing => Image is null;
}

/// <summary>A material of a map: a texture and what the surface is.</summary>
/// <param name="Name">Its name in the source game.</param>
/// <param name="Texture">The index of its texture in <see cref="ImportedScene.Textures"/>, or -1 for none.</param>
/// <param name="Surface">What it is made of.</param>
/// <param name="Blend">How it shows what is behind it.</param>
/// <param name="IsDrawn">Whether it is seen at all; a tool texture (a clip brush's, a trigger's) is not.</param>
/// <param name="IsTwoSided">Whether both of its faces are seen.</param>
public sealed record ImportedMaterial(
    string Name,
    int Texture,
    SurfaceKind Surface,
    MaterialBlend Blend = MaterialBlend.Opaque,
    bool IsDrawn = true,
    bool IsTwoSided = false);

/// <summary>A corner of a drawn triangle.</summary>
/// <param name="Position">Where, in metres.</param>
/// <param name="Normal">The surface's outward normal there.</param>
/// <param name="U">The texture coordinate across, in whole repeats of the texture.</param>
/// <param name="V">The texture coordinate down, in whole repeats, growing down the image.</param>
public readonly record struct ImportedVertex(Vector3d Position, Vector3f Normal, float U, float V);

/// <summary>A drawn triangle.</summary>
/// <param name="A">Its first corner.</param>
/// <param name="B">Its second corner.</param>
/// <param name="C">Its third corner.</param>
/// <param name="Material">The index of its material in <see cref="ImportedScene.Materials"/>.</param>
/// <remarks>Its front is the side <c>(B − A) × (C − A)</c> points to: counter-clockwise seen from in front.</remarks>
public readonly record struct ImportedTriangle(int A, int B, int C, int Material);

/// <summary>A collision triangle.</summary>
/// <param name="A">Its first corner, in metres.</param>
/// <param name="B">Its second corner.</param>
/// <param name="C">Its third corner.</param>
/// <param name="Surface">What it is made of.</param>
/// <param name="Role">What it stops.</param>
public readonly record struct CollisionTriangle(Vector3d A, Vector3d B, Vector3d C, SurfaceKind Surface, CollisionRole Role);

/// <summary>A piece of a map's geometry: what is drawn and what is solid.</summary>
/// <param name="name">What it is, for messages.</param>
public sealed class ImportedMesh(string name)
{
    /// <summary>Gets what it is.</summary>
    public string Name { get; } = name;

    /// <summary>Gets the drawn corners.</summary>
    public List<ImportedVertex> Vertices { get; } = [];

    /// <summary>Gets the drawn triangles.</summary>
    public List<ImportedTriangle> Triangles { get; } = [];

    /// <summary>Gets the solid triangles.</summary>
    public List<CollisionTriangle> Collision { get; } = [];
}

/// <summary>A prop: a mesh of its own, placed.</summary>
/// <param name="Mesh">The index of its mesh in <see cref="ImportedScene.PropMeshes"/>, in the prop's own frame.</param>
/// <param name="Position">Where its origin stands, in metres.</param>
/// <param name="Rotation">How it is turned, its own frame to the map's.</param>
/// <param name="Scale">How much larger than its mesh it is drawn.</param>
public sealed record ImportedProp(int Mesh, Vector3d Position, Matrix3f Rotation, float Scale = 1f)
{
    /// <summary>Gets where a point of the prop's mesh stands in the map: <c>Position + Rotation · (Scale × local)</c>.</summary>
    /// <param name="local">The point, in the prop's frame.</param>
    /// <returns>The point, in the map's frame.</returns>
    public Vector3d Place(Vector3d local) => Position + Rotation.Transposed().Transform(local * Scale);
}

/// <summary>Where a player starts.</summary>
/// <param name="Feet">Where its feet are, in metres.</param>
/// <param name="YawDegrees">Which way it faces: nought along +X, growing counter-clockwise seen from above.</param>
/// <param name="Side">Its side.</param>
/// <param name="IsDeathmatch">Whether it is a free-for-all start rather than a side's.</param>
public sealed record ImportedSpawn(Vector3d Feet, double YawDegrees, TeamSide Side, bool IsDeathmatch = false);

/// <summary>A box of a map that is for something.</summary>
/// <param name="Kind">What it is for.</param>
/// <param name="Side">Whose it is.</param>
/// <param name="Min">Its lowest corner, in metres.</param>
/// <param name="Max">Its highest corner, in metres.</param>
/// <param name="Label">The name the source map gave it, if any.</param>
public sealed record ImportedZone(ZoneKind Kind, TeamSide Side, Vector3d Min, Vector3d Max, string? Label = null)
{
    /// <summary>Gets the box's centre.</summary>
    public Vector3d Centre => (Min + Max) * 0.5;
}

/// <summary>The sun a map is lit by.</summary>
/// <param name="Direction">The way towards the sun, unit length.</param>
/// <param name="Colour">Its colour, linear, each channel 0 to 1.</param>
/// <param name="Brightness">How bright, as the source game rated it.</param>
public sealed record ImportedSun(Vector3f Direction, Vector3f Colour, float Brightness);

/// <summary>
/// A map read from another game, before any title is in view: what is drawn, what is solid, and what the modes play for, in
/// metres, Z up, right-handed.
/// </summary>
public sealed class ImportedScene
{
    /// <summary>Gets or sets the map's name, as its source game names it.</summary>
    public required string Name { get; init; }

    /// <summary>Gets or sets the source game, as <c>cs16</c> or <c>css</c>.</summary>
    public required string SourceGame { get; init; }

    /// <summary>
    /// Gets or sets what the map was read from, hashed: the same on two machines exactly when both read the same files with
    /// the same reader, which is how a server and a player agree they imported the same map.
    /// </summary>
    public string Fingerprint { get; init; } = string.Empty;

    /// <summary>Gets the pictures.</summary>
    public List<ImportedTexture> Textures { get; } = [];

    /// <summary>Gets the materials.</summary>
    public List<ImportedMaterial> Materials { get; } = [];

    /// <summary>Gets the world's own geometry, in the map's frame.</summary>
    public List<ImportedMesh> World { get; } = [];

    /// <summary>Gets the props' meshes, each in its prop's frame.</summary>
    public List<ImportedMesh> PropMeshes { get; } = [];

    /// <summary>Gets the placed props.</summary>
    public List<ImportedProp> Props { get; } = [];

    /// <summary>Gets the player starts.</summary>
    public List<ImportedSpawn> Spawns { get; } = [];

    /// <summary>Gets the zones.</summary>
    public List<ImportedZone> Zones { get; } = [];

    /// <summary>Gets where hostages start.</summary>
    public List<Vector3d> Hostages { get; } = [];

    /// <summary>Gets or sets the sun, or <see langword="null"/> when the map names none.</summary>
    public ImportedSun? Sun { get; set; }

    /// <summary>Gets or sets the source map's sky name, or <see langword="null"/>.</summary>
    public string? Sky { get; set; }

    /// <summary>Gets the map's working parts: doors, traps, buttons, triggers, ladders.</summary>
    public List<ImportedLogic> Logic { get; } = [];

    /// <summary>
    /// Gets the pieces a breakable part throws when it breaks, by a name of the source game's model and piece (such as
    /// <c>metalplategibs#3</c>): each in its own frame about its middle, in metres, drawn and never solid.
    /// </summary>
    public SortedDictionary<string, ImportedMesh> Shards { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets the sounds the map's parts play, by the name the level plays them by, as the source game's wave files.</summary>
    public SortedDictionary<string, byte[]> Sounds { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets the classes of the map's working parts that are not carried over, with how many of each.</summary>
    public SortedDictionary<string, int> Unsupported { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Sets every player start down on what stands under it: the highest surface a body stands on, world or prop, within
    /// <paramref name="maxDrop"/> metres below its feet.
    /// </summary>
    /// <param name="maxDrop">How far a start may be lowered; a start with nothing that near below is left where it is.</param>
    /// <remarks>
    /// Counter-Strike drops a player to the floor as it spawns, so maps place some starts a little in the air (de_cbble's
    /// up to 2.4 m over its slope); a start is played where it is put, so it is put on the ground.
    /// </remarks>
    public void SettleSpawns(double maxDrop = 4)
    {
        List<(Vector3d A, Vector3d B, Vector3d C)> floors = [];
        foreach (ImportedMesh mesh in World)
        {
            floors.AddRange(mesh.Collision.Where(static t => t.Role is CollisionRole.Solid or CollisionRole.PlayerClip).Select(static t => (t.A, t.B, t.C)));
        }

        foreach (ImportedProp prop in Props)
        {
            floors.AddRange(PropMeshes[prop.Mesh].Collision.Select(t => (prop.Place(t.A), prop.Place(t.B), prop.Place(t.C))));
        }

        for (int i = 0; i < Spawns.Count; i++)
        {
            Vector3d feet = Spawns[i].Feet;
            double? ground = null;
            foreach ((Vector3d a, Vector3d b, Vector3d c) in floors)
            {
                if (HeightAt(a, b, c, feet.X, feet.Y) is double z && z <= feet.Z + 0.05 && z >= feet.Z - maxDrop && (ground is null || z > ground))
                {
                    ground = z;
                }
            }

            if (ground is double floor)
            {
                Spawns[i] = Spawns[i] with { Feet = new Vector3d(feet.X, feet.Y, floor) };
            }
        }
    }

    // The height of a triangle over a point, or null when the point is outside it seen from above (or it stands upright).
    private static double? HeightAt(Vector3d a, Vector3d b, Vector3d c, double x, double y)
    {
        double det = ((b.Y - c.Y) * (a.X - c.X)) + ((c.X - b.X) * (a.Y - c.Y));
        if (Math.Abs(det) < 1e-12)
        {
            return null;
        }

        double l1 = (((b.Y - c.Y) * (x - c.X)) + ((c.X - b.X) * (y - c.Y))) / det;
        double l2 = (((c.Y - a.Y) * (x - c.X)) + ((a.X - c.X) * (y - c.Y))) / det;
        double l3 = 1 - l1 - l2;
        return l1 < 0 || l2 < 0 || l3 < 0 ? null : (l1 * a.Z) + (l2 * b.Z) + (l3 * c.Z);
    }

    /// <summary>Gets the box every drawn and solid triangle of the world and its props fits in, in metres.</summary>
    /// <returns>The lowest and highest corners; nought for an empty map.</returns>
    public (Vector3d Min, Vector3d Max) Bounds()
    {
        Vector3d min = new(double.MaxValue, double.MaxValue, double.MaxValue);
        Vector3d max = new(double.MinValue, double.MinValue, double.MinValue);
        bool any = false;
        void Take(Vector3d p)
        {
            min = new Vector3d(Math.Min(min.X, p.X), Math.Min(min.Y, p.Y), Math.Min(min.Z, p.Z));
            max = new Vector3d(Math.Max(max.X, p.X), Math.Max(max.Y, p.Y), Math.Max(max.Z, p.Z));
            any = true;
        }

        foreach (ImportedMesh mesh in World)
        {
            mesh.Vertices.ForEach(v => Take(v.Position));
            mesh.Collision.ForEach(c => { Take(c.A); Take(c.B); Take(c.C); });
        }

        foreach (ImportedProp prop in Props)
        {
            foreach (ImportedVertex v in PropMeshes[prop.Mesh].Vertices)
            {
                Take(prop.Place(v.Position));
            }
        }

        foreach (ImportedLogic part in Logic)
        {
            part.Mesh?.Vertices.ForEach(v => Take(part.Origin + v.Position));
        }

        return any ? (min, max) : (default, default);
    }
}
