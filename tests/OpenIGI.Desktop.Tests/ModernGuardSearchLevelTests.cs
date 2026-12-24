using OpenIGI.Core.Numerics;
using OpenIGI.Game;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Ai.Stealth;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Host;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Desktop.Tests;

/// <summary>Mission one played with the modern mind: how its guards carry the search a fight turns into.</summary>
[Collection(AiScenarioSupport.CollectionName)]
public sealed class ModernGuardSearchLevelTests : IDisposable
{
    private const double Metre = 4096.0;
    private const int Player = AiDetectionCandidate.PlayerId;

    private readonly AiScenarioSupport _support = new();
    private readonly AiModel _model = GameplayCVars.AiModel.Value;

    public ModernGuardSearchLevelTests() => GameplayCVars.AiModel.Value = AiModel.Modern;

    public void Dispose()
    {
        GameplayCVars.AiModel.Value = _model;
        _support.Dispose();
    }

    /// <summary>
    /// The player is fought in sight, then is gone where no guard sees him. The fight gives him up: its search is laid in a ring
    /// about where he was, not on the place; the guards do not all start on it in the same tick, and the one sent to the place
    /// stands a second before he runs; and a searcher, walking, throws a look behind him -- his eye well round, his body walking on.
    /// </summary>
    [RequiresGameDataFact]
    public void A_fight_that_loses_the_player_is_searched_about_where_he_was_by_guards_who_start_in_turn_and_look_behind_them()
    {
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = ModernGuardScenario.StartMissionOne(_support, device, saves: false);
        PlayerCamera player = host.Player() ?? throw new InvalidOperationException("no player");
        StealthTuning tuning = stealth.Director.Tuning;
        (_, Igi1HumanAi guard, GuardMind mind) = ModernGuardScenario.ActiveGuards(soldiers, stealth)[0];
        Vector3d place = ModernGuardScenario.SpotSeenBy(guard, 12.0);
        Vector3d gone = OutOfTheWorld(place);

        int start = soldiers.TickCount, last = start;
        int fought = -1, two = -1, left = -1, lost = -1, sentAt = -1, ranAt = -1, laid = -1;
        HashSet<GuardMind> fighters = [];
        Dictionary<GuardMind, int> entered = [], began = [], called = [], calledBegan = [];
        List<string> calledWhy = [];
        GuardMind? sent = null;
        Vector3d sentFrom = default, lostAt = default;
        double sentStood = 0.0, inside = -1.0;
        int checkedAt = -1, goals = 0, lookEnded = -1;
        string keptOff = "never tried";
        Vector3d? onGoal = null;
        int lookTicks = 0, lookers = 0;
        double mostEye = 0.0, walkedLooking = 0.0;
        Dictionary<GuardMind, Vector3d> lookFrom = [];
        for (int step = 0; step < 60000 && soldiers.TickCount - start < 5400; step++)
        {
            int tick = soldiers.TickCount;
            left = left < 0 && fought >= 0 && (tick - fought >= 1200 || (two >= 0 && tick - two >= 60)) ? tick : left;
            player.Body.Position = onGoal ?? (left >= 0 ? gone : place);
            player.Body.Yaw = (float)Math.Atan2(guard.Position.X - place.X, guard.Position.Y - place.Y);
            player.Body.Health.Reset();
            Assert.True(host.Step());
            if (soldiers.TickCount == last)
            {
                continue;
            }

            last = soldiers.TickCount;
            if (onGoal is { } stoodOn)
            {
                // The player has stood a tick on the place a searcher would be sent to next: he is sent elsewhere.
                keptOff = KeptOff(stealth, soldiers, stoodOn, tuning);
                break;
            }

            bool anyAware = false;
            int fighting = 0;
            foreach ((_, Igi1HumanAi brain, GuardMind other) in ModernGuardScenario.ActiveGuards(soldiers, stealth))
            {
                anyAware |= other.Tier != StealthTier.Unaware;
                if (left < 0 && other.Tier == StealthTier.Searching && !fighters.Contains(other) && called.TryAdd(other, last))
                {
                    calledWhy.Add(other.Reason);
                }

                if (called.ContainsKey(other) && !calledBegan.ContainsKey(other) && other.Tier == StealthTier.Searching && !other.WaitsToStartAt(last))
                {
                    calledBegan[other] = last;
                }

                if (other.Tier == StealthTier.Combat)
                {
                    fighters.Add(other);
                    fighting++;
                    fought = fought < 0 && brain.SeesTarget ? last : fought;
                    two = two < 0 && fighting >= 2 ? last : two;
                    continue;
                }

                if (left < 0 || other.Tier != StealthTier.Searching || !fighters.Contains(other))
                {
                    continue;
                }

                // The first tick the fight gives him up, and each guard's first tick in the search and first out of his wait.
                if (entered.TryAdd(other, last) && lost < 0)
                {
                    lost = last;
                    stealth.Director.TryLastKnown(Player, out lostAt, out _);
                }

                if (!other.WaitsToStartAt(last) && other.Step != StealthStep.Hold)
                {
                    began.TryAdd(other, last);
                }

                if (sent is null && other.Charging)
                {
                    (sent, sentAt, sentFrom) = (other, last, brain.Position);
                }

                checkedAt = checkedAt < 0 && ReferenceEquals(other, sent) && !other.Charging ? last : checkedAt;

                if (ReferenceEquals(other, sent) && ranAt < 0)
                {
                    double off = AiScenarioSupport.Horizontal(brain.Position, sentFrom);
                    if (other.WaitsToStartAt(last))
                    {
                        sentStood = Math.Max(sentStood, off);
                    }
                    else if (off > 1.0 * Metre)
                    {
                        ranAt = last;
                    }
                }

                if (other.HasSearchGoal)
                {
                    goals++;
                }

                // A look behind: how far round his eye is from the way he faces, and how far he walks while he holds it.
                if (other.LooksBackAt(last))
                {
                    lookTicks++;
                    if (lookFrom.TryAdd(other, brain.Position))
                    {
                        lookers++;
                    }

                    Vector3d facing = other.Agent.Facing, eye = other.Agent.Forward;
                    mostEye = Math.Max(mostEye, Math.Abs(Math.Atan2((eye.X * facing.Y) - (eye.Y * facing.X), (eye.X * facing.X) + (eye.Y * facing.Y))));
                }
                else if (lookFrom.Remove(other, out Vector3d from))
                {
                    walkedLooking = Math.Max(walkedLooking, AiScenarioSupport.Horizontal(brain.Position, from));
                    lookEnded = lookEnded < 0 ? last : lookEnded;
                }
            }

            // The belief as the search first lays it: how much of it lies inside the ring.
            if (lost >= 0 && laid < 0)
            {
                foreach (OccupancyMap map in stealth.Director.Maps)
                {
                    if (map.Subject != Player || !map.AfterFight)
                    {
                        continue;
                    }

                    laid = last;
                    inside = 0.0;
                    for (int i = 0; i < map.Graph.Count; i++)
                    {
                        inside += SearchGraph.Spread(map.Graph.Position(i), lostAt) < tuning.SearchRingInner - (2.0 * Metre) ? map.Probability(i) : 0.0;
                    }
                }
            }

            if (lost >= 0 && !anyAware)
            {
                break;
            }

            // The search well under way -- everyone in it, a look behind seen through -- the player steps onto the very place a
            // searcher would be sent to next.
            if (lookEnded >= 0 && walkedLooking > 1.0 * Metre && began.Count == entered.Count && last - lookEnded > 30)
            {
                onGoal = NextPlace(stealth, soldiers);
                if (onGoal is null)
                {
                    keptOff = "no searcher had a next place";
                    break;
                }
            }
        }

        string starts = string.Join(", ", entered.Select(e => $"{e.Value - lost}>{(began.TryGetValue(e.Key, out int b) ? b - lost : -1)}"));
        string calls = string.Join(", ", called.Select(e => $"{e.Value - start}+{(calledBegan.TryGetValue(e.Key, out int b) ? b - e.Value : -1)}"));
        string told = $"{mind.Tier} {mind.Step} ({mind.Reason}); fought at {fought - start}, two at {two - start}, left at {left - start}, lost at {lost - start}, "
            + $"{fighters.Count} fought, in>began [{starts}], called [{calls}] ({string.Join("; ", calledWhy)}), sent at {sentAt - lost}, ran at {ranAt - lost}, stood {sentStood / Metre:F2} m, "
            + $"checked at {checkedAt - lost}, laid at {laid - lost} with {inside:F3} inside, {goals} goal ticks, kept off: {keptOff}, "
            + $"{lookers} lookers {lookTicks} ticks, eye {mostEye:F2} rad, walked {walkedLooking / Metre:F2} m";
        Assert.True(fought >= 0 && left >= 0 && lost >= 0, $"the player was never fought and lost: {told}");

        // The one sent stands his second where he is, and then runs.
        Assert.True(sent is not null && ranAt >= 0, $"nobody was sent to where he was: {told}");
        Assert.True(ranAt - sentAt >= tuning.SearchSecondStartTicks && ranAt - sentAt <= tuning.SearchSecondStartTicks + 45, $"he ran {ranAt - sentAt} ticks after he was sent: {told}");
        Assert.True(sentStood < 0.5 * Metre, $"he set off before his second was up: {told}");

        // Laid about the place, not on it; and nobody is sent to stand by the player himself.
        Assert.True(laid >= 0, $"the search was never laid as one after a fight: {told}");
        Assert.True(inside < 0.25, $"the search was laid on the place itself: {told}");
        Assert.True(keptOff == "yes", $"a searcher would be sent to stand by the player: {told}");

        // They start in turn: the one sent a second after the fight gives the player up, and those who held and watched only once
        // the place is checked, each after a while of his own.
        Assert.True(entered.Count >= 2 && began.Count == entered.Count, $"not two of them searched: {told}");
        Assert.True(Math.Abs(began[sent] - entered[sent] - tuning.SearchSecondStartTicks) <= 1, $"the one sent did not stand his second: {told}");
        Assert.True(checkedAt >= 0, $"the place was never checked: {told}");
        foreach ((GuardMind held, int joined) in began.Where(b => !ReferenceEquals(b.Key, sent)))
        {
            Assert.True(
                joined - checkedAt >= tuning.SearchToldLeastTicks && joined - checkedAt <= tuning.SearchToldMostTicks + 2,
                $"one who held joined {joined - checkedAt} ticks after the place was checked: {told}");
        }

        // A look behind, well round, walked through.
        Assert.True(lookers > 0, $"nobody looked behind him: {told}");
        Assert.True(mostEye > 1.5, $"his eye never got round: {told}");
        Assert.True(walkedLooking > 1.0 * Metre, $"he stood still to look behind him: {told}");
    }

