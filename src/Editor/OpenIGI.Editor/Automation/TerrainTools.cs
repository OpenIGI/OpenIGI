using System.Text.Json.Nodes;
using OpenIGI.Core.Numerics;
using OpenIGI.Import.Procedural;
using OpenIGI.Editor.Automation.Tools;
using OpenIGI.Editor.Terrain;
using OpenIGI.Game.World;
using OpenIGI.Host.Editor;
using static OpenIGI.Editor.Automation.ToolSchema;

namespace OpenIGI.Editor.Automation;

/// <summary>The ground: what it is, its heights, shaping it by brush or by formula, painting its materials, growing it.</summary>
internal static class TerrainTools
{
    private const string Group = "terrain";

    /// <summary>Gets the tools.</summary>
    /// <param name="host">The running game, whose ground they shape.</param>
    /// <returns>The tools.</returns>
    public static IEnumerable<AutomationTool> All(IEditorHost host)
    {
        yield return new FunctionTool(
            "terrain_info",
            Group,
            ToolEffect.Reads,
            "What ground the open mission has that can be shaped: each height grid with the world rectangle it covers and its spacing, the mountain areas, the ground materials that can be painted, and any limit on heights.",
            Object(null),
            (c, _) => Info(Terrain(host, c)));

        yield return new FunctionTool(
            "terrain_sample",
            Group,
            ToolEffect.Reads,
            "Heights of the ground in metres: at given points, or on a grid over a rectangle (at most 64x64 samples). Also gives the slope in degrees, to pick flat places to build.",
            Object(
                null,
                ("points", Array("Points [x, y] in metres.", Array("A point.", Number("metres"))), false),
                ("rect", Array("A rectangle [west, south, east, north] in metres.", Number("metres")), false),
                ("step", Number("Metres between samples in 'rect' (default: 32 across)."), false)),
            (c, a) => Sample(c, a));

        yield return new FunctionTool(
            "terrain_sculpt",
            Group,
            ToolEffect.Edits,
            "Shapes the ground with a round brush, as a person would, as one undoable step: each stroke follows its 'path' of points (or one 'at' point) and raises, lowers, smooths, or flattens to a height. "
            + "'strength' is metres a second at the centre; 'seconds' is how long the brush rests at each point along the path. Objects standing on the ground do not move with it: re-stand them with objects_place onGround.",
            Object(
                null,
                ("strokes", Array("The strokes, in order.", Object(
                    null,
                    ("mode", String("What it does.", "raise", "lower", "smooth", "flatten"), true),
                    ("path", Array("Points [x, y] in metres the brush follows.", Array("A point.", Number("metres"))), false),
                    ("at", Array("One point [x, y] in metres.", Number("metres")), false),
                    ("radius", Number("Brush radius in metres (default 10)."), false),
                    ("strength", Number("Metres a second at the centre (default 4)."), false),
                    ("seconds", Number("Seconds at each point (default 0.5)."), false),
                    ("flattenTo", Number("For flatten: the height in metres (default the ground's height at the first point)."), false))), true)),
            (c, a) => Sculpt(host, c, a));

        yield return new FunctionTool(
            "terrain_shape",
            Group,
            ToolEffect.Edits,
            "Shapes a round region of ground by formula, as one undoable step, blended into what is around it over 'falloff' metres. Shapes: "
            + "'plateau' sets the ground to 'height' (a flat pad for a base); 'raise' adds 'height'; 'hills' adds fractal noise of 'amplitude' metres and feature size 'scale'; "
            + "'ridges' adds sharp mountain crests; 'crater' digs a bowl 'height' deep with a rim; 'ramp' slopes from the ground at 'from' [x, y] to 'height' at the centre.",
            Object(
                null,
                ("shape", String("The shape.", "plateau", "raise", "hills", "ridges", "crater", "ramp"), true),
                ("center", Array("The centre [x, y] in metres.", Number("metres")), true),
                ("radius", Number("Full-strength radius in metres."), true),
                ("falloff", Number("Metres over which it fades into the ground around (default radius/2)."), false),
                ("height", Number("Metres: the plateau's height, how much to raise, the crater's depth, or the ramp's top."), false),
                ("amplitude", Number("For hills and ridges: metres up and down (default 10)."), false),
                ("scale", Number("For hills and ridges: feature size in metres (default 60)."), false),
                ("octaves", Integer("For hills and ridges: layers of detail (default 4)."), false),
                ("seed", Integer("For hills and ridges: the seed (default 1)."), false),
                ("from", Array("For ramp: where it starts [x, y].", Number("metres")), false)),
            (c, a) => Shape(host, c, a));

        yield return new FunctionTool(
            "terrain_paint",
            Group,
            ToolEffect.Edits,
            "Paints a ground material (by index or name from terrain_info) along a path or at a point, as one undoable step; 'erase' takes it away.",
            Object(
                null,
                ("layer", Any("The material: its index or name."), true),
                ("path", Array("Points [x, y] in metres.", Array("A point.", Number("metres"))), false),
                ("at", Array("One point [x, y].", Number("metres")), false),
                ("radius", Number("Metres (default 6)."), false),
                ("erase", Boolean("Take the material away instead."), false)),
            (c, a) => Paint(host, c, a));

        yield return new FunctionTool(
            "terrain_add_area",
            Group,
            ToolEffect.Edits,
            "Adds ground that can be shaped where the level's ground is fixed: a sculptable area over the point (on ground that is partly sculptable), or with mountain=true a mountain area that can rise as high as wanted.",
            Object(
                null,
                ("at", Vector3("A point in metres on the ground."), true),
                ("mountain", Boolean("A mountain area rather than a sculptable area."), false)),
            (c, a) => AddArea(host, c, a));
    }

