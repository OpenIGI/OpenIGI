namespace OpenIGI.Import.Procedural;

/// <summary>A hole in a wall: a door or a window.</summary>
/// <param name="Along">Where its middle is along the wall, metres from the wall's middle.</param>
/// <param name="Width">Its width.</param>
/// <param name="Bottom">Its sill above the wall's foot (nought for a door).</param>
/// <param name="Height">Its height.</param>
public readonly record struct WallOpening(double Along, double Width, double Bottom, double Height);

/// <summary>Which wall of a building: its front faces north (+Y), so a heading turns the front where it is wanted.</summary>
public enum BuildingSide
{
    /// <summary>The front, toward +Y.</summary>
    Front,

    /// <summary>The back, toward -Y.</summary>
    Back,

    /// <summary>The left, toward -X.</summary>
    Left,

    /// <summary>The right, toward +X.</summary>
    Right,
}

/// <summary>A building's settings.</summary>
/// <param name="Width">Across, east to west, metres.</param>
/// <param name="Depth">Front to back.</param>
/// <param name="Storeys">How many floors.</param>
public sealed record BuildingSpec(double Width, double Depth, int Storeys)
{
    /// <summary>Gets the height of a storey, floor to floor.</summary>
    public double StoreyHeight { get; init; } = 3.2;

    /// <summary>Gets how thick the walls are.</summary>
    public double WallThickness { get; init; } = 0.3;

    /// <summary>Gets the walls' material.</summary>
    public string Walls { get; init; } = "plaster";

    /// <summary>Gets the floors' material.</summary>
    public string Floors { get; init; } = "concrete";

    /// <summary>Gets the roof's material.</summary>
    public string Roof { get; init; } = "concrete";

    /// <summary>Gets the doors on the ground floor: which wall, and where along it (metres from its middle).</summary>
    public IReadOnlyList<(BuildingSide Side, double Along)> Doors { get; init; } = [(BuildingSide.Front, 0)];

    /// <summary>Gets the metres between windows along a wall; nought for none.</summary>
    public double WindowSpacing { get; init; } = 3.5;

    /// <summary>Gets whether the roof has a parapet round it (and stairs up to it).</summary>
    public bool Parapet { get; init; } = true;

    /// <summary>Gets whether stairs go up inside, floor to floor (and to the roof when it has a parapet).</summary>
    public bool Stairs { get; init; } = true;
}

/// <summary>
/// Buildings and structures made from boxes, for levels built from prompts: houses and barracks of several storeys with doors,
/// windows, floors, stairs and a roof to stand on; watchtowers; bunkers; walls with openings; fences, stairs, ramps, sandbag walls.
/// All are in metres about their origin, the middle of their footprint on the ground, front to +Y.
/// </summary>
public static class Architecture
{
    private const double DoorWidth = 1.2;
    private const double DoorHeight = 2.2;
    private const double WindowWidth = 1.2;
    private const double WindowSill = 1.0;
    private const double WindowHeight = 1.2;
    private const double StepRise = 0.2;
    private const double StepRun = 0.3;

    /// <summary>A straight wall along X, centred on the origin, with openings.</summary>
    /// <param name="shape">The shape to add to.</param>
    /// <param name="length">Its length.</param>
    /// <param name="height">Its height.</param>
    /// <param name="thickness">Its thickness.</param>
    /// <param name="material">Its material.</param>
    /// <param name="openings">Its doors and windows.</param>
    /// <param name="z">Its foot's height.</param>
    /// <returns>The shape.</returns>
    public static ShapeBuilder Wall(ShapeBuilder shape, double length, double height, double thickness, string material, IReadOnlyList<WallOpening>? openings = null, double z = 0) =>
        WallAlong(shape, -length / 2, length / 2, -thickness / 2, thickness / 2, z, z + height, alongX: true, material, openings ?? []);

