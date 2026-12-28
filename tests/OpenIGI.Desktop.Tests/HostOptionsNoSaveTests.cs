using OpenIGI.Host.Configuration;
using Xunit;

namespace OpenIGI.Desktop.Tests;

/// <summary><c>-nosave</c>: a run that writes nothing of the player's own, profiles or settings.</summary>
public sealed class HostOptionsNoSaveTests
{
    [Fact]
    public void An_ordinary_run_saves_the_players_files()
    {
        HostOptions options = HostOptions.Parse(["-mission", "11"]);
        Assert.False(options.NoSave);
        Assert.True(options.SavesUserFiles);
    }

    [Fact]
    public void Nosave_keeps_the_players_files_as_they_were()
    {
        HostOptions options = HostOptions.Parse(["-mission", "11", "-lockstep", "-nosave"]);
        Assert.True(options.NoSave);
        Assert.False(options.SavesUserFiles);
    }

    [Fact]
    public void A_lockstep_run_neither_reads_nor_writes_the_players_profiles()
    {
        HostOptions options = HostOptions.Parse(["-mission", "1", "-lockstep"]);
        Assert.False(options.ReadsUserProfiles);
        Assert.False(options.SavesUserFiles);
        Assert.True(HostOptions.Parse(["-mission", "1"]).ReadsUserProfiles);
    }

    [Fact]
    public void Lockstep_only_plays_editor_files_supplied_as_content()
    {
        string files = Path.Combine(Path.GetTempPath(), "openigi-edited-level");
        HostOptions capture = HostOptions.Parse(["-mission", "6", "-lockstep", "-content", files]);

        Assert.False(capture.ReadsDefaultEditorProject);
        Assert.Equal(files, Assert.Single(capture.ContentDirectories));
        Assert.True(HostOptions.Parse(["-mission", "6", "-nosave"]).ReadsDefaultEditorProject);
    }

    [Fact]
    public void Player_services_are_only_used_by_an_interactive_run_with_persistence()
    {
        HostOptions ordinary = HostOptions.Parse(["-mission", "1"]);
        Assert.True(ordinary.UsesPlayerServices);
        Assert.False((ordinary with { SimulationOnly = true }).UsesPlayerServices);
        Assert.False((ordinary with { NoSave = true }).UsesPlayerServices);
        Assert.False((ordinary with { Lockstep = true }).UsesPlayerServices);
    }

    [Fact]
    public void A_benchmark_saves_nothing_either()
    {
        HostOptions options = HostOptions.Parse(["-benchmark", Path.Combine(Path.GetTempPath(), "openigi-nosave-bench.json")]);
        Assert.False(options.NoSave);
        Assert.False(options.SavesUserFiles);
    }
}
