using OpenIGI.Core.Numerics;

namespace OpenIGI.Rendering;

/// <summary>
/// Everything the remastered blizzard is tuned by: how much snow falls, how the wind drives it, and how
/// thick the air gets.
/// </summary>
/// <remarks>
/// <para>
/// The snow counterpart of <see cref="PrecipitationSettings"/>, and like it a record whose defaults
/// already look right: metres, seconds, tuned by eye at human scale.
/// </para>
/// <para>
/// <b>Two volumes of snow, both travelling with the eye.</b> The flakes close enough to be seen as flakes —
/// a centimetre across, lit, tumbling — are kept in a short column round the eye at a density no level-wide
/// fall could afford. Beyond it a much wider box holds sparser, larger sprites, which is what snow a few tens
/// of metres off looks like; past that the fog carries it. Both are fixed populations that wrap round as
/// the wind carries them out of one side, so a gale thins neither.
/// </para>
/// <para>
/// <b>One dial, many consequences.</b> A blizzard is not light snow with more flakes. As it strengthens
/// the wind rises from a drift to a gale, the flakes stop falling and start flying, the ground begins to
/// smoke with blown snow, and the air closes in. So <see cref="Intensity"/> drives all of it along one curve
/// — see <see cref="Curve"/> — and the per-field values below are what the curve reaches at full strength.
/// </para>
/// </remarks>
public sealed record BlizzardSettings
{
    /// <summary>A full blizzard: the defaults every other field is measured against.</summary>
    public static BlizzardSettings Default { get; } = new();

    /// <summary>How hard it is snowing, 0 (still) to 1 (a full blizzard).</summary>
    public float Intensity { get; init; } = 1f;

    /// <summary>Multiplier on the wind, applied on top of the intensity curve.</summary>
    public float WindScale { get; init; } = 1f;

    /// <summary>Multiplier on how much the blowing snow thickens the air, 0 to 1.</summary>
    public float FogScale { get; init; } = 1f;

    /// <summary>Multiplier on how hard the eddies swirl the snow.</summary>
    public float TurbulenceScale { get; init; } = 1f;

    /// <summary>The radius of the dense close column round the eye, in metres.</summary>
    public float NearRadiusMetres { get; init; } = 2.5f;

    /// <summary>The height of the close column, in metres, centred a little above the eye.</summary>
    public float NearHeightMetres { get; init; } = 3f;

    /// <summary>How many close flakes fill each cubic metre at full intensity.</summary>
    /// <remarks>
    /// Real heavy snow carries thousands of crystals a cubic metre, most too small to see; this counts the ones a
    /// lens resolves. At the default radius it is a few thousand flakes about the eye.
    /// </remarks>
    public float NearFlakesPerCubicMetre { get; init; } = 64f;

    /// <summary>The diameter of an ordinary close flake, in metres.</summary>
    public float NearFlakeSizeMetres { get; init; } = 0.01f;

    /// <summary>What share of flakes are large wet clumps rather than single crystals.</summary>
    public float ClumpFraction { get; init; } = 0.06f;

    /// <summary>How much larger a clump is than a flake.</summary>
    public float ClumpScale { get; init; } = 1.5f;

    /// <summary>How fast a flake tumbles at most, in radians a second.</summary>
    public float TumbleRadiansPerSecond { get; init; } = 7f;

    /// <summary>Half the width of the far box, in metres.</summary>
    public float FarHalfWidthMetres { get; init; } = 24f;

    /// <summary>The height of the far box, in metres.</summary>
    public float FarHeightMetres { get; init; } = 14f;

    /// <summary>How far below the eye the far box starts, in metres.</summary>
    public float FarBelowEyeMetres { get; init; } = 3f;

    /// <summary>How many far flakes there are at full intensity.</summary>
    public int FarFlakes { get; init; } = 15000;

    /// <summary>The diameter of a far flake, in metres: larger than a close one, as distant snow reads.</summary>
    public float FarFlakeSizeMetres { get; init; } = 0.035f;