    private static IEditableTerrain Terrain(IEditorHost host, AutomationContext context)
    {
        _ = context.Document;
        return host.Terrain ?? throw new ToolException("The open mission's ground cannot be shaped here (no level is up, or its ground is not editable).");
    }

    private static ToolOutcome Info(IEditableTerrain terrain)
    {
        JsonArray grids = [.. terrain.Grids.Select(static g =>
        {
            (double x0, double y0) = g.SampleMetres(0, 0);
            (double x1, double y1) = g.SampleMetres(g.Width - 1, g.Height - 1);
            return (JsonNode)new JsonObject
            {
                ["name"] = g.Name,
                ["rect"] = new JsonArray(Math.Round(Math.Min(x0, x1), 1), Math.Round(Math.Min(y0, y1), 1), Math.Round(Math.Max(x0, x1), 1), Math.Round(Math.Max(y0, y1), 1)),
                ["samples"] = new JsonArray(g.Width, g.Height),
                ["spacingMetres"] = Math.Round(Math.Abs(x1 - x0) / Math.Max(1, g.Width - 1), 3),
            };
        })];
        JsonArray layers = [.. terrain.PaintLayers.Select(static l => (JsonNode)new JsonObject
        {
            ["index"] = l.Index,
            ["name"] = l.Name,
            ["rect"] = new JsonArray(Math.Round(l.MinX, 1), Math.Round(l.MinY, 1), Math.Round(l.MaxX, 1), Math.Round(l.MaxY, 1)),
        })];
        JsonObject json = new()
        {
            ["grids"] = grids,
            ["mountains"] = terrain.Mountains.Count,
            ["paintLayers"] = layers,
            ["partial"] = terrain.IsPartial,
        };
        if (terrain.LimitDescription is { } limit)
        {
            json["limit"] = limit;
        }

        return new ToolOutcome($"{grids.Count} height grid(s), {layers.Count} paintable material(s).", json);
    }

