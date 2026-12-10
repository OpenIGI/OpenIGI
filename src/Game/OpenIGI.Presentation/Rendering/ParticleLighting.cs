using OpenIGI.Core.Numerics;

namespace OpenIGI.Presentation.Rendering;

/// <summary>How a weather particle is lit: the sky's fill, a floor under it, and the lamps it falls past.</summary>
/// <remarks>
/// <para>
/// Shared by the storm and the blizzard. Nothing in the forward pass lights a particle, so a falling
/// drop or flake carries its light in its vertex colour, computed here on the CPU from the same lamps and
/// the same fill the deferred lighting shades the ground beside it with.
/// </para>
/// <para>
/// A particle is lit from every side, so a lamp reaches it as a sphere's average cosine rather than a
/// surface's n.l; one seen against the lamp — the lamp behind it — also gathers light through itself,
/// which is returned separately because water and ice do very different things with it.
/// </para>
/// </remarks>
internal static class ParticleLighting
{
    /// <summary>The average of max(n.l, 0) over a sphere: how much of a light a small round body takes.</summary>
    internal const float SphereAverageCosine = 0.25f;

    /// <summary>The fill a particle is lit by, raised to the veil where the scene gives it less.</summary>
    /// <param name="fill">The frame's fill light.</param>
    /// <param name="veil">The least light a particle is drawn with, in the scene's units.</param>
    /// <returns>The fill, raised in brightness and not in hue, so a blue night leaves blue weather.</returns>
    internal static Vector3f Veiled(in Vector3f fill, float veil)
    {
        float luma = (fill.X * 0.2126f) + (fill.Y * 0.7152f) + (fill.Z * 0.0722f);

        if (!(veil > luma))
        {
            return fill;
        }

        return luma > 1e-6f ? fill * (veil / luma) : new Vector3f(veil, veil, veil);
    }

    /// <summary>The fill desaturated towards its own grey and scaled.</summary>
    /// <param name="fill">The fill light.</param>
    /// <param name="saturation">How much colour survives, 0 grey to 1 untouched.</param>
    /// <param name="intensity">The scale applied after.</param>
    /// <returns>The adjusted fill.</returns>
    internal static (float R, float G, float B) Desaturated(in Vector3f fill, float saturation, float intensity)
    {
        float luma = (fill.X * 0.212639f) + (fill.Y * 0.715169f) + (fill.Z * 0.072192f);
        float greying = Math.Clamp(1f - saturation, 0f, 1f);
        float scale = MathF.Max(0f, intensity);
        return (
            (fill.X + ((luma - fill.X) * greying)) * scale,
            (fill.Y + ((luma - fill.Y) * greying)) * scale,
            (fill.Z + ((luma - fill.Z) * greying)) * scale);
    }

    /// <summary>The light the frame's lamps throw on a particle.</summary>
    /// <param name="lamps">The lamps, positioned relative to the eye.</param>
    /// <param name="at">The particle, relative to the eye.</param>
    /// <param name="toEye">The unit direction from the particle to the eye.</param>
    /// <returns>
    /// <c>Lit</c>: the light falling on it, averaged over a sphere. <c>Through</c>: the light of lamps
    /// behind it, weighted by how squarely the eye looks through the particle at each.
    /// </returns>
    /// <remarks>
    /// The same windowed inverse square and facing the deferred lighting gives the lamps, so the
    /// weather is lit by what lights the ground beside it, and shows in a cone under every fitting.
    /// </remarks>
    internal static (Vector3f Lit, Vector3f Through) Lamps(
        ReadOnlySpan<StormLamp> lamps,
        in Vector3f at,
        in Vector3f toEye)
    {
        Vector3f lit = Vector3f.Zero;
        Vector3f through = Vector3f.Zero;

        for (int l = 0; l < lamps.Length; l++)
        {
            StormLamp lamp = lamps[l];
            float dx = lamp.Position.X - at.X, dy = lamp.Position.Y - at.Y, dz = lamp.Position.Z - at.Z;
            float distanceSq = (dx * dx) + (dy * dy) + (dz * dz);
            float reachSq = lamp.Reach * lamp.Reach;

            if (!(distanceSq < reachSq))
            {
                continue;
            }

            float ratio = distanceSq / MathF.Max(reachSq, 1e-4f);
            float window = Math.Clamp(1f - (ratio * ratio), 0f, 1f);
            float attenuation = (window * window) / (distanceSq + 1f);

            float inverse = 1f / MathF.Max(MathF.Sqrt(distanceSq), 1e-4f);
            float tx = dx * inverse, ty = dy * inverse, tz = dz * inverse;

            if ((lamp.Facing.X * lamp.Facing.X) + (lamp.Facing.Y * lamp.Facing.Y) + (lamp.Facing.Z * lamp.Facing.Z) > 0.25f)
            {
                attenuation *= MathF.Max(-((lamp.Facing.X * tx) + (lamp.Facing.Y * ty) + (lamp.Facing.Z * tz)), 0f);
            }

            if (!(attenuation > 0f))
            {
                continue;
            }

            lit += lamp.Radiance * (attenuation * SphereAverageCosine);

            float behind = Math.Clamp(-((toEye.X * tx) + (toEye.Y * ty) + (toEye.Z * tz)), 0f, 1f);
            through += lamp.Radiance * (behind * behind * attenuation);
        }

        return (lit, through);
    }
}
