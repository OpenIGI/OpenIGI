using OpenIGI.Game.World;

namespace OpenIGI.Presentation.Rendering;

/// <summary>
/// The highest surface open to the sky at any point of the level -- what snow settles on -- read from the
/// finest of the top-down maps that holds the point.
/// </summary>
/// <remarks>
/// <para>
/// Three maps, finest first: the fine one the host draws round the eye (an eighth of a metre a cell, the
/// level's solids and its ground together); the level's roof map of its solids (half a metre); and its ground's
/// own raster (a metre). Beyond the fine map the higher of the other two is the surface.
/// </para>
/// <para>
/// <b>Smooth where the surface is, sharp where it is not.</b> A point is blended from the four cells round it
/// when they lie close enough together to be one surface -- a slope is a slope, not a staircase of cells -- and
/// takes the nearest one alone where they do not: blended across the foot of a wall, a point would hang
/// halfway up it, and the snow would be draped over every wall like a sheet.
/// </para>
/// </remarks>
public sealed class SnowGround
{
    /// <summary>Gets or sets the fine map round the eye, or <see langword="null"/> for none.</summary>
    public ShelterHeightField? Near { get; set; }

    /// <summary>Gets or sets the level's roof map, or <see langword="null"/> for none.</summary>
    public ShelterHeightField? Level { get; set; }

    /// <summary>Gets or sets the level's ground raster, or <see langword="null"/> for none.</summary>
    public ShelterHeightField? Terrain { get; set; }

    /// <summary>Gets whether any map is held.</summary>
    public bool IsPresent => Near is { IsEmpty: false } || Level is { IsEmpty: false } || Terrain is { IsEmpty: false };

    /// <summary>Whether a point falls inside the fine map, clear of its edge.</summary>
    /// <param name="x">The point's world X, in metres.</param>
    /// <param name="y">Its world Y.</param>
    /// <returns><see langword="true"/> when the fine map answers there.</returns>
    public bool IsFine(double x, double y) => Inside(Near, x, y);

    /// <summary>The surface snow lies on at a point.</summary>
    /// <param name="x">The point's world X, in metres.</param>
    /// <param name="y">Its world Y.</param>
    /// <param name="z">The surface's height, in metres.</param>
    /// <returns><see langword="false"/> where nothing stands at all.</returns>
    public bool TrySample(double x, double y, out double z)
    {
        if (Inside(Near, x, y))
        {
            return TrySample(Near!, x, y, out z);
        }

        double roof = 0.0;
        double land = 0.0;
        bool roofs = Level is { IsEmpty: false } && TrySample(Level, x, y, out roof);
        bool ground = Terrain is { IsEmpty: false } && TrySample(Terrain, x, y, out land);
        if (!roofs && !ground)
        {
            z = 0.0;
            return false;
        }

        z = roofs && ground ? Math.Max(roof, land) : roofs ? roof : land;
        return true;
    }

    private static bool Inside(ShelterHeightField? field, double x, double y)
    {
        if (field is not { IsEmpty: false })
        {
            return false;
        }

        double cell = field.CellMetres;
        return x > field.OriginX + cell && y > field.OriginY + cell
            && x < field.OriginX + ((field.Width - 1) * cell) && y < field.OriginY + ((field.Depth - 1) * cell);
    }

    // One map's surface at a point: blended over the four cells round it where they are one surface, the
    // nearest cell where they are not.
    private static bool TrySample(ShelterHeightField field, double x, double y, out double z)
    {
        double cell = field.CellMetres;
        double gx = ((x - field.OriginX) / cell) - 0.5;
        double gy = ((y - field.OriginY) / cell) - 0.5;
        int cx = (int)Math.Floor(gx);
        int cy = (int)Math.Floor(gy);
        double fx = gx - cx;
        double fy = gy - cy;

        double a = At(field, cx, cy);
        double b = At(field, cx + 1, cy);
        double c = At(field, cx, cy + 1);
        double d = At(field, cx + 1, cy + 1);

        double nearest = fx < 0.5 ? (fy < 0.5 ? a : c) : (fy < 0.5 ? b : d);
        if (double.IsNegativeInfinity(nearest))
        {
            z = 0.0;
            return false;
        }

        double low = Math.Min(Math.Min(a, b), Math.Min(c, d));
        double high = Math.Max(Math.Max(a, b), Math.Max(c, d));

        // One surface if the four lie within what a slope of about fifty degrees climbs over a cell.
        if (double.IsNegativeInfinity(low) || high - low > (cell * 1.2) + 0.05)
        {
            z = nearest;
            return true;
        }

        z = (((a * (1.0 - fx)) + (b * fx)) * (1.0 - fy)) + (((c * (1.0 - fx)) + (d * fx)) * fy);
        return true;
    }

    private static double At(ShelterHeightField field, int cellX, int cellY)
    {
        double x = field.OriginX + ((cellX + 0.5) * field.CellMetres);
        double y = field.OriginY + ((cellY + 0.5) * field.CellMetres);
        return field.SurfaceOver(x, y);
    }
}
