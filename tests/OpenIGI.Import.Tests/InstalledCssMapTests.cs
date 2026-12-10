using System.Diagnostics;
using OpenIGI.Core.Numerics;
using OpenIGI.Import.Scene;
using OpenIGI.Import.Source;
using OpenIGI.Import.Sources;
using Xunit;
using Xunit.Abstractions;

namespace OpenIGI.Import.Tests;

/// <summary>Every Counter-Strike: Source map installed here, read and checked.</summary>
public sealed class InstalledCssMapTests(ITestOutputHelper output)
{
    // Materials a model names that the game itself does not ship: it draws them as missing too.
    private static readonly HashSet<string> GameLacks = new(StringComparer.OrdinalIgnoreCase) { "models/props_lab/monitor_lost" };

    [RequiresCssFact]
    public void Every_installed_map_reads_with_both_sides_starts_its_pictures_and_ground_under_every_start()
    {
        List<string> problems = [];
        foreach (string path in InstalledMaps.CssFiles.Where(static p => !Path.GetFileName(p).StartsWith("test_", StringComparison.OrdinalIgnoreCase)))
        {
            string name = Path.GetFileNameWithoutExtension(path);
            Stopwatch clock = Stopwatch.StartNew();
            ImportedScene scene;
            try
            {
                scene = SourceMapReader.Read(path);
            }
            catch (InvalidDataException error)
            {
                problems.Add($"{name}: {error.Message}");
                continue;
            }

            clock.Stop();
            ImportedMesh world = scene.World[0];
            int sites = scene.Zones.Count(static z => z.Kind == ZoneKind.BombSite);
            int clips = world.Collision.Count(static c => c.Role == CollisionRole.PlayerClip);
            string[] missing = [.. scene.Textures.Where(static t => t.IsMissing && !GameLacks.Contains(t.Name)).Select(static t => t.Name)];
            string labels = string.Join(",", scene.Zones.Where(static z => z.Kind == ZoneKind.BombSite).Select(static z => z.Label ?? "?"));
            output.WriteLine($"{name,-14} {clock.ElapsedMilliseconds,6} ms  tris {world.Triangles.Count,6}  solid {world.Collision.Count - clips,6}  clip {clips,5}  "
                + $"tex {scene.Textures.Count,3} (missing {missing.Length})  T {scene.Spawns.Count(static s => s.Side == TeamSide.Attackers),2}  "
                + $"CT {scene.Spawns.Count(static s => s.Side == TeamSide.Defenders),2}  sites {sites} [{labels}]  hostages {scene.Hostages.Count}");
            if (missing.Length > 0)
            {
                output.WriteLine("   missing: " + string.Join(", ", missing.Take(12)));
            }

            if (!scene.Spawns.Any(static s => s.Side == TeamSide.Attackers) || !scene.Spawns.Any(static s => s.Side == TeamSide.Defenders))
            {
                problems.Add($"{name}: a side has no start");
            }

            if (name.StartsWith("de_", StringComparison.OrdinalIgnoreCase) && sites < 2)
            {
                problems.Add($"{name}: {sites} bomb site(s)");
            }

            if (missing.Length > 0)
            {
                problems.Add($"{name}: {missing.Length} missing picture(s)");
            }

            int floating = scene.Spawns.Count(s => !GroundUnder(world, s.Feet));
            if (floating > 0)
            {
                problems.Add($"{name}: {floating} start(s) with no solid ground within 2 m below");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [RequiresCssFact]
    public void Dust2s_displacements_meet_their_neighbours_wherever_their_flat_edges_touch()
    {
        string path = InstalledMaps.CssFiles.First(static p => Path.GetFileNameWithoutExtension(p).Equals("de_dust2", StringComparison.OrdinalIgnoreCase));
        Vbsp map = Vbsp.Read(File.ReadAllBytes(path));
        List<(int Disp, Vector3d Flat, Vector3d Point)> border = [];
        for (int d = 0; d < map.DispInfo.Length; d++)
        {
            VbspDispInfo info = map.DispInfo[d];
            Vector3d[] corners = map.Corners(map.Faces[info.Face]);
            if (corners.Length != 4)
            {
                continue;
            }

            Displacement grid = Displacement.Build(info, corners, map.DispVertices);
            for (int i = 0; i < grid.Points.Length; i++)
            {
                int row = i / grid.Size, column = i % grid.Size;
                if (row == 0 || column == 0 || row == grid.Size - 1 || column == grid.Size - 1)
                {
                    border.Add((d, grid.Flat[i], grid.Points[i]));
                }
            }
        }

        // Two displacements whose flat edges touch are sewn there: Source keeps their pushed points together.
        ILookup<(long, long, long), (int Disp, Vector3d Flat, Vector3d Point)> cells = border.ToLookup(static b => Cell(b.Flat));
        Dictionary<int, (int Touching, int Met)> perDisp = [];
        foreach ((int d, Vector3d flat, Vector3d point) in border)
        {
            List<(int Disp, Vector3d Flat, Vector3d Point)> twins = [.. Near(cells, flat).Where(n => n.Disp != d && Vector3d.Distance(n.Flat, flat) < 0.5)];
            if (twins.Count == 0)
            {
                continue;
            }

            (int touching, int met) = perDisp.GetValueOrDefault(d);
            perDisp[d] = (touching + 1, met + (twins.Any(t => Vector3d.Distance(t.Point, point) < 0.5) ? 1 : 0));
        }

        int all = perDisp.Values.Sum(static v => v.Touching), meeting = perDisp.Values.Sum(static v => v.Met);
        output.WriteLine($"{map.DispInfo.Length} displacements; {all} edge points touch a neighbour's flat edge, {meeting} meet it pushed ({(double)meeting / Math.Max(1, all):P1})");
        foreach ((int d, (int touching, int met)) in perDisp.Where(static p => p.Value.Met < p.Value.Touching).OrderBy(static p => p.Key))
        {
            VbspDispInfo info = map.DispInfo[d];
            output.WriteLine($"  disp {d,3} power {info.Power} face {info.Face}: {met}/{touching} meet; start {info.Start}");
        }

        Assert.True(meeting >= all * 0.98, $"{meeting} of {all} touching edge points meet");

        static (long, long, long) Cell(Vector3d p) => ((long)Math.Floor(p.X / 4), (long)Math.Floor(p.Y / 4), (long)Math.Floor(p.Z / 4));

        static IEnumerable<(int Disp, Vector3d Flat, Vector3d Point)> Near(ILookup<(long, long, long), (int Disp, Vector3d Flat, Vector3d Point)> cells, Vector3d p)
        {
            (long cx, long cy, long cz) = Cell(p);
            for (int x = -1; x <= 1; x++)
            {
                for (int y = -1; y <= 1; y++)
                {
                    for (int z = -1; z <= 1; z++)
                    {
                        foreach ((int Disp, Vector3d Flat, Vector3d Point) n in cells[(cx + x, cy + y, cz + z)])
                        {
                            yield return n;
                        }
                    }
                }
            }
        }
    }

    [RequiresCssFact]
    public void Every_installed_maps_props_are_found_and_their_solids_lie_over_what_is_drawn()
    {
        List<string> problems = [];
        foreach (string path in InstalledMaps.CssFiles.Where(static p => !Path.GetFileName(p).StartsWith("test_", StringComparison.OrdinalIgnoreCase)))
        {
            string name = Path.GetFileNameWithoutExtension(path);
            ImportedScene scene = SourceMapReader.Read(path);
            int solid = scene.PropMeshes.Count(static m => m.Collision.Count > 0);
            int drawn = scene.PropMeshes.Sum(static m => m.Triangles.Count);
            int placed = SourceMapReader.StaticProps(Vbsp.Read(File.ReadAllBytes(path))).Count;
            output.WriteLine($"{name,-14} static {placed,4}  placed {scene.Props.Count,4}  meshes {scene.PropMeshes.Count,3} ({solid} solid)  drawn tris {drawn,6}");

            // A solid that strays far outside what is drawn is read in the wrong frame or units.
            foreach (ImportedMesh mesh in scene.PropMeshes.Where(static m => m.Collision.Count > 0 && m.Vertices.Count > 0))
            {
                (Vector3d min, Vector3d max) = Bounds(mesh.Vertices.Select(static v => v.Position));
                (Vector3d cmin, Vector3d cmax) = Bounds(mesh.Collision.SelectMany(static c => new[] { c.A, c.B, c.C }));
                double slack = Math.Max(0.15, (max - min).Length * 0.1);
                if (cmin.X < min.X - slack || cmin.Y < min.Y - slack || cmin.Z < min.Z - slack
                    || cmax.X > max.X + slack || cmax.Y > max.Y + slack || cmax.Z > max.Z + slack)
                {
                    problems.Add($"{name}: {mesh.Name} solid {cmin}..{cmax} outside drawn {min}..{max}");
                }
            }

            int unseen = scene.Props.Count(p => scene.PropMeshes[p.Mesh].Triangles.Count == 0);
            if (unseen > 0)
            {
                problems.Add($"{name}: {unseen} placed prop(s) with nothing drawn");
            }

            string[] missing = [.. scene.Textures.Where(static t => t.IsMissing && !GameLacks.Contains(t.Name)).Select(static t => t.Name)];
            if (missing.Length > 0)
            {
                problems.Add($"{name}: missing {string.Join(", ", missing.Take(8))}");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems.Take(40)));
    }

    [RequiresCssFact]
    public void From_every_maps_player_starts_no_wall_is_seen_from_behind()
    {
        // A Source map keeps only the faces a player can see, each facing the player: one seen from behind is turned wrong
        // and drawn as a hole.
        List<string> problems = [];
        foreach (string path in InstalledMaps.CssFiles.Where(static p => !Path.GetFileName(p).StartsWith("test_", StringComparison.OrdinalIgnoreCase)))
        {
            string name = Path.GetFileNameWithoutExtension(path);
            ImportedScene scene = SourceMapReader.Read(path);
            ImportedMesh world = scene.World[0];
            int hits = 0, behind = 0;
            foreach (ImportedSpawn start in scene.Spawns.GroupBy(static s => s.Side).SelectMany(static g => g.Take(3)))
            {
                Vector3d eye = start.Feet + new Vector3d(0, 0, 1.6);
                for (int ray = 0; ray < 48; ray++)
                {
                    double yaw = ray * Math.PI * 2 / 16, pitch = ((ray / 16) - 1) * 0.35;
                    Vector3d dir = new(Math.Cos(pitch) * Math.Cos(yaw), Math.Cos(pitch) * Math.Sin(yaw), Math.Sin(pitch));
                    if (Nearest(world, eye, dir) is not { } t)
                    {
                        continue;
                    }

                    hits++;
                    ImportedTriangle tri = world.Triangles[t];
                    ImportedMaterial material = scene.Materials[tri.Material];
                    Vector3d a = world.Vertices[tri.A].Position;
                    Vector3d n = Vector3d.Cross(world.Vertices[tri.B].Position - a, world.Vertices[tri.C].Position - a);
                    behind += !material.IsTwoSided && material.Blend == MaterialBlend.Opaque && Vector3d.Dot(n, dir) > 0 ? 1 : 0;
                }
            }

            output.WriteLine($"{name,-14} {hits,4} hits, {behind} from behind");
            if (behind > hits / 100)
            {
                problems.Add($"{name}: {behind} of {hits} rays from the starts see a wall from behind");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [RequiresCssFact]
    public void No_trigger_or_zone_is_solid()
    {
        // Their brushes sit in the map's one brush list beside the world's: a sound zone across a tunnel must not wall it off.
        string[] solidClasses = ["func_wall", "func_wall_toggle", "func_breakable", "func_breakable_surf", "func_door", "func_door_rotating", "func_brush",
            "func_movelinear", "func_rotating", "func_physbox", "func_physbox_multiplayer", "func_lod", "func_tracktrain", "func_train", "func_button",
            "func_rot_button", "func_conveyor"];
        List<string> problems = [];
        foreach (string path in InstalledMaps.CssFiles.Where(static p => !Path.GetFileName(p).StartsWith("test_", StringComparison.OrdinalIgnoreCase)))
        {
            string name = Path.GetFileNameWithoutExtension(path);
            Vbsp map = Vbsp.Read(File.ReadAllBytes(path));
            HashSet<int> world = map.BrushesOf(0);
            HashSet<int> triggers = [];
            foreach (MapEntity entity in MapEntityText.Read(map.Entities.Span))
            {
                if (entity.Get("model") is ['*', .. string digits] && !solidClasses.Contains(entity.ClassName, StringComparer.OrdinalIgnoreCase))
                {
                    triggers.UnionWith(map.BrushesOf(int.Parse(digits, System.Globalization.CultureInfo.InvariantCulture)));
                }
            }

            triggers.ExceptWith(world);
            ImportedMesh mesh = SourceMapReader.Read(path).World[0];
            // A zone may lie flush on a floor or wall, so parts of its sides meet real collision; a solid one is tiled with it on
            // every side. Zones are boxes, so each side's area is the product of the box's other two sizes.
            int walled = 0;
            foreach (int index in triggers)
            {
                VbspBrush brush = map.Brushes[index];
                bool everySide = brush.SideCount == 6;
                for (int s = brush.FirstSide; s < brush.FirstSide + brush.SideCount && everySide; s++)
                {
                    VbspPlane plane = map.Planes[map.BrushSides[s].Plane];
                    double covered = mesh.Collision
                        .Where(t => Math.Abs(Vector3d.Dot(plane.Normal, t.A / SourceMapReader.MetresPerUnit) - plane.Distance) < 0.05
                            && Math.Abs(Vector3d.Dot(plane.Normal, t.B / SourceMapReader.MetresPerUnit) - plane.Distance) < 0.05
                            && Math.Abs(Vector3d.Dot(plane.Normal, t.C / SourceMapReader.MetresPerUnit) - plane.Distance) < 0.05
                            && InsideBrush(map, brush, ((t.A + t.B + t.C) / 3) / SourceMapReader.MetresPerUnit, s))
                        .Sum(static t => Vector3d.Cross(t.B - t.A, t.C - t.A).Length / 2);
                    everySide = covered >= SideArea(map, brush, plane.Normal) * 0.95;
                }

                walled += everySide ? 1 : 0;
            }

            output.WriteLine($"{name,-14} world brushes {world.Count,5}  trigger/zone brushes {triggers.Count,4}  of {map.Brushes.Length,5}  solid triggers {walled}");
            if (walled > 0)
            {
                problems.Add($"{name}: {walled} trigger or zone brush(es) are solid");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    // A box brush's side area in square metres: the product of its sizes along the two axes the side does not face.
    private static double SideArea(Vbsp map, VbspBrush brush, Vector3d facing)
    {
        double[] size = new double[3];
        for (int axis = 0; axis < 3; axis++)
        {
            double low = double.NaN, high = double.NaN;
            for (int s = brush.FirstSide; s < brush.FirstSide + brush.SideCount; s++)
            {
                VbspPlane plane = map.Planes[map.BrushSides[s].Plane];
                double along = axis == 0 ? plane.Normal.X : axis == 1 ? plane.Normal.Y : plane.Normal.Z;
                if (along > 0.999)
                {
                    high = plane.Distance;
                }
                else if (along < -0.999)
                {
                    low = -plane.Distance;
                }
            }

            size[axis] = (high - low) * SourceMapReader.MetresPerUnit;
        }

        int faced = Math.Abs(facing.X) > 0.999 ? 0 : Math.Abs(facing.Y) > 0.999 ? 1 : 2;
        double area = 1;
        for (int axis = 0; axis < 3; axis++)
        {
            area *= axis == faced ? 1 : size[axis];
        }

        return double.IsNaN(area) ? double.PositiveInfinity : area;
    }

    // Whether a point on one side of a brush lies within all its other sides.
    private static bool InsideBrush(Vbsp map, VbspBrush brush, Vector3d point, int onSide)
    {
        for (int s = brush.FirstSide; s < brush.FirstSide + brush.SideCount; s++)
        {
            VbspPlane plane = map.Planes[map.BrushSides[s].Plane];
            if (s != onSide && Vector3d.Dot(plane.Normal, point) - plane.Distance > 0.05)
            {
                return false;
            }
        }

        return true;
    }

    private static int? Nearest(ImportedMesh mesh, Vector3d from, Vector3d dir)
    {
        double best = double.MaxValue;
        int? found = null;
        for (int i = 0; i < mesh.Triangles.Count; i++)
        {
            ImportedTriangle t = mesh.Triangles[i];
            Vector3d a = mesh.Vertices[t.A].Position;
            Vector3d e1 = mesh.Vertices[t.B].Position - a, e2 = mesh.Vertices[t.C].Position - a, p = Vector3d.Cross(dir, e2);
            double det = Vector3d.Dot(e1, p);
            if (Math.Abs(det) < 1e-12)
            {
                continue;
            }

            Vector3d s = from - a;
            double u = Vector3d.Dot(s, p) / det;
            Vector3d q = Vector3d.Cross(s, e1);
            double v = Vector3d.Dot(dir, q) / det, distance = Vector3d.Dot(e2, q) / det;
            if (u >= 0 && v >= 0 && u + v <= 1 && distance > 0.01 && distance < best)
            {
                best = distance;
                found = i;
            }
        }

        return found;
    }

    private static (Vector3d Min, Vector3d Max) Bounds(IEnumerable<Vector3d> points)
    {
        Vector3d min = new(double.MaxValue), max = new(double.MinValue);
        foreach (Vector3d p in points)
        {
            min = new Vector3d(Math.Min(min.X, p.X), Math.Min(min.Y, p.Y), Math.Min(min.Z, p.Z));
            max = new Vector3d(Math.Max(max.X, p.X), Math.Max(max.Y, p.Y), Math.Max(max.Z, p.Z));
        }

        return (min, max);
    }

    private static bool GroundUnder(ImportedMesh world, Vector3d feet)
    {
        Vector3d from = feet + new Vector3d(0, 0, 0.5);
        foreach (CollisionTriangle t in world.Collision)
        {
            Vector3d a = t.A, b = t.B, c = t.C;
            double det = ((b.Y - c.Y) * (a.X - c.X)) + ((c.X - b.X) * (a.Y - c.Y));
            if (Math.Abs(det) < 1e-12)
            {
                continue;
            }

            double l1 = (((b.Y - c.Y) * (from.X - c.X)) + ((c.X - b.X) * (from.Y - c.Y))) / det;
            double l2 = (((c.Y - a.Y) * (from.X - c.X)) + ((a.X - c.X) * (from.Y - c.Y))) / det;
            double l3 = 1 - l1 - l2;
            if (l1 < 0 || l2 < 0 || l3 < 0)
            {
                continue;
            }

            double z = (l1 * a.Z) + (l2 * b.Z) + (l3 * c.Z);
            if (z <= from.Z && from.Z - z <= 2.5)
            {
                return true;
            }
        }

        return false;
    }
}
