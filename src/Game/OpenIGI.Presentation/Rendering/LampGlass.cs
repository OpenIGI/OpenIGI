using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;
using OpenIGI.Game.World.Fracture;

namespace OpenIGI.Presentation.Rendering;

public sealed partial class ImpactParticleRenderer
{
    private WorldRayCast? _lampWalls;

    /// <summary>Chips a fixture or drops its whole diffuser in tumbling pieces.</summary>
    /// <param name="hit">Glass contact in metres.</param>
    /// <param name="centre">Fixture centre in metres.</param>
    /// <param name="travel">Unit bullet direction.</param>
    /// <param name="walls">Solid world and terrain in engine units.</param>
    public void SpawnLampGlass(LampHit hit, Vector3d centre, Vector3d travel, WorldRayCast? walls)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _lampWalls = walls;
        foreach (ImpactParticle piece in LampGlass.Fracture(hit, centre, travel, _random))
        {
            Emit(piece);
        }
    }
}

/// <summary>Fracture in the diffuser's plane, then flight in world units per 30 Hz tick.</summary>
internal static class LampGlass
{
    private const double Units = WorldScene.UnitsPerMetre;

    internal static IEnumerable<ImpactParticle> Fracture(LampHit hit, Vector3d centre, Vector3d travel, IgiRandom random)
    {
        Vector3d across = Vector3d.Cross(hit.Normal, hit.Along);
        Vector3d offset = hit.Point - centre;
        float x = (float)hit.HalfLength;
        float y = (float)hit.HalfWidth;
        float u = Math.Clamp((float)Vector3d.Dot(offset, hit.Along), -x, x);
        float v = Math.Clamp((float)Vector3d.Dot(offset, across), -y, y);
        float reach = hit.Destroyed ? 2 * Math.Max(x, y) : 0.036f;
        float left = Math.Max(-x, u - reach);
        float right = Math.Min(x, u + reach);
        float bottom = Math.Max(-y, v - reach);
        float top = Math.Min(y, v + reach);

        // C4's Voronoi clipping, restricted to the glass face. Cluster a few sites at the
        // puncture to get little splinters there and longer pieces out towards the rim.
        FracturePolygon face = new([Corner(left, bottom), Corner(right, bottom), Corner(right, top), Corner(left, top)], 0);
        int count = hit.Destroyed ? Math.Clamp((int)(x * y * 240), 9, 24) : 4;
        Vector3f[] sites = new Vector3f[count];
        for (int i = 0; i < count; i++)
        {
            float scale = i < count / 3 ? 0.25f : 1f;
            sites[i] = new Vector3f(
                u + ((left + ((right - left) * random.NextSingle()) - u) * scale),
                v + ((bottom + ((top - bottom) * random.NextSingle()) - v) * scale), 0);
        }

        // Release just clear of the front glass, away from the back plate.
        Vector3d front = centre + (hit.Normal * (Math.Max(0, Vector3d.Dot(offset, hit.Normal)) + 0.006));
        Vector3d tangent = travel - (hit.Normal * Vector3d.Dot(travel, hit.Normal));
        foreach (Vector3f site in sites)
        {
            FracturePolygon? cell = face;
            foreach (Vector3f other in sites)
            {
                if (site != other && cell is not null)
                {
                    cell.Split(FracturePlane.Between(site, other), out cell, out _);
                }
            }

            if (cell is null)
            {
                continue;
            }

            List<Vertex3D> vertices = cell.Vertices;
            Vector3d a = World(vertices[0]);
            for (int i = 2; i < vertices.Count; i++)
            {
                Vector3d b = World(vertices[i - 1]);
                Vector3d c = World(vertices[i]);
                double area = Vector3d.Cross(b - a, c - a).Length * 0.5;
                if (area < 0.000002)
                {
                    continue;
                }

                Vector3d mid = (a + b + c) / 3;
                Vector3d radial = mid - hit.Point;
                radial -= hit.Normal * Vector3d.Dot(radial, hit.Normal);
                double kick = (0.65 + random.NextDouble()) / (1 + (4 * radial.Length) + (10 * Math.Sqrt(area)));
                Vector3d velocity = ((hit.Normal * (0.5 + random.NextDouble())) + (radial.Normalized() * 2.4) + tangent) * kick;
                Vector3d spin = (hit.Along * (random.NextDouble() - 0.5)) + (across * (random.NextDouble() - 0.5));
                yield return new ImpactParticle
                {
                    IsGlassShard = true,
                    PreviousPosition = mid * Units,
                    Position = mid * Units,
                    GlassA = (a - mid) * Units,
                    GlassB = (b - mid) * Units,
                    GlassC = (c - mid) * Units,
                    GlassNormal = hit.Normal,
                    GlassSpin = (spin.Normalized() * (0.12 + (0.45 * kick))).ToVector3f(),
                    Velocity = (velocity * (Units / 30)).ToVector3f(),
                    LifeTicks = 80 + (int)random.NextBounded(40),
                    GravityScale = 1f,
                    Drag = 0.994f,
                };
            }
        }

        Vector3d World(Vertex3D vertex) => front + (hit.Along * vertex.Position.X) + (across * vertex.Position.Y);
        static Vertex3D Corner(float a, float b) => new(new Vector3f(a, b, 0), Vector3f.UnitZ, 0, 0);
    }

    // Sweep from the last tick so even fast slivers cannot skip through a floor or thin wall.
    internal static void Advance(ref ImpactParticle p, WorldRayCast? walls)
    {
        Vector3d spin = p.GlassSpin.ToVector3d();
        if (walls is not null && walls(p.PreviousPosition, p.Position, out WorldRayHit hit))
        {
            Vector3d n = hit.Normal.ToVector3d().Normalized();
            Vector3d velocity = p.Velocity.ToVector3d();
            if (Vector3d.Dot(n, velocity) > 0)
            {
                n = -n;
            }

            p.Position = hit.Position + (n * (0.002 * Units));
            Vector3d normalSpeed = n * Vector3d.Dot(velocity, n);
            velocity = ((velocity - normalSpeed) * 0.58) - (normalSpeed * 0.28);
            p.Velocity = velocity.ToVector3f();
            spin *= 0.48;
            p.GlassSpin = spin.ToVector3f();
            if (n.Z > 0.6 && velocity.Length < Units * 0.55 / 30)
            {
                p.Settled = true;
                p.Velocity = default;
                p.GlassSpin = default;
                Vector3d axis = Vector3d.Cross(p.GlassNormal, n);
                spin = axis.Normalized() * Math.Atan2(axis.Length, Vector3d.Dot(p.GlassNormal, n));
            }
        }

        // Rotate the rigid triangle about its centre with Rodrigues' formula.
        Vector3d unit = spin.Normalized();
        (double sin, double cos) = Math.SinCos(spin.Length);
        p.GlassA = Rotate(p.GlassA);
        p.GlassB = Rotate(p.GlassB);
        p.GlassC = Rotate(p.GlassC);
        p.GlassNormal = Rotate(p.GlassNormal);

        Vector3d Rotate(Vector3d v) => (v * cos) + (Vector3d.Cross(unit, v) * sin) + (unit * (Vector3d.Dot(unit, v) * (1 - cos)));
    }
}