    private static ToolOutcome Sample(AutomationContext context, ToolArguments arguments)
    {
        List<(double X, double Y)> points = [.. arguments.Points("points")];
        if (arguments.Has("rect"))
        {
            double[] r = ToolArguments.Numbers(arguments.Json["rect"], "rect");
            if (r.Length != 4)
            {
                throw new ToolException("'rect' is [west, south, east, north].");
            }

            double step = arguments.OptionalNumber("step") ?? Math.Max(r[2] - r[0], r[3] - r[1]) / 32.0;
            step = Math.Max(step, Math.Max(r[2] - r[0], r[3] - r[1]) / 64.0);
            for (double y = r[3]; y >= r[1]; y -= step)
            {
                for (double x = r[0]; x <= r[2]; x += step)
                {
                    points.Add((x, y));
                }
            }
        }

        JsonArray samples = [];
        foreach ((double x, double y) in points.Take(4096))
        {
            double? h = context.World.GroundHeight(x, y);
            JsonObject sample = new() { ["at"] = new JsonArray(Math.Round(x, 2), Math.Round(y, 2)), ["height"] = h is { } v ? Math.Round(v, 2) : null };
            if (h is { } here && context.World.GroundHeight(x + 1, y) is { } east && context.World.GroundHeight(x, y + 1) is { } north)
            {
                sample["slope"] = Math.Round(Math.Atan(Math.Sqrt(((east - here) * (east - here)) + ((north - here) * (north - here)))) * (180.0 / Math.PI), 1);
            }

            samples.Add((JsonNode)sample);
        }

        return new ToolOutcome($"{samples.Count} sample(s).", new JsonObject { ["samples"] = samples });
    }

    private static ToolOutcome Sculpt(IEditorHost host, AutomationContext context, ToolArguments arguments)
    {
        IEditableTerrain terrain = Terrain(host, context);
        TerrainStroke stroke = new(terrain);
        TerrainBrush brush = new();
        int strokes = 0;
        foreach (ToolArguments spec in arguments.Objects("strokes"))
        {
            brush.Mode = spec.String("mode").ToLowerInvariant() switch
            {
                "raise" => TerrainBrushMode.Raise,
                "lower" => TerrainBrushMode.Lower,
                "smooth" => TerrainBrushMode.Smooth,
                "flatten" => TerrainBrushMode.Flatten,
                string other => throw new ToolException($"No brush mode '{other}'."),
            };
            brush.RadiusMetres = Math.Clamp(spec.OptionalNumber("radius") ?? 10, 0.5, 500);
            brush.Strength = Math.Clamp(spec.OptionalNumber("strength") ?? 4, 0.01, 200);
            double seconds = Math.Clamp(spec.OptionalNumber("seconds") ?? 0.5, 0.01, 30);
            List<(double X, double Y)> path = [.. Along(spec.Points("path").Concat(spec.OptionalPoint("at") is { } at ? [at] : []), brush.RadiusMetres * 0.25)];
            if (path.Count == 0)
            {
                throw new ToolException("A stroke needs a 'path' or an 'at' point.");
            }

            double flattenTo = spec.OptionalNumber("flattenTo")
                ?? (terrain.TryGetHeight(path[0].X, path[0].Y, out double start) ? start : 0.0);
            foreach ((double x, double y) in path)
            {
                // The brush works in tenths of a second, as a held mouse button does, so long rests shape as smoothly.
                for (double left = seconds; left > 0.0; left -= 0.1)
                {
                    brush.Apply(terrain, new Vector3d(x, y, 0), Math.Min(left, 0.1), flattenTo, stroke);
                }
            }

            strokes++;
        }

        terrain.Settle();
        stroke.Finish();
        if (stroke.IsEmpty)
        {
            return new ToolOutcome("The strokes changed nothing: they missed the ground that can be shaped (see terrain_info).");
        }

        context.History.Record(stroke);
        return new ToolOutcome($"Sculpted {strokes} stroke(s).{Limit(terrain)}");
    }