    // The searcher with a search after a fight to go on, and the place it would send him to next; none, and null.
    private static Vector3d? NextPlace(Igi1Stealth stealth, SoldierSimulation soldiers)
    {
        foreach ((_, _, GuardMind mind) in ModernGuardScenario.ActiveGuards(soldiers, stealth))
        {
            if (mind.Tier == StealthTier.Searching && mind.Agent.SearchGraph is { } graph
                && stealth.Director.MapFor(Player, graph, soldiers.TickCount) is { AfterFight: true } map
                && stealth.Director.NextGoal(mind.Agent, map) is >= 0 and int next)
            {
                return graph.Position(next);
            }
        }

        return null;
    }

    // Whether, the player standing on the place a searcher would have been sent to, that searcher knows where he is and is sent
    // somewhere five metres and more from him instead: "yes", or what went wrong.
    private static string KeptOff(Igi1Stealth stealth, SoldierSimulation soldiers, Vector3d stoodOn, StealthTuning tuning)
    {
        foreach ((_, _, GuardMind mind) in ModernGuardScenario.ActiveGuards(soldiers, stealth))
        {
            if (mind.Tier != StealthTier.Searching || mind.Agent.SearchGraph is not { } graph
                || stealth.Director.MapFor(Player, graph, soldiers.TickCount) is not { AfterFight: true } map)
            {
                continue;
            }

            if (mind.Agent.WhereIs(Player) is not { } where || SearchGraph.Spread(where, stoodOn) > 1.0 * Metre)
            {
                return "the searcher does not know where the player is";
            }

            int next = stealth.Director.NextGoal(mind.Agent, map);
            double off = next < 0 ? double.MaxValue : SearchGraph.Spread(graph.Position(next), stoodOn);
            return off >= tuning.SearchKeepOffIntruder ? "yes" : $"sent {off / Metre:F1} m from him";
        }

        return "no search after a fight was left";
    }

