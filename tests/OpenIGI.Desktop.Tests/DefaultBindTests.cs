using OpenIGI.Core.Configuration;
using OpenIGI.Game;
using OpenIGI.Host.Configuration;
using OpenIGI.Rendering;
using Xunit;

namespace OpenIGI.Desktop.Tests;

/// <summary>Guards the one rule the default key bindings have to keep.</summary>
[Collection(nameof(KeyLayoutCVars))]
public sealed class DefaultBindTests
{
    /// <summary>
    /// A key the game binds for itself must not write a setting the game saves.
    /// </summary>
    /// <remarks>
    /// <para>
    /// These keys exist to flip between two implementations while looking at the same frame. If the
    /// setting behind one is archived, that flip is written into <c>settings.cfg</c> and silently becomes
    /// what the game starts as — which is not something anybody pressing a key to compare two pictures
    /// has agreed to.
    /// </para>
    /// <para>
    /// It happened. <c>r_rt</c> was archived while F6 toggled it: comparing the hardware and software
    /// trace once left the software path in the settings file, the next launch came up on it, the
    /// graphics preset read as Custom because a managed value no longer matched, and the picture was
    /// quietly worse with nothing on screen explaining why. The report was "my ultra preset looks bad and
    /// I think something overrode my settings", and it took a diff of the saved file against a freshly
    /// applied Ultra to find. This is that diff, made automatic.
    /// </para>
    /// </remarks>
    [Fact]
    public void NoDefaultBindTogglesASavedSetting()
    {
        // Forces the render variables to register, so the registry can be asked about them.
        _ = LightingCVars.Lighting;

        // And the gameplay ones, which live in another assembly and another static constructor: the
        // third-person view is bound by default, so the rule below has to be able to see it.
        _ = GameplayCVars.ThirdPerson;

        List<string> archived = [];
        foreach ((string key, string statement) in DefaultBinds.All)
        {
            if (DefaultBinds.ToggledVariable(statement) is not { } name)
            {
                continue;
            }

            Assert.True(
                CVarRegistry.Default.TryGet(name, out ICVar? variable) && variable is not null,
                $"The default bind on {key} toggles {name}, which is not a variable that exists.");

            if (variable.Flags.HasFlag(CVarOptions.Archive))
            {
                archived.Add($"{key} -> {name}");
            }
        }

        Assert.True(
            archived.Count == 0,
            "These keys are bound by default to settings the game saves, so pressing one to compare two "
                + "pictures decides what the game starts as next time: " + string.Join(", ", archived));
    }

    /// <summary>Every default bind names a distinct key, so none of them quietly loses to another.</summary>
    [Fact]
    public void DefaultBindsDoNotCollide()
    {
        HashSet<string> keys = [];
        foreach ((string key, _) in DefaultBinds.All)
        {
            Assert.True(keys.Add(key), $"Two default binds claim {key}; only the first would ever apply.");
        }
    }

    /// <summary>A statement the player moved to another key is not given its old key back at the next start.</summary>
    [Fact]
    public void AStatementMovedToAnotherKeyKeepsOnlyThatKey()
    {
        ConsoleSystem console = new(new CVarRegistry());
        DefaultBinds.Apply(console);
        Assert.Equal("p", DefaultBinds.KeyOf(console.Binds, "toggle g_thirdperson"));

        DefaultBinds.Rebind(console, "toggle g_thirdperson", "o");
        Assert.False(console.Binds.ContainsKey("p"));

        // The next start: the saved binds are there, then the defaults are offered.
        DefaultBinds.Apply(console);
        Assert.Equal("o", DefaultBinds.KeyOf(console.Binds, "toggle g_thirdperson"));
        Assert.False(console.Binds.ContainsKey("p"));
    }

