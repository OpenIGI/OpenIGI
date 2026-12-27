using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;

namespace OpenIGI.Presentation.Rendering;

/// <summary>Tapered wood and folded sprays, all fixed in model space including the undersides of boughs.</summary>
internal sealed class TreeGeometry(bool far)
{
    private const float ForkFraction = 0.39f;
    private readonly List<Shoot> _shoots = [];
    private readonly List<Vertex3D> _vertices = [];
    private readonly List<ushort> _wood = [];
    private readonly List<ushort> _leaves = [];
    private static Vector3f Up => Vector3f.UnitZ;

    internal readonly record struct Site(Vector3f Root, float Height);

    internal static Site[]? Sites(MeshGeometry source, int count)
    {
        if (count is not (1 or 10) || source.Vertices.Length != count * 36 || source.TriangleCount != count * 16)
        {
            return null;
        }

        var sites = new Site[count];
        for (int i = 0; i < count; ++i)
        {
            var sheets = source.Vertices.AsSpan(i * 36, 36);
            var centre = sheets[0].Position;
            float top = centre.Z;
            float bottom = centre.Z;
            int common = 0;
            foreach (var vertex in sheets)
            {
                var point = vertex.Position;
                float dx = point.X - centre.X;
                float dy = point.Y - centre.Y;
                float radiusSquared = (dx * dx) + (dy * dy);
                if (!float.IsFinite(radiusSquared) || !float.IsFinite(point.Z) || radiusSquared > 40f)
                {
                    return null;
                }

                if (radiusSquared < 0.01f)
                {
                    common++;
                }

                top = Math.Max(top, point.Z);
                bottom = Math.Min(bottom, point.Z);
            }

            if (common < 8 || top - bottom is < 4f or > 23f)
            {
                return null;
            }

            var root = new Vector3f(centre.X, centre.Y, bottom);
            sites[i] = new(root, top - bottom);
        }

        return sites;
    }

    internal static MeshGeometry? Grow(MeshGeometry source, int count, bool pine, int variant, bool far)
    {
        if (Sites(source, count) is not { } sites)
        {
            return null;
        }

        TreeGeometry tree = new(far);
        for (int i = 0; i < sites.Length; ++i)
        {
            tree.GrowTree(461 + (variant * 491) + (i * 73), sites[i].Root, sites[i].Height, pine);
        }

        return new MeshGeometry([.. tree._vertices], [.. tree._wood, .. tree._leaves],
        [
            new(0, tree._wood.Count, 0, -1),
            new(tree._wood.Count, tree._leaves.Count, 1, -1, Blend: SubsetBlend.AlphaTested),
        ]);
    }

    private static Vector3f Radial(float angle) => new(MathF.Cos(angle), MathF.Sin(angle), 0);

