using OpenIGI.Core.Configuration;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;
using OpenIGI.Host.Configuration;
using OpenIGI.Host.Lighting;
using OpenIGI.Presentation;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;

namespace OpenIGI.Host.Services;

/// <summary>What the time of day reads of the host: whether the title authors its fill, whether it is raining, and the clock.</summary>
internal interface ITimeOfDayHost
{
    /// <summary>Gets a value indicating whether the level authors its own ambient, which the cycle then leaves as it is.</summary>
    bool TitleAuthorsAmbient { get; }

    /// <summary>Gets a value indicating whether the level has active rain or snow.</summary>
    bool WeatherFalls { get; }

    /// <summary>Gets how hard the falling weather is, 0 to 1: the storm's intensity, or the blizzard's while it snows.</summary>
    float WeatherIntensity { get; }

    /// <summary>Gets how much a blizzard veils the sun by day, 0 (none) to 1 (a whiteout).</summary>
    float BlizzardOvercast { get; }

    /// <summary>Gets the mission's cloud cover before precipitation.</summary>
    float DryCloudCover { get; }

    /// <summary>Gets the horizontal wind in world metres per second.</summary>
    Vector3f CloudWind { get; }

    /// <summary>Gets the host's clock, in milliseconds.</summary>
    int Milliseconds { get; }
}

/// <summary>
/// The level's light by the hour: the sun it authors, that sun as the day/night cycle sees it, the sun -- or moon -- the frame
/// is lit by, the sky's fill, and the night sky beyond the atmosphere.
/// </summary>
/// <param name="device">The device, which reports the sky's irradiance as the lighting pass has it.</param>
/// <param name="options">The host's options, whose pinned sun bypasses the cycle.</param>
/// <param name="host">What the cycle reads of the host.</param>
/// <remarks>
/// One answer for everything that lights the level -- the frame, the shadows, the surface cache, the lamps and the bakes ask
/// it -- because two answers is how a level ended up lit twice.
/// </remarks>
internal sealed class TimeOfDayLighting(IGraphicsDevice device, HostOptions options, ITimeOfDayHost host) : IHostService
{
    /// <inheritdoc/>
    public string Name => "Time of day";

    /// <summary>Gets the interactive day/night cycle, scrubbed on real elapsed time so a held key sweeps smoothly.</summary>
    public DayNightCycle DayNight { get; } = new();

    /// <summary>Gets or sets the sun the level authors, its Dirlight; <see langword="null"/> for none.</summary>
    public DirectionalLightSettings? Sun { get; set; }

    /// <summary>Gets or sets the level's sun as the cycle has to see it, which is not always as the level wrote it (see <see cref="ResetForLevel"/>).</summary>
    public DirectionalLightSettings? BoundSun { get; set; }

