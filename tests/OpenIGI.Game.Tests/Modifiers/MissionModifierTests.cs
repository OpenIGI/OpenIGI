using OpenIGI.Core.Configuration;
using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Game.Modifiers;
using OpenIGI.Game.Replays;
using Xunit;

namespace OpenIGI.Game.Tests.Modifiers;

/// <summary>
/// The mission modifiers as data: a share code gives back the set it was made from and refuses one mistyped; the randomizers'
/// draws are the seed's and the mission's alone; the set reads back from the settings a replay keeps; a day's challenge is the
/// same for everyone and ranks on its day's board; and a roguelite run's offers and layouts are its seed's. None of it touches
/// the game's own settings, which other tests may be changing.
/// </summary>
[Collection(ExperienceSettings.Name)]
public sealed class MissionModifierTests
{
    private static readonly MissionModifiers Chaos = MissionModifiers.None with
    {
        Seed = 4821,
        GuardWeapons = true,
        GuardPosts = true,
        Loadout = LoadoutRandomizer.Scavenger,
        Pickups = true,
        OneHit = true,
        Ammo = AmmoSupply.Starved,
        FailOn = FailRule.Spotted,
        GuardHealth = 1.75f,
        Gravity = 0.5f,
        Speed = 1.3f,
        NoHud = true,
    };

    public MissionModifierTests()
    {
        _ = ModifierCVars.Seed;
    }

    [Fact]
    public void A_share_code_gives_back_its_set()
    {
        string code = ModifierCode.Encode(Chaos);
        Assert.StartsWith("IGI-", code, StringComparison.Ordinal);
        Assert.True(ModifierCode.TryDecode(code, out MissionModifiers read));
        Assert.Equal(Chaos, read);

        // Read however it is typed: lower case, without its dashes.
        Assert.True(ModifierCode.TryDecode(code.ToLowerInvariant().Replace("-", string.Empty, StringComparison.Ordinal), out MissionModifiers loose));
        Assert.Equal(Chaos, loose);
    }

    [Fact]
    public void A_mistyped_share_code_is_refused()
    {
        string code = ModifierCode.Encode(Chaos);
        char last = code[^1];
        string wrong = code[..^1] + (last == 'A' ? 'B' : 'A');
        Assert.False(ModifierCode.TryDecode(wrong, out _));
        Assert.False(ModifierCode.TryDecode("IGI-NOPE", out _));
        Assert.False(ModifierCode.TryDecode(string.Empty, out _));
    }

    [Fact]
    public void A_randomizers_draws_are_its_seeds_and_its_missions()
    {
        uint[] Draws(int seed, int mission, ModifierDraw draw)
        {
            var random = ModifierRandom.For(seed, mission, draw);
            return [.. Enumerable.Range(0, 8).Select(_ => random.NextRaw())];
        }

        Assert.Equal(Draws(7, 3, ModifierDraw.GuardPosts), Draws(7, 3, ModifierDraw.GuardPosts));
        Assert.NotEqual(Draws(7, 3, ModifierDraw.GuardPosts), Draws(8, 3, ModifierDraw.GuardPosts));
        Assert.NotEqual(Draws(7, 3, ModifierDraw.GuardPosts), Draws(7, 4, ModifierDraw.GuardPosts));
        Assert.NotEqual(Draws(7, 3, ModifierDraw.GuardPosts), Draws(7, 3, ModifierDraw.Pickups));
    }

    [Fact]
    public void A_set_reads_back_from_the_settings_it_writes()
    {
        Assert.Equal(Chaos, MissionModifiers.FromSettings(Chaos.Settings()));
        Assert.Equal(MissionModifiers.None, MissionModifiers.FromSettings([]));
        Assert.All(Chaos.Settings(), static s => Assert.True(MissionModifiers.IsModifier(s.Name)));
    }

    [Fact]
    public void Modifiers_that_help_are_worth_less_and_those_that_hinder_more()
    {
        Assert.Equal(1f, ModifierCatalog.ScoreMultiplier(MissionModifiers.None));
        Assert.True(ModifierCatalog.ScoreMultiplier(MissionModifiers.None with { OneHit = true }) > 1f);
        Assert.True(ModifierCatalog.ScoreMultiplier(MissionModifiers.None with { InfiniteAmmo = true }) < 1f);

        // Only what the game played reads counts: I.G.I. 2 reads no guard randomizer.
        MissionModifiers shuffled = MissionModifiers.None with { GuardPosts = true };
        Assert.True(ModifierCatalog.ScoreMultiplier(shuffled, "igi1") > ModifierCatalog.ScoreMultiplier(shuffled, "igi2"));
    }

