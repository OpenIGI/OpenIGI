using OpenIGI.Core.Numerics;

namespace OpenIGI.Rendering;

/// <summary>What a blizzard does to the air the level is seen through.</summary>
/// <remarks>
/// <para>
/// A whiteout is the fog, not the flakes. Past twenty or thirty metres no single flake is resolved;
/// what the eye sees is the air itself turned white and thick by the snow in it, closing the far side of
/// a compound down to a grey shape and then to nothing. So the blizzard drives the volumetric medium the
/// whole frame is marched through: denser, whiter, more evenly lit, with the walls and gaps of blowing snow
/// carried along by the gale.
/// </para>
/// <para>
/// It only ever thickens. A level whose own air is already denser than the blizzard asks for keeps it.
/// </para>
/// </remarks>
public static class BlizzardAtmosphere
{
    /// <summary>How far one can see at the height of a full blizzard, in metres.</summary>
    /// <remarks>
    /// Seventy: the far side of a yard. A meteorological blizzard is under four hundred metres; a bad
    /// one is tens. Any less and the game is unplayable, which is not the same as dramatic.
    /// </remarks>
    public const float WhiteoutVisibilityMetres = 70f;

    /// <summary>The extinction that leaves a dark object at the edge of visibility at the contrast threshold.</summary>
    /// <remarks>Koschmieder's relation: three over the visual range.</remarks>
    public static float ExtinctionFor(float visibilityMetres) => 3f / MathF.Max(visibilityMetres, 1f);

    /// <summary>The snow's own scattering albedo: whiter than a mist's, with the faint blue of ice.</summary>
    public static Vector3f SnowAlbedo => new(0.93f, 0.95f, 0.99f);

    /// <summary>Thickens a medium by a blizzard.</summary>
    /// <param name="medium">The level's own medium, as resolved for this frame.</param>
    /// <param name="blizzard">The blizzard's tuning.</param>
    /// <param name="gale">The gale blowing now, in world metres per second.</param>
    /// <returns>The medium the frame should be marched through.</returns>
    /// <remarks>
    /// <para>
    /// The extinction is eased towards the whiteout's along the haze curve, never below the level's
    /// own. The height band flattens, because blowing snow fills the air from the ground up rather than
    /// pooling in the hollows. Multiple scattering goes up and the forward lobe comes down: inside a
    /// blizzard the light comes from everywhere, which is why a whiteout has no shadows and no horizon.
    /// </para>
    /// <para>
    /// A medium that is off stays off: the player who turned the fog off is not handed one.
    /// </para>
    /// </remarks>
    public static VolumetricFogSettings Thicken(in VolumetricFogSettings medium, BlizzardSettings blizzard, Vector3f gale)
    {
        ArgumentNullException.ThrowIfNull(blizzard);

        if (medium.Steps <= 0 || medium.Distance <= 0f)
        {
            return medium;
        }

        float haze = BlizzardSettings.Curve(blizzard.Intensity).Haze * Math.Clamp(blizzard.FogScale, 0f, 1f);
        if (!(haze > 0f))
        {
            return medium;
        }

        float whiteout = ExtinctionFor(WhiteoutVisibilityMetres);
        float density = MathF.Max(medium.Density, Lerp(medium.Density, whiteout, haze));
        Vector3f albedo = medium.ScatteringAlbedo;

        return medium with
        {
            Density = density,
            UniformFraction = Lerp(medium.UniformFraction, 0.85f, haze),
            HeightFalloff = MathF.Max(medium.HeightFalloff, Lerp(medium.HeightFalloff, 60f, haze)),
            Albedo = albedo + ((SnowAlbedo - albedo) * haze),
            Anisotropy = Lerp(medium.Anisotropy, 0.45f, haze),
            MultipleScattering = Lerp(medium.MultipleScattering, 0.75f, haze),
            AmbientIntensity = medium.AmbientIntensity * (1f + (0.4f * haze)),
            Gale = gale,
            BlowingSnow = Math.Clamp(haze * 0.9f, 0f, 1f),
        };

        static float Lerp(float a, float b, float t) => a + ((b - a) * t);
    }
}
