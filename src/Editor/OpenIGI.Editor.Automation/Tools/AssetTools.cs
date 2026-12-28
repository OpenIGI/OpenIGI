using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Editor.Core.Missions;
using OpenIGI.Formats.World;
using OpenIGI.Import.Igi1;
using OpenIGI.Import.Procedural;
using OpenIGI.Import.Scene;
using OpenIGI.Import.Sources;
using static OpenIGI.Editor.Automation.ToolSchema;

namespace OpenIGI.Editor.Automation.Tools;

/// <summary>
/// New models for the open level: buildings, towers, bunkers, walls, fences, stairs, ramps and sandbags made from parameters (or
/// boxes laid out by hand), with their own textures, added to the level's pack and placed.
/// </summary>
internal static partial class AssetTools
{
    private const string Group = "assets";

    /// <summary>Gets the tools.</summary>
    /// <returns>The tools.</returns>
    public static IEnumerable<AutomationTool> All()
    {
        JsonObject placement = Object(
            null,
            ("position", Array("Where [x, y] or [x, y, z] in metres.", Number("metres")), true),
            ("heading", Number("Which way its front faces, degrees (0 north, 90 west)."), false),
            ("onGround", Boolean("Stand it on the ground (default true)."), false),
            ("label", String("Its label."), false));

        yield return new FunctionTool(
            "asset_build",
            Group,
            ToolEffect.Edits,
            "Makes a new model for the open level (IGI1) and places it: kind 'building' (width, depth, storeys, storeyHeight, doors [{side: front|back|left|right, along}], windowSpacing, parapet, stairs), "
            + "'tower' (height, size, roof), 'bunker' (width, depth, height), 'wall' (length, height, thickness, openings [{along, width, bottom, height}]), 'fence' (length, height, solid), "
            + "'stairs' (width, height), 'ramp' (width, length, height), 'sandbags' (length, height), 'boxes' (boxes [{min, max, material}] in metres about the origin), "
            + "or 'mesh' (vertices [[x, y, z]], triangles [[a, b, c]] counter-clockwise seen from outside, material). "
            + "Materials: concrete, plaster, brick, metal, corrugated, wood, roof, tiles, sandbag, camo ('material', 'walls', 'floors', 'roof'; 'tint' {material: [r, g, b]} 0-255). "
            + "Shapes stand on their origin, the middle of their footprint, front toward +Y before 'heading' turns it. Everything is solid. "
            + "The model is added to the level's pack in the project; save and level_reload to see it. Returns the model names, which objects_create can place again.",
            Object(
                null,
                ("kind", String("What to make.", "building", "tower", "bunker", "wall", "fence", "stairs", "ramp", "sandbags", "boxes", "mesh"), true),
                ("params", Any("Its settings, as listed for its kind."), false),
                ("place", Array("Where to place it (default nowhere: only made).", placement), false),
                ("seed", Integer("Seed for its textures (default 1)."), false)),
            Build);

        yield return new FunctionTool(
            "asset_import",
            Group,
            ToolEffect.Edits,
            "Brings a glTF 2.0 model (.gltf with its files beside it, or .glb) into the open level (IGI1) and places it: its meshes as placed by its nodes, "
            + "turned from glTF's Y up and +Z front to the game's Z up and +Y front, in metres times 'scale'. Base-colour pictures (PNG, JPEG) become its textures; "
            + "a material without one is drawn in its colour. Surfaces are guessed from material names (metal, wood, glass, ...) unless 'surface' names one. "
            + "Save and level_reload to see it.",
            Object(
                null,
                ("path", String("The model file's full path."), false),
                ("data", String("Or the model's bytes in base64 (a .glb, or a .gltf with its buffers inside)."), false),
                ("name", String("Its name (default the file's)."), false),
                ("scale", Number("Metres per model unit (default 1)."), false),
                ("surface", String("What it is to walk on and shoot, for every face: Concrete, Metal, Wood, Glass, ..."), false),
                ("solid", Boolean("Whether rounds and bodies meet it (default true)."), false),
                ("ground", Boolean("Stand it on its lowest point, centred over its origin (default false)."), false),
                ("place", Array("Where to place it (default nowhere: only made).", placement), false)),
            Import);

        yield return new FunctionTool(
            "asset_materials",
            Group,
            ToolEffect.Reads,
            "The materials generated models are drawn with, and the surface each is to walk on and shoot.",
            Object(null),
            (_, _) => new ToolOutcome(
                $"{ProceduralMaterials.All.Count} material(s).",
                new JsonObject { ["materials"] = new JsonArray([.. ProceduralMaterials.All.Select(static m => (JsonNode)new JsonObject { ["name"] = m.Name, ["surface"] = m.Surface.ToString(), ["tileMetres"] = m.TileMetres })]) }));
    }