    [Fact]
    public void GroundCyclesIndependentlyAndRespectsAnExistingCommaBind()
    {
        ConsoleSystem console = new(new CVarRegistry());
        BuiltInConsoleCommands.Register(console);
        var ground = CVar.Int("r_ground", 1, 0, 2, registry: console.Variables);
        DefaultBinds.Apply(console);
        string key = Input.BindKeyNames.NameOf(Input.KeyCode.Comma);
        foreach (int expected in new[] { 2, 0, 1 })
        {
            Assert.True(console.ExecuteBind(key));
            Assert.Equal(expected, ground.Value);
        }

        console.SetBind(key, "inspect");
        DefaultBinds.Apply(console);
        Assert.Equal("inspect", console.Binds[key]);
    }

    [Fact]
    public void BackslashTogglesPbrWithoutChangingHdOverrides()
    {
        ConsoleSystem console = new(new CVarRegistry());
        BuiltInConsoleCommands.Register(console);
        BoolCVar pbr = CVar.Bool("r_pbr", true, registry: console.Variables);
        BoolCVar hd = CVar.Bool("r_overrides", true, registry: console.Variables);
        DefaultBinds.Apply(console);
        Assert.Contains(DefaultBinds.Listed, row => row.Statement == DefaultBinds.TogglePbr);
        string key = Input.BindKeyNames.NameOf(Input.KeyCode.Backslash);
        Assert.True(console.ExecuteBind(key));
        Assert.False(pbr.Value);
        Assert.True(hd.Value);
        Assert.True(console.ExecuteBind(key));
        Assert.True(pbr.Value);
        Assert.True(hd.Value);
    }

    [Fact]
    public void ExistingPbrProfilesKeepTheirKeysAndCanRebindInControls()
    {
        ConsoleSystem console = new(new CVarRegistry());
        console.SetBind("scrolllock", DefaultBinds.TogglePbr);
        KeyLayoutCVars.Revision.Value = 1;
        DefaultBinds.Apply(console);
        Assert.Equal(DefaultBinds.CurrentRevision, KeyLayoutCVars.Revision.Value);
        Assert.Equal(DefaultBinds.TogglePbr, console.Binds["backslash"]);
        Assert.Equal(DefaultBinds.TogglePbr, console.Binds["scrolllock"]);
        DefaultBinds.Rebind(console, DefaultBinds.TogglePbr, "o");
        DefaultBinds.Apply(console);
        Assert.Equal("o", DefaultBinds.KeyOf(console.Binds, DefaultBinds.TogglePbr));
        Assert.False(console.Binds.ContainsKey("backslash"));
        Assert.False(console.Binds.ContainsKey("scrolllock"));

        DefaultBinds.Rebind(console, DefaultBinds.TogglePbr, "scrolllock");
        DefaultBinds.Apply(console);
        Assert.False(console.Binds.ContainsKey("backslash"));
        console.SetBind("backslash", "inspect");
        DefaultBinds.Apply(console);
        Assert.Equal("inspect", console.Binds["backslash"]);
    }

    [Fact]
    public void InspectionIsRebindableWithoutTakingThePerspectiveKey()
    {
        ConsoleSystem console = new(new CVarRegistry());
        DefaultBinds.Apply(console);
        Assert.Equal("period", DefaultBinds.KeyOf(console.Binds, "inspect"));
        Assert.Contains(DefaultBinds.Listed, row => row.Statement == "inspect");
        DefaultBinds.Rebind(console, "inspect", "comma");
        DefaultBinds.Apply(console);
        Assert.Equal("comma", DefaultBinds.KeyOf(console.Binds, "inspect"));
        Assert.False(console.Binds.ContainsKey("period"));
        Assert.Equal("p", DefaultBinds.KeyOf(console.Binds, "toggle g_thirdperson"));
    }

    /// <summary>Every row the Controls page lists is a statement a default key runs.</summary>
    [Fact]
    public void EveryListedStatementHasADefaultKey()
    {
        foreach ((string statement, _) in DefaultBinds.Listed)
        {
            Assert.Contains(DefaultBinds.All, bind => bind.Statement == statement);
        }
    }
}