    /// <summary>Applies the same opening light on a cold load, a preview and a change of campaign hour.</summary>
    public void ResetForLevel(DeferredLighting? lighting, float startHour, MissionLook look = default)
    {
        _lastCloudTime = null;
        _cloudDrift = default;
        BoundSun = Sun is { } sun ? DayNightBinding.Bind(sun, lighting) : null;
        DayNight.ResetForLevel(BoundSun, look.OpeningHour(startHour));
        if (look.SunYawDegrees is float yaw)
        {
            // Rotate the full arc so direct light, sky, moon and reflections agree.
            DayNight.RotateAxis(2, yaw * (MathF.PI / 180f));
        }

        // Reset clears the authored night. Restore it even when only the briefing hour changed,
        // since a preview can become the playable mission without another load.
        if (Sun is { } authored && lighting is { Night: { } night } level)
        {
            DayNight.SetNightLighting(night.SunIsMoon ? authored.Colour : null, level.Ambient);
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the level has no outdoors -- no ground at all, only buildings and tunnels, as the
    /// last mission is. Its Dirlight still lights the original's objects, but no sun or moon shines into it: the modern path
    /// would otherwise cast it through every gap in walls that were never built to be lit from outside.
    /// </summary>
    public bool Sunless { get; set; }

    /// <summary>Gets or sets the sun this frame is lit by: <see cref="CycleSun"/> as the frame took it.</summary>
    public DirectionalLightSettings? EffectiveSun { get; set; }

    // The sky as a source of indirect light: the colour a GI ray that escapes the geometry returns. The
    // level's Dirlight ambient is a dim fill (~0.27, its "Back Color"), authored to sit on top of the flat
    // ambient rather than to be the sky's whole radiance; r_sky_light scales it up to a daytime skylight so
    // the GI can carry the outdoor and window fill the flat ambient used to stand in for. Only surfaces
    // that actually see the sky read it, so a sealed interior is unaffected.
    public Vector3f SkyFillColour() =>
        ((EffectiveSun ?? Sun)?.Ambient ?? new Vector3f(0.27f, 0.29f, 0.33f)) * SkyCVars.SkyLight.Value;

    /// <summary>The sky's light averaged over every direction, as the lighting pass itself has it.</summary>
    /// <returns>
    /// The radiance a white diffuse surface would send back if the sky lit it from all round, with
    /// <c>r_sky_light</c> already in it; the flat fill where the renderer has no sky to report.
    /// </returns>
    /// <remarks>
    /// <para>
    /// For what hangs in the air rather than sits on a surface -- a falling drop is lit from every side.
    /// Taken from the same harmonics the deferred lighting and the fog read, averaged over the sphere: the
    /// linear terms' constants, and a third of the <c>z</c>-squared term, the only quadratic one whose
    /// average is not nought.
    /// </para>
    /// <para>
    /// Not the level's flat ambient. That is what the renderer fell back on before it had a sky, and at
    /// night it is several times the light the scene is actually lit by -- which is what drew every rain
    /// streak brighter than the ground it fell past, and a rainy night as a wall of rain.
    /// </para>
    /// </remarks>
    public Vector3f AmbientSkyLight()
    {
        Span<float> harmonics = stackalloc float[28];

        if (!device.TryGetSkyIrradiance(harmonics))
        {
            return SkyFillColour();
        }

        return Rendering.Sky.SkyParameters.AverageIrradiance(harmonics);
    }

    // The same, for a named sun rather than whatever the last frame used: the surface cache's convergence
    // runs before a level's first frame has set one.
    public static Vector3f SkyFillColour(DirectionalLightSettings sun) => SkyLight.Fill(sun);

    /// <summary>Re-points a light's colour to a target chromaticity while keeping its own luminance.</summary>
    /// <remarks>
    /// The level's authored light colours carry the game's stylised warmth; this swaps the HUE for a
    /// physical daylight one -- a near-white sun, a cool-blue sky -- without touching how BRIGHT the level
    /// asked the light to be. The target is scaled by the ratio of the source's luminance to its own, so a
    /// dim ambient stays dim and a strong sun stays strong; only the balance between the channels changes.
    /// </remarks>
    private static Vector3f DaylightColour(Vector3f colour, Vector3f chroma)
    {
        float luma = (colour.X * 0.2126f) + (colour.Y * 0.7152f) + (colour.Z * 0.0722f);
        float chromaLuma = (chroma.X * 0.2126f) + (chroma.Y * 0.7152f) + (chroma.Z * 0.0722f);
        return chroma * (luma / MathF.Max(chromaLuma, 1e-4f));
    }

    // Used only for a level that declares no Dirlight at all. The angles are mission 1's, which the probe
    // showed put the sun 60 degrees up at noon, with the warm sun and cool ambient every retail level pairs.
    public static readonly DirectionalLightSettings FallbackSun = new(
        DirectionalLightSettings.DirectionFrom(0.5236f, -4.92183f),
        new Vector3f(1.0f, 0.96f, 0.88f),
        new Vector3f(0.27f, 0.29f, 0.33f),
        Beta: 0.5236f,
        Gamma: -4.92183f,
        TimeOfDay: 12f,
        Intensity: 18f,
        AffectsTerrain: true,
        AffectsObjects: true);

    private int? _lastCloudTime;
    private Vector3f _cloudDrift;

    /// <summary>The sun -- or the moon -- the level is lit by at the cycle's current hour.</summary>
    /// <remarks>
    /// <para>
    /// One answer for everything that lights the level, because two answers is how the level ended up lit
    /// twice. The frame used to derive its sun inline while the surface cache converged under
    /// <c>EffectiveSun ?? Sun</c> -- and during a load the first is not set yet, so the second, the
    /// level's raw authored Dirlight, lit the whole cache. Every Project I.G.I. mission authors that as a
    /// NOON sun, so a night mission's every distant surface was converged in daylight and stayed that way:
    /// the steady refresh only reaches cards near the camera, so a tunnel across the valley glowed until
    /// the player walked up to it.
    /// </para>
    /// <para>
    /// A pinned sun (<c>-sundir</c>) keeps the level's own colour with the pinned direction.
    /// Otherwise the level's bound sun is swept to the hour; a title that leaves its fill to the renderer
    /// has its ambient re-pointed to a daylight chroma by day; and under cloud the moon loses most of its
    /// directional light to the deck.
    /// </para>
    /// </remarks>
    public DirectionalLightSettings CycleSun()
    {
        DirectionalLightSettings light;
        bool pinned = options.SunDirection is not null;
        if (options.SunDirection is { } fixedSun)
        {
            // A fixed sun for matching an external render: the level's own colour and ambient, but a
            // direction pinned to the one given, bypassing the day/night sweep -- which leaves the
            // cycle's nightfall at nought, so the re-tint below treats it as full day.
            Vector3f dir = new(fixedSun.X, fixedSun.Y, fixedSun.Z);
            float len = dir.Length;
            dir = len > 1e-5f ? dir / len : Vector3f.UnitZ;
            light = (Sun ?? FallbackSun) with { Direction = dir };
        }
        else
        {
            // The BOUND sun, not the raw authored one: a title whose levels do not author a noon sun has
            // already had that answered for it. See DayNightBinding.
            light = DayNight.Apply(BoundSun ?? Sun ?? FallbackSun);
        }

        // The level's flat cool ambient stands in for a sky
        // the dynamic model now largely derives itself -- and only for a title that leaves its fill to the
        // renderer: one that authored an ambient per level means it (the sequel's night fills with a cold
        // blue). Only by DAY, crossed out as the night comes in: the fill the cycle crosses to at night is
        // its own moonlit blue, and re-pointed as well a clear night was filled with a warm amber.
        if (!host.TitleAuthorsAmbient)
        {
            Vector3f warmed = DaylightColour(light.Ambient, new Vector3f(1.18f, 0.88f, 0.58f));
            float day = 1f - DayNight.Nightfall;
            light = light with
            {
                Ambient = light.Ambient + ((warmed - light.Ambient) * day),
            };
        }

        // Use the mean deck for direct light, so passing cloud detail cannot
        // flicker the shadows or trigger a surface cache relight every frame.
        if (!pinned)
        {
            float cover = WeatherCloudCover();
            if (DayNight.Moonrise > 0f)
            {
                light = light with { Colour = light.Colour * ((1f - (0.75f * cover)) * SkyCVars.EffectiveMoonlight) };
            }
            else
            {
                // Thick cloud softens the beam and scatters daylight towards a cool white.
                // Keep the grazing sun's colour through dawn and dusk.
                float deck = cover * cover;
                float highSun = Math.Clamp((DayNight.SunDirection.Z - 0.06f) / 0.28f, 0f, 1f);
                Vector3f diffuse = DaylightColour(light.Colour, new Vector3f(0.90f, 0.96f, 1.0f));
                Vector3f filtered = light.Colour + ((diffuse - light.Colour) * (deck * highSun));
                light = light with { Colour = filtered * (1f - (0.85f * deck)) };
            }
        }

        // A level with no outdoors has neither: its fill stays, its directional light does not.
        if (Sunless)
        {
            light = light with { Colour = Vector3f.Zero };
        }

        return light;
    }

    // How bright the brightest star is drawn, in the lit scene's own units. Relative to the night sky it is
    // drawn over, which sits around the airglow's few thousandths: some thirty times that, so the few
    // brightest stars stand out as points and the rest sit at the edge of seeing, as under a dark sky.
    private const float StarRadiance = 0.12f;

    // How bright the moon's disc is drawn, likewise, before r_moon_brightness. The real ratio to the sky is
    // several thousand and would burn the disc to white and flood the bloom across half the screen. This is
    // bright enough to read as the brightest thing in a night sky, and no brighter: at 2.5 the bloom spread
    // it into a glow over a third of the sky.
    private const float MoonDiscRadiance = 1.0f;

    /// <summary>Coverage outside, independent of whether the eye is under a roof.</summary>
    public float WeatherCloudCover()
    {
        float dry = Math.Clamp(host.DryCloudCover, 0f, 1f);
        float rainOrSnow = host.WeatherFalls ? Math.Clamp(host.WeatherIntensity, 0f, 1f) : 0f;
        // A shower forms a broken deck quickly, closing the last gaps in a storm.
        return 1f - ((1f - dry) * (1f - rainOrSnow) * (1f - rainOrSnow));
    }

    /// <summary>Weather all day, with celestial sources fading in through twilight.</summary>
    /// <param name="duskGlow">How strongly this mission colours the twilight sky.</param>
    /// <param name="twilightScale">Mission calibration for diffuse twilight.</param>
    public NightSky FrameNightSky(float duskGlow = 0f, float twilightScale = 1f)
    {
        if (options.SunDirection is not null || Sunless)
        {
            return NightSky.None;
        }

        // Integrate displacement instead of scaling absolute time by today's wind.
        // Changes in wind alter the speed without moving clouds to another place.
        int now = host.Milliseconds;
        float elapsed = Math.Clamp(now - (_lastCloudTime ?? now), 0, 1000) * 0.001f;
        _lastCloudTime = now;
        _cloudDrift += host.CloudWind * (elapsed / 650f);
        float night = DayNight.Nightfall;
        float cover = WeatherCloudCover();
        // The horizon still sees the sun just below the local horizon. Fade
        // through twilight on both sides of night and close the gaps in storms.
        float height = DayNight.SunDirection.Z;
        float twilight = Math.Clamp((0.05f - height) / 0.10f, 0f, 1f) * Math.Clamp((height + 0.24f) / 0.12f, 0f, 1f);
        twilight *= twilight * (3f - (2f * twilight));
        float dusk = Math.Clamp(duskGlow, 0f, 1f) * twilight * Math.Clamp((1f - cover) / 0.35f, 0f, 1f);
        bool stars = night > 0f && SkyCVars.Stars.Value;

        Vector3f moon = DayNight.MoonDirection;
        float moonUp = Math.Clamp((moon.Z + 0.02f) / 0.06f, 0f, 1f);
        moonUp = moonUp * moonUp * (3f - (2f * moonUp));

        // Approximate light returned by a snowfield to the low cloud deck. Feed the sky so that
        // indirect light, fog and flakes see the same diffuse source. Keep interiors occluded.
        Vector3f incident = DayNight.MoonColour * (SkyCVars.EffectiveMoonlight * SkyCVars.AtmosphereSunScale.Value);
        float moonLuma = (incident.X * 0.2126f) + (incident.Y * 0.7152f) + (incident.Z * 0.0722f);
        float snowBounce = Math.Min(0.025f, moonLuma * 0.22f) * host.BlizzardOvercast * moonUp;

        return new NightSky(
            // Not weighted by the night: the glow is emission, there all day, and only outshone while the
            // sun lights the sky. Faded in with the night, it was missing through the whole of dusk, which
            // left the sky between the sun's last light and full night darker than the night itself.
            // A mission's look may raise it at night (MissionLook.NightGlow), faded in with the night so the dusk
            // keeps the glow it has.
            Airglow: night > 0f ? SkyCVars.EffectiveAirglow(night) + snowBounce : 0f,
            CloudCover: cover,
            StarRadiance: stars ? StarRadiance * DayNight.StarVisibility * (1f - dusk) : 0f,
            MoonDirection: moon,
            MoonRadiance: stars ? MoonDiscRadiance * SkyCVars.MoonBrightness.Value * moonUp * night : 0f,
            Seconds: now / 1000f,
            CloudDrift: _cloudDrift,
            SunHeight: DayNight.SunDirection.Z,
            MoonHoldsLight: DayNight.Moonrise > 0f,
            DuskGlow: dusk,
            TwilightRadiance: TwilightRadiance(DayNight.TimeHours, height, cover) * Math.Clamp(twilightScale, 0f, 2f));
    }

    // The shallow alpine solar arcs never reach the same depression as the lowland sun.
    // Use elapsed solar time for the night fade so that every arc loses twilight by midnight.
    internal static float TwilightRadiance(float hour, float height, float cover)
    {
        static float Fade(float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return 1f - (t * t * (3f - (2f * t)));
        }

        float phase = MathF.Cos(hour * MathF.PI / 12f);
        float dusk = Fade((phase - 0.32f) / 0.48f) * Fade(height / 0.16f);
        return 0.074f * dusk * (1f - (0.50f * cover));
    }

    /// <summary>How much of the night-vision shift a night this deep takes, nought to one.</summary>
    /// <param name="nightfall">How far into night the sky is (<see cref="ExposureCVars.Nightfall"/>).</param>
    /// <returns>Nought through dusk, rising once the sun is some six degrees under, one at full night.</returns>
    public static float NightVisionWeight(float nightfall)
    {
        float t = Math.Clamp((nightfall - 0.45f) / 0.55f, 0f, 1f);
        return t * t * (3f - (2f * t));
    }

    /// <summary>Registers the console's handle on the time of day.</summary>
    /// <param name="console">The console to register with.</param>
    public void RegisterCommands(ConsoleSystem console)
    {
        console.Commands.Add("lightinfo", "Shows sky and indirect lighting builds, hour and resolved exposure.", context =>
        {
            var status = device.LightingDiagnostics;
            string fill = status.IrradianceBuild?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "fallback";
            string exposure = status.ResolvedExposure?.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) ?? "unavailable";
            context.Print(FormattableString.Invariant($"Hour {DayNight.TimeHours:F2}  Sky {status.SkyBuild}  Irradiance {fill}  Exposure {exposure}"));
        });

        // The clock, set the way the [ and ] scrub sets it: mid-mission, with nothing else reset. What a
        // capture needs to reproduce a scrub into the night without a key held down.
        console.Commands.Add(
            "settime",
            "Moves the time of day to an hour, 0 to 24, as the [ and ] scrub does; a second number sweeps there over that many seconds. Not in the original.",
            context =>
            {
                if (context.Count < 1
                    || !float.TryParse(context[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float hours))
                {
                    context.Print($"The time is {DayNight.TimeHours:0.00}.");
                    return;
                }

                float seconds = context.Count > 1
                    && float.TryParse(context[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float over)
                    ? over
                    : 0f;
                DayNight.SweepToHour(hours, seconds);
                context.Print(seconds > 0f ? $"Sweeping to {hours:0.00} over {seconds:0.#} s." : $"Time set to {DayNight.TimeHours:0.00}.");
            });
    }

    /// <inheritdoc/>
    public void Dispose()
    {
    }
}
