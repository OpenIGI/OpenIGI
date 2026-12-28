using OpenIGI.Presentation.Rendering;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;
using OpenIGI.Input;
using OpenIGI.Host.Services;
using OpenIGI.Presentation;
using OpenIGI.Rendering;
using OpenIGI.Rendering.Headless;
using Xunit;

namespace OpenIGI.Desktop.Tests;

/// <summary>
/// The cycle's opening state, held to the one thing a player would notice: a mission opens under the sun
/// its authors placed, whatever hour they placed it at, unless somebody asked for another -- and, where
/// the player has asked time to pass, the rate it then passes at and how far into night that has got.
/// </summary>
public sealed class DayNightCycleTests
{
    [Fact]
    public void Rendering_a_tick_repeatedly_or_scrubbing_the_sky_does_not_change_guard_visibility()
    {
        MissionSun sun = MissionSun.Bind(null, night: false);
        MissionDayClock clock = new(sun, 18f, 30);
        DayNightCycle sky = new();
        sky.ResetForLevel(sun.Reference, 18f);
        KeyboardState keyboard = new();
        for (int tick = 0; tick < 90; tick++)
        {
            clock.Advance(30f);
            for (int frame = 0; frame < tick % 5; frame++)
            {
                sky.Observe(clock.Current);
                sky.Update(keyboard, 0.1f);
                sky.Apply(sun.Reference);
                Assert.Equal(clock.Current.TimeHours, sky.TimeHours);
                Assert.Equal(clock.Current.Nightfall, sky.Nightfall);
            }
        }

        MissionDaylight sample = clock.Current;
        Assert.True(sample.Nightfall > 0.5f);
        sky.SetHour(12f);
        sky.Observe(clock.Current);
        sky.Apply(sun.Reference);
        Assert.Equal(0f, sky.Nightfall);
        Assert.Equal(sample, clock.Current);
    }

    [Theory]
    [InlineData(0.15f)]
    [InlineData(0.31f)]
    [InlineData(0.55f)]
    public void TwilightFillsTheValleyOnBothSolarArcsAndLeavesMidnightAlone(float peak)
    {
        float At(float hour, float cover = 0f) =>
            TimeOfDayLighting.TwilightRadiance(hour, -peak * MathF.Cos(hour * MathF.PI / 12f), cover);

        Assert.Equal(0f, At(0));
        Assert.Equal(0f, At(24));
        Assert.InRange(At(12), 0f, 0.001f);
        Assert.True(At(19.6f) > At(20.5f));
        Assert.True(At(19.6f, 1f) > 0f);
        Assert.True(At(19.6f, 1f) < At(19.6f));
        Assert.Equal(At(19.6f), At(4.4f), 5);
    }

    [Fact]
    public void RestartRestoresTheAuthoredNightAfterAChangedBriefingHourAndAnUnfinishedSweep()
    {
        using RecordingGraphicsDevice device = new();
        TimeOfDayLighting lighting = new(device, default, new ClearWeather()) { Sun = AuthoredAt(12f) };
        Vector3f nightFill = new(0.06f, 0.1f, 0.15f);
        DeferredLighting level = new(nightFill, 1f, new AuthoredNight(24f, Vector3f.One, Vector3f.One));

        lighting.ResetForLevel(level, 12f);
        lighting.DayNight.SweepToHour(18f, 2f);
        lighting.ResetForLevel(level, -1f);
        lighting.DayNight.Update(new KeyboardState(), 1f);
        Assert.Equal(0f, lighting.DayNight.TimeHours);
        DirectionalLightSettings moon = lighting.DayNight.Apply(lighting.BoundSun!.Value);
        Assert.Equal(nightFill.X, moon.Ambient.X, 5);
        Assert.Equal(nightFill.Y, moon.Ambient.Y, 5);
        Assert.Equal(nightFill.Z, moon.Ambient.Z, 5);

        lighting.ResetForLevel(level, -1f);
        Assert.Equal(moon, lighting.DayNight.Apply(lighting.BoundSun!.Value));
    }