    /// <summary>Extra far-flake size per metre of distance, so far flakes do not fall below a pixel.</summary>
    public float SizeBoostPerMetre { get; init; } = 0.0016f;

    /// <summary>From this distance out, far flakes shrink away to nothing at the edge of the box, in metres.</summary>
    public float FarFadeStartMetres { get; init; } = 18f;

    /// <summary>The fall speed of the largest flakes, in metres per second.</summary>
    /// <remarks>
    /// Real snow falls at about a metre a second, and that is what makes it snow: anything faster is
    /// sleet. The smallest flakes fall at half of this.
    /// </remarks>
    public float FallSpeedMetresPerSecond { get; init; } = 1.2f;

    /// <summary>Multiplier on the fall speed: 0 hangs the flakes, 1 is the tuned speed.</summary>
    public float FallSpeedScale { get; init; } = 1f;

    /// <summary>The wind at full intensity.</summary>
    /// <remarks>
    /// A gale: fourteen metres a second, gusting by seven either way. Against a fall of a metre a second
    /// that drives the snow within a few degrees of horizontal, which is the single most recognisable
    /// thing a blizzard does. The heading swings wider than the rain's, because a gale through buildings is
    /// turned by every corner it passes.
    /// </remarks>
    public WindRange Wind { get; init; } = new(
        MeanMetresPerSecond: 14f,
        GustMetresPerSecond: 7f,
        DirectionDegrees: 35f,
        SwingDegrees: 25f,
        VariationSeconds: 4f,
        UpdraftMetresPerSecond: 0f);

    /// <summary>The wind in light snow, which the intensity curve eases from.</summary>
    public WindRange CalmWind { get; init; } = new(
        MeanMetresPerSecond: 0.8f,
        GustMetresPerSecond: 0.8f,
        DirectionDegrees: 35f,
        SwingDegrees: 40f,
        VariationSeconds: 8f,
        UpdraftMetresPerSecond: 0f);

    /// <summary>How hard the eddies push a flake about, in metres per second at full intensity.</summary>
    /// <remarks>
    /// The speed of a curl field, so the flakes drift along smooth flow lines and gather and part the way
    /// snow in moving air does, rather than jittering. Kept under the fall speed in calm snow so flakes still
    /// settle, and over it in a blizzard so the air visibly churns.
    /// </remarks>
    public float TurbulenceMetresPerSecond { get; init; } = 2.2f;

    /// <summary>The size of one eddy, in metres.</summary>
    public float TurbulenceSizeMetres { get; init; } = 2.4f;

    /// <summary>How fast the eddies evolve, in cells per second.</summary>
    public float TurbulenceRate { get; init; } = 0.33f;

    /// <summary>How quickly a flake takes up the air's velocity, per second.</summary>
    /// <remarks>
    /// A flake is all drag: it is carried by the air rather than flying through it, and it reaches the air's
    /// velocity plus its own settling speed along an exponential, the closed form of a linear drag, so the
    /// motion is the same at any step. Each flake's drag is spread a little either side of this, as each one's
    /// mass is, so a gust takes them unevenly.
    /// </remarks>
    public float DragPerSecond { get; init; } = 5f;

    /// <summary>The blown snow at full intensity: how many soft sheets of it stream past at once.</summary>
    /// <remarks>Needs a strong wind; nothing below about a third of the intensity curve.</remarks>
    public int DriftCount { get; init; } = 18;

    /// <summary>The smallest a sheet of blown snow is, in metres.</summary>
    public float DriftSizeMinimumMetres { get; init; } = 3f;

    /// <summary>The largest a sheet of blown snow is, in metres.</summary>
    public float DriftSizeMaximumMetres { get; init; } = 14f;

    /// <summary>How far out the sheets are scattered, in metres.</summary>
    public float DriftReachMetres { get; init; } = 34f;

    /// <summary>How long one sheet streams past before it fades and another comes in upwind, in seconds.</summary>
    public float DriftLifeSeconds { get; init; } = 10f;

    /// <summary>Peak opacity of a sheet of blown snow.</summary>
    public float DriftAlpha { get; init; } = 0.5f;