    // Where the player goes to be lost: a kilometre straight up, where no guard on the level sees or hears him.
    private static Vector3d OutOfTheWorld(Vector3d from) => new(from.X, from.Y, from.Z + (1000 * Metre));

    /// <summary>
    /// A guard who has fought the player and lost him finds him again in his search: he lets fly at once, every round of it wide,
    /// for a second, and then fights as ever.
    /// </summary>
    [RequiresGameDataFact]
    public void A_guard_who_fought_and_finds_the_player_again_in_his_search_lets_fly_before_he_aims()
    {
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = ModernGuardScenario.StartMissionOne(_support, device, saves: false);
        PlayerCamera player = host.Player() ?? throw new InvalidOperationException("no player");
        StealthTuning tuning = stealth.Director.Tuning;
        (_, Igi1HumanAi guard, GuardMind mind) = ModernGuardScenario.ActiveGuards(soldiers, stealth)[0];
        Vector3d place = ModernGuardScenario.SpotSeenBy(guard, 12.0);
        Vector3d gone = OutOfTheWorld(place);

        Dictionary<SoldierView, int> rounds = [];
        SoldierSimulation.SoldierRound? before = soldiers.RoundHandler;
        soldiers.SetRoundHandler((origin, aim, hit, weapon, shooter) =>
        {
            if (shooter is not null)
            {
                rounds[shooter] = rounds.GetValueOrDefault(shooter) + 1;
            }

            before?.Invoke(origin, aim, hit, weapon, shooter);
        });

        int start = soldiers.TickCount, last = start;
        int fought = -1, two = -1, left = -1, lost = -1, found = -1, firstRound = -1, sprayed = 0, meant = 0, roundsThen = 0, wildRounds = 0;
        HashSet<GuardMind> fighters = [];
        Vector3d? back = null;
        SoldierView? finderView = null;
        Igi1StealthGuard? finder = null;
        GuardMind? finderMind = null;
        for (int step = 0; step < 60000 && soldiers.TickCount - start < 3600; step++)
        {
            int tick = soldiers.TickCount;
            left = left < 0 && fought >= 0 && (tick - fought >= 1200 || (two >= 0 && tick - two >= 60)) ? tick : left;

            // Give the searcher room for a clear shot as he turns. A teammate walking into the line
            // during recognition must prevent even a wild shot.
            if (back is null && lost >= 0 && tick - lost >= 600)
            {
                foreach ((_, Igi1HumanAi brain, GuardMind other) in ModernGuardScenario.ActiveGuards(soldiers, stealth))
                {
                    if (other.Tier == StealthTier.Searching && fighters.Contains(other) && !other.WaitsToStartAt(tick)
                        && ModernGuardScenario.SpotInSightOf(brain, 10.0) is { } seen
                        && !stealth.Director.Minds.Any(m => m != other && m.Agent.Alive
                            && (Vector3d.Distance(m.Agent.Feet, brain.Position) < 3 * Metre
                                || LineOfFire.Blocks(brain.ViewPosition(), seen + new Vector3d(0, 0, Metre),
                                    m.Agent.Feet, tuning.FriendlyLineRadius + Metre))))
                    {
                        back = seen;
                        break;
                    }
                }
            }

            Vector3d stands = back ?? (left >= 0 ? gone : place);
            player.Body.Position = stands;
            player.Body.Yaw = (float)Math.Atan2(guard.Position.X - stands.X, guard.Position.Y - stands.Y);
            player.Body.Health.Reset();
            Assert.True(host.Step());
            if (soldiers.TickCount == last)
            {
                continue;
            }

            last = soldiers.TickCount;
            foreach ((SoldierView view, Igi1HumanAi brain, GuardMind other) in ModernGuardScenario.ActiveGuards(soldiers, stealth))
            {
                if (other.Tier == StealthTier.Combat && back is null)
                {
                    fighters.Add(other);
                    fought = fought < 0 && brain.SeesTarget ? last : fought;
                    two = two < 0 && fighters.Count >= 2 ? last : two;
                }

                lost = lost < 0 && left >= 0 && other.Tier == StealthTier.Searching && fighters.Contains(other) ? last : lost;
                if (back is not null && finder is null && other.Tier == StealthTier.Combat && other.Reason == "spotted while searching")
                {
                    (finder, finderView, finderMind, found) = (brain.BehaviourOf<Igi1StealthGuard>(), view, other, last);
                    roundsThen = rounds.GetValueOrDefault(view);
                }
            }

            if (finder is null || finderView is null)
            {
                continue;
            }

            int fired = rounds.GetValueOrDefault(finderView) - roundsThen;
            firstRound = firstRound < 0 && fired > 0 ? last : firstRound;
            FireOrder order = finder.LastFire;
            if (finder.Fire.Spraying(last))
            {
                sprayed++;
                meant += order.Action == FireAction.Fire && order.HitProbability > 0f ? 1 : 0;
                wildRounds = fired;
            }

            if (last - found > 150)
            {
                break;
            }
        }

        int after = finderView is null ? 0 : rounds.GetValueOrDefault(finderView) - roundsThen - wildRounds;
        string told = $"{mind.Tier} {mind.Step} ({mind.Reason}); fought at {fought - start}, left at {left - start}, lost at {lost - start}, "
            + $"back {(back is null ? "never" : "yes")}, found at {found - start}, first round {firstRound - found} ticks on, "
            + $"sprayed {sprayed} ticks, {wildRounds} wild rounds, {meant} meant, {after} rounds after; finder {finderMind?.Tier} {finderMind?.Reason}, {finder?.LastFire}";
        Assert.True(lost >= 0 && back is not null, $"the player was never fought, lost and brought back: {told}");
        Assert.True(finder is not null, $"no searcher found him again: {told}");

        // A second of it from his first round, which leaves as soon as his gun is up; none of it aimed; and then his fight as ever.
        Assert.True(firstRound >= 0 && firstRound - found <= tuning.SprayTicks, $"his first round was slow to leave: {told}");
        Assert.True(sprayed >= tuning.SprayTicks && sprayed <= tuning.SprayTicks + (firstRound - found) + 2, $"he let fly for {sprayed} ticks: {told}");
        Assert.True(wildRounds >= 8, $"he let little fly: {told}");
        Assert.True(meant == 0, $"a round of it was aimed: {told}");
        Assert.True(after > 0, $"he did not fight on after: {told}");
    }
}