    [Fact]
    public void A_days_challenge_is_the_same_for_everyone_and_changes_by_the_day()
    {
        var day = new DateOnly(2026, 12, 9);
        DailyChallenge today = DailyChallenge.For(day, "igi1");
        Assert.Equal(today, DailyChallenge.For(day, "igi1"));
        Assert.Equal("daily-20261209", today.RulesetId);
        Assert.True(today.Modifiers.GuardPosts);
        Assert.False(today.Modifiers.InfiniteAmmo);
        Assert.False(today.Modifiers.ExplosiveRounds);
        Assert.Contains(Enumerable.Range(1, 14), offset => DailyChallenge.For(day.AddDays(offset), "igi1").Modifiers != today.Modifiers);
        Assert.InRange(today.MissionOf([1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14])!.Value, 1, 14);
        Assert.Null(today.MissionOf([]));
    }

    [Fact]
    public void A_days_challenge_ranks_on_its_days_board_and_nowhere_else_if_changed()
    {
        _ = OpenIGI.Game.Player.PlayerCheatCVars.InfiniteHealth;
        var day = new DateOnly(2026, 12, 9);
        DailyChallenge challenge = DailyChallenge.For(day, "igi1");
        List<(string Name, string Value)> settings = ModernWith(challenge.Modifiers.Settings());
        Set(settings, ModifierCVars.Daily.Name, challenge.Day.ToString(System.Globalization.CultureInfo.InvariantCulture));

        (Ruleset rules, string why) = Ruleset.Of(settings, CVarRegistry.Default, ExperiencePresetRegistry.Default, "igi1");
        Assert.True(rules.IsDaily, why);
        Assert.Equal(challenge.RulesetId, rules.Id);

        // Another seed is not the day's: a custom set that says the day.
        Set(settings, ModifierCVars.Seed.Name, (challenge.Modifiers.Seed + 1).ToString(System.Globalization.CultureInfo.InvariantCulture));
        (Ruleset other, _) = Ruleset.Of(settings, CVarRegistry.Default, ExperiencePresetRegistry.Default, "igi1");
        Assert.True(other.IsCustom);
    }

    [Fact]
    public void A_roguelite_runs_offers_and_layouts_are_its_seeds()
    {
        RoguelikeRun run = RoguelikeRun.Start("igi1", 1234, [1, 2, 3, 4], difficulty: 2);
        Assert.Equal(1, run.Current);
        IReadOnlyList<RunPick> offer = run.Offer();
        Assert.Equal(RoguelikeRun.OfferSize, offer.Count);
        Assert.Equal(2, offer.Count(static p => p.Curse));
        Assert.Equal(offer.Select(static p => p.Id), RoguelikeRun.Start("igi1", 1234, [1, 2, 3, 4], 2).Offer().Select(static p => p.Id));

        MissionModifiers first = run.ModifiersFor();
        Assert.True(first.GuardPosts && first.GuardWeapons && first.Pickups);

        // A mission done and a curse picked: the next is laid out afresh, the curse on top, the points carried.
        RoguelikeRun next = run.Advance(9000).Pick(offer[0].Id);
        Assert.Equal(2, next.Current);
        Assert.Equal(9000, next.Points);
        Assert.NotEqual(first.Seed, next.ModifiersFor().Seed);
        Assert.NotEqual(run.Advance(9000).ModifiersFor(), next.ModifiersFor());
        Assert.DoesNotContain(next.Offer(), p => p.Id == offer[0].Id);

        RoguelikeRun read = RoguelikeRun.FromJson(next.ToJson())!;
        Assert.Equal((next.TitleId, next.Seed, next.Index, next.Points, next.Difficulty), (read.TitleId, read.Seed, read.Index, read.Points, read.Difficulty));
        Assert.Equal(next.Missions, read.Missions);
        Assert.Equal(next.Picks, read.Picks);
        Assert.Null(RoguelikeRun.FromJson("{ not json"));
        Assert.True(run.Advance(1).Advance(1).Advance(1).Advance(1).IsFinished);
    }

    // Every simulation setting as the Enhanced experience has it, with these set over it.
    private static List<(string Name, string Value)> ModernWith(IEnumerable<(string Name, string Value)> over)
    {
        Dictionary<string, string> values = CVarRegistry.Default.All
            .Where(static v => (v.Flags & CVarOptions.Simulation) != 0)
            .ToDictionary(static v => v.Name, static v => v.DefaultText, StringComparer.Ordinal);
        foreach ((ICVar variable, string value) in ExperiencePresetRegistry.Default.ValuesOf(ExperiencePreset.Enhanced))
        {
            if (values.ContainsKey(variable.Name))
            {
                values[variable.Name] = value;
            }
        }

        foreach ((string name, string value) in over)
        {
            if (values.ContainsKey(name))
            {
                values[name] = value;
            }
        }

        return [.. values.Select(static p => (p.Key, p.Value))];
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
}
