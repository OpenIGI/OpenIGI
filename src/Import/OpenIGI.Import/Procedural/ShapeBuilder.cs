using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Import.Scene;

namespace OpenIGI.Import.Procedural;

/// <summary>
/// Builds a shape out of boxes, each drawn with a procedural material and solid to rounds and bodies alike, into a scene ready to be
/// added to a level's pack: its one prop mesh in metres about its origin, Z up.
/// </summary>
/// <param name="name">The shape's name.</param>
/// <param name="seed">The seed its textures are made with.</param>
public sealed class ShapeBuilder(string name, int seed = 1)
{
    private readonly ImportedMesh _mesh = new(name);
    private readonly Dictionary<string, int> _materials = new(StringComparer.OrdinalIgnoreCase);
    private readonly ImportedScene _scene = new() { Name = name, SourceGame = "generated" };

    /// <summary>Gets or sets the colour materials are tinted with, by material name; white for their own.</summary>
    public IDictionary<string, Bgra32> Tints { get; } = new Dictionary<string, Bgra32>(StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets the triangles drawn so far.</summary>
    public int Triangles => _mesh.Triangles.Count;

    /// <summary>Adds a box between two corners, in metres.</summary>
    /// <param name="min">Its lowest corner.</param>
    /// <param name="max">Its highest corner.</param>
    /// <param name="material">Its material's name (<see cref="ProceduralMaterials"/>).</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentException">The material is unknown.</exception>
    public ShapeBuilder Box(Vector3d min, Vector3d max, string material)
    {
        if (max.X - min.X < 1e-4 || max.Y - min.Y < 1e-4 || max.Z - min.Z < 1e-4)
        {
            return this;
        }

        (int index, ProceduralMaterial kind) = Material(material);
        Vector3d[] c =
        [
            new(min.X, min.Y, min.Z), new(max.X, min.Y, min.Z), new(max.X, max.Y, min.Z), new(min.X, max.Y, min.Z),
            new(min.X, min.Y, max.Z), new(max.X, min.Y, max.Z), new(max.X, max.Y, max.Z), new(min.X, max.Y, max.Z),
        ];

        // Each face's corners counter-clockwise seen from outside.
        Quad(c[0], c[3], c[2], c[1], new Vector3f(0, 0, -1), index, kind);
        Quad(c[4], c[5], c[6], c[7], new Vector3f(0, 0, 1), index, kind);
        Quad(c[0], c[1], c[5], c[4], new Vector3f(0, -1, 0), index, kind);
        Quad(c[2], c[3], c[7], c[6], new Vector3f(0, 1, 0), index, kind);
        Quad(c[1], c[2], c[6], c[5], new Vector3f(1, 0, 0), index, kind);
        Quad(c[3], c[0], c[4], c[7], new Vector3f(-1, 0, 0), index, kind);
        return this;
    }

    /// <summary>Adds a box by its footprint and height.</summary>
    /// <param name="x0">West.</param>
    /// <param name="y0">South.</param>
    /// <param name="z0">Bottom.</param>
    /// <param name="x1">East.</param>
    /// <param name="y1">North.</param>
    /// <param name="z1">Top.</param>
    /// <param name="material">Its material.</param>
    /// <returns>This builder.</returns>
    public ShapeBuilder Box(double x0, double y0, double z0, double x1, double y1, double z1, string material) =>
        Box(new Vector3d(Math.Min(x0, x1), Math.Min(y0, y1), Math.Min(z0, z1)), new Vector3d(Math.Max(x0, x1), Math.Max(y0, y1), Math.Max(z0, z1)), material);

    /// <summary>Adds one triangle, its corners counter-clockwise seen from the side it faces, mapped flat on the plane it most faces.</summary>
    /// <param name="a">Its first corner, in metres.</param>
    /// <param name="b">Its second.</param>
    /// <param name="c">Its third.</param>
    /// <param name="material">Its material's name.</param>
    /// <returns>This builder.</returns>
    public ShapeBuilder Triangle(Vector3d a, Vector3d b, Vector3d c, string material)
    {
        Vector3d n = Vector3d.Cross(b - a, c - a);
        double length = n.Length;
        if (length < 1e-9)
        {
            return this;
        }

        (int index, ProceduralMaterial kind) = Material(material);
        Vector3f normal = new((float)(n.X / length), (float)(n.Y / length), (float)(n.Z / length));
        int first = _mesh.Vertices.Count;
        foreach (Vector3d p in (ReadOnlySpan<Vector3d>)[a, b, c])
        {
            _mesh.Vertices.Add(Vertex(p, normal, kind));
        }

        _mesh.Triangles.Add(new ImportedTriangle(first, first + 1, first + 2, index));
        _mesh.Collision.Add(new CollisionTriangle(a, b, c, kind.Surface, CollisionRole.Solid));
        return this;
    }

    /// <summary>Gets the scene the shape is in, its one prop mesh the shape.</summary>
    /// <returns>The scene.</returns>
    public ImportedScene Build()
    {
        if (_scene.PropMeshes.Count == 0)
        {
            _scene.PropMeshes.Add(_mesh);
        }

        return _scene;
    }

    private (int Index, ProceduralMaterial Kind) Material(string material)
    {
        ProceduralMaterial kind = ProceduralMaterials.Find(material)
            ?? throw new ArgumentException($"No material '{material}'; there are {string.Join(", ", ProceduralMaterials.All.Select(static m => m.Name))}.", nameof(material));
        if (!_materials.TryGetValue(kind.Name, out int index))
        {
            Bgra32 tint = Tints.TryGetValue(kind.Name, out Bgra32 t) ? t : new Bgra32(255, 255, 255, 255);
            _scene.Textures.Add(new ImportedTexture(kind.Name, ProceduralMaterials.Texture(kind, tint, seed + _scene.Textures.Count)));
            index = _scene.Materials.Count;
            _scene.Materials.Add(new ImportedMaterial(kind.Name, _scene.Textures.Count - 1, kind.Surface));
            _materials[kind.Name] = index;
        }

        return (index, kind);
    }

    private static ImportedVertex Vertex(Vector3d p, Vector3f normal, ProceduralMaterial kind)
    {
        float ax = Math.Abs(normal.X), ay = Math.Abs(normal.Y), az = Math.Abs(normal.Z);
        (double u, double v) = az >= ax && az >= ay ? (p.X, p.Y) : ax >= ay ? (p.Y, p.Z) : (p.X, p.Z);
        return new ImportedVertex(p, normal, (float)(u / kind.TileMetres), (float)(-v / kind.TileMetres));
    }

    // A quad as two triangles, mapped flat on the plane its normal faces, one repeat to the material's tile.
    private void Quad(Vector3d a, Vector3d b, Vector3d c, Vector3d d, Vector3f normal, int material, ProceduralMaterial kind)
    {
        int first = _mesh.Vertices.Count;
        foreach (Vector3d p in (ReadOnlySpan<Vector3d>)[a, b, c, d])
        {
            _mesh.Vertices.Add(Vertex(p, normal, kind));
        }

        _mesh.Triangles.Add(new ImportedTriangle(first, first + 1, first + 2, material));
        _mesh.Triangles.Add(new ImportedTriangle(first, first + 2, first + 3, material));
        _mesh.Collision.Add(new CollisionTriangle(a, b, c, kind.Surface, CollisionRole.Solid));
        _mesh.Collision.Add(new CollisionTriangle(a, c, d, kind.Surface, CollisionRole.Solid));
    }
}
