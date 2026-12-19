using OpenIGI.Core.Numerics;
using OpenIGI.Game;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Ai.Stealth;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Player;
using OpenIGI.Host;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Desktop.Tests;

/// <summary>Mission one played with the modern mind: what its guards do about one of their own who has gone down.</summary>
[Collection(AiScenarioSupport.CollectionName)]
public sealed class ModernGuardBodyLevelTests : IDisposable
{
    private const double Metre = 4096.0;

    private readonly AiScenarioSupport _support = new();
    private readonly AiModel _model = GameplayCVars.AiModel.Value;

    public ModernGuardBodyLevelTests() => GameplayCVars.AiModel.Value = AiModel.Modern;

    public void Dispose()
    {
        GameplayCVars.AiModel.Value = _model;
        _support.Dispose();
    }

    /// <summary>
    /// A guard goes down beside a friend who has stood by him. Seven seconds on, at the latest, the friend has made something of
    /// it. Whoever sees the body runs to it, stops by it and gets down on a knee, the game's own kneel, within a second; he stays
    /// down, then gets up; the base hears nothing until he has, and then it is on alert.
    /// </summary>
    [RequiresGameDataFact]
    public void A_guard_who_goes_down_is_missed_by_the_friend_beside_him_and_his_body_is_knelt_by_before_the_base_hears()
    {
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = ModernGuardScenario.StartMissionOne(_support, device, saves: false);
        StealthTuning tuning = stealth.Director.Tuning;
        List<(SoldierView View, Igi1HumanAi Brain, GuardMind Mind)> guards =
            [.. ModernGuardScenario.ActiveGuards(soldiers, stealth).Where(static g => g.Mind.Agent.CanBeTakenOver)];

        // Six seconds of the level as it is: which two guards keep nearest each other through them.
        Dictionary<(int, int), double> apart = [];
        int start = soldiers.TickCount;
        for (int step = 0; step < 4000 && soldiers.TickCount - start < 180; step++)
        {
            Assert.True(host.Step());
            for (int i = 0; i < guards.Count; i++)
            {
                for (int j = i + 1; j < guards.Count; j++)
                {
                    double d = Vector3d.Distance(guards[i].Brain.Position, guards[j].Brain.Position);
                    apart[(i, j)] = Math.Max(apart.GetValueOrDefault((i, j)), d);
                }
            }
        }

        ((int a, int b), double most) = apart.MinBy(static p => p.Value);
        Assert.True(most < tuning.NeighbourDistance, $"mission 1 has no two guards who stand together: the nearest two are {most / Metre:F1} m apart");
        Assert.DoesNotContain(guards, static g => g.Mind.Tier != StealthTier.Unaware);
        (SoldierView View, Igi1HumanAi Brain, GuardMind Mind) victim = guards[a], friend = guards[b];
        int fallen = victim.Mind.Agent.Id;

        soldiers.KillForTesting(victim.View);
        int fell = soldiers.TickCount, last = fell;
        int made = -1, claimed = -1, down = -1, knelt = -1, told = -1, kneeling = 0;
        bool rose = false;
        double short_ = -Metre;
        GuardMind? checker = null;
        Igi1HumanAi? body = null;
        string path = string.Empty;
        for (int step = 0; step < 40_000 && soldiers.TickCount - fell < 90 * 30 && (told < 0 || soldiers.TickCount - told < 90); step++)
        {
            Assert.True(host.Step());
            if (soldiers.TickCount == last)
            {
                continue;
            }

            last = soldiers.TickCount;
            if (made < 0 && friend.Mind.Tier != StealthTier.Unaware)
            {
                (made, path) = (last, friend.Mind.Reason);
            }

            if (checker is null)
            {
                foreach ((_, Igi1HumanAi brain, GuardMind mind) in ModernGuardScenario.ActiveGuards(soldiers, stealth))
                {
                    if (mind.Checking == fallen)
                    {
                        (checker, body, claimed) = (mind, brain, last);
                    }
                }
            }

            if (checker is not null && checker.Step == StealthStep.CheckBody)
            {
                if (down < 0)
                {
                    down = last;
                    short_ = AiScenarioSupport.Horizontal(body!.Position, stealth.Director.Bodies[fallen].At);
                }

                if (body!.CombatState == HumanSoldierStates.KneelingState)
                {
                    knelt = knelt < 0 ? last : knelt;
                    kneeling++;
                }

                rose |= body.RisesFromKneel;
            }

            if (told < 0 && stealth.Director.Alert != BaseAlert.Calm)
            {
                told = last;
            }
        }

        string seen = $"friend made of it at {Seconds(made - fell)} s ({path}); body seen at {Seconds(claimed - fell)} s, down by it at {Seconds(down - fell)} s "
            + $"{short_ / Metre:F2} m off, kneeling at {Seconds(knelt - fell)} s, base told at {Seconds(told - fell)} s; "
            + $"friend {friend.Mind.Tier}/{friend.Mind.Step} ({friend.Mind.Reason}), "
            + $"{AiScenarioSupport.Horizontal(friend.Brain.Position, victim.View.Position) / Metre:F1} m from him";
        Assert.True(made >= 0 && made - fell <= tuning.NeighbourMissTicks + 3, $"his friend made nothing of it in seven seconds: {seen}");
        Assert.True(checker is not null, $"nobody saw the body: {seen}");
        Assert.True(down >= 0, $"he never got down by it: {seen}");
        Assert.True(short_ >= 0.0 && short_ <= 1.6 * Metre, $"he stopped far from it: {seen}");
        Assert.True(knelt >= 0 && knelt - down <= 30, $"his body was not down on a knee within a second: {seen}");
        Assert.True(kneeling >= tuning.BodyCheckTicks - 35, $"he was on his knee only {kneeling} ticks: {seen}");
        Assert.True(rose, $"he was never shown getting up: {seen}");
        Assert.True(told >= down + tuning.BodyCheckTicks - 2, $"the base heard before he had seen to it: {seen}");
        Assert.True(told <= down + tuning.BodyCheckTicks + tuning.BodyRiseTicks + 5, $"the base never heard: {seen}");
        Assert.Equal(-1, checker!.Checking);
        Assert.Equal(StealthTier.Searching, checker.Tier);
    }

    private static string Seconds(int ticks) => ticks < 0 ? "never" : (ticks / 30.0).ToString("F1", System.Globalization.CultureInfo.InvariantCulture);
}
