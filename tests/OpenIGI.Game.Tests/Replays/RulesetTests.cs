using OpenIGI.Core.Configuration;
using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Game.Modifiers;
using OpenIGI.Game.Multiplayer;
using OpenIGI.Game.Player;
using OpenIGI.Game.Player.Aim;
using OpenIGI.Game.Replays;
using Xunit;

namespace OpenIGI.Game.Tests.Replays;

/// <summary>
/// A run's rules are what its settings make: the original's every setting as the Vanilla experience has it, the remaster's as
/// the Enhanced one does, and a cheat or a setting changed on its own outside both. Read from recorded settings, never the
/// game's own, which other tests may be changing.
/// </summary>
public sealed class RulesetTests
{
    public RulesetTests()
    {
        // The containers register their variables as they are first touched.
        _ = GameplayCVars.GrenadeCook;
        _ = ModernAimCVars.Enabled;
        _ = AdsTuningCVars.Tune;
        _ = PlayerCheatCVars.InfiniteHealth;
        _ = CoopCVars.FriendlyFire;
        _ = NetCVars.TimeLimit;
        _ = ModifierCVars.Seed;
    }

    [Fact]
    public void The_vanilla_experience_plays_by_the_classic_rules()
    {
        (Ruleset rules, string why) = Ruleset.Of(SettingsOf(ExperiencePreset.Vanilla), CVarRegistry.Default, ExperiencePresetRegistry.Default);
        Assert.True(rules == Ruleset.Classic, why);
    }

    [Fact]
    public void The_enhanced_experience_plays_by_the_modern_rules()
    {
        (Ruleset rules, string why) = Ruleset.Of(SettingsOf(ExperiencePreset.Enhanced), CVarRegistry.Default, ExperiencePresetRegistry.Default);
        Assert.True(rules == Ruleset.Modern, why);
    }

    [Fact]
    public void A_game_is_held_only_to_the_settings_its_single_player_reads()
    {
        // I.G.I. 2's movement changed, and a server's time limit: neither is read in Project I.G.I.'s single player.
        List<(string Name, string Value)> settings = [.. SettingsOf(ExperiencePreset.Vanilla)];
        Set(settings, GameplayCVars.Igi2Movement.Name, "igi1");
        Set(settings, NetCVars.TimeLimit.Name, "25");

        (Ruleset igi1, string why) = Ruleset.Of(settings, CVarRegistry.Default, ExperiencePresetRegistry.Default, "igi1");
        Assert.True(igi1 == Ruleset.Classic, why);

        // I.G.I. 2 reads its movement: changed, its run is no longer the original's, but a custom set changed from it.
        (Ruleset igi2, string reason) = Ruleset.Of(settings, CVarRegistry.Default, ExperiencePresetRegistry.Default, "igi2");
        Assert.True(igi2.IsCustom, reason);
        Assert.Equal(Ruleset.Classic, igi2.Base);
        Assert.Contains(GameplayCVars.Igi2Movement.Name, reason, StringComparison.Ordinal);
        Assert.DoesNotContain(NetCVars.TimeLimit.Name, reason, StringComparison.Ordinal);

        static void Set(List<(string Name, string Value)> list, string name, string value)
        {
            int at = list.FindIndex(s => s.Name == name);
            if (at >= 0)
            {
                list[at] = (name, value);
            }
            else
            {
                list.Add((name, value));
            }
        }
    }

    [Fact]
    public void A_cheat_leaves_both_rules()
    {
        List<(string Name, string Value)> settings = [.. SettingsOf(ExperiencePreset.Vanilla)];
        int at = settings.FindIndex(static s => s.Name == PlayerCheatCVars.InfiniteHealth.Name);
        settings[at] = (PlayerCheatCVars.InfiniteHealth.Name, "1");

        (Ruleset rules, string why) = Ruleset.Of(settings, CVarRegistry.Default, ExperiencePresetRegistry.Default);
        Assert.Equal(Ruleset.Unranked, rules);
        Assert.Contains(PlayerCheatCVars.InfiniteHealth.Name, why, StringComparison.Ordinal);
    }

    [Fact]
    public void A_setting_the_game_does_not_know_leaves_both_rules()
    {
        List<(string Name, string Value)> settings = [.. SettingsOf(ExperiencePreset.Enhanced), ("g_made_up", "1")];
        (Ruleset rules, string why) = Ruleset.Of(settings, CVarRegistry.Default, ExperiencePresetRegistry.Default);
        Assert.Equal(Ruleset.Unranked, rules);
        Assert.Contains("g_made_up", why, StringComparison.Ordinal);
    }

    [Fact]
    public void How_the_dead_are_drawn_is_no_part_of_either_rules()
    {
        // The Vanilla experience turns the ragdolls off, but they only draw a death: a classic run may have them on.
        Assert.Equal(CVarOptions.None, GameplayCVars.Ragdoll.Flags & CVarOptions.Simulation);
        List<(string Name, string Value)> settings = SettingsOf(ExperiencePreset.Vanilla);
        Assert.DoesNotContain(settings, static s => s.Name.StartsWith("g_ragdoll", StringComparison.Ordinal));
        (Ruleset rules, string why) = Ruleset.Of(settings, CVarRegistry.Default, ExperiencePresetRegistry.Default);
        Assert.True(rules == Ruleset.Classic, why);
    }