    /// <summary>A building of storeys: walls with doors and windows, floors, stairs inside, a roof with a parapet.</summary>
    /// <param name="shape">The shape to add to.</param>
    /// <param name="spec">Its settings.</param>
    /// <returns>The shape.</returns>
    public static ShapeBuilder Building(ShapeBuilder shape, BuildingSpec spec)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(spec);
        double w = Math.Max(3, spec.Width), d = Math.Max(3, spec.Depth), t = spec.WallThickness, h = spec.StoreyHeight;
        int storeys = Math.Clamp(spec.Storeys, 1, 12);
        double slab = 0.25;
        double hx = w / 2, hy = d / 2;

        // Stairs in the back-left corner, rising toward the front along the left wall.
        int steps = (int)Math.Ceiling(h / StepRise);
        double stairLength = steps * StepRun;
        double stairWidth = 1.2;
        bool stairs = spec.Stairs && (storeys > 1 || spec.Parapet) && stairLength < d - (2 * t) - 1.5 && w > stairWidth + (2 * t) + 2;
        (double X0, double Y0, double X1, double Y1) hole = (-hx + t, -hy + t, -hx + t + stairWidth, -hy + t + stairLength);

        for (int s = 0; s < storeys; s++)
        {
            double z0 = s * h;
            double z1 = z0 + h;

            // The floor: the ground floor's a slab on the ground; above, a slab with the stairwell open.
            if (s == 0)
            {
                shape.Box(-hx + t, -hy + t, -0.05, hx - t, hy - t, 0.05, spec.Floors);
            }
            else
            {
                Slab(shape, -hx + t, -hy + t, hx - t, hy - t, z0 - slab, z0, stairs ? hole : null, spec.Floors);
            }

            foreach (BuildingSide side in (BuildingSide[])[BuildingSide.Front, BuildingSide.Back, BuildingSide.Left, BuildingSide.Right])
            {
                double length = side is BuildingSide.Front or BuildingSide.Back ? w : d - (2 * t);
                List<WallOpening> openings = [];
                if (s == 0)
                {
                    openings.AddRange(spec.Doors.Where(door => door.Side == side).Select(static door => new WallOpening(door.Along, DoorWidth, 0, DoorHeight)));
                }

                if (spec.WindowSpacing > 0)
                {
                    int count = (int)Math.Floor((length - 1) / spec.WindowSpacing);
                    for (int i = 0; i < count; i++)
                    {
                        double along = (-(count - 1) * spec.WindowSpacing / 2) + (i * spec.WindowSpacing);
                        bool clear = openings.All(o => Math.Abs(o.Along - along) > (o.Width + WindowWidth) / 2 + 0.4);
                        bool besideStairs = stairs && side == BuildingSide.Left;
                        if (clear && !besideStairs)
                        {
                            openings.Add(new WallOpening(along, WindowWidth, WindowSill, Math.Min(WindowHeight, h - WindowSill - 0.4)));
                        }
                    }
                }

                switch (side)
                {
                    case BuildingSide.Front:
                        WallAlong(shape, -hx, hx, hy - t, hy, z0, z1, alongX: true, spec.Walls, openings);
                        break;
                    case BuildingSide.Back:
                        WallAlong(shape, -hx, hx, -hy, -hy + t, z0, z1, alongX: true, spec.Walls, Mirror(openings));
                        break;
                    case BuildingSide.Left:
                        WallAlong(shape, -hy + t, hy - t, -hx, -hx + t, z0, z1, alongX: false, spec.Walls, Mirror(openings));
                        break;
                    default:
                        WallAlong(shape, -hy + t, hy - t, hx - t, hx, z0, z1, alongX: false, spec.Walls, openings);
                        break;
                }
            }

            bool toRoof = s == storeys - 1;
            if (stairs && (!toRoof || spec.Parapet))
            {
                Steps(shape, hole.X0, hole.X1, hole.Y0, z0, steps, StepRise * (h / (steps * StepRise)), StepRun, alongY: true, spec.Floors);
            }
        }

