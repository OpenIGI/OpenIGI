using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Igi1;

public sealed partial class SoldierRenderer
{
    private static readonly SurfaceMaterial GlintMaterial = new(
        Roughness: 1f, Metallic: 0f, Emissive: 1f, CastsOcclusion: false, NoHistory: true);

    private readonly GlowQuadBatch _scopeGlints = new(32);
    private TextureHandle _glintTexture = TextureHandle.None;

    // Centre of the objective rim on the held Dragunov (105_01_1), in model metres.
    // Use the interpolated attachment that drew the rifle, just as for its muzzle.
    internal static Vector3d ScopeLens(Vector3d origin, Matrix3f rotation)
    {
        Vector3f offset = rotation.Transposed().Transform(new Vector3f(0f, 0.2436f, 0.0573f));
        return origin + new Vector3d(offset.X, offset.Y, offset.Z);
    }

    /// <inheritdoc/>
    public void DrawScopeGlints(in Camera3D camera, in Matrix4f projection)
    {
        int used = 0;
        Vector3d eyeUnits = camera.Position * WorldScene.UnitsPerMetre;
        foreach (SoldierGroup group in _groups)
        {
            foreach (SoldierMember member in group.Soldiers)
            {
                if (!member.DrewWeapon || !ScopedWeapons.IsScoped(member.Agent.WeaponType?.ScriptId))
                {
                    continue;
                }

                Vector3d lens = ScopeLens(member.DrawnWeaponOrigin, member.DrawnWeaponRotation);
                Vector3d offset = lens - camera.Position;
                float alignment = ScopeAlignment(member.DrawnWeaponRotation, offset);
                if (alignment <= 0f)
                {
                    continue;
                }

                float strength = alignment * _sim.ScopeGlintStrength(member.Agent.View, eyeUnits, lens * WorldScene.UnitsPerMetre);
                if (strength > 0f)
                {
                    // The barrel extends 75 cm beyond the lens. Pull only the flare clear of it
                    // along the same ray, keeping the projected centre and size exactly fixed.
                    double share = ModelGlowRenderer.Pull(offset, 0.76);
                    double radius = Math.Min(2.4, offset.Length * 0.06);
                    Bgra32 tint = new(218, 244, 255, (byte)(255 * strength));
                    used = _scopeGlints.Add(used, camera.Position + (offset * share), (float)(radius * share), tint, 0, camera);
                }
            }
        }

        if (used > 0)
        {
            if (!_glintTexture.IsValid)
            {
                _glintTexture = CreateGlintTexture(_device);
            }

            // Forward additive meshes use the lightmap gain before tone mapping.
            _device.SetLightmapScale(2.4f);
            try
            {
                _scopeGlints.Draw(_device, used, camera, projection, _glintTexture, GlintMaterial);
            }
            finally
            {
                _device.SetLightmapScale(1f);
            }
        }
    }

    // The objective faces along the rifle's local +Y. Fade as the sniper swings off target.
    internal static float ScopeAlignment(Matrix3f rotation, Vector3d cameraToLens)
    {
        Vector3d forward = new(rotation.M12, rotation.M22, rotation.M32);
        double cosine = -Vector3d.Dot(forward, cameraToLens.Normalized());
        return (float)Math.Clamp((cosine - 0.96) / 0.035, 0, 1);
    }

    private static TextureHandle CreateGlintTexture(IGraphicsDevice device)
    {
        const int size = 192;
        const float centre = (size - 1) * 0.5f;
        Bgra32[] pixels = new Bgra32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x - centre) / centre;
                float v = (y - centre) / centre;
                float r2 = (u * u) + (v * v);
                float core = MathF.Exp(-110f * r2);
                float halo = 0.12f * MathF.Exp(-7f * r2);
                float streak = 0.2f * MathF.Exp((-4f * u * u) - (1100f * v * v));
                byte alpha = (byte)(255f * Math.Min(1f, core + halo + streak));
                pixels[(y * size) + x] = new Bgra32(255, 255, 255, alpha);
            }
        }

        return device.CreateTexture(new TextureDescription(size, size, 1, TextureFilter.Linear, TextureAddressMode.Clamp), pixels);
    }
}
