using System.Buffers;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Rendering;

/// <summary>What one tile of the snow's surface is built from.</summary>
/// <param name="Ground">The surfaces the snow lies on.</param>
/// <param name="Prints">The tracks pressed into it, or <see langword="null"/> for a tile too coarse to show them.</param>
/// <param name="DepthMetres">How deep the snow lies on level ground, in metres.</param>
/// <param name="WindX">The direction the wind blows towards, X: the dunes lie across it.</param>
/// <param name="WindY">Its Y.</param>
/// <param name="Anchor">The world point the vertices are held relative to, in metres.</param>
/// <param name="Whole">
/// The square round the eye where the surface takes the whole print -- its middle and half its side -- and not only
/// the depth the shading cannot draw; a half of nought for none.
/// </param>
public readonly record struct SnowLayerSource(
    SnowGround Ground,
    SnowPrintField? Prints,
    float DepthMetres,
    float WindX,
    float WindY,
    Vector3d Anchor,
    (double X, double Y, double Half) Whole = default);

/// <summary>
/// Builds one square tile of the snow's own surface: the ground under it raised by the snow lying on it, pressed
/// down wherever a track was made, and torn wherever the ground under it jumps.
/// </summary>
/// <remarks>
/// <para>
/// A grid of <see cref="Cells"/> squared cells. Each corner stands on the surface the snow lies on, raised by the
/// snow's depth -- a little more in the lee of the wind's dunes and a little less on their crests, and none at all
/// on a slope too steep to hold it -- and lowered by the track pressed there.
/// </para>
/// <para>
/// <b>Torn, not draped.</b> A triangle whose corners stand on surfaces too far apart in height to be one slope --
/// the floor at the foot of a wall and the roof at its top, a kerb, the edge of a step -- is left out, so the
/// snow ends at the wall instead of hanging off its top like a sheet. Where the snow is thinner than a finger
/// it is left out as well, and the ground's own shaded cover is what shows.
/// </para>
/// <para>
/// <b>A skirt round the edge.</b> Tiles of different sizes meet edge to edge, and the coarser one's straight edge
/// does not pass through the finer one's middle corners; a strip hung straight down from every tile's edge fills
/// the crack with snow instead of showing what is under it.
/// </para>
/// </remarks>
public static class SnowLayerTile
{
    /// <summary>How many cells across and down a tile.</summary>
    public const int Cells = 32;

    /// <summary>How many corners a tile's grid has across.</summary>
    public const int Corners = Cells + 1;

    /// <summary>The most vertices one tile uses: its grid, the foot of its skirt, and its grid carried into the walls.</summary>
    public const int MaximumVertices = (2 * Corners * Corners) + (4 * Corners);

    /// <summary>The most indices one tile uses: two triangles a cell and two a skirt segment.</summary>
    public const int MaximumIndices = (Cells * Cells * 6) + (4 * Cells * 6);

    // Snow thinner than this is left to the ground's shaded cover.
    private const double ThinnestMetres = 0.012;

    // How much deeper and shallower the dunes make the snow, as a share of its depth.
    private const double DuneShare = 0.15;

    /// <summary>How far past a corner a tile reads the prints, beyond the cells round it.</summary>
    public const double PrintReachMetres = PrintSpreadMetres + 0.02;

    /// <summary>How wide the band inside the edge of the whole-print square is over which the surface takes over.</summary>
    public const double WholePrintFadeMetres = 2.0;

    // How far round a corner the surface spreads the depth of a print it is pressed by (kTrackSpread).
    private const double PrintSpreadMetres = 0.04;

    // How far in from a drop-off the snow rounds over, as a share of its depth, and at most.
    private const double RoundShare = 0.8;
    private const double LongestRoundMetres = 0.3;

    private static readonly Bgra32 SnowColour = new(232, 232, 232, 255);