        // The roof, open over the stairs when they come up to it, and its parapet.
        double top = storeys * h;
        Slab(shape, -hx, -hy, hx, hy, top - slab, top, stairs && spec.Parapet ? hole : null, spec.Roof);
        if (spec.Parapet)
        {
            const double rail = 1.0, pt = 0.2;
            shape.Box(-hx, hy - pt, top, hx, hy, top + rail, spec.Walls);
            shape.Box(-hx, -hy, top, hx, -hy + pt, top + rail, spec.Walls);
            shape.Box(-hx, -hy + pt, top, -hx + pt, hy - pt, top + rail, spec.Walls);
            shape.Box(hx - pt, -hy + pt, top, hx, hy - pt, top + rail, spec.Walls);
            if (stairs)
            {
                // A low rail round the stairwell's open sides on the roof.
                shape.Box(hole.X1, hole.Y0, top, hole.X1 + 0.1, hole.Y1, top + rail, "metal");
                shape.Box(hole.X0, hole.Y0, top, hole.X1, hole.Y0 + 0.1, top + rail, "metal");
            }
        }

        return shape;
    }

    /// <summary>A watchtower: four legs, braced, a platform with a railing and a roof, and steep stairs up one side.</summary>
    /// <param name="shape">The shape.</param>
    /// <param name="height">The platform's height.</param>
    /// <param name="size">The platform's side.</param>
    /// <param name="material">The frame's material.</param>
    /// <param name="roof">Whether it has a roof.</param>
    /// <returns>The shape.</returns>
    public static ShapeBuilder Tower(ShapeBuilder shape, double height, double size, string material = "wood", bool roof = true)
    {
        ArgumentNullException.ThrowIfNull(shape);
        height = Math.Clamp(height, 2, 40);
        size = Math.Clamp(size, 2, 12);
        double h = size / 2, leg = 0.25;
        foreach ((double x, double y) in (ReadOnlySpan<(double, double)>)[(-h, -h), (h - leg, -h), (-h, h - leg), (h - leg, h - leg)])
        {
            shape.Box(x, y, 0, x + leg, y + leg, height + (roof ? 2.6 : 1.1), material);
        }

        for (double z = 2.5; z < height - 0.5; z += 3)
        {
            shape.Box(-h, -h, z, h, -h + 0.12, z + 0.15, material);
            shape.Box(-h, h - 0.12, z, h, h, z + 0.15, material);
            shape.Box(-h, -h, z, -h + 0.12, h, z + 0.15, material);
            shape.Box(h - 0.12, -h, z, h, h, z + 0.15, material);
        }

        shape.Box(-h, -h, height - 0.2, h, h, height, material);
        const double gap = 1.0;
        shape.Box(-h, h - 0.1, height, h, h, height + 1.0, material);
        shape.Box(-h, -h, height, -h + 0.1, h, height + 1.0, material);
        shape.Box(h - 0.1, -h, height, h, h, height + 1.0, material);
        shape.Box(-h + gap, -h, height, h, -h + 0.1, height + 1.0, material);
        if (roof)
        {
            shape.Box(-h - 0.3, -h - 0.3, height + 2.6, h + 0.3, h + 0.3, height + 2.8, "corrugated");
        }

        // Steep stairs from the ground at the back up to the platform's open corner.
        int steps = (int)Math.Ceiling(height / 0.25);
        double run = Math.Min(0.25, 8.0 / steps);
        Steps(shape, -h, -h + gap, -h - (steps * run), 0, steps, height / steps, run, alongY: true, material);
        return shape;
    }

    /// <summary>A bunker: thick concrete walls, a door at the front, firing slits all round, a roof covered in sandbags.</summary>
    /// <param name="shape">The shape.</param>
    /// <param name="width">Across.</param>
    /// <param name="depth">Front to back.</param>
    /// <param name="height">Inside height.</param>
    /// <returns>The shape.</returns>
    public static ShapeBuilder Bunker(ShapeBuilder shape, double width, double depth, double height = 2.4)
    {
        ArgumentNullException.ThrowIfNull(shape);
        BuildingSpec spec = new(width, depth, 1)
        {
            StoreyHeight = height,
            WallThickness = 0.6,
            Walls = "concrete",
            Roof = "concrete",
            WindowSpacing = 0,
            Parapet = false,
            Stairs = false,
        };
        double hx = width / 2, hy = depth / 2, t = spec.WallThickness;

        // Slits: a long low opening each side, at eye height.
        double slit = 0.25, sill = 1.4;
        WallAlong(shape, -hx, hx, hy - t, hy, 0, height, alongX: true, "concrete", [new(0, DoorWidth, 0, DoorHeight), new(-hx / 2 - 0.3, 1.6, sill, slit), new(hx / 2 + 0.3, 1.6, sill, slit)]);
        WallAlong(shape, -hx, hx, -hy, -hy + t, 0, height, alongX: true, "concrete", [new(0, 2.5, sill, slit)]);
        WallAlong(shape, -hy + t, hy - t, -hx, -hx + t, 0, height, alongX: false, "concrete", [new(0, 1.6, sill, slit)]);
        WallAlong(shape, -hy + t, hy - t, hx - t, hx, 0, height, alongX: false, "concrete", [new(0, 1.6, sill, slit)]);
        shape.Box(-hx + t, -hy + t, -0.05, hx - t, hy - t, 0.05, "concrete");
        shape.Box(-hx - 0.2, -hy - 0.2, height, hx + 0.2, hy + 0.2, height + 0.4, "concrete");
        shape.Box(-hx, -hy, height + 0.4, hx, hy, height + 0.8, "sandbag");
        return shape;
    }

    /// <summary>A fence along X, centred: posts, and solid panels or two rails between them.</summary>
    /// <param name="shape">The shape.</param>
    /// <param name="length">Its length.</param>
    /// <param name="height">Its height.</param>
    /// <param name="material">Its material.</param>
    /// <param name="solid">Panels rather than rails.</param>
    /// <returns>The shape.</returns>
    public static ShapeBuilder Fence(ShapeBuilder shape, double length, double height = 2, string material = "metal", bool solid = true)
    {
        ArgumentNullException.ThrowIfNull(shape);
        int posts = Math.Max(2, (int)Math.Ceiling(length / 3) + 1);
        double step = length / (posts - 1), x0 = -length / 2;
        for (int i = 0; i < posts; i++)
        {
            double x = x0 + (i * step);
            shape.Box(x - 0.08, -0.08, 0, x + 0.08, 0.08, height + 0.1, material);
        }

        if (solid)
        {
            shape.Box(x0, -0.03, 0, -x0, 0.03, height, material == "metal" ? "corrugated" : material);
        }
        else
        {
            shape.Box(x0, -0.04, height * 0.45, -x0, 0.04, (height * 0.45) + 0.1, material);
            shape.Box(x0, -0.04, height - 0.1, -x0, 0.04, height, material);
        }

        return shape;
    }

    /// <summary>A straight flight of stairs climbing toward +Y, centred across X, from the origin.</summary>
    /// <param name="shape">The shape.</param>
    /// <param name="width">Its width.</param>
    /// <param name="height">How high it climbs.</param>
    /// <param name="material">Its material.</param>
    /// <returns>The shape.</returns>
    public static ShapeBuilder Stairs(ShapeBuilder shape, double width, double height, string material = "concrete")
    {
        int steps = Math.Max(1, (int)Math.Ceiling(height / StepRise));
        return Steps(shape, -width / 2, width / 2, -(steps * StepRun) / 2, 0, steps, height / steps, StepRun, alongY: true, material);
    }

    /// <summary>A ramp climbing toward +Y, centred, solid underneath (as steps of a few centimetres, so it is walked smoothly).</summary>
    /// <param name="shape">The shape.</param>
    /// <param name="width">Its width.</param>
    /// <param name="length">Its length.</param>
    /// <param name="height">How high it climbs.</param>
    /// <param name="material">Its material.</param>
    /// <returns>The shape.</returns>
    public static ShapeBuilder Ramp(ShapeBuilder shape, double width, double length, double height, string material = "concrete")
    {
        int steps = Math.Clamp((int)Math.Ceiling(height / 0.05), 1, 400);
        return Steps(shape, -width / 2, width / 2, -length / 2, 0, steps, height / steps, length / steps, alongY: true, material);
    }

    /// <summary>A low wall of sandbags along X, centred.</summary>
    /// <param name="shape">The shape.</param>
    /// <param name="length">Its length.</param>
    /// <param name="height">Its height (default chest high, 1.1 m).</param>
    /// <returns>The shape.</returns>
    public static ShapeBuilder Sandbags(ShapeBuilder shape, double length, double height = 1.1)
    {
        ArgumentNullException.ThrowIfNull(shape);
        int rows = Math.Max(1, (int)Math.Round(height / 0.22));
        for (int r = 0; r < rows; r++)
        {
            double inset = r * 0.04;
            shape.Box(-length / 2 + inset, -0.35 + inset, r * height / rows, (length / 2) - inset, 0.35 - inset, (r + 1) * height / rows, "sandbag");
        }

        return shape;
    }

    // A straight wall between two points along one axis, its holes cut by laying it in pieces round them.
    private static ShapeBuilder WallAlong(ShapeBuilder shape, double from, double to, double across0, double across1, double z0, double z1, bool alongX, string material, IReadOnlyList<WallOpening> openings)
    {
        double middle = (from + to) / 2;
        void Piece(double a0, double a1, double b0, double b1)
        {
            if (a1 - a0 > 1e-3 && b1 - b0 > 1e-3)
            {
                if (alongX)
                {
                    shape.Box(a0, across0, b0, a1, across1, b1, material);
                }
                else
                {
                    shape.Box(across0, a0, b0, across1, a1, b1, material);
                }
            }
        }

        double at = from;
        foreach (WallOpening o in openings.OrderBy(static o => o.Along))
        {
            double o0 = Math.Clamp(middle + o.Along - (o.Width / 2), from, to);
            double o1 = Math.Clamp(middle + o.Along + (o.Width / 2), from, to);
            if (o0 < at)
            {
                continue;
            }

            Piece(at, o0, z0, z1);
            Piece(o0, o1, z0, Math.Min(z1, z0 + o.Bottom));
            Piece(o0, o1, Math.Min(z1, z0 + o.Bottom + o.Height), z1);
            at = o1;
        }

        Piece(at, to, z0, z1);
        return shape;
    }

    // A wall's openings seen from its other face: along it the other way.
    private static List<WallOpening> Mirror(List<WallOpening> openings) => [.. openings.Select(static o => o with { Along = -o.Along })];

    // A floor slab with a rectangular hole: the four strips round it.
    private static void Slab(ShapeBuilder shape, double x0, double y0, double x1, double y1, double z0, double z1, (double X0, double Y0, double X1, double Y1)? hole, string material)
    {
        if (hole is not { } h)
        {
            shape.Box(x0, y0, z0, x1, y1, z1, material);
            return;
        }

        shape.Box(x0, y0, z0, h.X0, y1, z1, material);
        shape.Box(h.X1, y0, z0, x1, y1, z1, material);
        shape.Box(h.X0, y0, z0, h.X1, h.Y0, z1, material);
        shape.Box(h.X0, h.Y1, z0, h.X1, y1, z1, material);
    }

    // Steps climbing along Y (or X), each a block from the start's floor to its tread, so the flight is solid underneath.
    private static ShapeBuilder Steps(ShapeBuilder shape, double across0, double across1, double start, double z, int count, double rise, double run, bool alongY, string material)
    {
        for (int i = 0; i < count; i++)
        {
            double a0 = start + (i * run), a1 = a0 + run, top = z + ((i + 1) * rise);
            if (alongY)
            {
                shape.Box(across0, a0, z, across1, a1, top, material);
            }
            else
            {
                shape.Box(a0, across0, z, a1, across1, top, material);
            }
        }

        return shape;
    }
}
