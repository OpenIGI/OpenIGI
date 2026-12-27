using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;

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
        double x = hit.HalfLength;
        double y = hit.HalfWidth;
        double u = Math.Clamp(Vector3d.Dot(offset, hit.Along), -x, x);
        double v = Math.Clamp(Vector3d.Dot(offset, across), -y, y);
        double left = hit.Destroyed ? -x : Math.Max(-x, u - 0.036);
        double right = hit.Destroyed ? x : Math.Min(x, u + 0.036);
        double bottom = hit.Destroyed ? -y : Math.Max(-y, v - 0.036);
        double top = hit.Destroyed ? y : Math.Min(y, v + 0.036);

        // Break each patch around a random point. Even the longest diagonal is under 12 cm.
        // On very large panels sample across the face instead of growing the shards or
        // filling the shared particle pool with a single lamp.
        const double patchSize = 0.08;
        const int maxPatches = 40;
        int columns = Math.Max(1, (int)Math.Ceiling((right - left) / patchSize));
        int rows = Math.Max(1, (int)Math.Ceiling((top - bottom) / patchSize));
        double width = (right - left) / columns;
        double height = (top - bottom) / rows;
        int patches = columns * rows;
        int samples = Math.Min(patches, maxPatches);

        // Release just clear of the front glass, away from the back plate.
        Vector3d front = centre + (hit.Normal * (Math.Max(0, Vector3d.Dot(offset, hit.Normal)) + 0.006));
        Vector3d tangent = travel - (hit.Normal * Vector3d.Dot(travel, hit.Normal));
        for (int sample = 0; sample < samples; sample++)
        {
            int first = sample * patches / samples;
            int end = (sample + 1) * patches / samples;
            int patch = first + (int)random.NextBounded((uint)(end - first));
            Vector3d corner = front + (hit.Along * (left + (patch % columns * width)))
                + (across * (bottom + (patch / columns * height)));
            Vector3d horizontal = hit.Along * width;
            Vector3d vertical = across * height;
            Vector3d a = corner + (horizontal * (0.1 + (0.8 * random.NextDouble())))
                + (vertical * (0.1 + (0.8 * random.NextDouble())));
            Vector3d c = corner;
            for (int edge = 0; edge < 4; edge++)
            {
                Vector3d b = c;
                c = edge switch
                {
                    0 => corner + horizontal,
                    1 => corner + horizontal + vertical,
                    2 => corner + vertical,
                    _ => corner,
                };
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