    [Fact]
    public void ALowAuthoredMoonDoesNotHoldTheNoonSunAtSunset()
    {
        DayNightCycle cycle = new();
        DirectionalLightSettings bound = AuthoredAt(24f) with
        {
            Direction = new Vector3f(-MathF.Cos(0.17f), 0f, -MathF.Sin(0.17f)),
        };
        cycle.ResetForLevel(bound);
        cycle.Apply(bound);
        Assert.Equal(-bound.Direction.Z, cycle.MoonDirection.Z, 5);
        cycle.SetHour(12f);
        Assert.True(cycle.Apply(bound).Direction.Z > 0.55f);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(12f)]
    public void TheDeckClosesInBothDayAndNightWithoutMovingWhenTheWindChanges(float hour)
    {
        using RecordingGraphicsDevice device = new();
        ClearWeather weather = new() { DryCloudCover = 0.2f, CloudWind = Vector3f.UnitX };
        TimeOfDayLighting lighting = new(device, default, weather) { Sun = AuthoredAt(12f) };
        lighting.ResetForLevel(null, hour);
        float clear = lighting.CycleSun().Colour.X;
        var sky = lighting.FrameNightSky();
        Assert.Equal(0.2f, sky.CloudCover, 5);
        Assert.Equal(hour == 0f, sky.MoonHoldsLight);
        weather.WeatherFalls = true;
        weather.WeatherIntensity = 0.5f;
        weather.Milliseconds = 500;
        sky = lighting.FrameNightSky();
        Assert.InRange(sky.CloudCover, 0.21f, 0.99f);
        Assert.True(sky.CloudDrift.X > 0f);
        weather.CloudWind = Vector3f.UnitY;
        weather.WeatherIntensity = 1f;
        Assert.Equal(sky.CloudDrift, lighting.FrameNightSky().CloudDrift);
        Assert.Equal(1f, lighting.FrameNightSky().CloudCover);
        Assert.True(lighting.CycleSun().Colour.X < clear);
        weather.WeatherIntensity = 0f;
        Assert.Equal(0.2f, lighting.FrameNightSky().CloudCover, 5);
        lighting.ResetForLevel(null, hour);
        Assert.Equal(Vector3f.Zero, lighting.FrameNightSky().CloudDrift);
    }

