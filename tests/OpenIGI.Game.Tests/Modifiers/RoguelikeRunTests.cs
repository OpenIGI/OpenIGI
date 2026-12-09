using OpenIGI.Game.Modifiers;
using Xunit;

namespace OpenIGI.Game.Tests.Modifiers;

/// <summary>
/// A roguelite run through a whole campaign: every choice offers three cards however the player picks, none of them two that
/// undo each other; a rule that goes further each time is offered again until it is spent and one that does not is never
/// offered twice; a rule that builds on another waits for it; and the share code keeps the stepped modifiers, reading a code
/// made before them as it was.
/// </summary>
public sealed class RoguelikeRunTests
{
    // I.G.I.'s campaign: fourteen missions, thirteen choices between them.
    private static readonly int[] Campaign = [.. Enumerable.Range(1, 14)];

    public static TheoryData<string> Strategies => ["first", "boon", "last", "spread"];

    [Theory]
    [MemberData(nameof(Strategies))]
    public void Every_choice_of_a_whole_campaign_offers_three_cards(string strategy)
    {
        for (int seed = 1; seed <= 60; seed++)
        {
            RoguelikeRun run = RoguelikeRun.Start("igi1", seed, Campaign, 1);
            for (int choice = 0; choice < Campaign.Length - 1; choice++)
            {
                run = run.Advance(1000);
                IReadOnlyList<RunPick> offer = run.Offer();
                Assert.Equal(RoguelikeRun.OfferSize, offer.Count);
                Assert.Equal(offer.Count, offer.Select(static p => p.Id).Distinct().Count());
                Assert.DoesNotContain(offer, p => offer.Any(o => o.Clashes.Contains(p.Id)));

                RunPick pick = strategy switch
                {
                    "first" => offer[0],
                    "boon" => offer.FirstOrDefault(static p => !p.Curse) ?? offer[0],
                    "last" => offer[^1],
                    _ => offer[(seed + choice) % offer.Count],
                };

                RoguelikeRun picked = run.Pick(pick.Id);
                Assert.Equal(run.Picks.Count + 1, picked.Picks.Count);
                run = picked;
                _ = run.ModifiersFor();
            }

            // Nothing past what it may be picked, and nothing that clashes with another held.
            foreach (RunPick held in run.InForce())
            {
                Assert.InRange(run.Times(held.Id), 1, RoguelikeRun.Find(held.Id)!.MaxTimes);
                Assert.DoesNotContain(held.Clashes, run.Picks.Contains);
            }
        }
    }

    [Fact]
    public void A_rule_that_goes_further_is_offered_again_until_spent()
    {
        RoguelikeRun run = RoguelikeRun.Start("igi1", 7, Campaign, 1);
        run = run.Pick("tough-guards").Pick("tough-guards").Pick("tough-guards");
        Assert.Equal(1.6f, run.ModifiersFor().GuardHealth, 3);

        // Spent: a fourth is refused, and it is never offered again.
        Assert.Same(run, run.Pick("tough-guards"));
        Assert.Equal(3, run.InForce().Single(static p => p.Id == "tough-guards").Step);
        Assert.Equal("Body armour III", run.InForce().Single(static p => p.Id == "tough-guards").Title);
        for (int i = 0; i < 13; i++)
        {
            run = run.Advance(0);
            Assert.DoesNotContain(run.Offer(), static p => p.Id is "tough-guards" or "weak-guards");
        }
    }

    [Fact]
    public void A_rule_with_no_steps_is_never_taken_twice()
    {
        RoguelikeRun run = RoguelikeRun.Start("igi1", 7, Campaign, 1).Pick("no-hud");
        Assert.Same(run, run.Pick("no-hud"));
        for (int i = 0; i < 13; i++)
        {
            run = run.Advance(0);
            Assert.DoesNotContain(run.Offer(), static p => p.Id == "no-hud");
        }
    }

    [Fact]
    public void Each_step_is_the_size_it_says()
    {
        RoguelikeRun run = RoguelikeRun.Start("igi1", 7, Campaign, 1);
        MissionModifiers once = run.Pick("thin-skin").Pick("glass-bones").Pick("sharp-ears").Pick("steady-aim").Pick("bounty")
            .Pick("fast-feet").Pick("scarce").Pick("lean-pickings").ModifiersFor();
        Assert.Equal(0.85f, once.MaxHealthScale, 3);
        Assert.Equal(1.15f, once.DamageTakenScale, 3);
        Assert.Equal(1.2f, once.HearingScale, 3);
        Assert.Equal(0.85f, once.AimScale, 3);
        Assert.Equal(1.2f, once.BountyScale, 3);
        Assert.Equal(1.1f, once.Speed, 3);
        Assert.Equal(0.75f, once.AmmoScale, 3);
        Assert.Equal(0.5f, once.DropScale, 3);

        MissionModifiers twice = run.Pick("thin-skin").Pick("thin-skin").Pick("scarce").Pick("scarce").Pick("scrounger").Pick("scrounger")
            .Pick("weak-guards").Pick("weak-guards").ModifiersFor();
        Assert.Equal(0.7f, twice.MaxHealthScale, 3);
        Assert.Equal(0.5f, twice.AmmoScale, 3);
        Assert.Equal(1.5f, twice.DropScale, 3);
        Assert.Equal(0.7f, twice.GuardHealth, 3);
    }

