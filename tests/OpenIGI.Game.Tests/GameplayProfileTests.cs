using OpenIGI.Core.Configuration;
using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Core.Titles;
using OpenIGI.Game.Ai;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>
/// Pins the vanilla gameplay profile.
/// </summary>
/// <remarks>
/// <para>
/// "Vanilla restores the original" is a promise, and a promise nothing asserts is a comment. The
/// remaster track's whole contract is that <c>-vanilla</c> gives back the 2000 build, and for the
/// gameplay layer that means the retail death animations and no simulated bodies.
/// </para>
/// <para>
/// These variables are process-wide <c>static readonly</c> singletons, so the isolation has to be manual
/// — the same arrangement <c>AudioProfileTests</c> uses.
/// </para>
/// </remarks>
[Collection(ExperienceSettings.Name)]
public sealed class GameplayProfileTests : IDisposable
{
    private readonly ExperiencePreset _preset = GameplayCVars.Preset.Value;
    private readonly float _force = GameplayCVars.RagdollForce.Value;
    private readonly int _substeps = GameplayCVars.RagdollSubsteps.Value;

    // Every value an experience writes, for putting back: applying one reaches all of them.
    private readonly (ICVar Variable, string Value)[] _managed =
        [.. ExperiencePresetRegistry.Default.Managed.Select(static variable => (variable, variable.ValueText))];

    [Theory]
    [InlineData(ExperiencePreset.Vanilla, AiModel.Classic, Igi2PlayerMovement.Igi2, Igi2Loadout.Original)]
    [InlineData(ExperiencePreset.Enhanced, AiModel.Modern, Igi2PlayerMovement.Igi1, Igi2Loadout.Tactical)]
    public void One_preset_reaches_both_title_defaults_and_existing_mod_fields(
        ExperiencePreset preset, AiModel mind, Igi2PlayerMovement movement, Igi2Loadout loadout)
    {
        GameplayCVars.Apply(preset);
        Assert.Equal(mind, Igi1GameplayCVars.AiModel.Value);
        Assert.Equal(movement, Igi2GameplayCVars.Movement.Value);
        Assert.Equal(loadout, Igi2GameplayCVars.Loadout.Value);
        Assert.Same(GameplayCVars.Igi1Saves, Igi1GameplayCVars.Saves);
        Assert.Same(GameplayCVars.AiModel, Igi1GameplayCVars.AiModel);
        Assert.Same(GameplayCVars.Igi2Movement, Igi2GameplayCVars.Movement);
        Assert.Same(GameplayCVars.Igi2Loadout, Igi2GameplayCVars.Loadout);
        Assert.Same(GameplayCVars.Igi2Igi1Weight, Igi2GameplayCVars.Igi1Weight);
        Assert.Same(GameplayCVars.Igi2MovementCompare, Igi2GameplayCVars.MovementCompare);
    }

    [Fact]
    public void Both_games_register_once_with_their_own_scope_before_a_mission_opens()
    {
        Generated.CVarRegistrations.RegisterAll();
        Generated.CVarRegistrations.RegisterAll();
        AssertScope("g_ai_model", Igi1GameplayCVars.AiModel, true, false);
        AssertScope("g_lamp_damage", Igi1GameplayCVars.LampDamage, true, false);
        AssertScope("g_igi2_movement", Igi2GameplayCVars.Movement, false, true);
        AssertScope("g_igi2_loadout", Igi2GameplayCVars.Loadout, false, true);
        AssertScope("g_body_discovery", GameplayCVars.BodyDiscovery, true, true);
        Assert.False(GameTitle.Igi2.RunsHeld);
        Assert.Equal(GraphicsPreset.Vanilla, GameTitle.Igi2.GraphicsPresetHeld);

        static void AssertScope(string name, ICVar setting, bool first, bool second)
        {
            Assert.Same(setting, Assert.Single(CVarRegistry.Default.All, variable => variable.Name == name));
            Assert.Equal(first, setting.IsReadIn([GameTitle.Igi1.Id]));
            Assert.Equal(second, setting.IsReadIn([GameTitle.Igi2.Id]));
        }
    }

