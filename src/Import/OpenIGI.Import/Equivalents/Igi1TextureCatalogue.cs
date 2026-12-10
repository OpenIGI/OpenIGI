using System.Text.Json;
using System.Text.Json.Serialization;
using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Ilff;
using OpenIGI.Formats.Textures;
using OpenIGI.Formats.World;
using OpenIGI.Import.Igi1;
using OpenIGI.Import.Scene;

namespace OpenIGI.Import.Equivalents;

/// <summary>One of Project I.G.I.'s own textures, as an imported map's surfaces might stand in for: what it looks like and how it is used.</summary>
/// <param name="Name">Its name, as its pack names it (<c>316_04_1</c>).</param>
/// <param name="Archive">The textures archive that holds it, relative to the installation.</param>
/// <param name="Width">Its width.</param>
/// <param name="Height">Its height.</param>
/// <param name="Signature">What it looks like.</param>
/// <param name="Surface">What the shipped models that draw it are made of, by their collision; <see langword="null"/> when none says.</param>
/// <param name="RepeatsPerMetre">How many times across it repeats in a metre, as the shipped models lay it.</param>
/// <param name="Uses">How many shipped triangles draw it: how much of the game is made of it.</param>
public sealed record Igi1TextureEntry(
    string Name,
    string Archive,
    int Width,
    int Height,
    PictureSignature Signature,
    SurfaceKind? Surface,
    double RepeatsPerMetre,
    int Uses);

/// <summary>A level pack's three files, as the catalogue reads them.</summary>
/// <param name="TexturesPath">The textures archive's path, relative to the installation.</param>
/// <param name="Pack">The <c>.mtp</c>.</param>
/// <param name="Models">The models archive.</param>
/// <param name="Textures">The textures archive.</param>
public sealed record Igi1PackFiles(string TexturesPath, ReadOnlyMemory<byte> Pack, ReadOnlyMemory<byte> Models, ReadOnlyMemory<byte> Textures);

/// <summary>Every texture Project I.G.I.'s levels draw their models with, measured: what an imported map's surfaces are matched against.</summary>
/// <remarks>
/// <para>
/// Built from the player's own installation, once, and kept (<see cref="ToJson"/>). For each texture a model of a level pack
/// draws: its <see cref="PictureSignature"/>; what it is made of, read from the shipped collision under the triangles that draw
/// it (the material most of its area lies on); and how large it is laid, its area-weighted repeats a metre. A texture several
/// packs carry is the first pack's.
/// </para>
/// <para>
/// Only textures some model draws are kept: the ground's tiles, the menus' pictures and the sprites are not surfaces a wall
/// could be made of.
/// </para>
/// </remarks>
public sealed class Igi1TextureCatalogue
{
    /// <summary>The catalogue format this build writes and reads.</summary>
    public const int Format = 1;

    private const double MetresPerUnit = 1.0 / WorldUnits.PerMetre;

    /// <summary>Initializes a new instance of the <see cref="Igi1TextureCatalogue"/> class.</summary>
    /// <param name="entries">Its textures.</param>
    public Igi1TextureCatalogue(IReadOnlyList<Igi1TextureEntry> entries) => Entries = entries ?? throw new ArgumentNullException(nameof(entries));

    /// <summary>Gets its textures, in name order.</summary>
    public IReadOnlyList<Igi1TextureEntry> Entries { get; }