    private void GrowTree(int seed, Vector3f root, float height, bool pine)
    {
        var rng = new Random(seed);
        // Crown variation must not move any of the woody forks between detail levels.
        var foliage = new Random(seed ^ 0x41b7);
        float phase = rng.NextSingle() * MathF.Tau;
        float radius = height * (pine ? 0.016f : 0.025f);
        var lean = Radial(phase) * (height * (pine ? 0.014f : 0.052f));
        float twist = phase;
        Vector3f Stem(float t) => root + (Up * (height * t)) + (lean * (t * t))
            + (Radial(twist + (t * 15)) * (radius * t * (pine ? 0.19f : 0.95f)));
        // Sample the same centreline for both the bark mesh and branch attachments.
        // Leave the bottom ring buried, and extend the leader above the highest tier.
        int intervals = far ? 10 : 24;
        Span<Ring> stem = stackalloc Ring[intervals + 2];
        stem[0] = new(root - (Up * 0.45f), radius * 1.65f);
        for (int k = 0; k <= intervals; ++k)
        {
            float t = 0.96f * k / intervals;
            float flare = MathF.Max(0, 1 - (t * 8));
            stem[k + 1] = new(Stem(t), radius * (1 - t) * (1 + (0.36f * flare * flare)));
        }
        Sweep(stem, far ? 6 : 14);

        // Separate tiers on spruce. The deciduous leader forks into a rounded, asymmetric crown.
        int rings = pine ? 15 : 7;
        for (int ring = 0; ring < rings; ++ring)
        {
            float f = ring / (float)rings;
            // Vary the number of limbs in pairs of tiers without growing the mesh.
            int change = ring == rings - 1 ? 0 : (ring % 2 == 0 ? 1 : -1);
            int count = (pine ? 6 : 5) + change;
            phase += 2.12f + (0.56f * rng.NextSingle());
            for (int j = 0; j < count; ++j)
            {
                float t = pine ? 0.145f + (0.82f * f) : 0.235f + (0.535f * f);
                t += (rng.NextSingle() - 0.5f) * 0.049f;
                float segment = t * intervals / 0.96f;
                int lower = (int)segment;
                var start = Vector3f.Lerp(stem[lower + 1].Centre, stem[lower + 2].Centre, segment - lower);
                var trunk = new Parent((stem[lower + 2].Centre - stem[lower + 1].Centre).Normalized(), radius * (1 - t));
                float angle = phase + ((j + (rng.NextSingle() * 0.55f)) * MathF.Tau / count);
                var dir = Radial(angle);
                var side = Vector3f.Cross(Up, dir);
                float spread = pine ? 0.237f * (1 - (0.84f * f)) : 0.378f * (1 - (0.64f * f * f));
                float lobe = MathF.Cos((angle * 3) + twist + (f * 2)) * (pine ? 0.08f : 0.16f);
                float reach = height * spread * (0.69f + lobe + (rng.NextSingle() * 0.38f));
                float rise = pine ? (0.056f * f) - 0.027f + ((rng.NextSingle() - 0.5f) * 0.05f)
                    : 0.09f + (rng.NextSingle() * 0.145f) - (f * 0.04f);
                var end = start + (dir * reach) + (Up * (height * rise));
                var fork = Vector3f.Lerp(start, end, ForkFraction) - (Up * (0.044f * reach))
                    + (side * (reach * (rng.NextSingle() - 0.5f) * 0.24f));
                float thickness = radius * (pine ? 0.19f : 0.35f) * (1 - (f * 0.7f));
                float tone = 0.79f + (rng.NextSingle() * 0.15f) + (0.06f * f);
                if (pine)
                {
                    if (!far)
                    {
                        Sweep([new(start, thickness), new(fork, thickness * 0.52f),
                            new(Vector3f.Lerp(fork, end, 0.5f), thickness * 0.15f)], 5, trunk);
                    }
                    float roll = (rng.NextSingle() - 0.5f) * 0.85f;
                    PineBough(start, fork, end, Tilt(side, dir, roll), dir, reach, f, tone, foliage);
                }
                else
                {
                    for (int split = -1; split <= 1; ++split)
                    {
                        var tip = end + (side * (split * 1.05f)) + (Up * (rng.NextSingle() * 1.45f))
                            + (dir * (rng.NextSingle() - 0.5f));
                        var shoulder = Vector3f.Lerp(fork, tip, 0.58f);
                        GrowFork(start, fork, shoulder, thickness, split == 0, trunk);
                        float scale = Math.Clamp(height / 9f, 0.65f, 1.36f);
                        LeafCluster(shoulder, tip, dir, side, scale, tone, foliage);
                    }
                }
            }
        }

        if (pine)
        {
            Spray(Stem(0.905f), Stem(1.015f), Vector3f.UnitX, Up, 0.57f, 1);
            Spray(Stem(0.905f), Stem(1.015f), Vector3f.UnitY, Up, 0.57f, 1);
        }

        ShadeCrown(root, height, pine);
    }