    /// <summary>How far above a flake cover is searched for, in metres; 0 disables the shelter test.</summary>
    public float ShelterHeightMetres { get; init; } = PrecipitationSettings.DefaultShelterHeightMetres;

    /// <summary>The blizzard's strength mapped onto its consequences.</summary>
    /// <param name="intensity">How hard it is snowing, 0 to 1.</param>
    /// <returns>
    /// <c>Snowfall</c>: how much of the snow is in the air. <c>Gale</c>: how far the wind has gone from
    /// calm to the full gale. <c>Drift</c>: how much blown snow. <c>Haze</c>: how much the air has thickened.
    /// </returns>
    /// <remarks>
    /// The snowfall comes in first and steadily; the gale comes in squared, so a light snow stays a light
    /// snow until well past half; blown snow needs the gale and so starts late; the haze follows the
    /// snowfall and the gale together, because what thickens the air is snow in motion.
    /// </remarks>
    public static (float Snowfall, float Gale, float Drift, float Haze) Curve(float intensity)
    {
        float i = Math.Clamp(intensity, 0f, 1f);
        float gale = i * i;
        float drift = Math.Clamp((i - 0.35f) / 0.65f, 0f, 1f);
        return (MathF.Sqrt(i), gale, drift * drift, Math.Clamp((0.35f * i) + (0.65f * gale), 0f, 1f));
    }

    /// <summary>The persistent wind for settled deposits and advected fog, in world metres per second.</summary>
    public Vector3f MeanWind()
    {
        WindRange range = WindNow();
        (float x, float y, float z) = range.Velocity(range.MeanMetresPerSecond, range.DirectionDegrees);
        return new Vector3f(x, y, z);
    }

    /// <summary>The wind at this intensity: calm eased towards the gale along the curve.</summary>
    /// <returns>The wind range the blizzard's wind wanders over now.</returns>
    public WindRange WindNow()
    {
        float gale = Curve(Intensity).Gale;
        float scale = MathF.Max(0f, WindScale);
        WindRange calm = CalmWind;
        WindRange full = Wind;
        return new WindRange(
            Lerp(calm.MeanMetresPerSecond, full.MeanMetresPerSecond, gale) * scale,
            Lerp(calm.GustMetresPerSecond, full.GustMetresPerSecond, gale) * scale,
            Lerp(calm.DirectionDegrees, full.DirectionDegrees, gale),
            Lerp(calm.SwingDegrees, full.SwingDegrees, gale),
            Lerp(calm.VariationSeconds, full.VariationSeconds, gale),
            Lerp(calm.UpdraftMetresPerSecond, full.UpdraftMetresPerSecond, gale));

        static float Lerp(float a, float b, float t) => a + ((b - a) * t);
    }

    /// <summary>How many close flakes are in the air at this intensity, before any cap.</summary>
    /// <returns>The count.</returns>
    /// <remarks>The column is filled as the box it wraps in, which is what holds them.</remarks>
    public int NearFlakeCount()
    {
        float side = 2f * MathF.Max(0.5f, NearRadiusMetres);
        float volume = side * side * MathF.Max(0.5f, NearHeightMetres);
        return (int)MathF.Ceiling(MathF.Max(0f, NearFlakesPerCubicMetre) * volume * Curve(Intensity).Snowfall);
    }

    /// <summary>How many far flakes are in the air at this intensity, before any cap.</summary>
    /// <returns>The count.</returns>
    public int FarFlakeCount() => (int)MathF.Ceiling(MathF.Max(0, FarFlakes) * Curve(Intensity).Snowfall);

    /// <summary>How many sheets of blown snow stream past at this intensity.</summary>
    /// <returns>The count.</returns>
    public int DriftCountNow()
    {
        float transport = Math.Clamp(WindNow().MeanMetresPerSecond / 6f, 0f, 1f);
        return (int)MathF.Round(MathF.Max(0, DriftCount) * MathF.Sqrt(Curve(Intensity).Drift) * transport);
    }
}