    [Fact]
    public void A_setting_changed_from_a_preset_is_ranked_on_a_custom_board_of_its_own()
    {
        List<(string Name, string Value)> settings = SettingsOf(ExperiencePreset.Enhanced);
        Set(settings, ModifierCVars.OneHit.Name, "1");
        (Ruleset rules, string why) = Ruleset.Of(settings, CVarRegistry.Default, ExperiencePresetRegistry.Default, "igi1");

        Assert.True(rules.IsCustom, why);
        Assert.True(rules.IsRanked);
        Assert.Equal(Ruleset.Modern, rules.Base);
        Assert.Matches("^custom-modern-[0-9a-f]{12}$", rules.Id);
        Assert.Contains("One hit", rules.Name, StringComparison.OrdinalIgnoreCase);
        Assert.StartsWith("Modern + ", rules.Name, StringComparison.Ordinal);

        // The same change, recorded in another order, is the same board; another change is another.
        List<(string Name, string Value)> reversed = [.. settings.AsEnumerable().Reverse()];
        Assert.Equal(rules.Id, Ruleset.Of(reversed, CVarRegistry.Default, ExperiencePresetRegistry.Default, "igi1").Rules.Id);
        Set(settings, ModifierCVars.SharpGuards.Name, "1");
        Assert.NotEqual(rules.Id, Ruleset.Of(settings, CVarRegistry.Default, ExperiencePresetRegistry.Default, "igi1").Rules.Id);
    }

    [Fact]
    public void A_seed_counts_only_where_a_randomizer_draws_from_it()
    {
        List<(string Name, string Value)> settings = SettingsOf(ExperiencePreset.Vanilla);
        Set(settings, ModifierCVars.Seed.Name, "4821");
        (Ruleset plain, string why) = Ruleset.Of(settings, CVarRegistry.Default, ExperiencePresetRegistry.Default, "igi1");
        Assert.True(plain == Ruleset.Classic, why);

        Set(settings, ModifierCVars.GuardPosts.Name, "1");
        (Ruleset first, _) = Ruleset.Of(settings, CVarRegistry.Default, ExperiencePresetRegistry.Default, "igi1");
        Set(settings, ModifierCVars.Seed.Name, "4822");
        (Ruleset second, _) = Ruleset.Of(settings, CVarRegistry.Default, ExperiencePresetRegistry.Default, "igi1");
        Assert.True(first.IsCustom);
        Assert.NotEqual(first.Id, second.Id);
        Assert.Contains("seed 4822", second.Name, StringComparison.Ordinal);
    }

    [Fact]
    public void A_cheat_beside_a_custom_change_still_leaves_every_board()
    {
        List<(string Name, string Value)> settings = SettingsOf(ExperiencePreset.Enhanced);
        Set(settings, ModifierCVars.OneHit.Name, "1");
        Set(settings, PlayerCheatCVars.InfiniteHealth.Name, "1");
        Assert.Equal(Ruleset.Unranked, Ruleset.Of(settings, CVarRegistry.Default, ExperiencePresetRegistry.Default, "igi1").Rules);
    }

    [Fact]
    public void A_custom_ruleset_is_named_again_from_its_recorded_settings()
    {
        List<(string Name, string Value)> settings = SettingsOf(ExperiencePreset.Enhanced);
        Set(settings, ModifierCVars.NoMedipacks.Name, "1");
        (Ruleset rules, _) = Ruleset.Of(settings, CVarRegistry.Default, ExperiencePresetRegistry.Default, "igi1");

        Assert.Equal(rules, Ruleset.Recorded(rules.Id, settings, CVarRegistry.Default, ExperiencePresetRegistry.Default, "igi1"));
        Assert.Equal("Custom", Ruleset.Recorded(rules.Id, SettingsOf(ExperiencePreset.Enhanced), CVarRegistry.Default, ExperiencePresetRegistry.Default, "igi1").Name);
        Assert.Equal(rules.Id, Ruleset.FromId(rules.Id).Id);
        Assert.Equal(Ruleset.Unranked, Ruleset.FromId("custom-modern-XYZ"));
    }

    [Fact]
    public void A_ruleset_is_found_by_its_id()
    {
        Assert.Equal(Ruleset.Classic, Ruleset.FromId("classic"));
        Assert.Equal(Ruleset.Modern, Ruleset.FromId("modern"));
        Assert.Equal(Ruleset.Unranked, Ruleset.FromId("anything"));
        Assert.Equal(Ruleset.Unranked, Ruleset.FromId(null));
    }

    private static void Set(List<(string Name, string Value)> list, string name, string value)
    {
        int at = list.FindIndex(s => s.Name == name);
        if (at >= 0)
        {
            list[at] = (name, value);
        }
        else
        {
            list.Add((name, value));
        }
    }

    // Every simulation setting at its default, then as an experience sets it: what a run under that experience records.
    private static List<(string Name, string Value)> SettingsOf(ExperiencePreset preset)
    {
        Dictionary<string, string> values = CVarRegistry.Default.All
            .Where(static v => (v.Flags & CVarOptions.Simulation) != 0)
            .ToDictionary(static v => v.Name, static v => v.DefaultText, StringComparer.Ordinal);
        foreach ((ICVar variable, string value) in ExperiencePresetRegistry.Default.ValuesOf(preset))
        {
            if (values.ContainsKey(variable.Name))
            {
                values[variable.Name] = value;
            }
        }

        return [.. values.OrderBy(static p => p.Key, StringComparer.Ordinal).Select(static p => (p.Key, p.Value))];
    }
}
