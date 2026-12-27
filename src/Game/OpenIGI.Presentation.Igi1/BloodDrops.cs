using OpenIGI.Core.Numerics;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.World;

namespace OpenIGI.Presentation.Igi1;

internal sealed class BloodDrops
{
    internal readonly record struct Drop(Vector3d Position, Vector3d Velocity, double Radius, long Born);
    internal readonly record struct Spot(Vector3d Position, Vector3d Normal, Vector3d Across, Vector3d Along, long Born);
    private readonly List<Drop> _flying = [];
    private readonly Queue<Spot> _landed = new();
    private readonly Random _random = new(1337);
    internal IReadOnlyList<Drop> Flying => _flying;
    internal IEnumerable<Spot> Landed => _landed;

    internal void Spray(Vector3d origin, Vector3d direction, int afterDeath, long tick)
    {
        Vector3d right = Vector3d.Cross(direction, Math.Abs(direction.Z) < 0.9 ? Vector3d.UnitZ : Vector3d.UnitX).Normalized();
        Vector3d up = Vector3d.Cross(right, direction);
        int count = afterDeath == 0 ? 18 : 12 - afterDeath;
        for (int i = 0; i < count && _flying.Count < 128; i++)
        {
            bool back = i % 3 == 0;
            double azimuth = _random.NextDouble() * Math.Tau;
            double spread = Math.Sqrt(_random.NextDouble()) * (back ? 1.15 : 0.52);
            Vector3d ray = ((direction * (back ? -1 : 1)) +
                ((right * Math.Cos(azimuth)) + (up * Math.Sin(azimuth))) * spread).Normalized();
            double radius = 0.0007 + (0.0016 * _random.NextDouble());
            double speed = (back ? 1.1 : 2.4) * (1 + _random.NextDouble());
            _flying.Add(new(origin, ray * speed, radius, tick));
        }
    }

    internal void Tick(long tick, WorldRayCast? cast, IGroundHeightField? terrain)
    {
        const double units = WorldScene.UnitsPerMetre;
        const double dt = 1.0 / 30;
        while (_landed.TryPeek(out Spot oldest) && tick - oldest.Born > 1800)
        {
            _landed.Dequeue();
        }

        for (int i = _flying.Count - 1; i >= 0; i--)
        {
            Drop drop = _flying[i];
            if (tick - drop.Born > 60)
            {
                _flying.RemoveAt(i);
                continue;
            }

            // Quadratic air resistance for a sphere. Smaller beads slow down faster.
            double drag = 3 * 1.2 * 0.47 / (8 * 1060 * drop.Radius);
            Vector3d velocity = (drop.Velocity / (1 + (drag * drop.Velocity.Length * dt))) - (Vector3d.UnitZ * (9.81 * dt));
            Vector3d end = drop.Position + ((drop.Velocity + velocity) * (dt * 0.5));
            Vector3d from = drop.Position * units;
            Vector3d to = end * units;
            WorldRayHit? contact = cast is not null && cast(from, to, out WorldRayHit hit) ? hit : null;
            if (terrain is not null && to.Z < from.Z
                && SoldierContext.Probe(null, terrain, to.X, to.Y, from.Z, to.Z) is { } ground)
            {
                double t = (from.Z - ground.Height) / (from.Z - to.Z);
                double distance = (to - from).Length * t;
                if (contact is null || contact.Value.Distance > distance)
                {
                    contact = new WorldRayHit(from + ((to - from) * t), ground.Normal, distance);
                }
            }

            if (contact is not { } surface)
            {
                _flying[i] = drop with { Position = end, Velocity = velocity };
                continue;
            }

            _flying.RemoveAt(i);
            Vector3d normal = surface.Normal.ToVector3d();
            if (surface.IsExit || normal.LengthSquared < 0.5)
            {
                continue;
            }

            normal = normal.Normalized();
            double speed = Math.Abs(Vector3d.Dot(velocity, normal));
            Vector3d tangent = velocity - (normal * Vector3d.Dot(velocity, normal));
            double stretch = Math.Clamp(tangent.Length / Math.Max(0.3, speed), 0, 2);
            Vector3d along = tangent.LengthSquared > 1e-8 ? tangent.Normalized()
                : Vector3d.Cross(normal, Math.Abs(normal.Z) < 0.9 ? Vector3d.UnitZ : Vector3d.UnitX).Normalized();
            double size = drop.Radius * (2.6 + Math.Sqrt(speed));
            if (_landed.Count == 384)
            {
                _landed.Dequeue();
            }

            _landed.Enqueue(new((surface.Position / units) + (normal * 0.002),
                normal, Vector3d.Cross(normal, along) * size, along * (size * (1 + stretch)), tick));
        }
    }

    internal void Clear()
    {
        _flying.Clear();
        _landed.Clear();
    }
}