    /// <summary>Gets a texture by name.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>It, or <see langword="null"/>.</returns>
    public Igi1TextureEntry? Find(string name) => Entries.FirstOrDefault(e => e.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    /// <summary>Measures every texture the given packs' models draw.</summary>
    /// <param name="packs">The level packs, in the order they win a texture several carry.</param>
    /// <param name="surfaces">The game's materials, to read what the collision is made of.</param>
    /// <param name="cancel">Stops it.</param>
    /// <returns>The catalogue.</returns>
    public static Igi1TextureCatalogue Build(IEnumerable<Igi1PackFiles> packs, Igi1SurfaceMaterials surfaces, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(packs);
        ArgumentNullException.ThrowIfNull(surfaces);
        Dictionary<string, Tally> tallies = new(StringComparer.OrdinalIgnoreCase);
        foreach (Igi1PackFiles files in packs)
        {
            cancel.ThrowIfCancellationRequested();
            MtpPack pack = MtpPack.Read(files.Pack);
            IresArchive models = IresArchive.Read(files.Models);
            IresArchive textures = IresArchive.Read(files.Textures);
            Dictionary<string, IresEntry> modelByName = models.Entries
                .GroupBy(static e => Path.GetFileNameWithoutExtension(e.Name.Replace('\\', '/')), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(static g => g.Key, static g => g.First(), StringComparer.OrdinalIgnoreCase);
            foreach (MtpInstance instance in pack.Instances)
            {
                if (!modelByName.TryGetValue(instance.Name, out IresEntry? entry) || !IlffContainer.IsIlff(entry.Data.Span))
                {
                    continue;
                }

                MefModel model;
                try
                {
                    model = MefModel.Read(entry.Data);
                }
                catch (PackFormatException)
                {
                    continue;
                }

                if (model.Format == MefMeshFormat.Skinned)
                {
                    continue;
                }

                CollisionLookup collision = new(model, surfaces);
                foreach (MefDrawRecord record in model.DrawRecords)
                {
                    if (!pack.TryGetTextureName(instance, record.MaterialSlot, out string? name))
                    {
                        continue;
                    }

                    if (!tallies.TryGetValue(name, out Tally? tally))
                    {
                        IresEntry? picture = textures.Entries.FirstOrDefault(e => Path.GetFileNameWithoutExtension(e.Name.Replace('\\', '/')).Equals(name, StringComparison.OrdinalIgnoreCase));
                        if (picture is null || !TexFile.IsTexture(picture.Data.Span))
                        {
                            continue;
                        }

                        TextureImage image;
                        try
                        {
                            image = TexFile.LoadLevelZero(picture.Data.Span);
                        }
                        catch (TextureFormatException)
                        {
                            continue;
                        }

                        tally = new Tally(name, files.TexturesPath, image.Width, image.Height, PictureSignature.Of(image));
                        tallies.Add(name, tally);
                    }

                    tally.Add(model, record, collision);
                }
            }
        }

        return new Igi1TextureCatalogue([.. tallies.Values.Select(static t => t.Entry()).OrderBy(static e => e.Name, StringComparer.Ordinal)]);
    }

    /// <summary>Writes the catalogue, to keep.</summary>
    /// <param name="key">What it was built from (a hash of the installation's packs), so a changed installation builds it again.</param>
    /// <returns>Its text.</returns>
    public string ToJson(string key) => JsonSerializer.Serialize(new Stored(Format, key, [.. Entries]), CatalogueJson.Default.Stored);

    /// <summary>Reads a kept catalogue.</summary>
    /// <param name="json">Its text.</param>
    /// <param name="key">What the installation is now; a catalogue built from anything else is not taken.</param>
    /// <returns>The catalogue, or <see langword="null"/> when it is of another installation, another format, or unreadable.</returns>
    public static Igi1TextureCatalogue? FromJson(string json, string key)
    {
        try
        {
            Stored? stored = JsonSerializer.Deserialize(json, CatalogueJson.Default.Stored);
            return stored is { Format: Format } && stored.Key == key ? new Igi1TextureCatalogue(stored.Entries) : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    internal sealed record Stored(int Format, string Key, Igi1TextureEntry[] Entries);

    // What one texture's triangles add up to across every model that draws it.
    private sealed class Tally(string name, string archive, int width, int height, PictureSignature signature)
    {
        private readonly Dictionary<SurfaceKind, double> _surfaceArea = [];
        private double _area;
        private double _repeats;
        private int _uses;

        public void Add(MefModel model, MefDrawRecord record, CollisionLookup collision)
        {
            ReadOnlySpan<MefVertex> v = model.Vertices;
            foreach ((int a, int b, int c) in model.Triangles(record))
            {
                Vector3f pa = v[a].Position, pb = v[b].Position, pc = v[c].Position;
                double area = Vector3f.Cross(pb - pa, pc - pa).Length * 0.5 * MetresPerUnit * MetresPerUnit;
                double uvArea = Math.Abs(((v[b].DiffuseU - v[a].DiffuseU) * (v[c].DiffuseV - v[a].DiffuseV)) - ((v[c].DiffuseU - v[a].DiffuseU) * (v[b].DiffuseV - v[a].DiffuseV))) * 0.5;
                if (area < 1e-6 || uvArea < 1e-9)
                {
                    continue;
                }

                _area += area;
                _repeats += Math.Sqrt(uvArea / area) * area;
                _uses++;
                if (collision.SurfaceNear((pa + pb + pc) / 3f) is { } kind)
                {
                    _surfaceArea[kind] = _surfaceArea.GetValueOrDefault(kind) + area;
                }
            }
        }

        public Igi1TextureEntry Entry() => new(
            name,
            archive,
            width,
            height,
            signature,
            _surfaceArea.Count == 0 ? null : _surfaceArea.OrderByDescending(static e => e.Value).ThenBy(static e => e.Key).First().Key,
            _area > 0 ? _repeats / _area : 1,
            _uses);
    }

    // A model's collision faces by where they are, to say what a drawn triangle's surface is made of.
    private sealed class CollisionLookup
    {
        private const float Cell = 2048;
        private readonly Dictionary<(int, int, int), List<(Vector3f Centre, SurfaceKind Kind)>> _cells = [];

        public CollisionLookup(MefModel model, Igi1SurfaceMaterials surfaces)
        {
            if (!MefCollisionMesh.TryRead(model.Container, 0, out MefCollisionMesh? mesh) || mesh is null)
            {
                return;
            }

            foreach (MefCollisionFace face in mesh.Faces)
            {
                if (mesh.IsPortal(face.Material) || surfaces.KindOf(mesh.GlobalMaterial(face.Material)) is not { } kind)
                {
                    continue;
                }

                Vector3f centre = (mesh.Vertices[face.I0] + mesh.Vertices[face.I1] + mesh.Vertices[face.I2]) / 3f;
                (int, int, int) key = Key(centre);
                if (!_cells.TryGetValue(key, out var list))
                {
                    list = [];
                    _cells.Add(key, list);
                }

                list.Add((centre, kind));
            }
        }

        public SurfaceKind? SurfaceNear(Vector3f point)
        {
            (int x, int y, int z) = Key(point);
            SurfaceKind? best = null;
            float nearest = Cell * Cell;
            for (int i = -1; i <= 1; i++)
            {
                for (int j = -1; j <= 1; j++)
                {
                    for (int k = -1; k <= 1; k++)
                    {
                        if (_cells.TryGetValue((x + i, y + j, z + k), out var list))
                        {
                            foreach ((Vector3f centre, SurfaceKind kind) in list)
                            {
                                float d = Vector3f.DistanceSquared(centre, point);
                                if (d < nearest)
                                {
                                    nearest = d;
                                    best = kind;
                                }
                            }
                        }
                    }
                }
            }

            return best;
        }

        private static (int, int, int) Key(Vector3f p) => ((int)MathF.Floor(p.X / Cell), (int)MathF.Floor(p.Y / Cell), (int)MathF.Floor(p.Z / Cell));
    }
}

[JsonSourceGenerationOptions(WriteIndented = false, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UseStringEnumConverter = true)]
[JsonSerializable(typeof(Igi1TextureCatalogue.Stored))]
internal sealed partial class CatalogueJson : JsonSerializerContext;
