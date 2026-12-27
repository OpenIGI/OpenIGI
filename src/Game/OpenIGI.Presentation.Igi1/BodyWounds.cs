using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;

namespace OpenIGI.Presentation.Igi1;

// Store UVs on the struck triangles, not world-space quads. Their original vertex indices
// survive animation, flinches and the transition to the ragdoll.
internal sealed class BodyWounds
{
    internal readonly record struct Corner(ushort Index, float U, float V, float TearU, float TearV);
    internal const int PostDeathFeedLimit = 6;
    internal const int MarkCapacity = 64;
    internal int PostDeathFeeds { get; private set; }
    internal List<(Anchor Entry, float Amount)> PendingFeeds { get; } = [];
    private int _variation;

    // Barycentric coordinates keep the exact puncture on the same triangle after a fall.
    internal readonly record struct Anchor(ushort A, ushort B, ushort C, double U, double V)
    {
        internal Vector3d On(Vertex3D[] mesh) =>
            (mesh[A].Position.ToVector3d() * (1 - U - V)) +
            (mesh[B].Position.ToVector3d() * U) + (mesh[C].Position.ToVector3d() * V);
    }

    internal sealed record Patch(Corner[] Corners, long Born, Anchor Entry);

    internal List<Patch> Marks { get; } = [];
    internal bool Drawn { get; set; }
    internal object PoolOwner { get; } = new();
    internal Vector3d LastPosition { get; set; }
    internal int StillTicks { get; set; }
    internal int DeadTicks { get; set; }
    private Vector3f[]? _previous;

    internal void RememberStream(Vertex3D[] vertices)
    {
        if (_previous?.Length != vertices.Length)
        {
            _previous = new Vector3f[vertices.Length];
        }

        for (int i = 0; i < vertices.Length; i++)
        {
            _previous[i] = vertices[i].Position;
        }
    }

    internal Vector3f Position(Vertex3D[] vertices, ushort index, float blend) =>
        blend > 0 && _previous?.Length == vertices.Length
            ? Vector3f.Lerp(vertices[index].Position, _previous[index], blend)
            : vertices[index].Position;

    internal void Project(Vertex3D[] vertices, ushort[] indices, float blend, Vector3d contact, Vector3d direction, long tick, Vector3d down, bool dead = false)
    {
        Vector3d Point(int i) => Position(vertices, indices[i], blend).ToVector3d();
        // Collision hulls and the clothing surface differ. Find the closest crossing of
        // the shot on the visual mesh, falling back to the nearest fold for grazes.
        Vector3d centre = default;
        Vector3d outward = default;
        Anchor entry = default;
        double best = 0.18;
        for (int i = 0; i + 2 < indices.Length; i += 3)
        {
            Vector3d a = Point(i);
            Vector3d b = Point(i + 1);
            Vector3d c = Point(i + 2);
            Vector3d normal = Vector3d.Cross(b - a, c - a);
            if (normal.LengthSquared < 1e-14)
            {
                continue;
            }

            bool crossed = RayTriangle.Intersect(contact - (direction * 0.18), direction * 0.36, a, b, c, out double t);
            Vector3d at = crossed ? contact + (direction * ((t - 0.5) * 0.36)) : CollisionTriangle.ClosestPoint(contact, a, b, c);
            double score = (contact - at).Length + (crossed ? 0 : 0.045);
            if (score < best)
            {
                best = score;
                centre = at;
                outward = normal.Normalized();
                double weightB = Vector3d.Dot(Vector3d.Cross(at - a, c - a), normal) / normal.LengthSquared;
                double weightC = Vector3d.Dot(Vector3d.Cross(b - a, at - a), normal) / normal.LengthSquared;
                entry = new(indices[i], indices[i + 1], indices[i + 2], weightB, weightC);
            }
        }

        if (outward.LengthSquared == 0)
        {
            return;
        }

        // A grazing shot elongates the opening along its tangent. On a near-normal hit the
        // local fabric direction is otherwise undefined, so vary it deterministically.
        double turn = (centre.X * 97) + (centre.Z * 67) + (_variation * 2.4);
        Vector3d tangent = direction - (outward * Vector3d.Dot(direction, outward));
        Vector3d x = Vector3d.Cross(outward, Math.Abs(outward.Z) < 0.9 ? Vector3d.UnitZ : Vector3d.UnitX).Normalized();
        Vector3d y = Vector3d.Cross(outward, x);
        Vector3d tear = tangent.LengthSquared > 0.04
            ? tangent.Normalized() : (x * Math.Cos(turn)) + (y * Math.Sin(turn));
        Vector3d cross = Vector3d.Cross(outward, tear);
        double length = 0.048 + (0.03 * tangent.LengthSquared);

        // Orient the stain in the impact pose. Once absorbed it moves with the cloth.
        Vector3d downhill = down - (outward * Vector3d.Dot(down, outward));
        Vector3d v = downhill.LengthSquared > 0.01 ? downhill.Normalized() : cross;
        Vector3d u = Vector3d.Cross(v, outward) * (Math.Cos(turn) < 0 ? -1 : 1);
        double radius = 0.082 + (0.014 * Math.Cos(turn * 5));
        double height = radius * (0.72 + (0.56 * downhill.Length));
        List<Corner> corners = [];
        for (int i = 0; i + 2 < indices.Length; i += 3)
        {
            Vector3d a = Point(i);
            Vector3d b = Point(i + 1);
            Vector3d c = Point(i + 2);
            Vector3d normal = Vector3d.Cross(b - a, c - a);
            if (normal.LengthSquared < 1e-14 || Vector3d.Dot(normal.Normalized(), outward) < 0.24)
            {
                continue;
            }

            Vector3d delta = CollisionTriangle.ClosestPoint(centre, a, b, c) - centre;
            if (delta.LengthSquared > Math.Max(radius * radius, height * height) || Math.Abs(Vector3d.Dot(delta, outward)) > 0.022)
            {
                continue;
            }

            Add(indices[i], a);
            Add(indices[i + 1], b);
            Add(indices[i + 2], c);
        }

        if (corners.Count > 0)
        {
            // The decal cache rolls over independently of the finite liquid supply.
            if (Marks.Count == MarkCapacity)
            {
                Marks.RemoveAt(0);
            }

            Marks.Add(new([.. corners], tick, entry));
            _variation = (_variation + 1) % 256;
            if (dead)
            {
                if (PostDeathFeeds < PostDeathFeedLimit)
                {
                    PostDeathFeeds++;
                    PendingFeeds.Add((entry, 0.34f / PostDeathFeeds));
                }
            }
            else if (PendingFeeds.Count < 10)
            {
                PendingFeeds.Add((entry, 0.58f / (PendingFeeds.Count + 1)));
            }
        }

        void Add(ushort index, Vector3d p)
        {
            Vector3d d = p - centre;
            corners.Add(new(index,
                0.5f + (float)(Vector3d.Dot(d, u) / (radius * 2)),
                0.5f + (float)(Vector3d.Dot(d, v) / (height * 2)),
                0.5f + (float)(Vector3d.Dot(d, tear) / length),
                0.5f + (float)(Vector3d.Dot(d, cross) / 0.044)));
        }
    }
}