    [Fact]
    public void CampaignTwilightLightsExteriorMissionsOnlyAndFadesByMidnight()
    {
        var presets = FogPresets.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "fog-presets.json"));
        using RecordingGraphicsDevice device = new();
        var weather = new ClearWeather();
        var lighting = new TimeOfDayLighting(device, default, weather) { Sun = AuthoredAt(12f) };
        for (int mission = 1; mission <= 14; mission++)
        {
            var look = presets.LookFor(mission);
            weather.DryCloudCover = look.CloudCover ?? 0f;
            lighting.Sunless = mission == 14;
            lighting.ResetForLevel(null, 19.6f, look);
            lighting.CycleSun();
            float scale = look.TwilightScale ?? 1f;
            float fill = lighting.FrameNightSky(look.DuskGlow ?? 0f, scale).TwilightRadiance;
            Assert.Equal(!lighting.Sunless, fill > 0f);
            if (lighting.Sunless)
            {
                // The original lightmap is only fill behind the live fixtures.
                Assert.InRange(look.SunlessBakeScale ?? 1f, 0f, 1f);
                Assert.True((look.ExposureStops ?? 0f) <= 0f);
            }

            lighting.DayNight.SetHour(0);
            lighting.CycleSun();
            Assert.Equal(0f, lighting.FrameNightSky(look.DuskGlow ?? 0f, scale).TwilightRadiance);
        }
    }

    [Fact]
    public void NuclearInfiltrationOpensAtRedDuskWithTheGuardsStillOnNightLighting()
    {
        FogPresets presets = FogPresets.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "fog-presets.json"));
        MissionLook look = presets.LookFor(13);
        using RecordingGraphicsDevice device = new();
        ClearWeather weather = new() { DryCloudCover = look.CloudCover ?? 0f };
        TimeOfDayLighting lighting = new(device, default, weather)
        {
            // The station's authored light, 18 degrees above the horizon.
            Sun = AuthoredAt(12f) with { Direction = new Vector3f(0.19773515f, -0.9302739f, 0.30901673f) },
        };
        DeferredLighting level = new(Vector3f.Zero, 1f, new AuthoredNight(24f, Vector3f.One, Vector3f.One));
        lighting.ResetForLevel(level, -1f, look);
        lighting.CycleSun();
        Assert.True(lighting.DayNight.Nightfall >= 0.5f);
        Assert.True(lighting.FrameNightSky(look.DuskGlow ?? 0f).DuskGlow > 0.9f);
        // The last glow sits over the far roofs along the approach.
        Vector3f sun = lighting.DayNight.SunDirection;
        Assert.InRange(sun.X, 0.8f, 0.95f);
        Assert.InRange(sun.Y, -0.6f, -0.35f);
        lighting.ResetForLevel(level, -1f, look);
        lighting.CycleSun();
        Assert.Equal(sun, lighting.DayNight.SunDirection);
        Assert.Null(presets.LookFor(13, "igi2").DuskGlow);
        Assert.Null(presets.LookFor(13, "igi2").SunYawDegrees);
    }

    [Fact]
    public void RedTwilightRequiresTheMissionLookALowSunAndGapsInTheClouds()
    {
        using RecordingGraphicsDevice device = new();
        ClearWeather weather = new() { DryCloudCover = 0.52f };
        TimeOfDayLighting lighting = new(device, default, weather) { Sun = AuthoredAt(12f) };
        lighting.ResetForLevel(null, 18.4f);
        lighting.CycleSun();
        Assert.Equal(0f, lighting.FrameNightSky().DuskGlow);
        Assert.True(lighting.FrameNightSky(1f).DuskGlow > 0.9f);
        weather.WeatherFalls = true;
        weather.WeatherIntensity = 1f;
        Assert.Equal(0f, lighting.FrameNightSky(1f).DuskGlow);
        weather.WeatherFalls = false;
        lighting.ResetForLevel(null, 12f);
        lighting.CycleSun();
        Assert.Equal(0f, lighting.FrameNightSky(1f).DuskGlow);
        lighting.ResetForLevel(null, 0f);
        lighting.CycleSun();
        Assert.Equal(0f, lighting.FrameNightSky(1f).DuskGlow);
    }

    private sealed class ClearWeather : ITimeOfDayHost
    {
        public bool TitleAuthorsAmbient => true;
        public bool WeatherFalls { get; set; }
        public float WeatherIntensity { get; set; }
        public float DryCloudCover { get; set; }
        public Vector3f CloudWind { get; set; }
        public float BlizzardOvercast => 0f;
        public int Milliseconds { get; set; }
    }

    private static DirectionalLightSettings AuthoredAt(float hour)
    {
        // A mid-afternoon sun, low in the west, so noon and the authored hour disagree plainly.
        Vector3f direction = new(-0.55f, 0.35f, 0.76f);
        direction /= direction.Length;
        return new DirectionalLightSettings(
            direction,
            new Vector3f(1f, 0.95f, 0.85f),
            new Vector3f(0.2f, 0.22f, 0.25f),
            Beta: 0f,
            Gamma: 0f,
            TimeOfDay: hour,
            Intensity: 18f,
            AffectsTerrain: true,
            AffectsObjects: true);
    }

    [Fact]
    public void ALevelOpensOnItsOwnAuthoredSun()
    {
        DirectionalLightSettings authored = AuthoredAt(15.5f);
        var cycle = new DayNightCycle();

        cycle.ResetForLevel(authored);
        DirectionalLightSettings applied = cycle.Apply(authored);

        Assert.Equal(15.5f, cycle.TimeHours, 4);
        Assert.Equal(authored.Direction.X, applied.Direction.X, 3);
        Assert.Equal(authored.Direction.Y, applied.Direction.Y, 3);
        Assert.Equal(authored.Direction.Z, applied.Direction.Z, 3);
    }

    [Fact]
    public void AFixedNoonIsNotTheAuthoredSunForAnAfternoonLevel()
    {
        // The reason the reset keys on the level's hour: the arc only passes through the authored
        // direction at the authored hour.
        DirectionalLightSettings authored = AuthoredAt(15.5f);
        var cycle = new DayNightCycle();

        cycle.Reset(12f);
        DirectionalLightSettings applied = cycle.Apply(authored);

        float dot = (applied.Direction.X * authored.Direction.X)
            + (applied.Direction.Y * authored.Direction.Y)
            + (applied.Direction.Z * authored.Direction.Z);
        Assert.True(dot < 0.999f, $"noon should not reproduce a 15:30 sun, but the directions agree to {dot:F4}");
    }

    [Fact]
    public void AnExplicitHourWinsOverTheAuthoredOne()
    {
        var cycle = new DayNightCycle();
        cycle.ResetForLevel(AuthoredAt(15.5f), overrideHours: 22f);
        Assert.Equal(22f, cycle.TimeHours, 4);
    }

    /// <summary>A minute of play, at the day lengths r_day_length spans: a minute, the default, half a day.</summary>
    [Theory]
    [InlineData(60f)]
    [InlineData(2400f)]
    [InlineData(43200f)]
    public void TheAutomaticCycleAdvancesTheClockAtWhateverRateItIsGiven(float secondsPerDay)
    {
        var cycle = new DayNightCycle();
        var keyboard = new KeyboardState();
        cycle.Reset(12f);

        // The rate is the player's, so what is fixed is not a number of hours but the relationship: a
        // minute of play is a minute's worth of whatever a day has been set to cost.
        const float playSeconds = 60f;
        float step = secondsPerDay / DayNightCycle.AutomaticTicksPerDay;

        // Counted rather than accumulated towards a float total: at the fast end this is 3600 passes of a
        // sixtieth of a second, and summing that in single precision lands a hair under a minute and buys
        // one extra pass -- which is a whole tick of sky, and a test failing on its own arithmetic.
        int passes = (int)MathF.Round(playSeconds / step);

        for (int i = 0; i < passes; i++)
        {
            cycle.Update(keyboard, step, secondsPerDay);
        }

        float expected = (12f + (24f * (passes * step / secondsPerDay))) % 24f;
        Assert.Equal(expected, cycle.TimeHours, 3);
    }

    [Fact]
    public void ADayLengthOfNoughtIsTheClockStandingStill()
    {
        // How the caller says "time is not passing" -- a menu, a paused mission -- without a second flag
        // that could disagree with the rate beside it.
        var cycle = new DayNightCycle();
        var keyboard = new KeyboardState();
        cycle.Reset(15.5f);

        for (int i = 0; i < 600; i++)
        {
            cycle.Update(keyboard, 1f, automaticSecondsPerDay: 0f);
        }

        Assert.Equal(15.5f, cycle.TimeHours, 4);
    }

    [Theory]
    [InlineData(1f / 240f)]
    [InlineData(1f / 30f)]
    [InlineData(0.25f)]
    [InlineData(2f)]
    public void TheSameMinuteOfPlayIsTheSameMuchDayAtAnyFrameRate(float passSeconds)
    {
        // The clock moves in whole ticks, so a pass shorter than one has to BANK its seconds rather than
        // drop them -- otherwise a fast machine would run a slower day than a slow one, which is the bug
        // this shape of clock invites. Checked as the property it actually is: a minute of play is a
        // minute's worth of sky however the minute was cut up, to within the one tick still banked at the
        // end. Comparing two clocks outright would NOT do it -- one of them legitimately holds unspent
        // seconds -- and that is exactly the mistake this test was written as first.
        const float secondsPerDay = 2400f;
        const float playSeconds = 60f;

        var cycle = new DayNightCycle();
        var keyboard = new KeyboardState();
        cycle.Reset(12f);

        int passes = (int)MathF.Round(playSeconds / passSeconds);

        for (int i = 0; i < passes; i++)
        {
            cycle.Update(keyboard, passSeconds, secondsPerDay);
        }

        float expected = 12f + (24f * (passes * passSeconds / secondsPerDay));
        float step = secondsPerDay / DayNightCycle.AutomaticTicksPerDay;
        float tolerance = 24f * ((step + passSeconds) / secondsPerDay);

        Assert.True(
            MathF.Abs(cycle.TimeHours - expected) <= tolerance,
            $"a minute of play in {passSeconds:F4}s passes reached {cycle.TimeHours:F5}h, not {expected:F5}h "
                + $"(tolerance {tolerance:F5}h): the ticking is losing or inventing time at this frame rate");
    }

    [Fact]
    public void NightfallIsNoughtUnderTheAuthoredMiddaySunAndOneAtMidnight()
    {
        // What the exposure reads to know how much brightness to take off. Midday must give back exactly
        // nothing, or a level nobody has scrubbed would open darker than its authors lit it.
        DirectionalLightSettings authored = AuthoredAt(12f);
        var cycle = new DayNightCycle();

        cycle.ResetForLevel(authored);
        cycle.Apply(authored);
        Assert.Equal(0f, cycle.Nightfall, 4);

        cycle.Reset(0f);
        cycle.Apply(authored);
        Assert.Equal(1f, cycle.Nightfall, 4);
    }

    [Fact]
    public void NightfallComesOnThroughDuskRatherThanAtAMoment()
    {
        // The half of the ask the endpoints cannot show: between the two it has to move, and only ever
        // one way, so the picture darkens into the night and lightens back out of it.
        DirectionalLightSettings authored = AuthoredAt(12f);
        var cycle = new DayNightCycle();

        float previous = -1f;
        bool moved = false;

        for (float hour = 12f; hour <= 24f; hour += 0.5f)
        {
            cycle.Reset(hour % 24f);
            cycle.Apply(authored);

            Assert.True(
                cycle.Nightfall >= previous - 1e-5f,
                $"nightfall fell back from {previous:F4} to {cycle.Nightfall:F4} at {hour:F1}h");

            moved |= cycle.Nightfall is > 0.01f and < 0.99f;
            previous = cycle.Nightfall;
        }

        Assert.True(moved, "nightfall never took an intermediate value: the transition is a step, not a fade");
    }

    [Fact]
    public void ALevelWithNoUsableHourOpensAtNoon()
    {
        var cycle = new DayNightCycle();

        cycle.ResetForLevel(null);
        Assert.Equal(12f, cycle.TimeHours, 4);

        cycle.ResetForLevel(AuthoredAt(0f));
        Assert.Equal(12f, cycle.TimeHours, 4);
    }

    [Fact]
    public void TheMoonStandsOppositeTheSun()
    {
        DirectionalLightSettings authored = AuthoredAt(12f);
        var cycle = new DayNightCycle();

        cycle.Reset(15f);
        DirectionalLightSettings applied = cycle.Apply(authored);

        Assert.Equal(-applied.Direction.X, cycle.MoonDirection.X, 4);
        Assert.Equal(-applied.Direction.Y, cycle.MoonDirection.Y, 4);
        Assert.Equal(-applied.Direction.Z, cycle.MoonDirection.Z, 4);
    }

    [Fact]
    public void TheStarsComeOutOnlyOnceTheSunIsWellDown()
    {
        DirectionalLightSettings authored = AuthoredAt(12f);
        var cycle = new DayNightCycle();

        cycle.Reset(12f);
        cycle.Apply(authored);
        Assert.Equal(0f, cycle.StarVisibility);

        cycle.Reset(0f);
        cycle.Apply(authored);
        Assert.Equal(1f, cycle.StarVisibility);
    }

    [Fact]
    public void DuskAndDawnNeverPassThroughTotalDarkness()
    {
        // A full moon rises as the sun sets, so between day and night the light hands over rather than
        // going out. It used to go out: the sun faded to nothing just under the horizon and only then did
        // the moon begin to rise, which left every dusk and dawn a stretch with no light and no sky at all.
        //
        // Measured as the direct light and the fill together, because that is what the ground gets: with
        // both sun and moon on the horizon the direct light is honestly dim, and the twilight sky carries
        // the scene. Together they must never fall under a moonlit night's.
        DirectionalLightSettings authored = AuthoredAt(12f);
        var cycle = new DayNightCycle();
        float floor = Luminance(DayNightCycle.DefaultNightColour) + Luminance(DayNightCycle.DefaultNightAmbient);

        for (float hour = 0f; hour < 24f; hour += 0.01f)
        {
            cycle.Reset(hour);
            DirectionalLightSettings applied = cycle.Apply(authored);
            float lit = Luminance(applied.Colour) + Luminance(applied.Ambient);

            Assert.True(
                lit >= floor * 0.999f,
                $"At {hour:0.00} h the light and fill are {lit:0.#####}, under a moonlit night's {floor:0.#####}.");
        }
    }

    /// <summary>The sun's height asked for on its own is the height the frame lights with.</summary>
    /// <remarks>
    /// The lamps' photocells read it from outside the frame, before the sun has been applied. If the two
    /// answers drifted apart, a lamp would come on under a sky the picture still shows as daylight.
    /// </remarks>
    [Fact]
    public void TheSunsHeightOnItsOwnIsTheHeightTheFrameLightsWith()
    {
        DirectionalLightSettings authored = AuthoredAt(15.5f);
        var cycle = new DayNightCycle();

        for (float hour = 0f; hour < 24f; hour += 0.25f)
        {
            // Re-oriented as well, since the photocells must see the sun the player has turned.
            cycle.Reset(hour);
            cycle.RotateAxis(2, 0.4f);
            float asked = cycle.SunSine(authored);
            cycle.Apply(authored);

            Assert.Equal(cycle.SunDirection.Z, asked, 5);
        }
    }

    /// <summary>A level's opening hour is marked as one; the clock being scrubbed or reset by key is not.</summary>
    [Fact]
    public void OnlyALevelsOpeningMovesTheEpoch()
    {
        var cycle = new DayNightCycle();
        int before = cycle.LevelEpoch;

        cycle.Reset(6f);
        Assert.Equal(before, cycle.LevelEpoch);

        cycle.ResetForLevel(AuthoredAt(15.5f));
        Assert.Equal(before + 1, cycle.LevelEpoch);
    }

    private static float Luminance(Vector3f c) => (0.2126f * c.X) + (0.7152f * c.Y) + (0.0722f * c.Z);
}