    /// <summary>The vanilla profile turns simulated deaths off.</summary>
    [Fact]
    public void TheVanillaProfileRestoresTheOriginalsDeathAnimations()
    {
        GameplayCVars.Apply(ExperiencePreset.Vanilla);
        Assert.False(GameplayCVars.Ragdoll.Value);
        Assert.False(GameplayCVars.CorpseImpacts.Value);
        GameplayCVars.Apply(ExperiencePreset.Enhanced);
        Assert.True(GameplayCVars.CorpseImpacts.Value);
    }

    /// <summary>The vanilla profile takes away what the original never had: saves mid-mission, and bodies that stay.</summary>
    [Fact]
    public void TheVanillaProfileTakesAwayTheRemastersAdditions()
    {
        GameplayCVars.Apply(ExperiencePreset.Enhanced);
        Assert.True(GameplayCVars.Igi1Saves.Value);
        Assert.True(GameplayCVars.LampDamage.Value);
        Assert.True(GameplayCVars.BodiesStay.Value);
        Assert.Equal(ExperiencePreset.Enhanced, ExperiencePresetRegistry.Default.Detect());

        GameplayCVars.Apply(ExperiencePreset.Vanilla);
        Assert.False(GameplayCVars.Igi1Saves.Value);
        Assert.False(GameplayCVars.LampDamage.Value);
        Assert.False(GameplayCVars.BodiesStay.Value);
        Assert.Equal(ExperiencePreset.Vanilla, ExperiencePresetRegistry.Default.Detect());

        GameplayCVars.BodiesStay.Value = true;
        Assert.Equal(ExperiencePreset.Custom, ExperiencePresetRegistry.Default.Detect());
    }

    /// <summary>Simulated deaths ship off, and are something a player turns on.</summary>
    [Fact]
    public void SimulatedDeathsAreOffByDefault()
    {
        Assert.False(GameplayCVars.Ragdoll.DefaultValue);
    }

    /// <summary>The enhanced profile leaves them as the player set them, either way.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheEnhancedProfileLeavesSimulatedDeathsAlone(bool chosen)
    {
        GameplayCVars.Ragdoll.Value = chosen;
        GameplayCVars.Apply(ExperiencePreset.Enhanced);
        Assert.Equal(chosen, GameplayCVars.Ragdoll.Value);
    }

    /// <summary>Setting the profile variable applies it, which is how <c>g_preset vanilla</c> works at all.</summary>
    [Fact]
    public void SettingThePresetAppliesIt()
    {
        GameplayCVars.Preset.Value = ExperiencePreset.Enhanced;
        GameplayCVars.Ragdoll.Value = true;
        GameplayCVars.Preset.Value = ExperiencePreset.Vanilla;
        Assert.False(GameplayCVars.Ragdoll.Value);
    }

    /// <summary>The custom profile names no values and so changes nothing.</summary>
    [Fact]
    public void TheCustomProfileChangesNothing()
    {
        GameplayCVars.Ragdoll.Value = true;
        GameplayCVars.Apply(ExperiencePreset.Custom);
        Assert.True(GameplayCVars.Ragdoll.Value);
    }

    /// <summary>The variables carry the <c>g_</c> prefix the settings screen groups its gameplay page by.</summary>
    [Fact]
    public void EveryVariableIsOnTheGameplayPage()
    {
        Assert.StartsWith("g_", GameplayCVars.Preset.Name, StringComparison.Ordinal);
        Assert.StartsWith("g_", GameplayCVars.Ragdoll.Name, StringComparison.Ordinal);
        Assert.StartsWith("g_", GameplayCVars.RagdollForce.Name, StringComparison.Ordinal);
        Assert.StartsWith("g_", GameplayCVars.RagdollSubsteps.Name, StringComparison.Ordinal);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        GameplayCVars.Preset.Value = _preset;
        foreach ((ICVar variable, string value) in _managed)
        {
            variable.TrySetText(value, out _);
        }

        GameplayCVars.RagdollForce.Value = _force;
        GameplayCVars.RagdollSubsteps.Value = _substeps;
    }
}