    /// <summary>Builds a tile.</summary>
    /// <param name="source">What it is built from.</param>
    /// <param name="cellMetres">How wide one of its cells is, in metres.</param>
    /// <param name="tileX">Its column, counted in tiles of this size from the world's origin.</param>
    /// <param name="tileY">Its row.</param>
    /// <param name="baseVertex">The slot of its first vertex in the mesh it is written into.</param>
    /// <param name="vertices">Room for <see cref="MaximumVertices"/>.</param>
    /// <param name="indices">Room for <see cref="MaximumIndices"/>.</param>
    /// <param name="pressed">Whether a print pressed the surface anywhere on the tile.</param>
    /// <returns>How many indices were written; nought for a tile with no snow on it.</returns>
    public static int Build(
        in SnowLayerSource source,
        double cellMetres,
        int tileX,
        int tileY,
        int baseVertex,
        Span<Vertex3D> vertices,
        Span<ushort> indices,
        out bool pressed)
    {
        // Rounded over a drop-off by up to this far, and read that far past the tile's edge so the next tile agrees.
        double round = Math.Min(source.DepthMetres * RoundShare, LongestRoundMetres);
        // Include the neighbours used by normals and the extra sample needed to detect a rise.
        double reach = source.Ground.Terrain is null ? BankWidth(round) : Math.Max(RoofInsetMetres, BankWidth(round));
        int margin = 3 + (int)Math.Ceiling(reach / cellMetres);
        int border = Corners + (2 * margin);
        int area = border * border;
        double[] rented = ArrayPool<double>.Shared.Rent(area * 4);
        try
        {
            Grid grid = new(rented, area, border, margin);
            return Build(source, grid, round, cellMetres, tileX, tileY, baseVertex, vertices, indices, out pressed);
        }
        finally
        {
            ArrayPool<double>.Shared.Return(rented);
        }
    }

    // The heights round one tile, laid out a row at a time with a margin all round.
    private readonly ref struct Grid
    {
        public Grid(double[] store, int area, int border, int margin)
        {
            Ground = store.AsSpan(0, area);
            Top = store.AsSpan(area, area);
            Thick = store.AsSpan(area * 2, area);
            Edge = store.AsSpan(area * 3, area);
            Border = border;
            Margin = margin;
        }

        // The surface the snow lies on; NaN where nothing stands.
        public Span<double> Ground { get; }

        // The snow's top.
        public Span<double> Top { get; }

        // How deep the snow lies.
        public Span<double> Thick { get; }

        // How far to the nearest drop-off, in cells.
        public Span<double> Edge { get; }

        public int Border { get; }

        public int Margin { get; }

        // The slot of a corner of the tile's own grid.
        public int Of(int i, int j) => ((j + Margin) * Border) + i + Margin;
    }