    private static ToolOutcome Shape(IEditorHost host, AutomationContext context, ToolArguments arguments)
    {
        IEditableTerrain terrain = Terrain(host, context);
        string shape = arguments.String("shape").ToLowerInvariant();
        (double cx, double cy) = arguments.OptionalPoint("center") ?? throw new ToolException("'center' is required: a point [x, y].");
        double radius = Math.Max(0.5, arguments.Number("radius"));
        double falloff = Math.Max(0, arguments.OptionalNumber("falloff") ?? radius / 2);
        double height = arguments.OptionalNumber("height") ?? 0;
        double amplitude = arguments.OptionalNumber("amplitude") ?? 10;
        double scale = arguments.OptionalNumber("scale") ?? 60;
        int octaves = arguments.OptionalInteger("octaves") ?? 4;
        int seed = arguments.OptionalInteger("seed") ?? 1;
        (double X, double Y)? from = arguments.OptionalPoint("from");
        double fromHeight = from is { } f && terrain.TryGetHeight(f.X, f.Y, out double fh) ? fh : 0;
        if (shape == "ramp" && from is null)
        {
            throw new ToolException("A ramp needs 'from' [x, y].");
        }

        TerrainStroke stroke = new(terrain);
        double reach = radius + falloff;
        foreach (ITerrainHeightGrid grid in terrain.Grids)
        {
            (double c0, double r0) = grid.ToGrid(cx - reach, cy - reach);
            (double c1, double r1) = grid.ToGrid(cx + reach, cy + reach);
            int left = Math.Max(0, (int)Math.Floor(Math.Min(c0, c1)));
            int right = Math.Min(grid.Width - 1, (int)Math.Ceiling(Math.Max(c0, c1)));
            int top = Math.Max(0, (int)Math.Floor(Math.Min(r0, r1)));
            int bottom = Math.Min(grid.Height - 1, (int)Math.Ceiling(Math.Max(r0, r1)));
            if (left > right || top > bottom)
            {
                continue;
            }

            bool changed = false;
            for (int y = top; y <= bottom; y++)
            {
                for (int x = left; x <= right; x++)
                {
                    (double sx, double sy) = grid.SampleMetres(x, y);
                    double distance = Math.Sqrt(((sx - cx) * (sx - cx)) + ((sy - cy) * (sy - cy)));
                    double weight = Noise.Falloff(distance, radius, falloff);
                    if (weight <= 0.0)
                    {
                        continue;
                    }

                    double now = grid.GetHeight(x, y);
                    double target = shape switch
                    {
                        "plateau" => height,
                        "raise" => now + height,
                        "hills" => now + (amplitude * Noise.Fractal(sx, sy, scale, octaves, seed)),
                        "ridges" => now + (amplitude * Noise.Fractal(sx, sy, scale, octaves, seed, ridged: true)),
                        "crater" => now - (height * Bowl(distance, radius)),
                        "ramp" => RampHeight(sx, sy, from!.Value, (cx, cy), fromHeight, height),
                        _ => throw new ToolException($"No shape '{shape}'."),
                    };
                    double next = now + ((target - now) * weight);
                    if (Math.Abs(next - now) > 1e-6)
                    {
                        stroke.Remember(grid, x, y);
                        grid.SetHeight(x, y, next);
                        changed = true;
                    }
                }
            }

            if (changed)
            {
                terrain.Refresh(grid, left, top, right, bottom);
            }
        }

        terrain.Settle();
        stroke.Finish();
        if (stroke.IsEmpty)
        {
            return new ToolOutcome("The shape changed nothing: it missed the ground that can be shaped (see terrain_info).");
        }

        context.History.Record(stroke);
        return new ToolOutcome($"Shaped a {shape} of {radius:0.#} m at [{cx:0.#}, {cy:0.#}].{Limit(terrain)}");
    }

    // A bowl's depth across it: full in the middle, nothing at its edge, with a raised lip just inside.
    private static double Bowl(double distance, double radius)
    {
        double t = Math.Clamp(distance / radius, 0, 1);
        return (1.0 - (t * t)) - (0.25 * Math.Exp(-Math.Pow((t - 0.9) / 0.08, 2)));
    }

