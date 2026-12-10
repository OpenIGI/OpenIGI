namespace OpenIGI.Presentation.Rendering;

/// <summary>The smooth fields every kind of falling weather is modulated by: gusts, glimmer, swirl.</summary>
/// <remarks>
/// Shared by the storm and the blizzard so that both read the same air: a gust that thins the rain is
/// the same shape of gust that drives the snow.
/// </remarks>
internal static class PrecipitationNoise
{
    /// <summary>A cheap deterministic hash of a lattice point, which <see cref="Smooth"/> is built from.</summary>
    /// <remarks>
    /// <para>
    /// Internal so the gust shape can be asserted on directly: a field that is accidentally constant
    /// makes the storm look even rather than broken, which is not a difference anyone spots by eye.
    /// </para>
    /// <para>
    /// <b>Integers, not a sine.</b> This was the usual <c>frac(sin(dot(p, k)) * 43758)</c>, which costs a
    /// transcendental. Twelve thousand drops each taking two smoothed samples is a hundred and ninety
    /// thousand sines a frame, which is milliseconds of CPU spent on a field nobody can point at — and
    /// the sine's own periodicity puts visible structure in it at large coordinates, where the world
    /// actually is. A bit mix is a handful of integer operations and better distributed.
    /// </para>
    /// </remarks>
    internal static float Hash(float x, float y, float z)
    {
        unchecked
        {
            uint hash = (uint)((int)MathF.Floor(x) * 73856093)
                ^ (uint)((int)MathF.Floor(y) * 19349663)
                ^ (uint)((int)MathF.Floor(z) * 83492791);
            hash ^= hash >> 13;
            hash *= 0x5BD1E995u;
            hash ^= hash >> 15;
            return (hash & 0xFFFFFFu) * (1f / 0xFFFFFFu);
        }
    }

    /// <summary>A smooth value noise in [0, 1]: the hash on a unit lattice, interpolated between.</summary>
    /// <remarks>
    /// <para>
    /// <b>Why this exists at all.</b> The gust field was the raw hash, sampled at the drop's own
    /// position. A hash has no correlation length: two drops a hand's breadth apart get unrelated
    /// values, so what was meant to arrive as sheets of rain came out as per-drop random opacity —
    /// invisible as sheets, and visible as the storm having a slightly dirty, speckled quality. A gust
    /// field has to be smooth: neighbouring drops must agree, or there is no sheet.
    /// </para>
    /// <para>
    /// The same is true of the glimmer for a different reason. Sampled from a hash on a coordinate that
    /// moves with time, a drop's flash is a fresh random number every frame — a strobe rather than a
    /// glint. Interpolated, it ramps up and back down over the several frames it takes the coordinate
    /// to cross a lattice cell, which is what a drop catching the light actually does.
    /// </para>
    /// </remarks>
    internal static float Smooth(float x, float y, float z)
    {
        float fx = MathF.Floor(x), fy = MathF.Floor(y), fz = MathF.Floor(z);
        float tx = Fade(x - fx), ty = Fade(y - fy), tz = Fade(z - fz);

        float c000 = Hash(fx, fy, fz);
        float c100 = Hash(fx + 1f, fy, fz);
        float c010 = Hash(fx, fy + 1f, fz);
        float c110 = Hash(fx + 1f, fy + 1f, fz);
        float c001 = Hash(fx, fy, fz + 1f);
        float c101 = Hash(fx + 1f, fy, fz + 1f);
        float c011 = Hash(fx, fy + 1f, fz + 1f);
        float c111 = Hash(fx + 1f, fy + 1f, fz + 1f);

        float x00 = c000 + ((c100 - c000) * tx);
        float x10 = c010 + ((c110 - c010) * tx);
        float x01 = c001 + ((c101 - c001) * tx);
        float x11 = c011 + ((c111 - c011) * tx);
        float y0 = x00 + ((x10 - x00) * ty);
        float y1 = x01 + ((x11 - x01) * ty);
        return y0 + ((y1 - y0) * tz);

        // Smoothstep on the cell fraction. Interpolating linearly leaves a crease at every lattice
        // plane, and a crease in a gust field is a straight edge crossing the storm.
        static float Fade(float t) => t * t * (3f - (2f * t));
    }

    /// <summary>A divergence-free swirl at a point: the curl of three offset smooth fields.</summary>
    /// <param name="x">Sample X, in lattice cells.</param>
    /// <param name="y">Sample Y, in lattice cells.</param>
    /// <param name="z">Sample Z, in lattice cells.</param>
    /// <returns>A velocity direction of roughly unit magnitude at most.</returns>
    /// <remarks>
    /// <para>
    /// What makes snow read as snow rather than as slow rain. A flake is light enough to be carried by
    /// every eddy in the air, and eddies are rotational: a random push per flake gives a jittering
    /// cloud, where the curl of a smooth field gives flakes that swirl round each other in coherent
    /// whorls and never bunch up or thin out, because a curl has no sources and no sinks.
    /// </para>
    /// <para>
    /// Central differences over a fixed step of a cell's quarter: small enough to follow the field,
    /// large enough that single-precision cancellation does not turn it into noise.
    /// </para>
    /// </remarks>
    internal static (float X, float Y, float Z) Curl(float x, float y, float z)
    {
        const float H = 0.25f;
        const float Inverse = 1f / (2f * H);

        // Three potentials, each the same field read at a far offset so they are independent.
        float dPzDy = (Smooth(x + 31.4f, y + H, z + 17.2f) - Smooth(x + 31.4f, y - H, z + 17.2f)) * Inverse;
        float dPyDz = (Smooth(x - 19.7f, y + 5.3f, z + H) - Smooth(x - 19.7f, y + 5.3f, z - H)) * Inverse;
        float dPxDz = (Smooth(x, y, z + H) - Smooth(x, y, z - H)) * Inverse;
        float dPzDx = (Smooth(x + 31.4f + H, y, z + 17.2f) - Smooth(x + 31.4f - H, y, z + 17.2f)) * Inverse;
        float dPyDx = (Smooth(x - 19.7f + H, y + 5.3f, z) - Smooth(x - 19.7f - H, y + 5.3f, z)) * Inverse;
        float dPxDy = (Smooth(x, y + H, z) - Smooth(x, y - H, z)) * Inverse;

        return (dPzDy - dPyDz, dPxDz - dPzDx, dPyDx - dPxDy);
    }
}