    private static int Build(
        in SnowLayerSource source,
        Grid grid,
        double round,
        double cellMetres,
        int tileX,
        int tileY,
        int baseVertex,
        Span<Vertex3D> vertices,
        Span<ushort> indices,
        out bool pressed)
    {
        pressed = false;
        int border = grid.Border;
        int margin = grid.Margin;
        Span<double> ground = grid.Ground;
        Span<double> top = grid.Top;
        Span<double> thick = grid.Thick;
        Span<double> edge = grid.Edge;

        double westX = tileX * Cells * cellMetres;
        double southY = tileY * Cells * cellMetres;
        double tear = Tear(cellMetres);
        bool any = false;

        for (int j = 0; j < border; j++)
        {
            for (int i = 0; i < border; i++)
            {
                double x = westX + ((i - margin) * cellMetres);
                double y = southY + ((j - margin) * cellMetres);
                int at = (j * border) + i;
                if (!source.Ground.TrySample(x, y, out double g))
                {
                    ground[at] = double.NaN;
                    thick[at] = 0.0;
                    top[at] = double.NaN;
                    continue;
                }

                ground[at] = g;
                thick[at] = 0.0;
                any = true;
            }
        }

        if (!any)
        {
            return 0;
        }

        // Use the top buffer for distance to a wall until each vertex receives its final height.
        EdgeDistances(ground, edge, top, border, tear);
        double width = BankWidth(round);
        int roofRadius = (int)Math.Ceiling(RoofInsetMetres / cellMetres);
        double wind = Math.Min(1.0, Math.Sqrt((source.WindX * source.WindX) + (source.WindY * source.WindY)));

        // Only the distance transform needs the full margin. Carried vertices need
        // their neighbour's normal, so two extra rows of final heights suffice.
        int start = margin - 2;
        for (int j = start; j < border - start; j++)
        {
            for (int i = start; i < border - start; i++)
            {
                int at = (j * border) + i;
                if (double.IsNaN(ground[at]))
                {
                    top[at] = double.NaN;
                    continue;
                }

                // Off a slope too steep to hold it the snow slides away.
                double rise = Slope(ground, border, i, j, cellMetres);
                double x = westX + ((i - margin) * cellMetres);
                double y = southY + ((j - margin) * cellMetres);
                double depth = source.DepthMetres * Dunes(x, y, source.WindX, source.WindY)
                    * Math.Clamp((0.9 - rise) / 0.45, 0.0, 1.0);

                // The collision roof is a conservative silhouette. On thin, tilted parts (a wreck's
                // tail, a railing) it can be visibly above the art. Keep their coating on the actual
                // triangles. Only broad, gently sloping roofs can carry a separate raised surface.
                if (source.Ground.Terrain is { } terrain && ground[at] > terrain.SurfaceOver(x, y) + 0.2)
                {
                    depth *= RoofSupport(ground, at, border, roofRadius, cellMetres);
                }

                // A drift builds on the lower side only. Vary its crest along the wall so that
                // the contact line doesn't trace the straight edges of the collision mesh.
                double distance = top[at] * cellMetres;
                if (distance < width)
                {
                    double t = 1.0 - (distance / width);
                    double crest = SnowNoise.At(x / 0.91, y / 0.91);
                    depth *= 1.0 + ((0.15 + (0.50 * wind)) * (0.45 + crest) * t * t * (3.0 - (2.0 * t)));
                }

                // Over a drop-off the snow does not stand to the edge as a cut slab: it thins away to nothing at the lip,
                // where the shaded cover on the surface under it carries on, so no side of it is ever seen.
                if (round > 0.0)
                {
                    double t = Math.Min(edge[at] * cellMetres / round, 1.0);
                    depth *= t * t * (3.0 - (2.0 * t));
                }

                thick[at] = depth;
                top[at] = ground[at] + depth;

                // The prints after, so a print on a slope is as deep. The shading draws a print's top
                // ShadedDeepestMetres itself; the surface takes only what lies deeper.
                if (source.Prints is { } prints && depth > ThinnestMetres)
                {
                    double print = SmoothPrint(prints, x, y, ground[at], cellMetres);
                    pressed |= print != 0.0;
                    top[at] += SurfaceShare(print, depth, WholeShare(source.Whole, x, y));
                }
            }
        }

        // The grid's corners. A print's own fine slope is laid over their normals by the shading, from the track map.
        Vector3d anchor = source.Anchor;
        for (int j = 0; j < Corners; j++)
        {
            for (int i = 0; i < Corners; i++)
            {
                int at = grid.Of(i, j);
                double x = westX + (i * cellMetres);
                double y = southY + (j * cellMetres);
                double z = double.IsNaN(top[at]) ? anchor.Z : top[at];
                vertices[(j * Corners) + i] = new Vertex3D(
                    new Vector3f((float)(x - anchor.X), (float)(y - anchor.Y), (float)(z - anchor.Z)),
                    Normal(top, ground, border, i + margin, j + margin, cellMetres),
                    0f,
                    0f,
                    colour: SnowColour);
            }
        }

        // Each corner standing on something higher than a neighbour -- the top of a wall, a kerb, a step -- also has a
        // copy of itself at the height of the snow on that lower neighbour. A cell across the foot of the wall is then
        // laid with those copies in its high corners: the lower snow carries on a cell into the wall, and the wall
        // itself, drawn over it, is where it is seen to end -- along the wall's own line, not the grid's staircase.
        int carried = (Corners * Corners) + (4 * Corners);
        Span<bool> into = stackalloc bool[Corners * Corners];
        Span<double> intoTop = stackalloc double[Corners * Corners];
        for (int j = 0; j < Corners; j++)
        {
            for (int i = 0; i < Corners; i++)
            {
                int at = grid.Of(i, j);
                int k = (j * Corners) + i;
                into[k] = false;
                if (double.IsNaN(ground[at]))
                {
                    continue;
                }

                int best = -1;
                // All eight round it: a triangle across a wall that runs aslant the grid has its low corner on the diagonal.
                foreach (int next in (ReadOnlySpan<int>)[
                    at + 1, at - 1, at + border, at - border, at + border + 1, at + border - 1, at - border + 1, at - border - 1])
                {
                    if (!double.IsNaN(ground[next]) && ground[at] - ground[next] > tear && thick[next] > ThinnestMetres
                        && (best < 0 || top[next] > top[best]))
                    {
                        best = next;
                    }
                }

                if (best < 0)
                {
                    continue;
                }

                into[k] = true;
                intoTop[k] = top[best];
                Vertex3D own = vertices[k];
                int bestI = best % border;
                int bestJ = best / border;
                vertices[carried + k] = new Vertex3D(
                    new Vector3f(own.Position.X, own.Position.Y, (float)(top[best] - anchor.Z)),
                    Normal(top, ground, border, bestI, bestJ, cellMetres),
                    0f,
                    0f,
                    colour: SnowColour);
            }
        }

        // The cells: each split along the diagonal whose ends lie closer in height, so the crease runs with the surface.
        // A trench wall aslant the grid then folds along its own line; split one way only, every other cell crossed it
        // and its edge was a row of teeth, which a low sun drew out into a saw.
        int count = 0;
        Footing footing = new(ground, thick, top, into, intoTop, tear, baseVertex, carried);
        for (int j = 0; j < Cells; j++)
        {
            for (int i = 0; i < Cells; i++)
            {
                int a = grid.Of(i, j);
                int b = a + 1;
                int c = a + border;
                int d = c + 1;

                int ka = (j * Corners) + i;
                int kb = ka + 1;
                int kc = ka + Corners;
                int kd = kc + 1;
                if (Math.Abs(top[a] - top[d]) <= Math.Abs(top[b] - top[c]))
                {
                    count = footing.Lay(indices, count, (a, ka), (b, kb), (d, kd));
                    count = footing.Lay(indices, count, (a, ka), (d, kd), (c, kc));
                }
                else
                {
                    count = footing.Lay(indices, count, (a, ka), (b, kb), (c, kc));
                    count = footing.Lay(indices, count, (b, kb), (d, kd), (c, kc));
                }
            }
        }

        if (count == 0)
        {
            return 0;
        }

        // The skirt: each edge's corners hung down past the ground.
        int foot = Corners * Corners;
        for (int side = 0; side < 4; side++)
        {
            for (int k = 0; k < Corners; k++)
            {
                (int i, int j) = Edge(side, k);
                int at = grid.Of(i, j);
                Vertex3D upper = vertices[(j * Corners) + i];
                float drop = (float)(thick[at] + 0.15);
                vertices[foot + (side * Corners) + k] = new Vertex3D(
                    upper.Position - new Vector3f(0f, 0f, drop),
                    upper.Normal,
                    0f,
                    0f,
                    colour: SnowColour);
            }

            for (int k = 0; k < Cells; k++)
            {
                (int i0, int j0) = Edge(side, k);
                (int i1, int j1) = Edge(side, k + 1);
                int at0 = grid.Of(i0, j0);
                int at1 = grid.Of(i1, j1);
                if (double.IsNaN(ground[at0]) || double.IsNaN(ground[at1])
                    || thick[at0] <= ThinnestMetres || thick[at1] <= ThinnestMetres
                    || Math.Abs(ground[at0] - ground[at1]) > tear)
                {
                    continue;
                }

                ushort t0 = (ushort)(baseVertex + (j0 * Corners) + i0);
                ushort t1 = (ushort)(baseVertex + (j1 * Corners) + i1);
                ushort f0 = (ushort)(baseVertex + foot + (side * Corners) + k);
                ushort f1 = (ushort)(f0 + 1);
                count = Triangle(indices, count, t0, t1, f1);
                count = Triangle(indices, count, t0, f1, f0);
            }
        }

        return count;
    }

