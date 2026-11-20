using OpenIGI.Core.Numerics;

namespace OpenIGI.Import.Scene;

/// <summary>Keeps bodies a little off a map's walls, as the game the map was made for kept its players.</summary>
/// <remarks>
/// <para>
/// A Counter-Strike player is a box sixteen units (0.4 m) to each side of its middle, so it never stands closer than that to a
/// wall, and a map's walls are single faces with nothing behind them. A Project I.G.I. body is a point with a hair's skin, its
/// eye straight over it, and the picture clips what is nearer the eye than a tenth of a metre: walked up to an imported
/// wall, the eye sees through it into the void the map never drew.
/// </para>
/// <para>
/// So each wall a body could walk into -- solid, near upright, taller than a step -- gets a copy for bodies alone, a quarter
/// of a metre out on each side: in front it keeps the eye off the wall, behind it lies inside the solid where no body is.
/// Rounds and sight still meet the wall itself. Short faces (a stair's riser) are left alone, or steps would begin in the
/// air before them; a quarter of a metre also leaves a ladder's mount (0.37 m out) clear.
/// </para>
/// </remarks>
public static class WallPadding
{
    /// <summary>How far the copies stand off a wall, in metres.</summary>
    public const double PadMetres = 0.25;

    // Faces leaning further than this from upright are floors or ramps, walked on rather than into.
    private const double UprightNormalZ = 0.3;

    // Faces no taller than this are steps' risers and kerbs.
    private const double StepMetres = 0.6;

    /// <summary>Pads every wall of the scene's world.</summary>
    /// <param name="scene">The scene.</param>
    /// <returns>How many walls were padded.</returns>
    public static int PadWalls(this ImportedScene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        int padded = 0;
        foreach (ImportedMesh mesh in scene.World)
        {
            List<CollisionTriangle> pads = [];
            foreach (CollisionTriangle t in mesh.Collision)
            {
                if (t.Role != CollisionRole.Solid || !IsWall(t, out Vector3d across))
                {
                    continue;
                }

                foreach (double side in new[] { PadMetres, -PadMetres })
                {
                    Vector3d shift = across * side;
                    pads.Add(t with { A = t.A + shift, B = t.B + shift, C = t.C + shift, Role = CollisionRole.PlayerClip });
                }

                padded++;
            }

            mesh.Collision.AddRange(pads);
        }

        return padded;
    }

    // An upright face taller than a step, with its horizontal normal.
    private static bool IsWall(CollisionTriangle t, out Vector3d across)
    {
        across = default;
        Vector3d n = Vector3d.Cross(t.B - t.A, t.C - t.A);
        if (n.LengthSquared < 1e-12)
        {
            return false;
        }

        n = n.Normalized();
        double low = Math.Min(t.A.Z, Math.Min(t.B.Z, t.C.Z)), high = Math.Max(t.A.Z, Math.Max(t.B.Z, t.C.Z));
        if (Math.Abs(n.Z) > UprightNormalZ || high - low <= StepMetres)
        {
            return false;
        }

        across = new Vector3d(n.X, n.Y, 0).Normalized();
        return true;
    }
}