    // A folded leader and four simpler side shoots cost the same 24 triangles as
    // three full sprays. Space the buds along the limb and bank them around its axis.
    private void PineBough(Vector3f start, Vector3f fork, Vector3f end, Vector3f across,
        Vector3f dir, float reach, float tier, float tone, Random rng)
    {
        float width = (0.30f * reach) + 0.15f;
        var axis = (end - fork).NormalizedOr(dir);
        var top = Vector3f.Cross(axis, across).NormalizedOr(Up);
        Spray(start, end, across, dir, width * (far ? 1 : 0.80f), tone);
        if (far)
        {
            // A second upright sheet keeps the bough visible edge-on in the distance.
            Spray(fork, end + (top * width * (tier - 0.5f)), top, dir, width * 0.86f, tone);
            return;
        }

        int flip = rng.Next(2) == 1 ? 1 : -1;
        for (int bud = 0; bud < 4; ++bud)
        {
            int sign = (bud % 2 == 0 ? 1 : -1) * flip;
            float t = 0.08f + (0.17f * bud) + (rng.NextSingle() * 0.08f);
            var anchor = t < ForkFraction
                ? Vector3f.Lerp(start, fork, t / ForkFraction)
                : Vector3f.Lerp(fork, end, (t - ForkFraction) / (1 - ForkFraction));
            float turn = sign * (0.94f - (t * 0.8f) + (0.32f * rng.NextSingle()));
            float pitch = (0.55f * tier) - 0.52f + (0.56f * rng.NextSingle());
            var shoot = (axis + (across * turn) + (top * pitch)).NormalizedOr(dir);
            var span = Vector3f.Cross(top, shoot).NormalizedOr(across);
            float bank = (sign * (bud < 2 ? -0.75f : 0.62f)) + ((rng.NextSingle() - 0.5f) * 0.8f);
            float length = reach * (0.67f - (0.36f * t) + (0.14f * rng.NextSingle()));
            Spray(anchor, anchor + (shoot * length), Tilt(span, shoot, bank), shoot,
                width * (0.66f - (0.24f * t)), tone * (0.90f + (0.10f * rng.NextSingle())), lateral: true);
        }
    }

    private void LeafCluster(Vector3f shoulder, Vector3f tip, Vector3f dir, Vector3f side,
        float scale, float tone, Random rng)
    {
        var axis = (tip - shoulder).NormalizedOr(dir);
        var across = Vector3f.Cross(Up, axis).NormalizedOr(side, 0.01f);
        var top = Vector3f.Cross(axis, across);
        float size = scale * (0.82f + (rng.NextSingle() * 0.46f));
        float angle = rng.NextSingle() * MathF.Tau;
        float length = Math.Clamp(Vector3f.Distance(shoulder, tip), 0.96f * size, 1.65f * size);
        var end = shoulder + (axis * length);
        Spray(shoulder, end, Tilt(across, axis, angle * 0.5f), dir, size * (far ? 0.82f : 0.63f), tone);

        // Buds spiral around the terminal shoot. Keep the two longest on both
        // detail levels, consuming the same random sequence throughout the tree.
        for (int i = 0; i < 4; ++i)
        {
            angle += 2.4f + (rng.NextSingle() * 0.36f);
            float t = (i * 0.15f) + (rng.NextSingle() * 0.12f);
            var outward = (across * MathF.Cos(angle)) + (top * MathF.Sin(angle));
            var shoot = (outward + (axis * (0.38f + t)) + (Up * (rng.NextSingle() * 0.42f))).NormalizedOr(dir);
            var span = Vector3f.Cross(Up, shoot).NormalizedOr(across, 0.01f);
            float roll = (rng.NextSingle() - 0.5f) * 2.85f;
            float reach = size * (1.14f - (0.62f * t) + (0.23f * rng.NextSingle()));
            if (!far || i == 0)
            {
                var basePoint = Vector3f.Lerp(shoulder, end, t);
                Spray(basePoint, basePoint + (shoot * reach), Tilt(span, shoot, roll),
                    (dir + shoot).NormalizedOr(dir), reach * (far ? 0.71f : 0.46f), tone, lateral: true);
            }
        }
    }

    private static Vector3f Tilt(Vector3f span, Vector3f axis, float angle) =>
        (span * MathF.Cos(angle)) + (Vector3f.Cross(axis, span) * MathF.Sin(angle));

    private readonly record struct Ring(Vector3f Centre, float Radius);
    private readonly record struct Parent(Vector3f Axis, float Radius);