    /// <summary>How much deeper than its mean the snow lies at a point: the low dunes the wind has laid across itself.</summary>
    /// <param name="x">The point's world X, in metres.</param>
    /// <param name="y">Its world Y.</param>
    /// <param name="windX">The direction the wind blows towards, X.</param>
    /// <param name="windY">Its Y.</param>
    /// <returns>A factor about one.</returns>
    /// <remarks>
    /// Drifts are long across the wind and short along it, so the noise is stretched across it: crests several
    /// metres apart one way and twenty or more the other. Calm air leaves the dunes round, and lower.
    /// </remarks>
    public static double Dunes(double x, double y, float windX, float windY)
    {
        double strength = Math.Min(Math.Sqrt((windX * windX) + (windY * windY)), 1.0);
        double ax = strength > 1e-3 ? windX / strength : 1.0;
        double ay = strength > 1e-3 ? windY / strength : 0.0;
        double along = (x * ax) + (y * ay);
        double across = (-x * ay) + (y * ax);
        double stretch = 1.0 + (2.0 * strength);
        double broad = SnowNoise.At(along / 7.0, across / (7.0 * stretch));
        double fine = SnowNoise.At((along / 2.6) + 17.3, (across / (2.6 * stretch)) - 5.1);
        double n = (broad * 0.8) + (fine * 0.2);
        return 1.0 + (((n * 2.0) - 1.0) * DuneShare * (0.5 + (0.5 * strength)));
    }

