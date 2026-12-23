using OpenIGI.Core.Graphics;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Numerics;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Igi1.World;

public sealed partial class TerrainRenderer
{
    private MeshHandle _inspectionMesh;
    private bool _exportedLandscape;

    // Same morph and crossfade as the label sampler. A Cycles patch can use the strongest
    // submitted tile for each triangle without requiring the game's terrain shader.
    private void LogGround(int chunk, int tile, ReadOnlySpan<Vertex3D> vertices, ReadOnlySpan<ushort> indices,
        in Matrix4f view, bool detail, Vector3f origin, float scale, float offset, float slope)
    {
        float[] data = new float[indices.Length * 6];
        int n = 0;
        foreach (ushort i in indices)
        {
            ref readonly Vertex3D v = ref vertices[i];
            var target = origin + v.Position + v.Normal;
            float reach = Math.Max(Math.Abs(target.X), Math.Max(Math.Abs(target.Y), Math.Abs(target.Z)));
            float fade = Math.Clamp(((reach * scale) - offset) * slope, 0f, 1f);
            var c = v.Colour;
            float weight = c.R == 255 && c.G == 255 && c.B == 255
                ? c.A switch { 255 => 1f, 170 => 1f - fade, 85 => fade, _ => 0f }
                : (c.R + ((c.G - c.B) * fade)) / 255f;
            var p = view.TransformPoint(v.Position + (v.Normal * fade));
            data[n++] = p.X;
            data[n++] = p.Y;
            data[n++] = p.Z;
            data[n++] = v.DiffuseU + (v.LightmapU * fade);
            data[n++] = v.DiffuseV + (v.LightmapV * fade);
            data[n++] = weight * (detail ? 1f - fade : fade);
        }

        string payload = Convert.ToBase64String(System.Runtime.InteropServices.MemoryMarshal.AsBytes(data.AsSpan()));
        _logger.Information(LogCategory, $"HDGround {chunk} {tile} {payload}");
    }

    // Same tile handles, clamp sampling and morph path as DrawDirect. The patches
    // deliberately isolate one layer each. They do not measure landscape blending.
    private void DrawInspection(in Camera3D camera, MaterialLabelGrid? labels, bool live)
    {
        Bgra32 up = Bgra32.FromRgba(127, 127, 127, 127);
        ReadOnlySpan<Vertex3D> vertices =
        [
            new(new(-.985f, .985f, 0), Vector3f.Zero, 0, 0, surfaceNormal: up),
            new(new(-.985f, -.985f, 0), Vector3f.Zero, 0, 1, surfaceNormal: up),
            new(new(.985f, -.985f, 0), Vector3f.Zero, 1, 1, surfaceNormal: up),
            new(new(.985f, .985f, 0), Vector3f.Zero, 1, 0, surfaceNormal: up),
        ];
        ReadOnlySpan<ushort> indices = [0, 1, 2, 0, 2, 3];
        if (!_inspectionMesh.IsValid)
        {
            _inspectionMesh = _device.CreateMesh(vertices, indices);
        }

        _device.SetCullMode(CullMode.None);
        _device.SetDepthState(DepthState.TestAndWrite);
        _device.SetAlphaReference(0);
        _device.SetDetailFade(1, 32, 1, true);
        for (int i = 0; i < _tiles.Count; i++)
        {
            var delta = new Vector3d(2 * (i % 6) - 5, 2 - 2 * (i / 6), -4.55);
            var view = camera.CreateModelView(camera.Position + delta);
            TextureHandle tile;
            if (live)
            {
                tile = BindTile(i);
            }
            else
            {
                _device.SetMaterialOverride(SurfaceMaterial.Default);
                tile = _tiles.Fallback(i);
            }

            _device.DrawMesh(_inspectionMesh, 0, indices.Length, view, tile,
                live ? _tiles.Landscape(i) : TextureHandle.None, BlendMode.Opaque);
            labels?.AddTerrain(vertices, indices, view, i, -1, true, delta.ToVector3f(), 1, 32, 1,
                live && _tiles.IsAuthored(i) ? _tiles.LabelFor(i) ?? "PBR" : "fallback");
        }

        _device.ClearDetailFade();
        _device.SetMaterialOverride(SurfaceMaterial.Default);
        _device.SetAlphaReference(IGraphicsDevice.DefaultAlphaReference);
    }
}
