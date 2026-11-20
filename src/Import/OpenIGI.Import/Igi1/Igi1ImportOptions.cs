namespace OpenIGI.Import.Igi1;

/// <summary>How an imported map is built into a Project I.G.I. level.</summary>
public sealed record Igi1ImportOptions
{
    /// <summary>Gets the widest or tallest a texture is kept, in pixels; a larger one is halved until it fits.</summary>
    public int TextureLimit { get; init; } = 2048;

    /// <summary>
    /// Gets the side a smaller picture is enlarged towards (by doubling, at most four times) so the remastered look derives its
    /// relief from shapes rather than texels; nought for none.
    /// </summary>
    public int UpscaleTo { get; init; } = 512;

    /// <summary>Gets the side of the square columns the world's geometry is cut into, in metres: what the renderer culls by.</summary>
    public double CellMetres { get; init; } = 32;

    /// <summary>Gets how far above the level's player start the map's lowest point stands, in metres.</summary>
    public double ClearanceMetres { get; init; } = 1000;

    /// <summary>Gets how much the play area reaches past the map's geometry on each side, in metres.</summary>
    public double BoundsMarginMetres { get; init; } = 2;

    /// <summary>Gets how far a site's or zone's box is grown up and down, in metres, so a player standing on its floor is in it.</summary>
    public double ZoneSlackMetres { get; init; } = 0.5;
}