    /// <summary>How much of a print the surface takes at a point, as it shares the print with the shading.</summary>
    /// <param name="print">The print's height against the cover, in metres: below nought a hollow, above a rim.</param>
    /// <param name="depth">How deep the snow lies there.</param>
    /// <param name="whole">How far into the square where the surface takes the whole print, nought to one.</param>
    /// <returns>The height the surface is raised or lowered by.</returns>
    /// <remarks>
    /// A rim is always the surface's: it stands up out of the snow and has a side to see. Of a hollow, inside the
    /// square the surface takes all; outside it, only what is deeper than the shading draws; between, a blend --
    /// the same blend the shading takes the other share by (kTrackWholeFade), so the two always add up to the print.
    /// </remarks>
    public static double SurfaceShare(double print, double depth, double whole)
    {
        if (print >= 0.0)
        {
            return print;
        }

        double hollow = Math.Max(print, -depth * 0.97);
        return Math.Min(hollow + (SnowPrints.ShadedDeepestMetres * (1.0 - whole)), 0.0);
    }

    /// <summary>How far into the square where the surface takes the whole print a point is, nought to one.</summary>
    /// <param name="whole">The square: its middle and half its side.</param>
    /// <param name="x">The point's world X.</param>
    /// <param name="y">Its world Y.</param>
    /// <returns>One inside it by more than <see cref="WholePrintFadeMetres"/>, nought outside it.</returns>
    public static double WholeShare((double X, double Y, double Half) whole, double x, double y)
    {
        double from = Math.Max(Math.Abs(x - whole.X), Math.Abs(y - whole.Y));
        return Math.Clamp((whole.Half - from) / WholePrintFadeMetres, 0.0, 1.0);
    }

    // A print's depth spread over a hand's width round a corner. The surface's corners are wider apart than the track
    // map's cells, and a hole read at its corners alone has walls as steep as the grid allows and as jagged; the same
    // width at every size of tile, so a trench is the same shape where one size meets the next.
    private static double SmoothPrint(SnowPrintField prints, double x, double y, double ground, double cellMetres)
    {
        double r = Math.Max(PrintSpreadMetres, cellMetres * 0.5);
        return (prints.Sample(x, y, ground) * 0.4)
            + ((prints.Sample(x + r, y, ground) + prints.Sample(x - r, y, ground)
                + prints.Sample(x, y + r, ground) + prints.Sample(x, y - r, ground)) * 0.15);
    }

    // How far apart in height two corners a cell apart may stand and still be one slope: about fifty degrees.
    private static double Tear(double cellMetres) => (cellMetres * 1.2) + 0.05;

    private const double RoofInsetMetres = 0.75;

