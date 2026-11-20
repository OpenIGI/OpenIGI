using OpenIGI.Core.Numerics;

namespace OpenIGI.Import.Scene;

/// <summary>
/// Turns a map's ladder volumes into climb lines: which way each faces, where its foot and head are, and how wide it is.
/// </summary>
/// <remarks>
/// <para>
/// A ladder in these maps is a thin box laid against what is climbed: bodies touching it climb. A climb line needs more -- the
/// wall it is on, so a body mounts facing it. The box's thinner horizontal side is its depth; the wall is on whichever side of
/// it the world's solids stand nearer (looked for at its foot, middle and head), and the ladder faces away from it.
/// </para>
/// <para>
/// The foot is the bottom of the box's wall-side face, at its middle; the head is straight above it at the box's top. A ladder
/// with solids on neither side faces along its depth.
/// </para>
/// </remarks>
public static class LadderFit
{
    // How far past the box a wall is looked for.
    private const double ReachMetres = 0.6;

    /// <summary>Fits every ladder of a scene.</summary>
    /// <param name="scene">The scene.</param>
    public static void FitLadders(this ImportedScene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        List<CollisionTriangle> solids = [.. scene.World.SelectMany(static m => m.Collision).Where(static t => t.Role == CollisionRole.Solid)];
        foreach (ImportedLogic ladder in scene.Logic.Where(static l => l.Kind == LogicKind.Ladder && l.Volume.Count > 0))
        {
            Fit(ladder, solids);
        }
    }

    private static void Fit(ImportedLogic ladder, List<CollisionTriangle> solids)
    {
        (Vector3d min, Vector3d max) = ladder.Volume[0];
        Vector3d size = max - min;
        bool deepAlongX = size.X <= size.Y;
        Vector3d depth = deepAlongX ? new Vector3d(1, 0, 0) : new Vector3d(0, 1, 0);
        double half = (deepAlongX ? size.X : size.Y) * 0.5;
        Vector3d centre = ladder.Origin + ((min + max) * 0.5);

        // The wall is on the side whose nearest solid is nearer.
        double plus = Nearest(centre, depth, half, size.Z, solids), minus = Nearest(centre, -depth, half, size.Z, solids);
        Vector3d outward = plus < minus ? -depth : depth;

        Vector3d wallFace = ((min + max) * 0.5) - (outward * half);
        ladder.Values["Foot"] = new Vector3d(wallFace.X, wallFace.Y, min.Z);
        ladder.Values["Head"] = new Vector3d(wallFace.X, wallFace.Y, max.Z);
        ladder.Values["Width"] = deepAlongX ? size.Y : size.X;

        // The ladder's way out is its second axis: Z(yaw) sends +Y to (-sin yaw, cos yaw).
        ladder.Yaw = Math.Atan2(-outward.X, outward.Y);
    }

    // The nearest solid a ray meets going one way from the box's middle at its foot, middle and head; infinity for none.
    private static double Nearest(Vector3d centre, Vector3d way, double half, double height, List<CollisionTriangle> solids)
    {
        double best = double.PositiveInfinity;
        foreach (double rise in new[] { -0.4, 0, 0.4 })
        {
            Vector3d from = centre + new Vector3d(0, 0, rise * height);
            double reach = half + ReachMetres;
            foreach (CollisionTriangle t in solids)
            {
                if (Hit(from, way, t) is double d && d > 0 && d <= reach && d < best)
                {
                    best = d;
                }
            }
        }

        return best;
    }

    private static double? Hit(Vector3d from, Vector3d way, CollisionTriangle t)
    {
        Vector3d e1 = t.B - t.A, e2 = t.C - t.A, p = Vector3d.Cross(way, e2);
        double det = Vector3d.Dot(e1, p);
        if (Math.Abs(det) < 1e-12)
        {
            return null;
        }

        Vector3d s = from - t.A;
        double u = Vector3d.Dot(s, p) / det;
        Vector3d q = Vector3d.Cross(s, e1);
        double v = Vector3d.Dot(way, q) / det;
        return u < 0 || v < 0 || u + v > 1 ? null : Vector3d.Dot(e2, q) / det;
    }
}
