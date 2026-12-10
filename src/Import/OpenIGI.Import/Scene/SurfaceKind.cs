namespace OpenIGI.Import.Scene;

/// <summary>What a surface is made of, as far as walking on it and shooting at it go.</summary>
/// <remarks>
/// The neutral vocabulary between a source game's material names and a title's game materials: a reader says what a
/// surface is, a builder says which of its title's materials that is.
/// </remarks>
public enum SurfaceKind
{
    /// <summary>Nothing more specific is known; built as concrete.</summary>
    Default,

    /// <summary>Concrete, plaster, stone, brick.</summary>
    Concrete,

    /// <summary>Tiles, ceramic, porcelain.</summary>
    Tile,

    /// <summary>Earth, mud, grass: soft ground.</summary>
    Dirt,

    /// <summary>Sand.</summary>
    Sand,

    /// <summary>Loose stones.</summary>
    Gravel,

    /// <summary>Snow and ice.</summary>
    Snow,

    /// <summary>Wood: planks, crates, doors.</summary>
    Wood,

    /// <summary>Solid metal: girders, machinery.</summary>
    Metal,

    /// <summary>Thin metal: sheets, ducts, vents.</summary>
    MetalSheet,

    /// <summary>Metal grating, chain-link and mesh: seen and shot through.</summary>
    MetalGrate,

    /// <summary>Glass.</summary>
    Glass,

    /// <summary>Water.</summary>
    Water,

    /// <summary>Carpet and rugs.</summary>
    Carpet,

    /// <summary>Cloth, sandbags, cushions.</summary>
    Fabric,

    /// <summary>Plastic.</summary>
    Plastic,

    /// <summary>Rubber, tyres.</summary>
    Rubber,

    /// <summary>Cardboard and paper.</summary>
    Cardboard,

    /// <summary>A ladder's rungs.</summary>
    Ladder,
}
