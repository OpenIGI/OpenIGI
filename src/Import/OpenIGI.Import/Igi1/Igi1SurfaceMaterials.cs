using OpenIGI.Formats.World;
using OpenIGI.Game.World;
using OpenIGI.Import.Scene;

namespace OpenIGI.Import.Igi1;

/// <summary>Which of Project I.G.I.'s game materials each kind of surface is built as: what its footsteps and hits sound like.</summary>
/// <remarks>
/// The game's materials are rows of <c>material/material.qvm</c>, found here by NAME, so the build follows the table the
/// game actually loads (a mod's included) rather than numbers copied out of it.
/// </remarks>
public sealed class Igi1SurfaceMaterials
{
    /// <summary>
    /// The rows of the shipped <c>material/material.qvm</c>, in its order: what a build uses when it has no loaded table.
    /// </summary>
    /// <remarks>Read from the shipped script; the row a face names is its place in this list (Glass is 14, Fence 18).</remarks>
    public static readonly IReadOnlyList<string> RetailNames =
    [
        "Air", "Ground", "Water", "Wood", "Carton", "StrongMetal", "NormalMetal", "SoftMetal", "Flesh", "BloodyFlesh",
        "Textiles", "Concrete", "Runway", "Rug", "Glass", "Plastic", "Porcelain", "Rubber", "Fence", "Gravel", "Snow",
        "HumanCollision", "MetalLadder", "MetalFence",
    ];

    private static readonly Dictionary<SurfaceKind, string> Names = new()
    {
        [SurfaceKind.Default] = "Concrete",
        [SurfaceKind.Concrete] = "Concrete",
        [SurfaceKind.Tile] = "Porcelain",
        [SurfaceKind.Dirt] = "Ground",
        [SurfaceKind.Sand] = "Ground",
        [SurfaceKind.Gravel] = "Gravel",
        [SurfaceKind.Snow] = "Snow",
        [SurfaceKind.Wood] = "Wood",
        [SurfaceKind.Metal] = "StrongMetal",
        [SurfaceKind.MetalSheet] = "NormalMetal",
        [SurfaceKind.MetalGrate] = "MetalFence",
        [SurfaceKind.Glass] = "Glass",
        [SurfaceKind.Water] = "Water",
        [SurfaceKind.Carpet] = "Rug",
        [SurfaceKind.Fabric] = "Textiles",
        [SurfaceKind.Plastic] = "Plastic",
        [SurfaceKind.Rubber] = "Rubber",
        [SurfaceKind.Cardboard] = "Carton",
        [SurfaceKind.Ladder] = "MetalLadder",
    };

    // What the game's materials are, as surfaces: the other way round, for reading what the shipped models are made of.
    private static readonly Dictionary<string, SurfaceKind> Kinds = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Ground"] = SurfaceKind.Dirt,
        ["Water"] = SurfaceKind.Water,
        ["Wood"] = SurfaceKind.Wood,
        ["Carton"] = SurfaceKind.Cardboard,
        ["StrongMetal"] = SurfaceKind.Metal,
        ["NormalMetal"] = SurfaceKind.MetalSheet,
        ["SoftMetal"] = SurfaceKind.MetalSheet,
        ["Textiles"] = SurfaceKind.Fabric,
        ["Concrete"] = SurfaceKind.Concrete,
        ["Runway"] = SurfaceKind.Concrete,
        ["Rug"] = SurfaceKind.Carpet,
        ["Glass"] = SurfaceKind.Glass,
        ["Plastic"] = SurfaceKind.Plastic,
        ["Porcelain"] = SurfaceKind.Tile,
        ["Rubber"] = SurfaceKind.Rubber,
        ["Fence"] = SurfaceKind.MetalGrate,
        ["MetalFence"] = SurfaceKind.MetalGrate,
        ["Gravel"] = SurfaceKind.Gravel,
        ["Snow"] = SurfaceKind.Snow,
        ["MetalLadder"] = SurfaceKind.Ladder,
    };

    private readonly Dictionary<string, int> _rows;
    private readonly Dictionary<int, string> _names;

    /// <summary>Initializes a new instance of the <see cref="Igi1SurfaceMaterials"/> class from a table's rows by name.</summary>
    /// <param name="rowsByName">Each material's row, by its name.</param>
    public Igi1SurfaceMaterials(IReadOnlyDictionary<string, int> rowsByName)
    {
        ArgumentNullException.ThrowIfNull(rowsByName);
        _rows = new Dictionary<string, int>(rowsByName, StringComparer.OrdinalIgnoreCase);
        _names = [];
        foreach ((string name, int row) in _rows.OrderBy(static e => e.Key, StringComparer.Ordinal))
        {
            _names.TryAdd(row, name);
        }
    }

    /// <summary>Gets what kind of surface a game-material row is.</summary>
    /// <param name="row">The row.</param>
    /// <returns>The surface, or <see langword="null"/> for a row that is no surface (air, flesh, a body) or that the table lacks.</returns>
    public SurfaceKind? KindOf(int row) =>
        _names.TryGetValue(row, out string? name) && Kinds.TryGetValue(name, out SurfaceKind kind) ? kind : null;

    /// <summary>Gets the materials of the shipped table.</summary>
    public static Igi1SurfaceMaterials Retail { get; } =
        new(RetailNames.Select(static (name, row) => (name, row)).ToDictionary(static e => e.name, static e => e.row));

    /// <summary>Gets the materials of the table the game loaded.</summary>
    /// <param name="registry">The loaded table.</param>
    /// <returns>The materials; the shipped rows stand in for any name the table lacks.</returns>
    public static Igi1SurfaceMaterials From(GameMaterialRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        Dictionary<string, int> rows = new(StringComparer.OrdinalIgnoreCase);
        foreach (GameMaterial material in registry.ByIndex.Values.OrderBy(static m => m.Index))
        {
            rows.TryAdd(material.Name, material.Index);
        }

        return rows.Count == 0 ? Retail : new Igi1SurfaceMaterials(rows);
    }

    /// <summary>Gets the row a kind of surface is built as.</summary>
    /// <param name="kind">The surface.</param>
    /// <returns>Its row, or <see cref="MefCollisionMesh.NotAPortal"/> (the game's "none", which it reads as ground) when the table has neither its material nor concrete.</returns>
    public int RowOf(SurfaceKind kind) =>
        _rows.TryGetValue(Names.GetValueOrDefault(kind, "Concrete"), out int row) ? row
        : _rows.TryGetValue("Concrete", out int concrete) ? concrete
        : MefCollisionMesh.NotAPortal;
}