    [Fact]
    public void Ghost_waits_for_zero_tolerance()
    {
        for (int seed = 1; seed <= 40; seed++)
        {
            RoguelikeRun run = RoguelikeRun.Start("igi1", seed, Campaign, 1);
            for (int i = 0; i < 13; i++)
            {
                run = run.Advance(0);
                IReadOnlyList<RunPick> offer = run.Offer();
                if (!run.Picks.Contains("alarm-fail"))
                {
                    Assert.DoesNotContain(offer, static p => p.Id == "spotted-fail");
                }

                run = run.Pick(offer[0].Id);
            }
        }
    }

    [Fact]
    public void A_share_code_keeps_the_stepped_modifiers()
    {
        MissionModifiers set = MissionModifiers.None with
        {
            Seed = 99,
            Frailty = RuleStep.Two,
            DamageTaken = RuleStep.One,
            GuardHearing = RuleStep.Two,
            Waves = RuleStep.One,
            Regeneration = RuleStep.Two,
            SteadyAim = RuleStep.One,
            Bounty = RuleStep.Two,
            Drops = DropSupply.Plenty,
            TimeLimit = true,
            Ammo = AmmoSupply.Lean,
            GuardHealth = 1.4f,
            Speed = 1.3f,
        };
        Assert.True(ModifierCode.TryDecode(ModifierCode.Encode(set), out MissionModifiers read));
        Assert.Equal(set, read);
        Assert.Equal(set, MissionModifiers.FromSettings(set.Settings()));
    }

    [Fact]
    public void A_code_made_before_the_stepped_modifiers_reads_as_it_was()
    {
        // Version 1: shifted posts, one hit, scavenger, scarce ammunition, zero tolerance, guards half as tough again, speed 1.2.
        Assert.True(ModifierCode.TryDecode("IGI-0455-G1G4-1KAH-4000-KR", out MissionModifiers read));
        Assert.Equal(
            MissionModifiers.None with
            {
                Seed = 4821,
                GuardPosts = true,
                OneHit = true,
                Loadout = LoadoutRandomizer.Scavenger,
                Ammo = AmmoSupply.Scarce,
                FailOn = FailRule.Alarm,
                GuardHealth = 1.5f,
                Speed = 1.2f,
            },
            read);
    }

    [Fact]
    public void A_new_run_opens_with_a_curse_and_a_boon_and_runs_differ()
    {
        RoguelikeRun run = RoguelikeRun.Start("igi1", 7, Campaign, 1).DealOpeningHand();
        Assert.Equal(2, run.Picks.Count);
        Assert.Single(run.Picks, id => RoguelikeRun.Find(id)!.Curse);
        Assert.Single(run.Picks, id => !RoguelikeRun.Find(id)!.Curse);
        Assert.Equal(run.Picks, RoguelikeRun.Start("igi1", 7, Campaign, 1).DealOpeningHand().Picks);
        Assert.True(
            Enumerable.Range(1, 20).Select(seed => string.Join(",", RoguelikeRun.Start("igi1", seed, Campaign, 1).DealOpeningHand().Picks)).Distinct().Count() > 5,
            "Twenty seeds dealt nearly the same hands.");
        Assert.Equal(run.Picks, run.DealOpeningHand().Picks);
    }

    [Fact]
    public void Every_opening_hand_lists_one_against_one_for_and_three_reshuffles()
    {
        for (int seed = 1; seed <= 200; seed++)
        {
            RoguelikeRun run = RoguelikeRun.Start("igi1", seed, Campaign, 1).DealOpeningHand();
            IReadOnlyList<ModifierInForce> on = ModifierCaptions.InForce(run.ModifiersFor(), "igi1");
            string seen = string.Join(", ", on.Select(static m => $"{m.Label}={m.Effect}"));
            Assert.True(on.Count(static m => m.Effect == ModifierEffect.Shuffle) == 3, $"Seed {seed}: {seen}");
            Assert.True(on.Count(static m => m.Effect == ModifierEffect.Harder) == 1, $"Seed {seed}: {seen}");
            Assert.True(on.Count(static m => m.Effect == ModifierEffect.Easier) == 1, $"Seed {seed}: {seen}");
        }
    }
}
