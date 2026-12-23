using OpenIGI.Engine.Tasks;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Presentation.Tests;

public sealed class LevelWeatherTests
{
    [Fact]
    public void An_active_weather_that_is_not_rain_is_snow()
    {
        LevelWeather weather = LevelWeather.Read(WeatherLevels.Build(WeatherLevels.RainEffect("FALSE", 50f, 20f, "TRUE", 0.06f)).Root);

        Assert.True(weather.Authored);
        Assert.True(weather.Snows);
        Assert.True(weather.Falls(WeatherKind.Snow, enabled: true, WeatherKind.Snow, force: false));
    }

    [Fact]
    public void Active_rain_is_not_snow()
    {
        LevelWeather weather = LevelWeather.Read(WeatherLevels.Build(WeatherLevels.RainEffect("TRUE", 50f, 20f, "TRUE", 0.13f)).Root);

        Assert.True(weather.Authored);
        Assert.False(weather.Snows);
    }

    [Fact]
    public void A_level_without_a_weather_task_has_none_unless_it_is_forced()
    {
        LevelWeather weather = LevelWeather.Read(WeatherLevels.Build().Root);

        Assert.False(weather.Authored);
        Assert.False(weather.Falls(WeatherKind.Snow, enabled: true, WeatherKind.Snow, force: false));
        Assert.True(weather.Falls(WeatherKind.Snow, enabled: true, WeatherKind.Snow, force: true));
    }

    [Fact]
    public void Fully_enclosed_levels_stay_dry_when_weather_is_forced_or_authored()
    {
        foreach (WeatherKind kind in new[] { WeatherKind.Rain, WeatherKind.Snow })
        {
            LevelWeather weather = new(Authored: true, Rain: kind == WeatherKind.Rain);
            Assert.False(default(LevelWeather).Falls(kind, true, kind, force: true, enclosed: true));
            Assert.False(weather.Falls(kind, true, kind, force: true, enclosed: true));
            Assert.False(weather.Falls(kind, true, kind, force: false, enclosed: true));
            Assert.True(weather.Falls(kind, true, kind, force: false, enclosed: false));
            Assert.True(default(LevelWeather).Falls(kind, true, kind, force: true, enclosed: false));
        }
    }

    [Fact]
    public void The_players_settings_switch_the_snow_off_and_on()
    {
        LevelWeather weather = LevelWeather.Read(WeatherLevels.Build(WeatherLevels.RainEffect("FALSE", 50f, 20f, "TRUE", 0.06f)).Root);

        Assert.False(weather.Falls(WeatherKind.Snow, enabled: true, WeatherKind.Rain, force: false));
        Assert.False(weather.Falls(WeatherKind.Snow, enabled: false, WeatherKind.Snow, force: true));
        Assert.True(weather.Falls(WeatherKind.Snow, enabled: true, WeatherKind.Snow, force: false));
    }

    [RequiresGameDataFact]
    public void The_retail_snow_levels_snow()
    {
        string missionsRoot = Path.Combine(GameData.RequireRoot(), "MISSIONS");
        foreach (string level in new[] { "level7", "level12" })
        {
            TaskTree tree = WeatherLevels.Load(Path.Combine(missionsRoot, "location0", level, "objects.qvm"));

            Assert.True(LevelWeather.Read(tree.Root).Snows, $"{level} does not snow.");
        }
    }

    [Fact]
    public void The_weather_task_is_found_under_the_level_root()
    {
        TaskTree tree = WeatherLevels.Build(WeatherLevels.RainEffect("TRUE", 9.0f, 3.0f, "TRUE", 0.5f));

        GameTask? found = LevelWeather.FindRainEffect(tree.Root);

        Assert.NotNull(found);
        Assert.Equal("RainEffect", found.Type.Name);
    }

    [Theory]
    [InlineData("TRUE", "TRUE", true, false)]
    [InlineData("FALSE", "TRUE", false, true)]
    [InlineData("TRUE", "FALSE", false, false)]
    public void A_level_rains_or_snows_only_where_its_weather_is_active(string isRain, string isActive, bool rains, bool snows)
    {
        LevelWeather weather = LevelWeather.Read(WeatherLevels.Build(WeatherLevels.RainEffect(isRain, 10f, 2f, isActive, 0.5f)).Root);

        Assert.Equal(rains, weather.Rains);
        Assert.Equal(snows, weather.Snows);
    }

    [RequiresGameDataFact]
    public void The_retail_rain_levels_rain()
    {
        string missionsRoot = Path.Combine(GameData.RequireRoot(), "MISSIONS");
        foreach (string level in new[] { "level3", "level9", "level10" })
        {
            TaskTree tree = WeatherLevels.Load(Path.Combine(missionsRoot, "location0", level, "objects.qvm"));

            Assert.True(LevelWeather.Read(tree.Root).Rains, $"{level} does not rain.");
        }
    }

    [Theory]
    [InlineData("TRUE", true)]
    [InlineData("true", true)]
    [InlineData("True", true)]
    [InlineData("1", true)]
    [InlineData("2", true)]
    [InlineData("\"TRUE\"", true)]
    [InlineData("FALSE", false)]
    [InlineData("false", false)]
    [InlineData("0", false)]
    [InlineData("\"FALSE\"", false)]
    [InlineData("", false)]
    [InlineData("banana", false)]
    public void A_flag_is_read_in_every_retail_spelling(string text, bool expected)
    {
        Assert.Equal(expected, LevelWeather.IsTrueText(text));
    }
}