    private static ToolOutcome Build(AutomationContext context, ToolArguments arguments)
    {
        RequireGeometryImport(context);
        ToolArguments spec = arguments.OptionalObject("params") is { } p ? new ToolArguments(p) : new ToolArguments([]);
        string kind = arguments.String("kind").ToLowerInvariant();
        ShapeBuilder shape = Shape(kind, spec, arguments.OptionalInteger("seed") ?? 1);
        return AddToLevel(context, arguments, shape.Build(), kind);
    }

    private static ToolOutcome Import(AutomationContext context, ToolArguments arguments)
    {
        RequireGeometryImport(context);
        string? path = arguments.OptionalString("path");
        byte[] data = arguments.FileBytes("a .gltf or .glb file");
        string? folder = path is null ? null : Path.GetDirectoryName(Path.GetFullPath(path));
        byte[]? Resolve(string relative)
        {
            if (folder is null)
            {
                return null;
            }

            // Files a model names stay beside it: nothing outside its folder is read.
            string full = Path.GetFullPath(Path.Combine(folder, relative));
            return full.StartsWith(folder, StringComparison.OrdinalIgnoreCase) && File.Exists(full) ? File.ReadAllBytes(full) : null;
        }

        SurfaceKind? surface = arguments.OptionalString("surface") is { } named
            ? Enum.TryParse(named, ignoreCase: true, out SurfaceKind kind) ? kind : throw new ToolException($"No surface '{named}'; there are {string.Join(", ", Enum.GetNames<SurfaceKind>())}.")
            : null;
        string name = arguments.OptionalString("name") ?? (path is null ? "model" : Path.GetFileNameWithoutExtension(path));
        ImportedScene scene;
        try
        {
            scene = GltfReader.Read(data, name, Resolve, arguments.OptionalNumber("scale") ?? 1, surface, !arguments.Has("solid") || arguments.Boolean("solid"));
        }
        catch (Exception error) when (error is InvalidDataException or System.Text.Json.JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException or FormatException)
        {
            throw new ToolException($"The model could not be read: {error.Message}");
        }

        if (arguments.Boolean("ground"))
        {
            // Stood on its lowest point and centred over its origin.
            (Vector3d min, Vector3d max) = scene.Bounds();
            Vector3d shift = new(-(min.X + max.X) / 2, -(min.Y + max.Y) / 2, -min.Z);
            ImportedMesh mesh = scene.PropMeshes[0];
            for (int i = 0; i < mesh.Vertices.Count; i++)
            {
                mesh.Vertices[i] = mesh.Vertices[i] with { Position = mesh.Vertices[i].Position + shift };
            }

            for (int i = 0; i < mesh.Collision.Count; i++)
            {
                CollisionTriangle t = mesh.Collision[i];
                mesh.Collision[i] = t with { A = t.A + shift, B = t.B + shift, C = t.C + shift };
            }
        }

        return AddToLevel(context, arguments, scene, name);
    }

    private static void RequireGeometryImport(AutomationContext context)
    {
        if (!context.Session.Facts.Authoring.CanImportGeometry)
        {
            throw new ToolException("New models are made for I.G.I. 1 levels here.");
        }
    }

