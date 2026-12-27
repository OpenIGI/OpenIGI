using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Textures;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Igi1;

// One camera-relative stream for all transparent draws. Floor samples stay in
// double precision until the camera is subtracted, just like the retail bullet marks.
internal sealed class BloodMarkBatch(IGraphicsDevice device) : IDisposable
{
    private readonly Vertex3D[] _vertices = new Vertex3D[32766];
    private MeshHandle _mesh = MeshHandle.None;
    private readonly List<Vertex3D> _tears = [];
    private TextureHandle _tear = TextureHandle.None;
    private TextureHandle _wound = TextureHandle.None;
    private TextureHandle _drop = TextureHandle.None;
    private readonly List<(BloodFilm Film, int Revision, TextureHandle Texture)> _textures = [];
    private readonly List<(TextureHandle Texture, int Start, int Count)> _ranges = [];
    private readonly Bgra32[] _pixels = new Bgra32[BloodFilm.TextureSize * BloodFilm.TextureSize];
    private int _used;

    internal void Body(BodyWounds wounds, Vertex3D[] vertices, SoldierMember member, Vector3d eye, long tick)
    {
        Matrix3f turn = member.DrawnOrientation.Transposed();
        Vector3f relative = (member.DrawnWhere - eye).ToVector3f();
        // Preserve the newest impacts if the shared frame buffer fills.
        for (int i = wounds.Marks.Count - 1; i >= 0; i--)
        {
            BodyWounds.Patch patch = wounds.Marks[i];
            if (_used + patch.Corners.Length > _vertices.Length / 2)
            {
                return;
            }

            float age = Math.Clamp((tick - patch.Born) / 135f, 0, 1);
            float scale = 1f / (0.39f + (0.61f * MathF.Sqrt(age)));
            foreach (BodyWounds.Corner c in patch.Corners)
            {
                Vector3f local = wounds.Position(vertices, c.Index, member.PoseBlend);
                Vector3f at = relative + turn.Transform(local);
                Vector3f towards = -at.Normalized();
                at += towards * 0.0016f;
                _tears.Add(new(at, towards, c.TearU, c.TearV));
                _vertices[_used++] = new(at, towards,
                    0.5f + ((c.U - 0.5f) * scale), 0.5f + ((c.V - 0.5f) * scale));
            }
        }
    }

