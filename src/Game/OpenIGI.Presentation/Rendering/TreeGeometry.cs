using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;

namespace OpenIGI.Presentation.Rendering;

/// <summary>Tapered wood and folded sprays, all fixed in model space including the undersides of boughs.</summary>
internal sealed class TreeGeometry(bool far)
{
    private readonly List<Vertex3D> _vertices = [];
    private readonly List<ushort> _wood = [];
    private readonly List<ushort> _leaves = [];
    private static Vector3f Up => Vector3f.UnitZ;

    internal static MeshGeometry? Grow(MeshGeometry source, int count, bool pine, int variant, bool far)
    {
        if (count is not (1 or 10) || source.Vertices.Length != count * 36 || source.TriangleCount != count * 16)
        {
            return null;
        }

        TreeGeometry tree = new(far);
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
                if (radiusSquared > 40f)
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
            tree.GrowTree(461 + (variant * 491) + (i * 73), root, top - bottom, pine);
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
            int count = pine ? 6 : 5;
            phase += 2.4f;
            for (int j = 0; j < count; ++j)
            {
                float t = pine ? 0.145f + (0.82f * f) : 0.235f + (0.535f * f);
                t += (rng.NextSingle() - 0.5f) * 0.049f;
                float segment = t * intervals / 0.96f;
                int lower = (int)segment;
                var start = Vector3f.Lerp(stem[lower + 1].Centre, stem[lower + 2].Centre, segment - lower);
                var trunk = new Parent((stem[lower + 2].Centre - stem[lower + 1].Centre).Normalized(), radius * (1 - t));
                var dir = Radial(phase + ((j + (rng.NextSingle() * 0.55f)) * MathF.Tau / count));
                var side = Vector3f.Cross(Up, dir);
                float spread = pine ? 0.237f * (1 - (0.84f * f)) : 0.378f * (1 - (0.64f * f * f));
                float reach = height * spread * (0.69f + (rng.NextSingle() * 0.38f));
                float rise = pine ? (0.056f * f) - 0.027f + ((rng.NextSingle() - 0.5f) * 0.05f)
                    : 0.09f + (rng.NextSingle() * 0.145f) - (f * 0.04f);
                var end = start + (dir * reach) + (Up * (height * rise));
                var fork = Vector3f.Lerp(start, end, 0.39f) - (Up * (0.044f * reach))
                    + (side * (reach * (rng.NextSingle() - 0.5f) * 0.24f));
                float thickness = radius * (pine ? 0.19f : 0.35f) * (1 - (f * 0.7f));
                float tone = 0.79f + (rng.NextSingle() * 0.15f) + (0.06f * f);
                float roll = (rng.NextSingle() - 0.5f) * 0.85f;
                var across = (side * MathF.Cos(roll)) + (Up * MathF.Sin(roll));
                if (pine)
                {
                    if (!far)
                    {
                        Sweep([new(start, thickness), new(fork, thickness * 0.52f),
                            new(Vector3f.Lerp(fork, end, 0.5f), thickness * 0.15f)], 5, trunk);
                    }
                    // Drooping lateral sprays fan out below older limbs. Younger
                    // boughs near the crown turn up towards the leader.
                    float width = (0.30f * reach) + 0.15f;
                    float lift = width * ((0.52f * f) + (foliage.NextSingle() * 0.42f) - 0.48f);
                    float spreadSide = (foliage.NextSingle() > 0.5f ? 1 : -1) * width;
                    Spray(start, end, across, dir, width, tone, true);
                    Spray(fork, end + (Up * lift) + (side * (spreadSide * 0.63f)),
                        (Up * 0.8f) + (across * 0.6f), dir, width * 0.82f, tone, true);
                    if (!far)
                    {
                        Spray(fork, end - (side * (spreadSide * 0.65f)) + (Up * (lift + (width * 0.42f))),
                            (across * 0.79f) - (Up * 0.61f), dir, width * 0.74f, tone, true);
                    }
                }
                else
                {
                    for (int split = -1; split <= 1; ++split)
                    {
                        var tip = end + (side * (split * 1.05f)) + (Up * (rng.NextSingle() * 1.45f))
                            + (dir * (rng.NextSingle() - 0.5f));
                        var shoulder = Vector3f.Lerp(fork, tip, 0.58f);
                        GrowFork(start, fork, shoulder, thickness, split == 0, trunk);
                        // Form a clump around each shoulder. Two outer shoots hold
                        // the silhouette and a shorter inner one fills the fork.
                        float scale = Math.Clamp(height / 9f, 0.65f, 1.36f);
                        float clump = scale * (0.68f + (foliage.NextSingle() * 0.46f));
                        for (int shoot = 0; shoot < 3; ++shoot)
                        {
                            var direction = Radial(phase + (shoot * 2.4f) + rng.NextSingle());
                            float width = clump * (0.54f + (rng.NextSingle() * 0.28f));
                            float extension = shoot == 2 ? 0.18f : 0.62f + (0.28f * foliage.NextSingle());
                            var shootVector = ((tip - shoulder) * extension) + (direction * (clump * 0.76f))
                                + (Up * (scale * (rng.NextSingle() - 0.43f)));
                            var axis = shootVector.NormalizedOr(dir);
                            // Keep a roughly leaf-sized aspect ratio even when a
                            // long lateral and the shoot point the same way.
                            float length = Math.Clamp(shootVector.Length, width * 1.08f, width * 2.12f);
                            var apex = shoulder + (axis * length);
                            var lateral = Vector3f.Cross(axis, Up).NormalizedOr(side, 0.01f);
                            float tilt = (rng.NextSingle() - 0.5f) * 2.6f;
                            var span = (lateral * MathF.Cos(tilt)) + (Vector3f.Cross(axis, lateral) * MathF.Sin(tilt));
                            float tint = tone * (0.87f + (0.13f * foliage.NextSingle()));
                            if (!far || shoot < 2)
                            {
                                Spray(shoulder, apex, span, (dir + direction).NormalizedOr(dir), width, tint, false);
                            }
                        }
                    }
                }
            }
        }

        if (pine)
        {
            Spray(Stem(0.905f), Stem(1.015f), Vector3f.UnitX, Up, 0.57f, 1, true);
            Spray(Stem(0.905f), Stem(1.015f), Vector3f.UnitY, Up, 0.57f, 1, true);
        }
    }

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

    // A soft normal field across a twig keeps adjacent leaflets lit as part of one crown.
    private void Spray(Vector3f basePoint, Vector3f tip, Vector3f span, Vector3f outward, float width, float tone, bool pine)
    {
        // Curve the shoot around its midrib. Both LODs keep the attachment,
        // tip and tilt. Only the near model needs the extra row at the bow.
        int steps = far ? 1 : 2;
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
                _vertices.Add(new Vertex3D(centre + offset, normal, 0.5f + (0.5f * k), 1 - t, colour: colour));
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
