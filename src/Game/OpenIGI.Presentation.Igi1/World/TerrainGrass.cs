using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Igi1.World;

/// <summary>One persistent mesh per nearby grass-bearing octree leaf. Keep a short residency margin for turns.</summary>
internal sealed class TerrainGrass(IGraphicsDevice device, IOpenIgiLogger logger) : IDisposable
{
    private const float Range = 30;
    private readonly GrassPatch _builder = new();
    private WorldScene? _scene;
    private GrassFloorMask? _floors;
    private readonly GrassTrail _trail = new();
    private GrassMotion? _motion;
    private readonly Dictionary<TerrainChunkEntry, Patch> _cache = [];
    private float[]? _density;
    private readonly List<TerrainChunkEntry> _expired = [];
    private readonly List<(TerrainChunkEntry Entry, Vector3d Origin, float Distance)> _visible = [];
    private bool _enabled;

    private sealed record Patch(MeshHandle Mesh, int Roots)
    {
        public long LastUsed { get; set; }
    }

    internal int DrawnBlades { get; private set; }

    internal void UpdateMotion(in TerrainFrame frame)
    {
        if (!ReferenceEquals(_scene, frame.Scene))
        {
            Clear();
            _scene = frame.Scene;
            _floors = null;
        }

        var (feet, tick, rate, blend) = frame.Vegetation;
        _motion = rate > 0 && MaterialCVars.Grass.Value && !GraphicsPresetRegistry.Default.IsVanillaLook
            ? _trail.Sample(feet, frame.Camera.Position, tick, rate, blend)
            : null;
    }

    internal bool Begin(long frame)
    {
        _enabled = MaterialCVars.Grass.Value && !GraphicsPresetRegistry.Default.IsVanillaLook;
        DrawnBlades = 0;
        _visible.Clear();
        _expired.Clear();
        foreach (var (entry, patch) in _cache)
        {
            if (entry.Evicted || frame - patch.LastUsed > 90)
            {
                _expired.Add(entry);
            }
        }

        foreach (var entry in _expired)
        {
            Release(_cache[entry]);
            _cache.Remove(entry);
        }

        return _enabled;
    }

    internal void Queue(TerrainChunkEntry entry, Vector3d origin, double distance)
    {
        if (_enabled && distance < Range && entry.Chunk.LodExponent == TerrainTraversal.MaximumExponent)
        {
            _visible.Add((entry, origin, (float)distance));
        }
    }

    internal void Draw(in Camera3D camera, long frame, TerrainTileTextures tiles)
    {
        if (_visible.Count == 0)
        {
            return;
        }

        if (_floors is null && _scene is not null)
        {
            _floors = GrassFloorMask.Build(_scene);
        }

        // A live PBR switch can turn meadow back into gravel under a cached patch.
        if (!ReferenceEquals(_density, tiles.GrassDensity))
        {
            ClearMeshes();
            _density = tiles.GrassDensity;
        }

        // The terrain already casts. Keep short, distance-thinned blades out of the static ray scene.
        bool pause = device.AcceptsShadowCasters;
        if (pause)
        {
            device.SetTracePaused(true);
        }

        try
        {
            device.SetCullMode(CullMode.None);
            device.SetDepthState(DepthState.TestAndWrite);
            device.SetMaterialOverride(new SurfaceMaterial(Roughness: 0.96f, Matte: true) { Grass = _motion });
            foreach (var (entry, origin, distance) in _visible)
            {
                if (!_cache.TryGetValue(entry, out var patch))
                {
                    _builder.Profile = tiles.Grass;
                    _builder.Build(entry.Geometry, origin, _density, _floors);
                    try
                    {
                        patch = _builder.Indices.IsEmpty ? new Patch(default, 0)
                            : new Patch(device.CreateMesh(_builder.Vertices, _builder.Indices), _builder.Vertices.Length / GrassPatch.VerticesPerRoot);
                    }
                    catch (GraphicsDeviceException ex)
                    {
                        logger.Warning("Terrain", $"Grass patch upload failed: {ex.Message}");
                        patch = new Patch(default, 0);
                    }

                    _cache.Add(entry, patch);
                }

                patch.LastUsed = frame;
                float fade = Math.Clamp((Range - distance) / (Range - 8), 0, 1);
                int roots = (int)(patch.Roots * (fade * (0.55f + (0.45f * fade))));
                if (roots > 0)
                {
                    bool far = distance > 10;
                    int offset = far ? patch.Roots * GrassPatch.NearIndicesPerRoot : 0;
                    int stride = far ? GrassPatch.FarIndicesPerRoot : GrassPatch.NearIndicesPerRoot;
                    device.DrawMesh(patch.Mesh, offset, roots * stride, camera.CreateModelView(origin),
                        TextureHandle.None, TextureHandle.None, BlendMode.Opaque);
                    DrawnBlades += roots * 2;
                }
            }
        }
        finally
        {
            if (pause)
            {
                device.SetTracePaused(false);
            }

            device.SetCullMode(CullMode.CounterClockwise);
            device.SetMaterialOverride(SurfaceMaterial.Default);
        }
    }

    private void Release(Patch patch)
    {
        if (patch.Mesh.IsValid)
        {
            device.DestroyMesh(patch.Mesh);
        }
    }

    private void ClearMeshes()
    {
        foreach (var patch in _cache.Values)
        {
            Release(patch);
        }

        _cache.Clear();
        _density = null;
    }

    internal void Clear()
    {
        ClearMeshes();
        _expired.Clear();
        _visible.Clear();
    }

    public void Dispose() => Clear();
}