    // Adds a scene's shape to the open level's pack (the project's copy of it) and places it where the call asks.
    private static ToolOutcome AddToLevel(AutomationContext context, ToolArguments arguments, ImportedScene scene, string kind)
    {
        MissionDocument document = context.Document;
        AutomationMission mission = context.Session.OpenMission ?? throw new ToolException("No mission is open.");
        int triangles = scene.PropMeshes.Sum(static m => m.Triangles.Count);

        // The level's pack: the project's copy when an earlier call added to it, else the game's.
        string level = (mission.LevelPack ?? $"{mission.Directory.TrimEnd('/', '\\')}/{Path.GetFileName(mission.Directory.TrimEnd('/', '\\'))}").Replace('\\', '/');
        string directory = level[..level.LastIndexOf('/')];
        string pack = level[(level.LastIndexOf('/') + 1)..];
        string mtpPath = $"{directory}/{pack}.mtp";
        string modelsPath = $"{directory}/models/{pack}.res";
        string texturesPath = $"{directory}/textures/{pack}.res";
        byte[] mtp = context.Session.ReadGameFile(mtpPath) ?? throw new ToolException($"The level has no pack at {mtpPath}.");
        byte[] models = context.Session.ReadGameFile(modelsPath) ?? throw new ToolException($"The level has no models archive at {modelsPath}.");
        byte[] textures = context.Session.ReadGameFile(texturesPath) ?? throw new ToolException($"The level has no textures archive at {texturesPath}.");

        string prefix = NextPrefix(MtpPack.Read(mtp).ModelNames);
        Igi1AddedModels added;
        try
        {
            added = Igi1LevelPack.Add(mtp, models, textures, scene, prefix, Igi1SurfaceMaterials.Retail, new Igi1ImportOptions { UpscaleTo = 0 });
        }
        catch (ArgumentException error)
        {
            throw new ToolException($"The model could not be added to the level: {error.Message}");
        }

        ProjectFiles.Write(context, [(mtpPath, added.Pack), (modelsPath, added.Models), (texturesPath, added.Textures)], $"Add {kind} model");

        // Placed: one object per model (a shape too big for one model is several, all at its origin).
        HashSet<int> used = MissionIds.Used(document);
        JsonArray placed = [];
        foreach (ToolArguments where in arguments.Objects("place"))
        {
            double[] at = ToolArguments.Numbers(where.Json["position"], "place.position");
            foreach (string model in added.ModelNames)
            {
                JsonObject parameters = new() { ["Model"] = model };
                foreach ((string name, double value) in (ReadOnlySpan<(string, double)>)[("Dirlight Angular Effect", 1), ("Dirlight Ambient Effect", 0)])
                {
                    if (document.Declarations.TryGetValue("EditRigidObj", out var declaration) && declaration.Parameters.Any(d => d.Name == name))
                    {
                        parameters[name] = new JsonArray(value, value, value);
                    }
                }

                JsonObject objectSpec = new()
                {
                    ["type"] = "EditRigidObj",
                    ["label"] = where.OptionalString("label") ?? $"{kind} {model}",
                    ["position"] = new JsonArray(at[0], at.Length > 1 ? at[1] : 0, at.Length > 2 ? at[2] : 0),
                    ["onGround"] = !where.Has("onGround") || where.Boolean("onGround"),
                    ["parameters"] = parameters,
                };
                if (where.OptionalNumber("heading") is { } heading)
                {
                    objectSpec["heading"] = heading;
                }

                placed.Add((JsonNode)ObjectJson.Brief(context, ObjectTools.CreateOne(context, document, used, new ToolArguments(objectSpec))));
            }
        }

        return new ToolOutcome(
            $"Made {kind} as {string.Join(", ", added.ModelNames)} ({triangles} triangles), size {added.Max.X - added.Min.X:0.#} x {added.Max.Y - added.Min.Y:0.#} x {added.Max.Z - added.Min.Z:0.#} m; placed {placed.Count} object(s). Save and level_reload to see it.",
            new JsonObject
            {
                ["models"] = new JsonArray([.. added.ModelNames.Select(static m => (JsonNode)JsonValue.Create(m)!)]),
                ["min"] = ObjectJson.Metres(added.Min),
                ["max"] = ObjectJson.Metres(added.Max),
                ["placed"] = placed,
            });
    }

    // The first prefix no model of the pack starts with: ga001_, ga002_, ...
    private static string NextPrefix(IReadOnlyList<string> names)
    {
        int highest = 0;
        foreach (string name in names)
        {
            if (Generated().Match(name) is { Success: true } match)
            {
                highest = Math.Max(highest, int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture));
            }
        }