    private void GrowFork(Vector3f start, Vector3f fork, Vector3f end, float radius, bool leader, Parent trunk)
    {
        // The middle shoot continues through the fork. The other two emerge from
        // inside that ring, curving away from the incoming direction.
        var incoming = (fork - start).Normalized();
        var outgoing = (end - fork).Normalized();
        var tangent = (incoming + outgoing).NormalizedOr(incoming);
        float bend = 0.32f * MathF.Min(Vector3f.Distance(start, fork), Vector3f.Distance(fork, end));
        float joint = radius * (leader ? 0.65f : 0.44f);
        float tip = MathF.Min(0.012f, joint * 0.45f);
        int steps = far ? 1 : 3;
        Span<Ring> path = stackalloc Ring[(leader ? 2 : 1) * steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            float t = (float)i / steps;
            float arc = 2 * t * (1 - t);
            if (leader && i > 0)
            {
                var centre = fork + ((start - fork) * (t * t)) - (tangent * (bend * arc));
                path[steps - i] = new(centre, joint + ((radius - joint) * t));
            }

            var point = fork + ((end - fork) * (t * t)) + (tangent * (bend * arc));
            path[path.Length - 1 - steps + i] = new(point, joint + ((tip - joint) * t));
        }

        Sweep(path, far ? 3 : leader ? 7 : 5, leader ? trunk : new Parent(incoming, radius * 0.65f));
    }

    // Transport a single frame along the centreline. Adjacent spans share the
    // same ring, including its taper normals and distance along the bark.
    private void Sweep(ReadOnlySpan<Ring> path, int sides, Parent parent = default)
    {
        // Flare the collar where the child emerges from the parent, then
        // return to the original taper. Keep the first ring buried inside.
        if (far || parent.Radius <= 0)
        {
            SweepRings(path, sides, default);
            return;
        }

        Span<Ring> collar = stackalloc Ring[path.Length + 1];
        var delta = path[1].Centre - path[0].Centre;
        float across = Vector3f.Cross(parent.Axis, delta).Length;
        float t = MathF.Min(0.74f, parent.Radius / MathF.Max(0.0001f, across));
        collar[0] = path[0];
        collar[1] = new(path[0].Centre + (delta * t), path[0].Radius * 1.28f);
        path[1..].CopyTo(collar[2..]);
        SweepRings(collar, sides, parent);
    }

    private void SweepRings(ReadOnlySpan<Ring> path, int sides, Parent parent)
    {
        int first = _vertices.Count;
        int stride = sides + 1;
        float length = 0;
        var a = Vector3f.UnitX;
        for (int k = 0; k < path.Length; ++k)
        {
            var ring = path[k];
            var prev = path[Math.Max(0, k - 1)];
            var next = path[Math.Min(path.Length - 1, k + 1)];
            var delta = next.Centre - prev.Centre;
            var axis = delta.NormalizedOr(Up);
            float slope = (next.Radius - prev.Radius) / MathF.Max(delta.Length, 0.0001f);
            length += Vector3f.Distance(prev.Centre, ring.Centre);
            if (k == 0 && MathF.Abs(axis.X) > 0.8f)
            {
                a = Up;
            }

            var b = Vector3f.Cross(axis, a).Normalized();
            a = Vector3f.Cross(b, axis);
            int row = _vertices.Count;
            for (int i = 0; i <= sides; ++i)
            {
                float u = (float)i / sides;
                // Duplicate only the UV seam. Its position must match exactly.
                var radial = i == sides ? a : (a * MathF.Cos(u * MathF.Tau)) + (b * MathF.Sin(u * MathF.Tau));
                var normal = (radial - (axis * slope)).Normalized();
                var point = ring.Centre + (radial * ring.Radius);
                if (parent.Radius > 0 && k <= 2)
                {
                    var offset = point - path[0].Centre;
                    var away = offset - (parent.Axis * Vector3f.Dot(offset, parent.Axis));
                    float blend = Math.Clamp(1 - ((away.Length - parent.Radius) / path[0].Radius), 0, 1);
                    normal = Vector3f.Lerp(normal, away.NormalizedOr(normal), blend * 0.84f).NormalizedOr(normal);
                }

                _vertices.Add(new Vertex3D(point, normal, u, length * 0.68f));
                if (k > 0 && i > 0)
                {
                    int v = row + i;
                    Triangle(v - stride - 1, v - 1, v - stride);
                    Triangle(v - stride, v - 1, v);
                }
            }
        }

        int last = _vertices.Count - stride;
        for (int i = 1; i < sides - 1; ++i)
        {
            Triangle(first, first + i, first + i + 1);
            Triangle(last, last + i + 1, last + i);
        }
    }

    private void Triangle(int a, int b, int c)
    {
        _wood.Add(checked((ushort)a));
        _wood.Add(checked((ushort)b));
        _wood.Add(checked((ushort)c));
    }