    // Sample across the footprint, since a single cell at the crest of a curved object can be
    // level even when both sides fall away sharply. A missing neighbour cannot support a cap.
    private static double RoofSupport(ReadOnlySpan<double> ground, int at, int border, int radius, double cell)
    {
        int row = radius * border;
        double drop = 0.0;
        foreach (int offset in (ReadOnlySpan<int>)[radius, -radius, row, -row, row + radius, row - radius, -row + radius, -row - radius])
        {
            double change = Math.Abs(ground[at + offset] - ground[at]);
            if (!(change < 0.32 * radius * cell))
            {
                return 0.0;
            }
            drop = Math.Max(drop, change);
        }

        double t = Math.Clamp((0.32 - (drop / (radius * cell))) / 0.18, 0.0, 1.0);
        return t * t * (3.0 - (2.0 * t));
    }

    private static double BankWidth(double round) => round * 2.25;

    // A height discontinuity has two sides. Propagating the upper lip's distance across
    // the discontinuity carved a moat in the snow at the foot of every wall.
    private static void EdgeDistances(ReadOnlySpan<double> ground, Span<double> lip, Span<double> bank, int border, double tear)
    {
        const double Far = 1e9;
        bool edges = false;
        lip.Fill(Far);
        bank.Fill(Far);
        for (int j = 1; j < border - 1; j++)
        {
            for (int i = 1; i < border - 1; i++)
            {
                int at = (j * border) + i;
                double here = ground[at];
                if (double.IsNaN(here))
                {
                    continue;
                }

                foreach (int next in (ReadOnlySpan<int>)[at - 1, at + 1, at - border, at + border])
                {
                    double step = ground[next] - here;
                    if (double.IsNaN(step) || step < -tear)
                    {
                        lip[at] = 0.0;
                        edges = true;
                    }
                    else if (step > tear)
                    {
                        bank[at] = 0.0;
                        edges = true;
                    }
                }
            }
        }

        if (!edges)
        {
            return;
        }

        // Two chamfer passes along connected ground. The margin contains the complete
        // footprint of both profiles, including at the seam of adjacent tiles.
        for (int direction = 1; direction >= -1; direction -= 2)
        {
            int row = direction * border;
            for (int j = 1; j < border - 1; j++)
            {
                for (int i = 1; i < border - 1; i++)
                {
                    int index = (j * border) + i;
                    int at = direction > 0 ? index : ground.Length - 1 - index;
                    foreach (int next in (ReadOnlySpan<int>)[at - direction, at - row, at - row - 1, at - row + 1])
                    {
                        if (Math.Abs(ground[next] - ground[at]) <= tear)
                        {
                            double cost = next == at - direction || next == at - row ? 1.0 : 1.41421356;
                            lip[at] = Math.Min(lip[at], lip[next] + cost);
                            bank[at] = Math.Min(bank[at], bank[next] + cost);
                        }
                    }
                }
            }
        }
    }