        return string.Create(CultureInfo.InvariantCulture, $"ga{highest + 1:000}_");
    }

    [GeneratedRegex(@"^ga(\d{3})_", RegexOptions.CultureInvariant)]
    private static partial Regex Generated();

    private static ShapeBuilder Shape(string kind, ToolArguments p, int seed)
    {
        ShapeBuilder shape = new(kind, seed);
        if (p.OptionalObject("tint") is { } tints)
        {
            foreach ((string tinted, JsonNode? colour) in tints)
            {
                double[] c = ToolArguments.Numbers(colour, $"tint.{tinted}");
                shape.Tints[tinted] = c.Length >= 3 ? new Bgra32(Byte(c[2]), Byte(c[1]), Byte(c[0]), 255) : throw new ToolException("A tint is [r, g, b].");
            }
        }

        string material = p.OptionalString("material") ?? (kind is "fence" ? "metal" : kind is "tower" ? "wood" : "concrete");
        try
        {
            switch (kind)
            {
                case "building":
                    Architecture.Building(shape, new BuildingSpec(p.OptionalNumber("width") ?? 10, p.OptionalNumber("depth") ?? 8, p.OptionalInteger("storeys") ?? 1)
                    {
                        StoreyHeight = p.OptionalNumber("storeyHeight") ?? 3.2,
                        WallThickness = p.OptionalNumber("wallThickness") ?? 0.3,
                        Walls = p.OptionalString("walls") ?? "plaster",
                        Floors = p.OptionalString("floors") ?? "concrete",
                        Roof = p.OptionalString("roof") ?? "concrete",
                        Doors = p.Has("doors") ? [.. p.Objects("doors").Select(Door)] : [(BuildingSide.Front, 0)],
                        WindowSpacing = p.OptionalNumber("windowSpacing") ?? 3.5,
                        Parapet = !p.Has("parapet") || p.Boolean("parapet"),
                        Stairs = !p.Has("stairs") || p.Boolean("stairs"),
                    });
                    break;
                case "tower":
                    Architecture.Tower(shape, p.OptionalNumber("height") ?? 8, p.OptionalNumber("size") ?? 3, material, !p.Has("roof") || p.Boolean("roof"));
                    break;
                case "bunker":
                    Architecture.Bunker(shape, p.OptionalNumber("width") ?? 6, p.OptionalNumber("depth") ?? 5, p.OptionalNumber("height") ?? 2.4);
                    break;
                case "wall":
                    Architecture.Wall(
                        shape,
                        p.OptionalNumber("length") ?? 10,
                        p.OptionalNumber("height") ?? 3,
                        p.OptionalNumber("thickness") ?? 0.4,
                        material,
                        [.. p.Objects("openings").Select(static o => new WallOpening(o.OptionalNumber("along") ?? 0, o.OptionalNumber("width") ?? 1.2, o.OptionalNumber("bottom") ?? 0, o.OptionalNumber("height") ?? 2.2))]);
                    break;
                case "fence":
                    Architecture.Fence(shape, p.OptionalNumber("length") ?? 12, p.OptionalNumber("height") ?? 2.2, material, !p.Has("solid") || p.Boolean("solid"));
                    break;
                case "stairs":
                    Architecture.Stairs(shape, p.OptionalNumber("width") ?? 1.5, p.OptionalNumber("height") ?? 3, material);
                    break;
                case "ramp":
                    Architecture.Ramp(shape, p.OptionalNumber("width") ?? 3, p.OptionalNumber("length") ?? 8, p.OptionalNumber("height") ?? 2, material);
                    break;
                case "sandbags":
                    Architecture.Sandbags(shape, p.OptionalNumber("length") ?? 4, p.OptionalNumber("height") ?? 1.1);
                    break;
                case "boxes":
                    foreach (ToolArguments box in p.Objects("boxes"))
                    {
                        shape.Box(box.Vector("min"), box.Vector("max"), box.OptionalString("material") ?? material);
                    }

                    break;
                case "mesh":
                    Vector3d[] vertices = [.. (p.Json["vertices"] as JsonArray ?? throw new ToolException("A mesh needs 'vertices'.")).Select(static (v, i) => Point(v, $"vertices[{i}]"))];
                    foreach (JsonNode? triangle in p.Json["triangles"] as JsonArray ?? throw new ToolException("A mesh needs 'triangles'."))
                    {
                        double[] t = ToolArguments.Numbers(triangle, "triangles[]");
                        int[] corner = [.. t.Select(static x => (int)x)];
                        if (corner.Length != 3 || corner.Any(c => c < 0 || c >= vertices.Length))
                        {
                            throw new ToolException("A triangle is three indices into 'vertices'.");
                        }

                        shape.Triangle(vertices[corner[0]], vertices[corner[1]], vertices[corner[2]], material);
                    }

                    break;
                default:
                    throw new ToolException($"No kind '{kind}'.");
            }
        }
        catch (ArgumentException error)
        {
            throw new ToolException(error.Message);
        }

        return shape.Triangles > 0 ? shape : throw new ToolException("The shape came out empty; check its sizes.");
    }

    private static (BuildingSide Side, double Along) Door(ToolArguments door) =>
        ((door.OptionalString("side") ?? "front").ToLowerInvariant() switch
        {
            "front" => BuildingSide.Front,
            "back" => BuildingSide.Back,
            "left" => BuildingSide.Left,
            "right" => BuildingSide.Right,
            string other => throw new ToolException($"No side '{other}'."),
        }, door.OptionalNumber("along") ?? 0);

    private static Vector3d Point(JsonNode? node, string name)
    {
        double[] v = ToolArguments.Numbers(node, name);
        return v.Length == 3 ? new Vector3d(v[0], v[1], v[2]) : throw new ToolException($"{name} is [x, y, z].");
    }

    private static byte Byte(double v) => (byte)Math.Clamp(Math.Round(v), 0, 255);
}