    private readonly record struct Shoot(Vector3f Root, Vector3f Tip, Vector3f Span, Vector3f Outward,
        float Width, float Tone, bool Lateral);

    private void Spray(Vector3f root, Vector3f tip, Vector3f span, Vector3f outward, float width, float tone,
        bool lateral = false) => _shoots.Add(new(root, tip, span, outward, width, tone, lateral));

    // Estimate sky exposure once per prototype. Deposit the projected size of each
    // shoot into a small grid, then diffuse overhead cover down through the crown.
    // Use individual tree coordinates even in a ten-tree stand.
    private void ShadeCrown(Vector3f root, float height, bool pine)
    {
        const int size = 14;
        const int layer = size * size;
        float scale = (size - 3) / height;
        int Cell(Vector3f point)
        {
            var p = (point - root) * scale;
            int x = Math.Clamp((int)(p.X + (size / 2)), 1, size - 2);
            int y = Math.Clamp((int)(p.Y + (size / 2)), 1, size - 2);
            int z = Math.Clamp((int)(p.Z + 1), 0, size - 1);
            return x + (size * y) + (z * layer);
        }

        Span<float> cover = stackalloc float[size * layer];
        cover.Clear();
        foreach (var shoot in _shoots)
        {
            float area = Vector3f.Distance(shoot.Root, shoot.Tip) * shoot.Width;
            cover[Cell(Vector3f.Lerp(shoot.Root, shoot.Tip, 0.5f))] += area * scale * scale;
        }

        for (int i = cover.Length - layer - 1; i >= 0; --i)
        {
            int above = i + layer;
            if (i % size is 0 or size - 1 || i % layer < size || i % layer >= layer - size)
            {
                continue;
            }

            float neighbours = cover[above - 1] + cover[above + 1] + cover[above - size] + cover[above + size];
            cover[i] += (cover[above] * 0.32f) + (neighbours * 0.13f);
        }

        foreach (var shoot in _shoots)
        {
            // Keep the response subtle under dynamic shadows. Average along the
            // shoot so crossing a cell boundary never draws a line on a leaf.
            float density = (cover[Cell(shoot.Root)] + cover[Cell(shoot.Tip)]) * 0.5f;
            float exposure = 0.79f + (0.25f / (1 + (0.23f * density)));
            EmitSpray(shoot, pine, MathF.Min(1, shoot.Tone * exposure));
        }

        _shoots.Clear();
    }

    // A soft normal field across a twig keeps adjacent leaflets lit as part of one crown.
    private void EmitSpray(Shoot shoot, bool pine, float tone)
    {
        var (basePoint, tip, span, outward, width, _, lateral) = shoot;
        int steps = far || lateral ? 1 : 2;
        var axis = (tip - basePoint).NormalizedOr(outward);
        span = (span - (axis * Vector3f.Dot(axis, span))).NormalizedOr(span, 0.01f);
        var bend = (Up - (axis * axis.Z)) * (width * (pine ? -0.21f : 0.26f));
        for (int row = 0; row <= steps; row++)
        {
            float t = (float)row / steps;
            var centre = Vector3f.Lerp(basePoint, tip, t) + (bend * (4 * t * (1 - t)));
            float shade = tone * float.Lerp(pine ? 210 : 202, 255, t);
            var colour = new Bgra32((byte)(shade * (1 - (0.08f * t))), (byte)shade, (byte)shade, 255);
            for (int k = -1; k <= 1; ++k)
            {
                float drop = pine ? 0.24f : 0.36f;
                var offset = (span * (width * k)) - (Up * (width * Math.Abs(k) * drop));
                var normal = ((outward * (0.45f + (0.39f * t))) + (Up * 0.84f) + (span * (0.56f * k))).Normalized();
                _vertices.Add(new Vertex3D(centre + offset, normal, 0.5f + ((outward.X < 0 ? -0.5f : 0.5f) * k), 1 - t, colour: colour));
                if (row > 0 && k >= 0)
                {
                    int v = _vertices.Count - 1;
                    _leaves.Add(checked((ushort)(v - 4)));
                    _leaves.Add((ushort)(v - 1));
                    _leaves.Add((ushort)(v - 3));
                    _leaves.Add((ushort)(v - 3));
                    _leaves.Add((ushort)(v - 1));
                    _leaves.Add(checked((ushort)v));
                }
            }
        }
    }
}
