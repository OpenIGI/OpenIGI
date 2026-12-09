using OpenIGI.Core.Configuration;
using OpenIGI.Core.Configuration.Presets;
using Xunit;

namespace OpenIGI.Core.Tests.Configuration;

/// <summary>
/// A preset retuned after players saved on it (<see cref="GraphicsPresetRegistry.CatchUp"/>): the settings file holds only what
/// differs from the defaults, so the old value comes back from it unless the preset is caught up.
/// </summary>
public sealed class RetunedPresetTests
{
    /// <summary>Saved on High as it was: the next start is High as it is, and reads as High.</summary>
    [Fact]
    public void A_player_on_the_preset_as_it_was_is_moved_onto_it_as_it_is()
    {
        Setup s = StartFrom("t_quality 2");

        Assert.Equal(GraphicsPreset.High, s.Presets.CatchUp());
        Assert.Equal("2", s.Cadence.ValueText);
        Assert.Equal("1", s.History.ValueText);
        Assert.Equal(GraphicsPreset.High, s.Presets.Detect());
    }

    /// <summary>Saved on Enhanced as it was, which only one of the retunes touched: Enhanced as it is.</summary>
    [Fact]
    public void Each_preset_catches_up_on_its_own_retunes()
    {
        Setup s = StartFrom("t_quality 1", "t_cadence 2");

        Assert.Equal(GraphicsPreset.Enhanced, s.Presets.CatchUp());
        Assert.Equal("1", s.History.ValueText);
        Assert.Equal(GraphicsPreset.Enhanced, s.Presets.Detect());
    }

    /// <summary>A player who changed a setting the preset sets is Custom, and keeps every value as they had it.</summary>
    [Fact]
    public void A_player_who_changed_a_setting_keeps_their_own()
    {
        Setup s = StartFrom("t_quality 2", "t_sharp 0");

        Assert.Equal(GraphicsPreset.Custom, s.Presets.CatchUp());
        Assert.Equal("1", s.Cadence.ValueText);
        Assert.Equal("0", s.History.ValueText);
        Assert.Equal(GraphicsPreset.Custom, s.Presets.Detect());
    }

    /// <summary>Settings that already match a preset as it is are left as they are.</summary>
    [Fact]
    public void A_preset_as_it_is_is_not_applied_again()
    {
        Setup s = StartFrom("t_quality 3", "t_cadence 2", "t_history 0");

        Assert.Equal(GraphicsPreset.Custom, s.Presets.CatchUp());
        Assert.Equal(GraphicsPreset.Ultra, s.Presets.Detect());
    }

    /// <summary>A locked build applies its preset at every start; there is nothing to catch up.</summary>
    [Fact]
    public void A_locked_build_is_not_caught_up()
    {
        Setup s = StartFrom();
        s.Presets.Lock(GraphicsPreset.Vanilla);
        s.Quality.Value = 2;

        Assert.Equal(GraphicsPreset.Custom, s.Presets.CatchUp());
        Assert.Equal("1", s.Cadence.ValueText);
    }

    // Shaped like the retune it was written for: High's cadence 1 -> 2, and history 0 -> 1 at Enhanced and High. The
    // defaults are the old values, so a file saved on the old High holds only the variables the defaults do not.
    private static Setup StartFrom(params string[] savedLines)
    {
        CVarRegistry variables = new();
        GraphicsPresetRegistry presets = new();
        NumericCVar<int> quality = presets.Define(
            CVar.Int("t_quality", 1, 0, 3, CVarOptions.Archive, registry: variables), "0", "1", "2", "3");
        NumericCVar<int> sharp = presets.Define(
            CVar.Int("t_sharp", 1, 0, 1, CVarOptions.Archive, registry: variables), "1", "1", "1", "1");
        NumericCVar<int> cadence = presets.Define(
            CVar.Int("t_cadence", 1, 1, 4, CVarOptions.Archive, registry: variables),
            "1",
            "2",
            "2",
            "2",
            formerly: [new(GraphicsPreset.High, "1")]);
        NumericCVar<int> history = presets.Define(
            CVar.Int("t_history", 0, 0, 2, CVarOptions.Archive, registry: variables),
            "0",
            "1",
            "1",
            "0",
            formerly: [new(GraphicsPreset.Enhanced, "0"), new(GraphicsPreset.High, "0")]);

        ConsoleSystem console = new(variables);
        foreach (string line in savedLines)
        {
            console.Execute(line);
        }

        return new Setup(presets, quality, cadence, history);
    }

    private sealed record Setup(
        GraphicsPresetRegistry Presets,
        NumericCVar<int> Quality,
        NumericCVar<int> Cadence,
        NumericCVar<int> History);
}
