using System.Diagnostics;
using OpenIGI.Core.Numerics;
using OpenIGI.Import.GoldSrc;
using OpenIGI.Import.Scene;
using Xunit;
using Xunit.Abstractions;

namespace OpenIGI.Import.Tests;

/// <summary>Every Counter-Strike 1.6 map installed here, read and checked: what a one-click import has to get right on real maps.</summary>
public sealed class InstalledCs16MapTests(ITestOutputHelper output)
{
    [RequiresCs16Fact]
    public void Every_installed_map_reads_with_both_sides_starts_its_pictures_and_ground_under_every_start()
    {
        List<string> problems = [];
        foreach (string path in InstalledMaps.Cs16Files)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            Stopwatch clock = Stopwatch.StartNew();
            ImportedScene scene = GoldSrcMapReader.Read(path);
            clock.Stop();

            ImportedMesh world = scene.World[0];
            int sites = scene.Zones.Count(static z => z.Kind == ZoneKind.BombSite);
            int clips = world.Collision.Count(static c => c.Role == CollisionRole.PlayerClip);
            int missing = scene.Textures.Count(static t => t.IsMissing);
            output.WriteLine($"{name,-14} {clock.ElapsedMilliseconds,6} ms  tris {world.Triangles.Count,6}  solid {world.Collision.Count - clips,6}  clip {clips,5}  "
                + $"tex {scene.Textures.Count,3} (missing {missing})  T {scene.Spawns.Count(static s => s.Side == TeamSide.Attackers),2}  "
                + $"CT {scene.Spawns.Count(static s => s.Side == TeamSide.Defenders),2}  sites {sites}  hostages {scene.Hostages.Count}");

            if (!scene.Spawns.Any(static s => s.Side == TeamSide.Attackers) || !scene.Spawns.Any(static s => s.Side == TeamSide.Defenders))
            {
                problems.Add($"{name}: a side has no start");
            }

            if (name.StartsWith("de_", StringComparison.OrdinalIgnoreCase) && sites < 2)
            {
                problems.Add($"{name}: {sites} bomb site(s)");
            }

            if (missing > 0)
            {
                problems.Add($"{name}: missing {string.Join(", ", scene.Textures.Where(static t => t.IsMissing).Select(static t => t.Name))}");
            }

            int floating = scene.Spawns.Count(s => !GroundUnder(world, s.Feet));
            if (floating > 0)
            {
                problems.Add($"{name}: {floating} start(s) with no solid ground within 2 m below");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [RequiresCs16Fact]
    public void Every_installed_breakable_throws_its_materials_pieces_and_makes_its_sounds()
    {
        List<string> problems = [];
        int breakables = 0;
        foreach (string path in InstalledMaps.Cs16Files)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            ImportedScene scene = GoldSrcMapReader.Read(path);
            foreach (ImportedLogic part in scene.Logic.Where(static p => p.Kind == LogicKind.Breakable))
            {
                breakables++;
                int material = (int)part.Values["Material"];
                if (material == 9)
                {
                    continue;
                }

                if (part.Shards.Count == 0 || part.Shards.Any(s => !scene.Shards.TryGetValue(s, out ImportedMesh? piece) || piece.Triangles.Count == 0))
                {
                    problems.Add($"{name} {part.Name}: material {material} has no pieces");
                }

                if (material != 7 && ((string)part.Values["Break sounds"]).Split(' ', StringSplitOptions.RemoveEmptyEntries).Any(s => !scene.Sounds.ContainsKey(s)))
                {
                    problems.Add($"{name} {part.Name}: a break sound is missing");
                }
            }
        }

        output.WriteLine($"{breakables} breakable(s)");
        Assert.True(problems.Count == 0, string.Join('\n', problems));
    }

    // Whether a solid floor is under a point, within two metres: a straight drop against every solid triangle.
    private static bool GroundUnder(ImportedMesh world, Vector3d feet)
    {
        Vector3d from = feet + new Vector3d(0, 0, 0.5);
        foreach (CollisionTriangle t in world.Collision)
        {
            if (t.Role is not (CollisionRole.Solid or CollisionRole.PlayerClip))
            {
                continue;
            }

            // Barycentric test in the horizontal plane, then the height there.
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