    internal void Draw(List<BloodPool> pools, BloodDrops drops, in Camera3D eye, in Matrix4f projection, long tick)
    {
        int body = _used;
        _tears.CopyTo(_vertices, _used);
        _used += _tears.Count;
        _tears.Clear();
        int dropStart = _used;
        foreach (var spot in drops.Landed)
        {
            if ((spot.Position - eye.Position).LengthSquared < 30 * 30)
            {
                Quad((spot.Position - eye.Position).ToVector3f(), spot.Across.ToVector3f(), spot.Along.ToVector3f(), spot.Normal.ToVector3f());
            }
        }

        foreach (var drop in drops.Flying)
        {
            float radius = (float)drop.Radius * 1.65f;
            Vector3f trail = drop.Velocity.ToVector3f() * 0.0015f;
            Vector3f axis = Vector3f.Cross(eye.Orientation.Row3, trail);
            Vector3f across = axis.LengthSquared > 1e-10f ? axis.Normalized() : eye.Orientation.Row1;
            Vector3f along = Vector3f.Cross(across, eye.Orientation.Row3);
            Quad((drop.Position - eye.Position).ToVector3f(), across * radius, along * (radius + axis.Length), -eye.Orientation.Row3);
        }

        foreach (BloodPool pool in pools)
        {
            foreach (BloodPool.Stream stream in pool.Streams)
            {
                long age = tick - stream.Start;
                if (age < 0 || age > 100 || (stream.Source - eye.Position).LengthSquared > 15 * 15)
                {
                    continue;
                }

                // Show samples of the continuous inflow, with the same decay as the solver.
                for (int release = 0; release <= age; release += 3 + (release / 12))
                {
                    double time = (age - release) / 30.0;
                    double fall = 0.5 * 9.81 * time * time;
                    if (fall >= stream.Height)
                    {
                        continue;
                    }

                    float flow = stream.Amount * 0.044f * MathF.Pow(0.956f, release);
                    float radius = Math.Min(0.004f, 0.0026f * MathF.Cbrt(flow));
                    Vector3f at = (stream.Source - eye.Position - (Vector3d.UnitZ * fall)).ToVector3f();
                    Quad(at, eye.Orientation.Row1 * radius, Vector3f.UnitZ * (radius + (float)(0.04 * time)), -eye.Orientation.Row3);
                }
            }
        }

        int dropCount = _used - dropStart;
        _ranges.Clear();
        int slot = 0;
        foreach (BloodPool pool in pools)
        {
            if (_used + pool.Corners.Count > _vertices.Length || (pool.Origin - eye.Position).LengthSquared > 60 * 60)
            {
                continue;
            }

            TextureHandle texture = Upload(slot++, pool.Film);
            if (!texture.IsValid)
            {
                continue;
            }

            _ranges.Add((texture, _used, pool.Corners.Count));
            float dry = Math.Clamp((tick - pool.Born) / 2700f, 0, 1);
            Bgra32 tint = Bgra32.FromRgba((byte)(255 - (dry * 93)), (byte)(255 - (dry * 35)), (byte)(255 - (dry * 83)), 255);
            foreach (BloodPool.Sample p in pool.Corners)
            {
                Vector3f at = (p.Point - eye.Position).ToVector3f() + (Vector3f.UnitZ * 0.003f);
                _vertices[_used++] = new(at, Vector3f.UnitZ, p.U, p.V, colour: tint);
            }
        }

        if (_used == 0)
        {
            return;
        }

        int count = _used;
        _used = 0;
        if (!_mesh.IsValid)
        {
            ushort[] indices = new ushort[_vertices.Length];
            for (ushort i = 0; i < indices.Length; i++)
            {
                indices[i] = i;
            }

            _mesh = device.CreateAnimatedMesh(_vertices, indices);
            if (!_mesh.IsValid)
            {
                return;
            }
        }

        device.UpdateAnimatedMesh(_mesh, _vertices.AsSpan(0, count));
        device.ClearPoseInterpolation();
        // The last visible window may have left the glass shader selected.
        device.SetMaterialOverride(SurfaceMaterial.Default);
        device.SetProjection(projection);
        device.SetCullMode(CullMode.None);
        device.SetDepthState(DepthState.TestOnly);
        Matrix4f view = eye.CreateModelView(eye.Position, Matrix3f.Identity);
        try
        {
            foreach (var range in _ranges)
            {
                device.DrawMesh(_mesh, range.Start, range.Count, view, range.Texture, TextureHandle.None, BlendMode.AlphaBlend);
            }

            Submit(ref _drop, dropStart, dropCount, BloodStains.Layer.Drop);
            Submit(ref _wound, 0, body, BloodStains.Layer.Soak);
            Submit(ref _tear, body, body, BloodStains.Layer.Tear);
        }
        finally
        {
            device.SetDepthState(DepthState.TestAndWrite);
        }

        void Submit(ref TextureHandle texture, int start, int length, BloodStains.Layer layer)
        {
            if (length == 0)
            {
                return;
            }

            if (!texture.IsValid)
            {
                const int size = BloodStains.Size;
                Bgra32[] pixels = BloodStains.Make(layer);
                if (layer == BloodStains.Layer.Drop)
                {
                    texture = device.CreateTexture(new TextureDescription(size, size), pixels);
                }
                else
                {
                    // Stop at 16x16 so the clamped border stays clear on the surrounding triangles.
                    var chain = MipChainBuilder.Build(pixels, size, size);
                    texture = device.CreateTexture(new TextureDescription(size, size, 5, TextureFilter.Linear,
                        TextureAddressMode.Clamp), chain.Pixels.AsSpan(0, chain.Offsets[5]));
                }
            }

            if (texture.IsValid)
            {
                device.DrawMesh(_mesh, start, length, view, texture, TextureHandle.None, BlendMode.AlphaBlend);
            }
        }
    }

    private TextureHandle Upload(int slot, BloodFilm film)
    {
        const int size = BloodFilm.TextureSize;
        if (slot == _textures.Count)
        {
            _textures.Add((film, -1, TextureHandle.None));
        }

        var (previous, revision, texture) = _textures[slot];
        if (previous != film || revision != film.Revision || !texture.IsValid)
        {
            film.Paint(_pixels);
            if (texture.IsValid)
            {
                device.UpdateTexture(texture, 0, _pixels);
            }
            else
            {
                texture = device.CreateTexture(new TextureDescription(size, size, 1, TextureFilter.Linear,
                    TextureAddressMode.Clamp), _pixels);
            }

            _textures[slot] = (film, film.Revision, texture);
        }

        return texture;
    }

    private void Quad(Vector3f at, Vector3f x, Vector3f y, Vector3f normal)
    {
        if (_used + 6 > _vertices.Length)
        {
            return;
        }

        _vertices[_used++] = new(at - x - y, normal, 0, 0);
        _vertices[_used++] = new(at + x - y, normal, 1, 0);
        _vertices[_used++] = new(at + x + y, normal, 1, 1);
        _vertices[_used++] = new(at - x - y, normal, 0, 0);
        _vertices[_used++] = new(at + x + y, normal, 1, 1);
        _vertices[_used++] = new(at - x + y, normal, 0, 1);
    }

    public void Dispose()
    {
        if (_mesh.IsValid)
        {
            device.DestroyMesh(_mesh);
        }

        if (_tear.IsValid)
        {
            device.DestroyTexture(_tear);
        }

        if (_wound.IsValid)
        {
            device.DestroyTexture(_wound);
        }

        if (_drop.IsValid)
        {
            device.DestroyTexture(_drop);
        }

        foreach (var entry in _textures)
        {
            if (entry.Texture.IsValid)
            {
                device.DestroyTexture(entry.Texture);
            }
        }

        _textures.Clear();
    }
}
