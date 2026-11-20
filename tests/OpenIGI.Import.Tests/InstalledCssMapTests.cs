using System.Diagnostics;
using OpenIGI.Core.Numerics;
using OpenIGI.Import.Scene;
using OpenIGI.Import.Source;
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
    public void Dust2s_displacements_meet_their_neighbours_along_their_edges()
    {
        string path = InstalledMaps.CssFiles.First(static p => Path.GetFileNameWithoutExtension(p).Equals("de_dust2", StringComparison.OrdinalIgnoreCase));
        Vbsp map = Vbsp.Read(File.ReadAllBytes(path));
        List<(int Disp, Vector3d Point)> border = [];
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
                    border.Add((d, grid.Points[i]));
                }
            }
        }

        // Neighbouring displacements share their edges' points once pushed, when the grid is laid the way Source lays it.
        Dictionary<(long, long, long), List<(int Disp, Vector3d Point)>> cells = [];
        foreach ((int d, Vector3d p) in border)
        {
            (long, long, long) key = Cell(p);
            if (!cells.TryGetValue(key, out var list))
            {
                cells[key] = list = [];
            }

            list.Add((d, p));
        }

        int shared = 0;
        foreach ((int d, Vector3d p) in border)
        {
            (long cx, long cy, long cz) = Cell(p);
            bool met = false;
            for (int x = -1; x <= 1 && !met; x++)
            {
                for (int y = -1; y <= 1 && !met; y++)
                {
                    for (int z = -1; z <= 1 && !met; z++)
                    {
                        met = cells.TryGetValue((cx + x, cy + y, cz + z), out var near) && near.Any(n => n.Disp != d && Vector3d.Distance(n.Point, p) < 0.5);
                    }
                }
            }

            shared += met ? 1 : 0;
        }

        output.WriteLine($"{map.DispInfo.Length} displacements, {border.Count} border points, {shared} meet a neighbour's ({(double)shared / border.Count:P0})");
        Assert.True(shared > border.Count * 0.5, $"{shared} of {border.Count} border points meet a neighbour");

        static (long, long, long) Cell(Vector3d p) => ((long)Math.Floor(p.X / 4), (long)Math.Floor(p.Y / 4), (long)Math.Floor(p.Z / 4));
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