    private static double RampHeight(double x, double y, (double X, double Y) from, (double X, double Y) to, double fromHeight, double toHeight)
    {
        double dx = to.X - from.X;
        double dy = to.Y - from.Y;
        double length2 = Math.Max((dx * dx) + (dy * dy), 1e-9);
        double t = Math.Clamp((((x - from.X) * dx) + ((y - from.Y) * dy)) / length2, 0, 1);
        return fromHeight + ((toHeight - fromHeight) * t);
    }

    private static ToolOutcome Paint(IEditorHost host, AutomationContext context, ToolArguments arguments)
    {
        IEditableTerrain terrain = Terrain(host, context);
        JsonNode? named = arguments.Json["layer"];
        TerrainPaintLayer layer = (named is JsonValue v && v.TryGetValue(out string? name)
                ? terrain.PaintLayers.FirstOrDefault(l => l.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                : terrain.PaintLayers.FirstOrDefault(l => l.Index == (int)ToolArguments.AsNumber(named, "layer")))
            ?? throw new ToolException($"No such material; terrain_info lists {terrain.PaintLayers.Count}.");
        double radius = Math.Clamp(arguments.OptionalNumber("radius") ?? 6, 0.5, 200);
        TerrainPaintStroke stroke = new(terrain, layer.Index);
        foreach ((double x, double y) in Along(arguments.Points("path").Concat(arguments.OptionalPoint("at") is { } at ? [at] : []), radius * 0.5))
        {
            stroke.Dab(x, y, radius, lay: !arguments.Boolean("erase"));
        }

        if (stroke.IsEmpty)
        {
            return new ToolOutcome("Nothing was painted: the ground there already had that material, or lies outside where it can be painted.");
        }

        context.History.Record(stroke);
        return new ToolOutcome($"Painted {stroke.Count} cell(s) of {layer.Name}.");
    }

    private static ToolOutcome AddArea(IEditorHost host, AutomationContext context, ToolArguments arguments)
    {
        IEditableTerrain terrain = Terrain(host, context);
        Vector3d at = arguments.Vector("at");
        if (arguments.Boolean("mountain"))
        {
            AddMountainCommand command = new(terrain, at);
            if (!command.TryApply())
            {
                throw new ToolException("No mountain area could be added there: it is in one already, there is no ground under it, or a heightmap there reaches past its square.");
            }

            context.History.Record(command);
            return new ToolOutcome("Added a mountain area; shape it with terrain_shape or terrain_sculpt.");
        }

        if (!terrain.IsPartial || terrain.AddArea(at) is not { } area)
        {
            throw new ToolException("No sculptable area could be added there: the point is on sculptable ground already, there is no ground under it, or this level's ground is all sculptable.");
        }

        context.History.Execute(AddTerrainAreaCommand.For(context.Document, terrain, area));
        return new ToolOutcome($"Added the sculptable area {area.Name}.");
    }

    private static string Limit(IEditableTerrain terrain) =>
        terrain.TakeClampCount() > 0 && terrain.LimitDescription is { } limit ? $" Some heights were held at the limit: {limit}" : string.Empty;

    // A path's points with more put between them, so a brush moving along it leaves no gaps.
    private static IEnumerable<(double X, double Y)> Along(IEnumerable<(double X, double Y)> points, double spacing)
    {
        (double X, double Y)? previous = null;
        foreach ((double x, double y) in points)
        {
            if (previous is { } p)
            {
                double length = Math.Sqrt(((x - p.X) * (x - p.X)) + ((y - p.Y) * (y - p.Y)));
                int steps = Math.Max(1, (int)Math.Ceiling(length / Math.Max(spacing, 0.1)));
                for (int i = 1; i <= steps; i++)
                {
                    yield return (p.X + ((x - p.X) * i / steps), p.Y + ((y - p.Y) * i / steps));
                }
            }
            else
            {
                yield return (x, y);
            }

            previous = (x, y);
        }
    }
}
