using System.Globalization;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Ai.Stealth;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Desktop.Tests;

/// <summary>
/// Set OPENIGI_GUARD_COMPARISON to a CSV path to compare fresh, unscripted brains on all 14 missions.
/// Use the same frozen mission sight queries, graph, guard pose, seed, AK and target trace in each pair.
/// Measures trigger decisions up to the first shot, independent of animation, damage or mission scripts.
/// </summary>
[Collection(AiScenarioSupport.CollectionName)]
public sealed class GuardComparisonTests
{
    private const double Metre = StealthTuning.Metre;

    [RequiresGameDataFact]
    public void PairedEncounters()
    {
        if (Environment.GetEnvironmentVariable("OPENIGI_GUARD_COMPARISON") is not { Length: > 0 } path)
        {
            return;
        }

        AiModel previous = GameplayCVars.AiModel.Value;
        try
        {
            GameplayCVars.AiModel.Value = AiModel.Modern;
            using StreamWriter log = new(path);
            log.WriteLine("mission,guard,seed,pattern,model,range_m,engaged_tick,first_trigger_tick,moved_before_trigger_m,clear_ticks,longest_clear_ticks");
            AiCombatParameters? ak = null;
            for (int mission = 1; mission <= 14; mission++)
            {
                CompareMission(mission, log, ref ak);
                log.Flush();
            }
        }
        finally
        {
            GameplayCVars.AiModel.Value = previous;
        }
    }

    private static void CompareMission(int mission, StreamWriter log, ref AiCombatParameters? ak)
    {
        using AiScenarioSupport support = new();
        using RecordingGraphicsDevice device = new();
        (_, SoldierSimulation soldiers, Igi1Stealth stealth) = ModernGuardScenario.StartMission(support, device, mission, saves: false);
        var guards = ModernGuardScenario.ActiveGuards(soldiers, stealth);
        // Use the first mission's AK settings even on maps with no AK guards.
        ak ??= soldiers.BrainPairsForTesting.Select(p => p.Value)
            .First(b => b.Type == AiType.GuardAk && b.CombatParameters != null).CombatParameters!;
        AiCombatParameters parameters = ak;
        int trials = 0;
        for (int i = 0; i < guards.Count * 32 && trials < 32; i++)
        {
            Igi1HumanAi source = guards[i % guards.Count].Brain;
            if (ModernGuardScenario.SpotInSightOf(source, 6 + ((i * 7) % 17)) is not { } target)
            {
                continue;
            }

            int seed = (100 * mission) + trials++;
            foreach (string pattern in (ReadOnlySpan<string>)["still", "crossing", "interrupted"])
            {
                Vector3d right = source.Orientation.Transposed().Transform(new Vector3d(1, 0, 0));
                AiDetectionCandidate[] trace = new AiDetectionCandidate[180];
                int clear = 0, longest = 0, current = 0;
                for (int tick = 0; tick < trace.Length; tick++)
                {
                    Vector3d feet = pattern == "crossing" ? target + (right * (2 * Metre * Math.Sin(tick / 20.0))) : target;
                    Vector3d mark = feet + new Vector3d(0, 0, Igi1HumanAi.DetectionMarkAboveFeet(crouching: false));
                    trace[tick] = new AiDetectionCandidate(AiDetectionCandidate.PlayerId, true, true, mark, feet, false, null);
                    bool visible = !Obscured(pattern, tick) && source.CanSeeBetween(source.EyePosition(), mark, AiDetectionCandidate.PlayerId);
                    current = visible ? current + 1 : 0;
                    clear += visible ? 1 : 0;
                    longest = Math.Max(longest, current);
                }

                Play(false);
                Play(true);

                void Play(bool modern)
                {
                    (int engaged, int first, double moved) = Run(source, trace, parameters, seed, pattern, modern);
                    string model = modern ? "modern" : "classic";
                    double range = Vector3d.Distance(source.Position, target) / Metre;
                    log.WriteLine(string.Create(CultureInfo.InvariantCulture,
                        $"{mission},{source.RuntimeId},{seed},{pattern},{model},{range:F2},{engaged},{first},{moved:F3},{clear},{longest}"));
                    // A crossing can disappear behind real geometry. Only require a shot
                    // when the entire trace (apart from the scripted interruption) is clear.
                    if (modern && clear == trace.Length - (pattern == "interrupted" ? 18 : 0))
                    {
                        Assert.True(first >= 0 && moved < 0.5, $"Mission {mission}, seed {seed}, trigger {first}, moved {moved} m");
                        if (pattern == "still" && range <= 10.001)
                        {
                            // Normal, full daylight. Tick zero is reserved for spawning.
                            Assert.True(first <= 19, $"Mission {mission}, seed {seed}, clear at {range:F2} m, trigger {first}");
                        }
                    }
                }
            }
        }

        Assert.True(trials == 32, $"Mission {mission} provided {trials} pairs per pattern");
    }

    private static bool Obscured(string pattern, int tick) => pattern == "interrupted" && tick is >= 30 and < 48;

    private static (int Engaged, int First, double Moved) Run(Igi1HumanAi source, AiDetectionCandidate[] trace,
        AiCombatParameters ak, int seed, string pattern, bool modern)
    {
        Igi1HumanAi brain = new(source.Graph, source.Position, source.Facing, seed % 4, seed) { RuntimeId = source.RuntimeId };
        using Igi1Stealth? stealth = modern ? new(new StealthDirector(new StealthTuning()), new Daylight()) : null;
        if (stealth != null)
        {
            brain.Attach(control => new Igi1StealthGuard(control, stealth), NullLogger.Instance);
        }

        brain.SetCombat(AiType.GuardAk, ak, static () => new AiCombatWeaponState(30, 30, 30, WeaponCategory.Gun));
        bool obscured = false;
        brain.SetLineOfSight((from, to, seen) =>
            !(obscured && seen == AiDetectionCandidate.PlayerId) && source.CanSeeBetween(from, to, seen));
        int engaged = -1, first = -1;
        double moved = 0;
        for (int tick = 0; tick < trace.Length; tick++)
        {
            obscured = Obscured(pattern, tick);
            brain.TickAmong(tick, [trace[tick]], 0);
            if (engaged < 0 && brain.HasCombatRecord)
            {
                engaged = tick;
            }

            if (brain.Combat.PullTrigger)
            {
                first = tick;
                break;
            }

            moved = Math.Max(moved, Vector3d.Distance(source.Position, brain.Position) / Metre);
        }

        return (engaged, first, moved);
    }

    private sealed class Daylight : IBakedLight
    {
        public float? LightAt(Vector3d point) => 1f;
    }
}
