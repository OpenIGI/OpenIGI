using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Rendering;

/// <summary>Samples submitted world triangles at sparse screen positions without reading the GPU back.</summary>
/// <remarks>Geometry only. Alpha holes in cutouts count as part of the cutout texture.</remarks>
public sealed class MaterialLabelGrid
{
    internal const int HalfWidth = 12;
    internal const int HalfHeight = 7;
    private const int Columns = (2 * HalfWidth) + 1;
    private readonly Hit[] _hits = new Hit[Columns * ((2 * HalfHeight) + 1)];
    private float _x;
    private float _y;
    private bool _single;
    internal MaterialLibrary Library { get; set; } = MaterialLibrary.Empty;

    internal readonly record struct Upload(int Width, int Height, bool Replaced, bool PackedDetail);
    internal readonly record struct Hit(float Depth, float Weight, string? Texture, SurfaceMaterial Material, int Tile,
        int Layer, Upload Image = default, string? TileName = null);

    internal Hit At(int x, int y) => _hits[((y + HalfHeight) * Columns) + x + HalfWidth];

    /// <summary>Start a new frame, optionally sampling only the crosshair.</summary>
    public void Clear(in Matrix4f projection, bool single)
    {
        Array.Clear(_hits);
        _x = projection.M11 * (HalfWidth + 1);
        _y = -projection.M22 * (HalfHeight + 1);
        _single = single;
    }

    internal void Add(ReadOnlySpan<Vertex3D> vertices, ReadOnlySpan<ushort> indices,
        in Matrix4f view, string? texture, in SurfaceMaterial material, Upload image = default)
    {
        var hit = new Hit(0, 1, texture, material, -1, -1, image);
        for (int i = 0; i < indices.Length; i += 3)
        {
            Sample(Project(view.TransformPoint(vertices[indices[i]].Position)),
                Project(view.TransformPoint(vertices[indices[i + 1]].Position)),
                Project(view.TransformPoint(vertices[indices[i + 2]].Position)), hit, new Vector3f(1, 1, 1));
        }
    }

    /// <summary>Include one terrain pass. Match the G-buffer's vertex morph and select the dominant layer at each sample.</summary>
    public void AddTerrain(ReadOnlySpan<Vertex3D> vertices, ReadOnlySpan<ushort> indices, Matrix4f view,
        int tile, int layer, bool detail, Vector3f origin, float scale, float offset, float slope, string? tileName = null)
    {
        Vector3f Vertex(in Vertex3D v, out float weight)
        {
            var target = origin + v.Position + v.Normal;
            float reach = Math.Max(Math.Abs(target.X), Math.Max(Math.Abs(target.Y), Math.Abs(target.Z)));
            float fade = Math.Clamp(((reach * scale) - offset) * slope, 0f, 1f);
            var c = v.Colour;
            float pass = c.R == 255 && c.G == 255 && c.B == 255
                ? c.A switch { 255 => 1f, 170 => 1f - fade, 85 => fade, _ => 0f }
                : (c.R + ((c.G - c.B) * fade)) / 255f;
            weight = pass * (detail ? 1f - fade : fade);
            return Project(view.TransformPoint(v.Position + (v.Normal * fade)));
        }

        var hit = new Hit(0, 0, "terrain.tex", default, tile, layer, TileName: tileName);
        for (int i = 0; i < indices.Length; i += 3)
        {
            var a = Vertex(vertices[indices[i]], out float wa);
            var b = Vertex(vertices[indices[i + 1]], out float wb);
            var c = Vertex(vertices[indices[i + 2]], out float wc);
            if (wa + wb + wc > 0f)
            {
                Sample(a, b, c, hit, new Vector3f(wa, wb, wc));
            }
        }
    }

    private Vector3f Project(Vector3f p) => new(p.X * _x, p.Y * _y, p.Z);

    private void Sample(Vector3f a, Vector3f b, Vector3f c, in Hit surface, Vector3f weights)
    {
        if (Math.Max(a.Z, Math.Max(b.Z, c.Z)) < 0.05f || Math.Min(a.Z, Math.Min(b.Z, c.Z)) > 120f)
        {
            return;
        }

        int right = _single ? 0 : HalfWidth;
        int bottom = _single ? 0 : HalfHeight;
        int left = -right;
        int top = -bottom;
        if (a.Z > 0f && b.Z > 0f && c.Z > 0f)
        {
            float ax = a.X / a.Z, bx = b.X / b.Z, cx = c.X / c.Z;
            float ay = a.Y / a.Z, by = b.Y / b.Z, cy = c.Y / c.Z;
            left = Math.Max(left, (int)MathF.Ceiling(Math.Min(ax, Math.Min(bx, cx))));
            right = Math.Min(right, (int)MathF.Floor(Math.Max(ax, Math.Max(bx, cx))));
            top = Math.Max(top, (int)MathF.Ceiling(Math.Min(ay, Math.Min(by, cy))));
            bottom = Math.Min(bottom, (int)MathF.Floor(Math.Max(ay, Math.Max(by, cy))));
            if (right < left || bottom < top)
            {
                return;
            }
        }

        // Homogeneous edge tests work across the near plane. The three signed areas
        // also give perspective-correct weights for blended terrain at this point.
        var u = Vector3f.Cross(b, c);
        var v = Vector3f.Cross(c, a);
        var w = Vector3f.Cross(a, b);
        float det = Vector3f.Dot(u, a);
        for (int y = top; y <= bottom; y++)
        {
            for (int x = left; x <= right; x++)
            {
                var ray = new Vector3f(x, y, 1);
                var areas = new Vector3f(Vector3f.Dot(u, ray), Vector3f.Dot(v, ray), Vector3f.Dot(w, ray));
                if (areas.X * det < 0 || areas.Y * det < 0 || areas.Z * det < 0)
                {
                    continue;
                }

                float sum = areas.X + areas.Y + areas.Z;
                float z = det / sum;
                if (!(z is >= 0.05f and <= 120f))
                {
                    continue;
                }

                ref Hit best = ref _hits[((y + HalfHeight) * Columns) + x + HalfWidth];
                float weight = Vector3f.Dot(areas, weights) / sum;
                if (weight > 0 && (best.Depth == 0 || z < best.Depth - 0.001f ||
                    (Math.Abs(z - best.Depth) <= 0.001f && weight > best.Weight)))
                {
                    best = surface with { Depth = z, Weight = weight };
                }
            }
        }
    }
}
