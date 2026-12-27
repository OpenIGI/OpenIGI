using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.World;

namespace OpenIGI.Presentation.Igi1.World;

/// <summary>Oriented garage interior in metres. The exterior includes roof overhangs.</summary>
internal readonly record struct GrassFloor(Vector3d Origin, Matrix3f ToLocal, Vector3d Min, Vector3d Max)
{
    internal static GrassFloor[] Garages(WorldScene scene)
    {
        List<GrassFloor> floors = [];
        foreach (var placement in scene.Placements)
        {
            if (placement.IsSuppressed || !placement.Instance.Name.Equals("410_02_1", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var (min, max, valid) = MefModelBounds.Of(placement.Model);
            if (valid)
            {
                floors.Add(new(placement.Position, placement.Orientation, min / WorldScene.UnitsPerMetre, max / WorldScene.UnitsPerMetre));
            }
        }

        return floors.ToArray();
    }

    internal bool Covers(Vector3d world)
    {
        var local = ToLocal.Transform(world - Origin);
        // Include roots below the slab within blade reach and the tuft's lateral spread.
        const double spread = 0.08;
        return local.Z >= Min.Z - 1 && local.Z <= Min.Z + 0.5
            && local.X >= Min.X - spread && local.X <= Max.X + spread
            && local.Y >= Min.Y - spread && local.Y <= Max.Y + spread;
    }
}

/// <summary>Scatter in a world-anchored jittered grid. Sample the actual triangles, including terrain edits and smoothing.</summary>
internal sealed class GrassPatch
{
    // Spread smaller clumps over each 8 m leaf. Even 48² fully occupied
    // cells use only 55,296 vertices, within one 16-bit mesh.
    private const int CellsPerMetre = 6;
    private const int RootsPerTuft = 4;
    internal const int VerticesPerRoot = 6;
    internal const int NearIndicesPerRoot = 12;
    internal const int FarIndicesPerRoot = 6;
    private readonly List<ushort> _roots = [];
    private readonly List<Vertex3D> _vertices = [];
    private readonly List<ushort> _indices = [];

    internal ReadOnlySpan<Vertex3D> Vertices => System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_vertices);
    internal ReadOnlySpan<ushort> Indices => System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_indices);

    internal GrassProfile Profile { get; set; } = GrassProfile.Default;

    internal static float Density(string? label) => GrassProfile.Default.Weight(label);

    // TerrainChunkMesh encodes near material influence in alpha on original vertices, red on refined ones.
    internal static float Weight(Bgra32 colour) =>
        colour.G == 255 && colour.B == 255 ? (colour.A >= 170 ? 1f : 0f) : colour.R / 255f;

    internal void Build(TerrainChunkGeometry ground, Vector3d origin, ReadOnlySpan<float> density, ReadOnlySpan<GrassFloor> floors = default)
    {
        _vertices.Clear();
        _indices.Clear();
        if (ground.Layers.Length == 0)
        {
            return;
        }

        // Every layer covers the same triangles. Only the close scale contributes at grass distances.
        int stride = ground.VerticesPerPass;
        Span<float> weights = stride <= 1024 ? stackalloc float[stride] : new float[stride];
        weights.Clear();
        bool eligible = false;
        for (int i = 0; i < ground.Layers.Length; ++i)
        {
            var layer = ground.Layers[i];
            if (!layer.IsDetail || (uint)layer.TileIndex >= density.Length || density[layer.TileIndex] <= 0)
            {
                continue;
            }

            eligible = true;
            for (int j = 0; j < stride; ++j)
            {
                weights[j] += density[layer.TileIndex] * Weight(ground.Vertices[(stride * i) + j].Colour);
            }
        }

        if (!eligible)
        {
            return;
        }

        int cellX = (int)Math.Round(origin.X * CellsPerMetre);
        int cellY = (int)Math.Round(origin.Y * CellsPerMetre);
        var triangles = ground.Indices.AsSpan(0, ground.Layers[0].IndexCount);
        for (int t = 0; t < triangles.Length; t += 3)
        {
            int ia = triangles[t], ib = triangles[t + 1], ic = triangles[t + 2];
            if (weights[ia] + weights[ib] + weights[ic] <= 0)
            {
                continue;
            }

            Scatter(ground.Vertices[ia].Position, ground.Vertices[ib].Position, ground.Vertices[ic].Position,
                weights[ia], weights[ib], weights[ic], cellX, cellY, origin, floors);
        }

        // A shorter index prefix thins the whole patch gradually, without replacing the mesh on movement.
        int count = _vertices.Count / VerticesPerRoot;
        uint state = Seed(cellX, cellY);
        _roots.Clear();
        for (int i = 0; i < count; ++i)
        {
            int dest = (int)(Next(ref state) * (i + 1));
            _roots.Add((ushort)(i * VerticesPerRoot));
            (_roots[i], _roots[dest]) = (_roots[dest], _roots[i]);
        }

        // Both index ranges reference the same roots and tips in the same order. Beyond the
        // close view omit the bend, halving triangle count without uploading a second mesh.
        _indices.EnsureCapacity(count * (NearIndicesPerRoot + FarIndicesPerRoot));
        EmitIndices([0, 1, 2, 2, 1, 3, 2, 3, 4, 0, 1, 5]);
        EmitIndices([0, 1, 4, 0, 1, 5]);
    }

    private void EmitIndices(ReadOnlySpan<byte> pattern)
    {
        foreach (int root in _roots)
        {
            foreach (byte index in pattern)
            {
                _indices.Add((ushort)(root + index));
            }
        }
    }

    private void Scatter(Vector3f a, Vector3f b, Vector3f c, float wa, float wb, float wc, int cellX, int cellY,
        Vector3d origin, ReadOnlySpan<GrassFloor> floors)
    {
        var ab = b - a;
        var ac = c - a;
        var area = Vector3f.Cross(ab, ac);
        if (MathF.Abs(area.Z) < 1e-6f || (area.Z * area.Z) < 0.55f * area.LengthSquared)
        {
            return;
        }

        int left = (int)MathF.Floor(CellsPerMetre * Math.Min(a.X, Math.Min(b.X, c.X)));
        int right = (int)MathF.Ceiling(CellsPerMetre * Math.Max(a.X, Math.Max(b.X, c.X)));
        int bottom = (int)MathF.Floor(CellsPerMetre * Math.Min(a.Y, Math.Min(b.Y, c.Y)));
        int top = (int)MathF.Ceiling(CellsPerMetre * Math.Max(a.Y, Math.Max(b.Y, c.Y)));
        if (right - left > 64 || top - bottom > 64)
        {
            return;
        }

        for (int y = bottom; y < top; ++y)
        {
            for (int x = left; x < right; ++x)
            {
                uint state = Seed(cellX + x, cellY + y);
                float dx = ((x + Next(ref state)) / CellsPerMetre) - a.X;
                float dy = ((y + Next(ref state)) / CellsPerMetre) - a.Y;
                float u = ((dx * ac.Y) - (dy * ac.X)) / area.Z;
                float v = ((dy * ab.X) - (dx * ab.Y)) / area.Z;
                if (u < 0 || v < 0 || u + v >= 1)
                {
                    continue;
                }

                float weight = wa + (u * (wb - wa)) + (v * (wc - wa));
                // Keep the large-scale height variation, but avoid deep holes where
                // a material transition coincides with a sparse part of the field.
                float patch = 1.18f + (0.16f * MathF.Sin((cellX + x) * 0.15f + MathF.Cos((cellY + y) * 0.23f)))
                    + (0.14f * MathF.Cos((cellX + cellY + x + y) * 0.13f));
                if (Next(ref state) < weight * patch && _vertices.Count <= ushort.MaxValue - (RootsPerTuft * VerticesPerRoot))
                {
                    var point = a + (ab * u) + (ac * v);
                    if (!floors.IsEmpty && Covered(origin + new Vector3d(point.X, point.Y, point.Z), floors))
                    {
                        continue;
                    }

                    float worldX = (cellX / (float)CellsPerMetre) + point.X;
                    float worldY = (cellY / (float)CellsPerMetre) + point.Y;
                    float growth = Growth(worldX, worldY, weight);
                    float phase = ((worldX * 1.15f) + (worldY * 0.73f)) % MathF.Tau;
                    Tuft(point, area / area.Z, growth, phase, ref state);
                }
            }
        }
    }

    private static bool Covered(Vector3d point, ReadOnlySpan<GrassFloor> floors)
    {
        foreach (ref readonly var floor in floors)
        {
            if (floor.Covers(point))
            {
                return true;
            }
        }

        return false;
    }

    // Broad stands with smaller breaks. A separate noise field leaves the original scatter
    // sequence intact, and neighbours across a chunk boundary share the same field.
    internal static float Growth(float x, float y, float weight)
    {
        float field = (0.7f * Noise(x * 0.29f, y * 0.29f)) + (0.3f * Noise(x * 0.93f, y * 0.93f));
        return Smooth((field - 0.24f) * 1.92f) * Smooth((weight - 0.24f) / 0.76f);
    }

    private static float Smooth(float value)
    {
        float t = Math.Clamp(value, 0, 1);
        return t * t * (3 - (2 * t));
    }

    private static float Noise(float x, float y)
    {
        int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y);
        float u = Smooth(x - i), v = Smooth(y - j);
        float a = Corner(i, j), b = Corner(i + 1, j), c = Corner(i, j + 1), d = Corner(i + 1, j + 1);
        return ((a + ((b - a) * u)) * (1 - v)) + ((c + ((d - c) * u)) * v);

        static float Corner(int i, int j)
        {
            uint hash = Seed(i, j);
            return Next(ref hash);
        }
    }

    private void Tuft(Vector3f point, Vector3f slope, float growth, float phase, ref uint state)
    {
        float height = (Profile.Short + ((Profile.Tall - Profile.Short) * growth)) * (0.71f + (Next(ref state) * 0.48f));
        float angle = Next(ref state) * MathF.Tau;
        float straw = (Next(ref state) * 0.72f) + ((1 - growth) * 0.28f);
        for (int i = 0; i < RootsPerTuft; ++i)
        {
            angle += 2.4f;
            var dir = new Vector3f(MathF.Cos(angle), MathF.Sin(angle), 0);
            var tangent = new Vector3f(-dir.Y, dir.X, 0);
            float width = 0.005f + (0.007f * Next(ref state));
            var side = tangent * width;
            var offset = dir * (0.074f * Next(ref state));
            var root = point + offset - (Vector3f.UnitZ * (0.022f + Vector3f.Dot(offset, slope)));
            // The core stays upright while older outer blades arc out and dry at the tips.
            float outer = i / (RootsPerTuft - 1f);
            float length = height * (0.65f + (Next(ref state) * 0.58f)) * (1 - (0.28f * outer * outer));
            float bend = 0.12f + (0.24f * outer) + ((0.75f - (0.28f * growth)) * Next(ref state));
            var lean = (dir * bend) + (Vector3f.UnitX * 0.12f);
            var middle = root + (((Vector3f.UnitZ * 0.54f) + (lean * 0.24f)) * length);
            var tip = root + (((Vector3f.UnitZ * (1.04f - (bend * bend * 0.38f))) + (lean * 0.83f)) * length);
            float twist = (Next(ref state) - 0.5f) * 1.65f;
            var span = (tangent + (dir * twist)).Normalized();
            var half = span * (width * 0.71f);
            var normal = (slope + (dir * (0.22f + (0.3f * bend)))).Normalized();
            var fold = span * 0.34f;
            float shade = 0.94f + (twist * 0.1f) - (0.08f * outer);
            float dry = Math.Min(1, (0.82f * straw) + (0.34f * outer * outer));
            var baseColour = new Bgra32(22, 43, 35, 255);
            var midColour = new Bgra32((byte)(45 * shade), (byte)((110 - (dry * 9)) * shade),
                (byte)((71 + (dry * 42)) * shade), 255);
            var colour = new Bgra32((byte)(78 * shade), (byte)((160 - (dry * 14)) * shade),
                (byte)((112 + (dry * 62)) * shade), 255);
            // Shared hinge and wind phase for both LODs. Opposing edge normals
            // suggest a folded midrib without extra vertices or a second draw.
            void Add(Vector3f vertex, Vector3f facing, Bgra32 tint) =>
                _vertices.Add(new Vertex3D(vertex, facing, root.X, root.Y, root.Z, phase, tint));
            Add(root - side, normal, baseColour);
            Add(root + side, normal, baseColour);
            Add(middle - half, (normal - fold).Normalized(), midColour);
            Add(middle + half, (normal + fold).Normalized(), midColour);
            Add(tip, normal, colour);
            var second = root + (((Vector3f.UnitZ * (0.54f + (0.38f * bend))) + (dir * 0.22f)
                + (tangent * ((i & 1) == 0 ? 0.46f : -0.46f))) * length);
            Add(second, normal, colour);
        }
    }

    private static uint Seed(int x, int y) => unchecked(((uint)x * 0x9e3779b1u) ^ ((uint)y * 0x85ebca77u) ^ 0x6a09e667u);

    private static float Next(ref uint state)
    {
        state = unchecked((state * 747796405u) + 2891336453u);
        uint bits = unchecked(((state >> ((int)(state >> 28) + 4)) ^ state) * 277803737u);
        return ((bits ^ (bits >> 22)) >> 8) * (1f / 16777216);
    }
}