    // Lays the cells' triangles: one on a single surface as it is, one across the foot of a wall with its high
    // corners carried down into the wall at the height of the snow below.
    private readonly ref struct Footing
    {
        private readonly ReadOnlySpan<double> _ground;
        private readonly ReadOnlySpan<double> _thick;
        private readonly ReadOnlySpan<double> _top;
        private readonly ReadOnlySpan<bool> _into;
        private readonly ReadOnlySpan<double> _intoTop;
        private readonly double _tear;
        private readonly int _base;
        private readonly int _carried;

        public Footing(
            ReadOnlySpan<double> ground,
            ReadOnlySpan<double> thick,
            ReadOnlySpan<double> top,
            ReadOnlySpan<bool> into,
            ReadOnlySpan<double> intoTop,
            double tear,
            int baseVertex,
            int carried)
        {
            _ground = ground;
            _thick = thick;
            _top = top;
            _into = into;
            _intoTop = intoTop;
            _tear = tear;
            _base = baseVertex;
            _carried = carried;
        }

        // A triangle by its corners' slots in the height grid and in the tile's own grid.
        public int Lay(Span<ushort> indices, int count, (int At, int K) a, (int At, int K) b, (int At, int K) c)
        {
            double ga = _ground[a.At];
            double gb = _ground[b.At];
            double gc = _ground[c.At];
            if (double.IsNaN(ga) || double.IsNaN(gb) || double.IsNaN(gc))
            {
                return count;
            }

            double low = Math.Min(ga, Math.Min(gb, gc));
            double lowTop = ga == low ? _top[a.At] : gb == low ? _top[b.At] : _top[c.At];
            if (!Corner(a, ga, low, lowTop, out ushort va)
                || !Corner(b, gb, low, lowTop, out ushort vb)
                || !Corner(c, gc, low, lowTop, out ushort vc))
            {
                return count;
            }

            return Triangle(indices, count, va, vb, vc);
        }

        // A corner on the lowest surface of its triangle stands as it is, if snow lies there; one higher stands in
        // for the wall's foot, carried down, if it can be -- and only to the snow this triangle carries on, not to a
        // ledge halfway up the wall it happens to stand beside.
        private bool Corner((int At, int K) corner, double ground, double low, double lowTop, out ushort vertex)
        {
            if (ground - low <= _tear)
            {
                vertex = (ushort)(_base + corner.K);
                return _thick[corner.At] > ThinnestMetres;
            }

            vertex = (ushort)(_base + _carried + corner.K);
            return _into[corner.K] && Math.Abs(_intoTop[corner.K] - lowTop) <= _tear;
        }
    }

    private static int Triangle(Span<ushort> indices, int count, ushort a, ushort b, ushort c)
    {
        indices[count] = a;
        indices[count + 1] = b;
        indices[count + 2] = c;
        return count + 3;
    }

    // The corner k along one edge of the grid: south, east, north, west.
    private static (int I, int J) Edge(int side, int k) => side switch
    {
        0 => (k, 0),
        1 => (Cells, k),
        2 => (Cells - k, Cells),
        _ => (0, Cells - k),
    };

    // How steeply the ground climbs at a corner, as rise over run; a corner beside a tear reads level.
    private static double Slope(ReadOnlySpan<double> ground, int border, int i, int j, double cell)
    {
        double here = ground[(j * border) + i];
        double east = Neighbour(ground, border, i + 1, j, here, cell);
        double west = Neighbour(ground, border, i - 1, j, here, cell);
        double north = Neighbour(ground, border, i, j + 1, here, cell);
        double south = Neighbour(ground, border, i, j - 1, here, cell);
        double gx = (east - west) / (2.0 * cell);
        double gy = (north - south) / (2.0 * cell);
        return Math.Sqrt((gx * gx) + (gy * gy));
    }

    // The surface's normal at a corner, from the heights round it. A neighbour across a tear in the ground under it
    // counts as level with it; a steep slope of snow alone -- a trench's wall, a drift's lee -- is still a slope.
    private static Vector3f Normal(ReadOnlySpan<double> top, ReadOnlySpan<double> ground, int border, int i, int j, double cell)
    {
        int at = (j * border) + i;
        double here = top[at];
        if (double.IsNaN(here))
        {
            return Vector3f.UnitZ;
        }

        double tear = Tear(cell);
        double east = Across(top, ground, at, at + 1, tear);
        double west = Across(top, ground, at, at - 1, tear);
        double north = Across(top, ground, at, at + border, tear);
        double south = Across(top, ground, at, at - border, tear);
        double nx = -(east - west) / (2.0 * cell);
        double ny = -(north - south) / (2.0 * cell);
        double length = Math.Sqrt((nx * nx) + (ny * ny) + 1.0);
        return new Vector3f((float)(nx / length), (float)(ny / length), (float)(1.0 / length));
    }

    // The snow's top at a neighbouring corner, or at this one where the ground between them tears.
    private static double Across(ReadOnlySpan<double> top, ReadOnlySpan<double> ground, int at, int next, double tear) =>
        double.IsNaN(top[next]) || Math.Abs(ground[next] - ground[at]) > tear ? top[at] : top[next];

    private static double Neighbour(ReadOnlySpan<double> heights, int border, int i, int j, double here, double cell)
    {
        double there = heights[(j * border) + i];
        return double.IsNaN(there) || Math.Abs(there - here) > Tear(cell) ? here : there;
    }
}
