using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Animation;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Ai.Stealth;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Igi1.Saves;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.Player;
using OpenIGI.Game.Saves;
using OpenIGI.Game.World;
using OpenIGI.Host;
using OpenIGI.Input;
using OpenIGI.Platform.Headless;
using OpenIGI.Presentation.Igi1;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Desktop.Tests;

/// <summary>Mission one played with the modern mind: whoever fights the player and sees him shoots at him.</summary>
[Collection(AiScenarioSupport.CollectionName)]
public sealed class ModernGuardLevelTests : IDisposable
{
    private const double Metre = 4096.0;

    // Two seconds of seeing the player in a fight: long past any reaction and any pause between bursts.
    private const int SeenLongEnough = 60;

    private readonly AiScenarioSupport _support = new();
    private readonly AiModel _model = GameplayCVars.AiModel.Value;

    public ModernGuardLevelTests() => GameplayCVars.AiModel.Value = AiModel.Modern;

    public void Dispose()
    {
        GameplayCVars.AiModel.Value = _model;
        _support.Dispose();
    }

    [RequiresGameDataFact]
    public void Every_guard_that_fights_and_sees_the_player_fires_at_him()
    {
        using RecordingGraphicsDevice device = new();
        GameHost host = _support.Host(device, new HeadlessGameWindow(), "-mission", "1", "-skipcutscene", "-lockstep", "-nosave", "-frames", "1000000");
        host.Start();
        host.ScriptedViewInput = new InputState();

        PlayerCamera? player = null;
        SoldierRenderer? renderer = null;
        for (int i = 0; i < 20_000 && (player is null || renderer is null); i++)
        {
            Assert.True(host.Step());
            player = host.Player();
            renderer = host.Soldiers();
        }

        Assert.NotNull(player);
        Assert.NotNull(renderer);
        SoldierSimulation soldiers = renderer.Simulation;
        for (int i = 0; i < 100_000 && soldiers.TickCount < 30; i++)
        {
            Assert.True(host.Step());
        }

        Igi1Stealth stealth = soldiers.Stealth ?? throw new InvalidOperationException("g_ai_model modern attached no modern mind");

        // The player stands somewhere the first awake guard the modern mind runs can see him, facing him.
        Igi1HumanAi watcher = soldiers.BrainPairsForTesting
            .Where(pair => !pair.Key.IsDead && ConditionalContainerGate.IsTaskActive(pair.Key.Soldier) && stealth.MindOf(pair.Value) is not null)
            .Select(static pair => pair.Value)
            .First();
        Vector3d place = SpotSeenBy(watcher);

        Dictionary<SoldierView, int> rounds = [];
        SoldierSimulation.SoldierRound? before = soldiers.RoundHandler;
        soldiers.SetRoundHandler((origin, aim, hit, weapon, view) =>
        {
            if (view is not null)
            {
                rounds[view] = rounds.GetValueOrDefault(view) + 1;
            }

            before?.Invoke(origin, aim, hit, weapon, view);
        });

        Dictionary<SoldierView, int> seenFighting = [];
        int start = soldiers.TickCount;
        for (int step = 0; step < 450 * 8 && soldiers.TickCount - start < 450; step++)
        {
            if (step == 0)
            {
                player.Body.Position = place;
                player.Body.Yaw = (float)Math.Atan2(watcher.Position.X - place.X, watcher.Position.Y - place.Y);
            }

            player.Body.Health.Reset();
            Assert.True(host.Step());
            foreach ((SoldierView view, Igi1HumanAi brain) in soldiers.BrainPairsForTesting)
            {
                if (stealth.MindOf(brain) is { Tier: StealthTier.Combat } && brain.SeesTarget && !view.IsDead)
                {
                    seenFighting[view] = seenFighting.GetValueOrDefault(view) + 1;
                }
            }
        }

        List<SoldierView> fought = [.. seenFighting.Where(static pair => pair.Value >= SeenLongEnough).Select(static pair => pair.Key)];
        GuardMind? mind = stealth.MindOf(watcher);
        Assert.True(fought.Count > 0, $"no guard fought the player in sight; the watcher is {mind?.Tier} ({mind?.Reason}), awareness {mind?.AwarenessOf(AiDetectionCandidate.PlayerId)}");
        string silent = string.Join(", ", fought
            .Where(view => rounds.GetValueOrDefault(view) == 0)
            .Select(view => $"{soldiers.BrainOf(view)?.RuntimeId}: {soldiers.BrainOf(view)?.BehaviourOf<Igi1StealthGuard>()?.LastFire}"));
        Assert.True(silent.Length == 0, $"guards that fought the player in sight and never fired: {silent}");
    }

    [RequiresGameDataFact]
    public void A_guard_who_finds_the_player_right_by_him_stands_frozen_then_fights()
    {
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = StartMissionOne(device, saves: false);
        PlayerCamera player = host.Player() ?? throw new InvalidOperationException("no player");
        (SoldierView view, Igi1HumanAi guard, GuardMind mind) = ActiveGuards(soldiers, stealth)[0];
        int surprise = stealth.Director.Tuning.SurpriseTicks;

        int rounds = 0;
        SoldierSimulation.SoldierRound? before = soldiers.RoundHandler;
        soldiers.SetRoundHandler((origin, aim, hit, weapon, shooter) =>
        {
            rounds += ReferenceEquals(shooter, view) ? 1 : 0;
            before?.Invoke(origin, aim, hit, weapon, shooter);
        });

        // The player steps out two and a half metres in front of him, and stays there once he is caught.
        // What is laid over his clips moves his hips: by how much more, at the height of his start, than as he stood before it.
        int pelvis = view.Rig()!.Pelvis;
        Vector3f Laid() => view.UnrotatedPose().Positions[pelvis] - view.ClipPose().Positions[pelvis];
        int frozen = 0, roundsFrozen = 0, toldFrozen = 0, fought = -1;
        float most = 0f;
        Vector3f hips = default;
        Vector3f stood = Laid();
        ReactionKind kind = ReactionKind.None;
        int start = soldiers.TickCount, last = start;
        for (int step = 0; step < 400 * 8 && soldiers.TickCount - start < 400 && fought < 0; step++)
        {
            if (mind.Tier == StealthTier.Unaware)
            {
                Vector3d place = SpotSeenBy(guard, 2.5);
                player.Body.Position = place;
                player.Body.Yaw = (float)Math.Atan2(guard.Position.X - place.X, guard.Position.Y - place.Y);
                stood = Laid();
            }

            player.Body.Health.Reset();
            Assert.True(host.Step());
            if (soldiers.TickCount == last)
            {
                continue;
            }

            last = soldiers.TickCount;
            if (mind.Step == StealthStep.Surprised)
            {
                frozen++;
                roundsFrozen = rounds;
                toldFrozen += guard.SeesTarget ? 1 : 0;
            }
            else if (mind.Tier == StealthTier.Combat)
            {
                fought = soldiers.TickCount;
            }

            // On Hard the short freeze ends as the startle reaches its peak.
            // Sample the handoff to combat too, keeping the no-fire checks above.
            if (frozen > 0 && view.Reaction.Amount > most)
            {
                most = view.Reaction.Amount;
                kind = view.Reaction.Kind;
                hips = Laid() - stood;
            }
        }

        string state = $"{mind.Tier} {mind.Step} ({mind.Reason}), awareness {mind.AwarenessOf(AiDetectionCandidate.PlayerId):F2}, {AiScenarioSupport.Horizontal(guard.Position, player.Body.Position) / Metre:F1} m off";
        Assert.True(frozen >= surprise - 2, $"he stood frozen {frozen} ticks of {surprise}; {state}");
        Assert.True(fought >= 0, $"he never came to and fought; {state}");
        Assert.Equal(0, roundsFrozen);
        Assert.Equal(0, toldFrozen);
        Assert.Equal(ReactionKind.Surprise, kind);
        Assert.True(most > 0.9f, $"his body was never all the way into its start: {most:F2}");
        Assert.True(hips.Length > 0.03f * (float)Metre, $"his hips never moved: {hips.Length / Metre:F3} m");
    }

    [RequiresGameDataFact]
    public void A_magazine_landing_near_a_guard_draws_the_guard_nearest_it()
    {
        using RecordingGraphicsDevice device = new();
        GameHost host = _support.Host(device, new HeadlessGameWindow(), "-mission", "1", "-skipcutscene", "-lockstep", "-nosave", "-frames", "1000000");
        host.Start();
        host.ScriptedViewInput = new InputState();
        SoldierRenderer? renderer = null;
        for (int i = 0; i < 20_000 && renderer is null; i++)
        {
            Assert.True(host.Step());
            renderer = host.Soldiers();
        }

        Assert.NotNull(renderer);
        SoldierSimulation soldiers = renderer.Simulation;
        for (int i = 0; i < 100_000 && soldiers.TickCount < 30; i++)
        {
            Assert.True(host.Step());
        }

        Igi1Stealth stealth = soldiers.Stealth ?? throw new InvalidOperationException("g_ai_model modern attached no modern mind");
        Igi1HumanAi guard = soldiers.BrainPairsForTesting
            .Where(pair => !pair.Key.IsDead && ConditionalContainerGate.IsTaskActive(pair.Key.Soldier) && stealth.MindOf(pair.Value) is not null)
            .Select(static pair => pair.Value)
            .First();

        // Seven metres off, somewhere he can see to: a magazine lands there. Whoever hears it, the base sends the guard nearest it.
        Vector3d spot = SpotSeenBy(guard, 7.0);
        soldiers.NotifyDistraction(spot, stealth.DistractionRadius);
        GuardMind mind;
        (guard, mind) = soldiers.BrainPairsForTesting
            .Select(pair => (Brain: pair.Value, Mind: stealth.MindOf(pair.Value)))
            .Where(static p => p.Mind is { Tier: StealthTier.Suspicious, Step: not StealthStep.Assist })
            .Select(static p => (p.Brain, p.Mind!))
            .Single();
        double before = AiScenarioSupport.Horizontal(guard.Position, spot);

        double nearest = before;
        int start = soldiers.TickCount;
        for (int step = 0; step < 400 * 8 && soldiers.TickCount - start < 400; step++)
        {
            Assert.True(host.Step());
            nearest = Math.Min(nearest, AiScenarioSupport.Horizontal(guard.Position, spot));
        }

        Assert.True(nearest < before - (2 * Metre), $"he never went to look: {before / Metre:F1} m off at first, {nearest / Metre:F1} m at nearest; {mind.Tier} {mind.Step} ({mind.Reason})");
    }

    [RequiresGameDataFact]
    public void A_guard_who_loses_a_shooter_glances_about_or_searches_the_likely_places_and_finds_him()
    {
        using RecordingGraphicsDevice device = new();
        GameHost host = _support.Host(device, new HeadlessGameWindow(), "-mission", "1", "-skipcutscene", "-lockstep", "-nosave", "-frames", "1000000");
        host.Start();
        host.ScriptedViewInput = new InputState();
        PlayerCamera? player = null;
        SoldierRenderer? renderer = null;
        for (int i = 0; i < 20_000 && (player is null || renderer is null); i++)
        {
            Assert.True(host.Step());
            player = host.Player();
            renderer = host.Soldiers();
        }

        Assert.NotNull(player);
        Assert.NotNull(renderer);
        SoldierSimulation soldiers = renderer.Simulation;
        for (int i = 0; i < 100_000 && soldiers.TickCount < 30; i++)
        {
            Assert.True(host.Step());
        }

        Igi1Stealth stealth = soldiers.Stealth ?? throw new InvalidOperationException("g_ai_model modern attached no modern mind");

        // An awake guard with a graph; a shot heard from a node of it a little way off; and the shooter gone from there to a node
        // near it that neither the guard nor the shot's own spot can see -- round a corner, behind a wall.
        (Igi1HumanAi guard, GuardMind mind, Vector3d shot, Vector3d hiding) = soldiers.BrainPairsForTesting
            .Where(pair => !pair.Key.IsDead && ConditionalContainerGate.IsTaskActive(pair.Key.Soldier))
            .Select(pair => (Brain: pair.Value, Mind: stealth.MindOf(pair.Value)))
            .Where(static p => p.Mind?.Agent.SearchGraph is not null)
            .Select(static p => (p.Brain, p.Mind!, Spots: Hideout(p.Brain, p.Mind!)))
            .Where(static p => p.Spots is not null)
            .Select(static p => (p.Brain, p.Item2, p.Spots!.Value.Shot, p.Spots!.Value.Hiding))
            .FirstOrDefault() is { Brain: not null } found ? found : throw new InvalidOperationException("no guard with a hideout near him");

        player.Body.Position = hiding;
        soldiers.NotifyGunshot(shot, range: 60 * Metre);
        Assert.Equal(StealthTier.Searching, mind.Tier);

        bool hadGoal = false;
        bool glanced = false;
        bool goingToShot = false;
        bool friendFought = false;
        List<GuardMind> friends = [.. ActiveGuards(soldiers, stealth).Select(static g => g.Mind).Where(m => !ReferenceEquals(m, mind))];
        string foundHow = string.Empty;
        (StealthStep lastStep, string lastReason, Vector3d lastFocus) = (mind.Step, mind.Reason, mind.Focus);
        int start = soldiers.TickCount;
        for (int step = 0; step < 2400 * 8 && soldiers.TickCount - start < 2400 && mind.Tier != StealthTier.Combat; step++)
        {
            player.Body.Position = hiding;
            player.Body.Health.Reset();
            Assert.True(host.Step());
            hadGoal |= mind.HasSearchGoal;
            friendFought |= mind.Tier != StealthTier.Combat && friends.Exists(static m => m.Tier == StealthTier.Combat);
            if (mind.Tier == StealthTier.Combat && !hadGoal)
            {
                glanced = mind.HeadTurn != 0f;
                goingToShot = AiScenarioSupport.Horizontal(lastFocus, shot) < 1.0 * Metre;
                foundHow = $"found at tick {soldiers.TickCount - start} on {lastStep} ({lastReason}), {AiScenarioSupport.Horizontal(guard.Position, hiding) / Metre:F1} m off, " +
                    $"{AiScenarioSupport.Horizontal(guard.Position, shot) / Metre:F1} m from the shot, head {mind.HeadTurn:F2}";
            }

            (lastStep, lastReason, lastFocus) = (mind.Step, mind.Reason, mind.Focus);
        }

        Assert.True(
            mind.Tier == StealthTier.Combat,
            $"never found him: {mind.Tier}/{mind.Step} ({mind.Reason}), searched by goal: {hadGoal}, {AiScenarioSupport.Horizontal(guard.Position, hiding) / Metre:F1} m off");
        // Found by searching, or -- the shooter only round the corner from the shot -- by glancing about as he got there or coming
        // on him on the way to where the shot was, or called there by a friend who saw him first and fights him: never by making
        // straight for where he hides knowing nothing of it.
        Assert.True(
            hadGoal || glanced || goingToShot || friendFought,
            "he found him without searching, glancing about, going to the shot or being called there: " + foundHow);

        // The debug view labels him with what he thinks, over his head.
        List<AiDebugMark> marks = [];
        stealth.CollectDebugMarks(WorldScene.ToMetres(guard.Position), 10.0, 3, marks);
        Assert.Contains(marks, static m => m.Label?.StartsWith("Combat/", StringComparison.Ordinal) == true);
    }

    [RequiresGameDataFact]
    public void A_guard_killed_unseen_is_missed_at_the_next_radio_check_and_looked_for()
    {
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = StartMissionOne(device, saves: false);
        List<(SoldierView View, Igi1HumanAi Brain, GuardMind Mind)> guards = ActiveGuards(soldiers, stealth);
        (SoldierView View, Igi1HumanAi Brain, GuardMind Mind) lost = guards.First(g =>
            guards.Any(o => o.Brain != g.Brain && o.Brain.AlarmControlId == g.Brain.AlarmControlId && o.Mind.Agent.CanBeTakenOver));
        int baseId = lost.Brain.AlarmControlId;
        Vector3d lastHeard = lost.View.Position;
        soldiers.KillForTesting(lost.View);

        int start = soldiers.TickCount;
        int check = stealth.Director.NextRadioCheck(baseId);
        Assert.InRange(check - start, 0, 60 * 30);
        GuardMind? checker = null;
        for (int step = 0; step < 100_000 && checker is null && soldiers.TickCount < check + 30; step++)
        {
            Assert.True(host.Step());
            checker = guards.FirstOrDefault(static g => g.Mind.Reason == "no answer on the radio").Mind;
        }

        Assert.True(checker is not null, $"nobody followed up the silence by tick {soldiers.TickCount} (check due {check}): "
            + string.Join("; ", guards.Select(static g => $"{g.Brain.RuntimeId} {g.Mind.Tier}/{g.Mind.Step} {g.Mind.Reason}")));
        Assert.True(soldiers.TickCount <= check + 2, "followed up, but not at the check");

        // He walks there.
        double before = AiScenarioSupport.Horizontal(checker.Agent.Feet, lastHeard);
        double nearest = before;
        for (int step = 0; step < 100_000 && soldiers.TickCount < check + 450; step++)
        {
            Assert.True(host.Step());
            nearest = Math.Min(nearest, AiScenarioSupport.Horizontal(checker.Agent.Feet, lastHeard));
        }

        Assert.True(nearest < Math.Max(3 * Metre, before - (3 * Metre)), $"he never went to look: {before / Metre:F1} m off, {nearest / Metre:F1} m at nearest; {checker.Tier}/{checker.Step} ({checker.Reason})");
    }

    [RequiresGameDataFact]
    public void A_body_sends_a_guard_with_an_alarm_to_set_it_off_and_it_sounds()
    {
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = StartMissionOne(device, saves: false);
        List<(SoldierView View, Igi1HumanAi Brain, GuardMind Mind)> guards = ActiveGuards(soldiers, stealth);
        (SoldierView View, Igi1HumanAi Brain, GuardMind Mind) runner = guards
            .Where(static g => g.Brain.AlarmControlId >= 0 && g.Mind.Agent.CanRaiseAlarm && g.Mind.Agent.CanBeTakenOver)
            .OrderBy(static g => g.Mind.Agent.AlarmDistance)
            .FirstOrDefault();
        Assert.True(runner.Brain is not null, "mission 1 has no guard with an alarm to run to");
        (SoldierView View, Igi1HumanAi Brain, GuardMind Mind) victim = guards
            .Where(g => g.Brain != runner.Brain)
            .MinBy(g => Vector3d.Distance(g.Brain.Position, runner.Brain.Position));
        soldiers.KillForTesting(victim.View);
        Assert.True(host.Step());
        Assert.False(soldiers.AlarmControls!.IsOn(runner.Brain.AlarmControlId));

        // He goes to the body first: the base hears of it, and he runs to his alarm, only once he has seen to it.
        Assert.True(runner.Mind.FoundBody(victim.Brain.RuntimeId, victim.View.Position, soldiers.TickCount));
        Assert.Equal(StealthStep.Approach, runner.Mind.Step);
        Assert.Equal(victim.Brain.RuntimeId, runner.Mind.Checking);
        Assert.Equal(BaseAlert.Calm, stealth.Director.Alert);

        int start = soldiers.TickCount;
        bool early = false;
        for (int step = 0; step < 100_000 && soldiers.TickCount - start < 120 * 30 && !soldiers.AlarmControls.IsOn(runner.Brain.AlarmControlId); step++)
        {
            Assert.True(host.Step());
            early |= runner.Mind.Checking >= 0 && runner.Mind.Step == StealthStep.Approach && stealth.Director.Alert != BaseAlert.Calm;
        }

        Assert.False(early, "the base was on alert while he was still on his way to the body");
        Assert.True(
            soldiers.AlarmControls.IsOn(runner.Brain.AlarmControlId),
            $"the alarm never sounded: {runner.Mind.Tier}/{runner.Mind.Step} ({runner.Mind.Reason}), {runner.Mind.Agent.AlarmDistance / Metre:F1} m from it, {runner.Brain.DescribeTick()}");
    }

    [RequiresGameDataFact]
    public void A_save_made_while_a_guard_searches_has_him_search_again_once_read_back()
    {
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = StartMissionOne(device, saves: true);
        MissionWorld world = host.Mission();
        (SoldierView view, Igi1HumanAi brain, GuardMind mind) = ActiveGuards(soldiers, stealth).First(static g => g.Mind.Agent.CanBeTakenOver);
        int runtimeId = brain.RuntimeId;
        soldiers.NotifyGunshot(SpotSeenBy(brain, 10.0), range: 60 * Metre);
        Assert.Equal(StealthTier.Searching, mind.Tier);
        for (int i = 0; i < 30; i++)
        {
            Assert.True(host.Step());
        }

        Assert.Equal(StealthTier.Searching, mind.Tier);
        Vector3d focus = mind.Focus;
        SaveContext context = Igi1SaveFormat.Context(world);
        string saved = SaveScript.Create(world.LevelRoot!, context.Info(1, 0), context)!;
        Assert.Contains("Igi1Stealth(", saved, StringComparison.Ordinal);

        // As the game loads onto the level played on: every soldier made afresh, the base forgotten, then the save read back.
        soldiers.RemakeForLoad();
        Assert.DoesNotContain(stealth.Director.Minds, static m => m.Tier != StealthTier.Unaware);
        Assert.True(SaveScript.Load(saved, world.LevelRoot!, Igi1SaveFormat.Context(world)).IsValid);
        Assert.True(host.Step());
        Assert.True(host.Step());
        Igi1HumanAi again = soldiers.BrainPairsForTesting.Select(static p => p.Value).Single(b => b.RuntimeId == runtimeId);
        GuardMind? back = stealth.MindOf(again);
        Assert.NotNull(back);
        Assert.NotSame(mind, back);
        Assert.Equal(StealthTier.Searching, back.Tier);
        Assert.Equal(focus, back.Focus);
        Assert.Equal(BaseAlert.Alert, stealth.Director.Alert);
        Assert.Equal(stealth.Director.Minds.Count, soldiers.BrainPairsForTesting.Count(p => stealth.MindOf(p.Value) is not null));
    }

    [RequiresGameDataFact]
    public void The_path_search_finds_what_the_levels_own_route_table_finds()
    {
        using RecordingGraphicsDevice device = new();
        (_, SoldierSimulation soldiers, Igi1Stealth stealth) = StartMissionOne(device, saves: false);
        Igi1HumanAi guard = ActiveGuards(soldiers, stealth).First(static g => g.Brain.Graph?.RouteTable is not null && g.Brain.Graph.Nodes.Count > 40).Brain;
        OpenIGI.Formats.Ai.GraphFile graph = guard.Graph!;
        SearchGraph search = stealth.SearchGraphOf(graph);
        GraphPathSearch paths = new(search);
        Span<int> path = stackalloc int[search.Count];
        int compared = 0, matched = 0;
        List<string> off = [];
        for (int a = 0; a < search.Count; a += 3)
        {
            for (int b = 1; b < search.Count; b += 7)
            {
                if (a == b || !graph.RouteTable!.TryGetStep(search.IdOf(a), search.IdOf(b), out _, out float table))
                {
                    continue;
                }

                compared++;
                int count = paths.Find(a, b, [], path, out double cost);
                if (count > 0 && Math.Abs(cost - table) <= Math.Max(1.0, table * 0.01))
                {
                    matched++;
                }
                else if (off.Count < 5)
                {
                    off.Add($"{search.IdOf(a)}->{search.IdOf(b)}: table {table / Metre:F2} m, search {(count > 0 ? cost / Metre : -1):F2} m");
                }
            }
        }

        Assert.True(compared > 100, $"only {compared} pairs routed");
        Assert.True(matched >= compared * 0.98, $"{matched} of {compared} match: {string.Join("; ", off)}");
    }

    [RequiresGameDataFact]
    public void A_squad_in_a_firefight_sends_one_round_the_players_side_and_never_fires_through_a_friend()
    {
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = StartMissionOne(device, saves: false);
        PlayerCamera player = host.Player()!;
        List<(SoldierView View, Igi1HumanAi Brain, GuardMind Mind)> guards = ActiveGuards(soldiers, stealth)
            .Where(static g => g.Mind.Agent.SearchGraph is not null && g.Mind.Agent.CanBeTakenOver)
            .ToList();

        // Four guards of one graph close together, and a node of it fifteen or so metres from them for the player to stand on.
        (List<GuardMind> squad, Vector3d spot) = guards
            .Select(g => guards.Where(o => o.Mind.Agent.SearchGraph == g.Mind.Agent.SearchGraph)
                .OrderBy(o => Vector3d.Distance(o.View.Position, g.View.Position))
                .Take(4)
                .Select(static o => o.Mind)
                .ToList())
            .Where(static s => s.Count == 4 && s.All(m => Vector3d.Distance(m.Agent.Feet, s[0].Agent.Feet) < 25 * Metre))
            .Select(static s => (Squad: s, Spot: SpotNear(s)))
            .First(static p => p.Spot is not null) is var found
            ? (found.Squad, found.Spot!.Value)
            : throw new InvalidOperationException("no four guards together");

        Vector3d hidden = new(spot.X, spot.Y, spot.Z + (1000 * Metre));
        foreach (GuardMind mind in squad)
        {
            mind.Hear(new StealthStimulus(StealthStimulusKind.Damage, spot, AiDetectionCandidate.PlayerId), soldiers.TickCount);
        }

        GuardMind? flanker = null;
        Vector3d flankFrom = default;
        double flankWalked = 0.0;
        int throughFriend = 0;
        List<string> misses = [];
        List<string> timeline = [];

        int start = soldiers.TickCount, noted = -1;
        for (int step = 0; step < 200_000 && soldiers.TickCount - start < 25 * 30; step++)
        {
            // Out of their sight: they hold where the rounds came from, and a flank is called only once nobody has hit him for a
            // while -- which a guard who has him in plain sight a few metres off never allows.
            player.Body.Position = hidden;
            player.Body.Health.Reset();
            Assert.True(host.Step());
            foreach (GuardMind mind in squad)
            {
                if (flanker is null && mind.Role == SquadRole.Flank)
                {
                    (flanker, flankFrom) = (mind, mind.Agent.Feet);
                }

                if (mind.Agent is Igi1StealthGuard guard && guard.LastFire.Action == FireAction.Fire
                    && stealth.Director.FriendInLine(guard, guard.Feet + new Vector3d(0, 0, 1.6 * Metre), guard.LastFire.Point))
                {
                    throughFriend++;
                    misses.Add($"t{soldiers.TickCount - start} guard {mind.Agent.Id} at {Vector3d.Distance(guard.Feet, guard.LastFire.Point) / Metre:F1} m");
                }
            }

            if (flanker is not null)
            {
                flankWalked = Math.Max(flankWalked, AiScenarioSupport.Horizontal(flanker.Agent.Feet, flankFrom));
            }

            if (soldiers.TickCount != noted && (soldiers.TickCount - start) % 60 == 0)
            {
                noted = soldiers.TickCount;
                timeline.Add($"t{noted - start} {stealth.Director.Alert}: " + string.Join(", ", squad.Select(m => $"{m.Agent.Id} {m.Tier}/{m.Step} {m.Role} {Vector3d.Distance(m.Agent.Feet, spot) / Metre:F0}m {(m.Find(AiDetectionCandidate.PlayerId) is { SeenNow: true } ? "sees" : "blind")}")));
            }
        }

        string state = string.Join("; ", squad.Select(static m => $"{m.Agent.Id} {m.Tier}/{m.Step} {m.Role} ({m.Reason})")) + " || " + string.Join(" | ", timeline);
        Assert.True(flanker is not null, "nobody was sent round: " + state);
        Assert.True(flankWalked > 3 * Metre, $"the flanker never went: {flankWalked / Metre:F1} m; " + state);
        Assert.True(throughFriend == 0, string.Join(" | ", misses));
    }

    [RequiresGameDataFact]
    public void A_head_turned_on_the_neck_looks_where_the_eye_is_turned_and_is_taken_back_out_of_the_eye_bone()
    {
        using RecordingGraphicsDevice device = new();
        (_, SoldierSimulation soldiers, Igi1Stealth stealth) = StartMissionOne(device, saves: false);
        SoldierView view = ActiveGuards(soldiers, stealth).First(static g => g.View.Pose().BoneCount > HumanAttachPoints.AiEye).View;
        const float Turn = 0.6f;
        const float Nod = 0.2f;

        // Turned aside, his trunk carrying a part of it, and tipped up.
        view.LookWith(default);
        Matrix3f straight = view.Pose().Rotations[HumanAttachPoints.AiEye];
        Matrix3f straightUnrotated = view.UnrotatedPose().Rotations[HumanAttachPoints.AiEye];
        view.LookWith(new BodyLook(Turn, 0.25f, Nod));
        Matrix3f turned = view.Pose().Rotations[HumanAttachPoints.AiEye];
        Matrix3f turnedUnrotated = view.UnrotatedPose().Rotations[HumanAttachPoints.AiEye];
        view.LookWith(default);

        // The head looks, across the ground, the way the eye a guard sees by is turned by the same glance.
        static double Heading(Matrix3f eye) => Math.Atan2(eye.M12, eye.M22);
        double expected = Heading(Igi1HumanAi.TurnedBy(Turn, straight));
        double off = Math.IEEERemainder(Heading(turned) - expected, Math.Tau);
        Assert.True(Math.Abs(off) < 0.03, $"the head looks {off:F3} rad off the eye's glance (head {Heading(turned) - Heading(straight):F3}, eye {expected - Heading(straight):F3})");

        // And up: the way it looks rises by about the nod.
        Assert.InRange(turned.M32 - straight.M32, MathF.Sin(Nod) - 0.06f, MathF.Sin(Nod) + 0.06f);

        // And the eye bone, the head's turn and then its nod taken back out, is the eye unturned: the look is the pose's last.
        Matrix3f undone = BonePose.TurnAbout(SoldierView.Side(null), -Nod) * (BonePose.TurnAbout(SoldierView.Up(null), -SoldierView.HeadTurnSign * Turn) * turnedUnrotated);
        Assert.True(Math.Abs(undone.M12 - straightUnrotated.M12) < 1e-4f && Math.Abs(undone.M22 - straightUnrotated.M22) < 1e-4f && Math.Abs(undone.M33 - straightUnrotated.M33) < 1e-4f);
        Assert.True(Math.Abs(undone.M32 - straightUnrotated.M32) < 1e-4f && Math.Abs(undone.M11 - straightUnrotated.M11) < 1e-4f);
    }

    /// <summary>
    /// Left to themselves on the level, the guards glance about: their heads here and there to both sides, no farther than a calm
    /// glance goes, their bodies showing what their minds look at, their eyes turned by exactly it -- and none of them made
    /// suspicious by it.
    /// </summary>
    [RequiresGameDataFact]
    public void Guards_with_nothing_on_their_minds_glance_about_and_see_along_their_glances()
    {
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = StartMissionOne(device, saves: false);
        PlayerCamera player = host.Player() ?? throw new InvalidOperationException("no player");
        StealthTuning tuning = stealth.Director.Tuning;
        List<(SoldierView View, Igi1HumanAi Brain, GuardMind Mind)> guards = ActiveGuards(soldiers, stealth);
        float[] most = new float[guards.Count], least = new float[guards.Count];
        bool[] calm = [.. guards.Select(static g => g.Mind.Tier == StealthTier.Unaware)];
        double offEye = 0, offBody = 0;

        int start = soldiers.TickCount, last = start;
        for (int step = 0; step < 300 * 8 && soldiers.TickCount - start < 300; step++)
        {
            player.Body.Health.Reset();
            Assert.True(host.Step());
            if (soldiers.TickCount == last)
            {
                continue;
            }

            last = soldiers.TickCount;
            for (int i = 0; i < guards.Count; i++)
            {
                (SoldierView view, _, GuardMind mind) = guards[i];
                calm[i] &= mind.Tier == StealthTier.Unaware && !view.IsDead;
                if (!calm[i])
                {
                    continue;
                }

                most[i] = Math.Max(most[i], mind.HeadTurn);
                least[i] = Math.Min(least[i], mind.HeadTurn);

                // His body shows the look his mind has, and his eye is turned from the way he faces by just its turn, to his right.
                offBody = Math.Max(offBody, Math.Abs(view.Look.Turn - mind.Look.Turn) + Math.Abs(view.Look.Nod - mind.Look.Nod));
                Vector3d facing = mind.Agent.Facing, eye = mind.Agent.Forward;
                double turned = Math.Atan2((eye.X * facing.Y) - (eye.Y * facing.X), (eye.X * facing.X) + (eye.Y * facing.Y));
                offEye = Math.Max(offEye, Math.Abs(turned - mind.HeadTurn));
            }
        }

        int stayedCalm = calm.Count(static c => c);
        int glanced = Enumerable.Range(0, guards.Count).Count(i => calm[i] && most[i] > 0.1f && least[i] < -0.1f);
        Assert.True(stayedCalm >= Math.Max(1, guards.Count - 1), $"{stayedCalm} of {guards.Count} guards stayed calm");
        Assert.True(glanced >= Math.Max(1, stayedCalm / 2), $"{glanced} of {stayedCalm} calm guards glanced to both sides");
        Assert.All(Enumerable.Range(0, guards.Count).Where(i => calm[i]), i => Assert.InRange(most[i] - least[i], 0f, (2f * tuning.CalmLook.Across) + 1e-4f));
        Assert.True(offBody <= (2f * tuning.CalmLook.HeadSpeed / StealthTuning.TicksPerSecond) + 1e-4f, $"a body showed a look {offBody:F3} rad off its mind's");
        // Across the ground, that is, where an eye tipped by its clip turns a shade more or less than about its own up.
        Assert.True(offEye < 0.02, $"an eye was turned {offEye:F4} rad off its mind's glance");
    }

    [RequiresGameDataFact]
    public void A_guard_who_half_sees_the_player_turns_his_head_onto_him_and_goes_to_look_once_he_is_gone()
    {
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = StartMissionOne(device, saves: false);
        PlayerCamera player = host.Player() ?? throw new InvalidOperationException("no player");
        Vector3d home = player.Body.Position;
        (Igi1HumanAi guard, GuardMind mind) = GuardStandingStill(host, soldiers, stealth, player);
        Vector3d place = SpotAside(guard, 20.0);

        // The player stands off to one side of where the guard looks, his back to him, until the guard is all but sure; then is gone.
        bool gone = false;
        float most = 0f;
        double eyeOff = double.NaN;
        int left = -1, noticed = -1;
        int start = soldiers.TickCount, last = start;
        for (int step = 0; step < 600 * 8 && soldiers.TickCount - start < 600 && noticed < 0; step++)
        {
            player.Body.Position = gone ? home : place;
            player.Body.Yaw = (float)Math.Atan2(place.X - guard.Position.X, place.Y - guard.Position.Y);
            player.Body.Health.Reset();
            Assert.True(host.Step());
            if (soldiers.TickCount == last)
            {
                continue;
            }

            last = soldiers.TickCount;
            if (gone)
            {
                noticed = mind.Tier != StealthTier.Unaware ? last : -1;
                continue;
            }

            if (mind.Tier != StealthTier.Unaware)
            {
                break;
            }

            most = mind.AwarenessOf(AiDetectionCandidate.PlayerId);
            if (most >= 0.9f)
            {
                // All but sure: his eye is round onto the player.
                Vector3d eye = mind.Agent.Forward;
                double x = place.X - guard.Position.X, y = place.Y - guard.Position.Y;
                eyeOff = Math.Acos(Math.Clamp(((eye.X * x) + (eye.Y * y)) / Math.Sqrt((x * x) + (y * y)), -1.0, 1.0));
                (gone, left) = (true, last);
            }
        }

        string state = $"{mind.Tier} {mind.Step} ({mind.Reason}), awareness {most:F2}, {AiScenarioSupport.Horizontal(guard.Position, place) / Metre:F1} m off";
        Assert.True(gone, $"he did not stay at his business until he was all but sure; {state}");
        Assert.True(eyeOff < 0.2, $"all but sure, his eye was {eyeOff:F2} rad off the player; {state}");
        Assert.True(noticed >= 0 && noticed - left <= 30, $"he did not go to look once the player was gone ({noticed - left} ticks); {state}");
        Assert.Equal(StealthTier.Suspicious, mind.Tier);

        // He, or whoever of them is nearest it, goes to where the player stood.
        Assert.Contains(
            ActiveGuards(soldiers, stealth),
            g => g.Mind.Investigating && AiScenarioSupport.Horizontal(g.Mind.Focus, place) < 1.0 * Metre);
    }

    [RequiresGameDataFact]
    public void A_guard_the_player_has_never_looked_at_takes_three_times_as_long_to_make_him_out()
    {
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = StartMissionOne(device, saves: false);
        PlayerCamera player = host.Player() ?? throw new InvalidOperationException("no player");
        (Igi1HumanAi guard, GuardMind mind) = GuardStandingStill(host, soldiers, stealth, player);
        Vector3d place = SpotSeenBy(guard, 20.0);
        float away = (float)Math.Atan2(place.X - guard.Position.X, place.Y - guard.Position.Y);

        // His back to the guard he has never looked at, the player is made out slowly; once he turns and looks at him, quickly.
        bool turned = false;
        (int Tick, float Value) unseenFrom = default, unseenTo = default, seenFrom = default, seenTo = default;
        int fought = -1;
        int start = soldiers.TickCount, last = start;
        for (int step = 0; step < 600 * 8 && soldiers.TickCount - start < 600 && fought < 0; step++)
        {
            player.Body.Position = place;
            player.Body.Yaw = turned ? away + MathF.PI : away;
            player.Body.Health.Reset();
            Assert.True(host.Step());
            if (soldiers.TickCount == last)
            {
                continue;
            }

            last = soldiers.TickCount;
            float value = mind.AwarenessOf(AiDetectionCandidate.PlayerId);
            if (mind.Tier == StealthTier.Combat)
            {
                fought = last;
            }
            else if (!turned)
            {
                unseenFrom = unseenFrom.Tick == 0 && value > 0f ? (last, value) : unseenFrom;
                unseenTo = (last, value);
                turned = value >= 0.3f;
            }
            else if (last - unseenTo.Tick >= 3 && value < 0.9f)
            {
                seenFrom = seenFrom.Tick == 0 ? (last, value) : seenFrom;
                seenTo = (last, value);
            }
        }

        string state = $"{mind.Tier} {mind.Step} ({mind.Reason}), alert {stealth.Director.Alert}, unseen {unseenFrom} to {unseenTo}, seen {seenFrom} to {seenTo}";
        Assert.True(fought >= 0, $"he never made the player out; {state}");
        Assert.True(unseenTo.Tick > unseenFrom.Tick && seenTo.Tick > seenFrom.Tick, $"too few sweeps to measure by; {state}");
        float unseen = (unseenTo.Value - unseenFrom.Value) / (unseenTo.Tick - unseenFrom.Tick);
        float seen = (seenTo.Value - seenFrom.Value) / (seenTo.Tick - seenFrom.Tick);
        Assert.True(seen / unseen is > 2.3f and < 3.9f, $"looked at, he was {seen / unseen:F2} times as quick; {state}");
    }

    [RequiresGameDataFact]
    public void Footsteps_a_way_off_are_walked_to_and_looked_about_and_close_by_they_start_a_search_at_a_run()
    {
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = StartMissionOne(device, saves: false);
        PlayerCamera player = host.Player() ?? throw new InvalidOperationException("no player");
        (Igi1HumanAi first, GuardMind firstMind) = GuardStandingStill(host, soldiers, stealth, player);
        const double Carries = 12.0 * Metre;

        // Steps nine metres from a guard, of the twelve they carry: whoever hears them, the base sends the guard nearest them.
        Vector3d steps = SpotBehind(first, firstMind, 9.0);
        soldiers.NotifyWalk(steps, steps, Carries);
        (Igi1HumanAi guard, GuardMind mind) = soldiers.BrainPairsForTesting
            .Select(pair => (Brain: pair.Value, Mind: stealth.MindOf(pair.Value)))
            .Where(static p => p.Mind is { Tier: StealthTier.Suspicious, Step: not StealthStep.Assist })
            .Select(static p => (p.Brain, p.Mind!))
            .Single();
        Assert.True(AiScenarioSupport.Horizontal(mind.Focus, steps) < HearingModel.MostJitter, $"he took the steps for {AiScenarioSupport.Horizontal(mind.Focus, steps) / Metre:F1} m from where they were");

        int looking = 0;
        double walked = 0.0;
        Vector3d at = guard.Position;
        int start = soldiers.TickCount, last = start;
        for (int step = 0; step < 1200 * 8 && soldiers.TickCount - start < 1200 && mind.Tier == StealthTier.Suspicious; step++)
        {
            player.Body.Health.Reset();
            Assert.True(host.Step());
            if (soldiers.TickCount == last)
            {
                continue;
            }

            last = soldiers.TickCount;
            looking += mind.Step == StealthStep.LookAround ? 1 : 0;
            walked = Math.Max(walked, AiScenarioSupport.Horizontal(guard.Position, at));
            at = guard.Position;
        }

        // Ten seconds of looking about, and the shake of his head over having found nothing.
        int tenSeconds = (10 * StealthTuning.TicksPerSecond) + stealth.Director.Tuning.DismissTicks;
        Assert.Equal(StealthTier.Unaware, mind.Tier);
        Assert.True(walked > 0.0, "he never went to look");
        Assert.InRange(looking, tenSeconds - 3, tenSeconds + 3);

        // Steps four metres from him: he knows someone is there, and searches at a run.
        Vector3d close = SpotBehind(guard, mind, 4.0);
        soldiers.NotifyWalk(close, close, Carries);
        Assert.Equal(StealthTier.Searching, mind.Tier);
        Assert.Equal("heard someone close by", mind.Reason);

        double ran = 0.0;
        at = guard.Position;
        start = last = soldiers.TickCount;
        for (int step = 0; step < 150 * 8 && soldiers.TickCount - start < 150; step++)
        {
            player.Body.Health.Reset();
            Assert.True(host.Step());
            if (soldiers.TickCount == last)
            {
                continue;
            }

            last = soldiers.TickCount;
            ran = Math.Max(ran, AiScenarioSupport.Horizontal(guard.Position, at));
            at = guard.Position;
        }

        Assert.True(ran > walked * 1.3, $"he went to steps close by no faster ({ran / Metre:F3} m a tick) than to steps a way off ({walked / Metre:F3} m a tick)");
    }

    // A spot so far from the guard, level with his feet, with nothing between it and him: behind him if there is one.
    private static Vector3d SpotBehind(Igi1HumanAi guard, GuardMind mind, double metres)
    {
        foreach (double degrees in new[] { 180.0, 150.0, -150.0, 120.0, -120.0, 90.0, -90.0, 60.0, -60.0, 30.0, -30.0, 0.0 })
        {
            double yaw = degrees * Math.PI / 180.0;
            Vector3d direction = guard.Orientation.Transposed().Transform(new Vector3d(Math.Sin(yaw), Math.Cos(yaw), 0.0));
            Vector3d candidate = new(guard.Position.X + (direction.X * metres * Metre), guard.Position.Y + (direction.Y * metres * Metre), guard.Position.Z);
            Vector3d mark = candidate + new Vector3d(0.0, 0.0, Igi1HumanAi.DetectionMarkAboveFeet(crouching: false));
            if (mind.Agent.CanSee(guard.EyePosition(), mark))
            {
                return candidate;
            }
        }

        throw new InvalidOperationException("no clear spot about the guard");
    }

    // The first of the level's awake guards who stands where he is, with nothing on his mind.
    private static (Igi1HumanAi Guard, GuardMind Mind) GuardStandingStill(GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth, PlayerCamera player)
    {
        List<(SoldierView View, Igi1HumanAi Brain, GuardMind Mind)> guards = ActiveGuards(soldiers, stealth);
        Vector3d[] stood = [.. guards.Select(static g => g.Brain.Position)];
        for (int start = soldiers.TickCount; soldiers.TickCount - start < 30;)
        {
            player.Body.Health.Reset();
            Assert.True(host.Step());
        }

        (_, Igi1HumanAi guard, GuardMind mind) = guards
            .Where((g, i) => g.Mind.Tier == StealthTier.Unaware && AiScenarioSupport.Horizontal(g.Brain.Position, stood[i]) < 0.05 * Metre)
            .First();
        return (guard, mind);
    }

    // A spot off to one side of where the guard looks, level with his feet, inside his cone with a clear line of sight.
    private static Vector3d SpotAside(Igi1HumanAi guard, double first)
    {
        foreach (double metres in new[] { first, 15.0, 12.0, 25.0 })
        {
            foreach (double degrees in new[] { 15.0, -15.0, 20.0, -20.0, 10.0, -10.0 })
            {
                double yaw = degrees * Math.PI / 180.0;
                Vector3d direction = guard.Orientation.Transposed().Transform(new Vector3d(Math.Sin(yaw), Math.Cos(yaw), 0.0));
                Vector3d candidate = new(guard.Position.X + (direction.X * metres * Metre), guard.Position.Y + (direction.Y * metres * Metre), guard.Position.Z);
                Vector3d mark = candidate + new Vector3d(0.0, 0.0, Igi1HumanAi.DetectionMarkAboveFeet(crouching: false));
                (_, bool inCone, bool clear, _, _) = guard.ProbeDetection(mark);
                if (inCone && clear)
                {
                    return candidate;
                }
            }
        }

        throw new InvalidOperationException("no spot off to the guard's side that he sees");
    }

    // A node of the squad's graph twelve to twenty metres from the first of them, near their height, that one of them sees.
    private static Vector3d? SpotNear(List<GuardMind> squad)
    {
        SearchGraph graph = squad[0].Agent.SearchGraph!;
        Vector3d from = squad[0].Agent.Feet;
        for (int i = 0; i < graph.Count; i++)
        {
            Vector3d node = graph.Position(i);
            double away = AiScenarioSupport.Horizontal(node, from);
            if (away >= 12 * Metre && away <= 20 * Metre && Math.Abs(node.Z - from.Z) < 2 * Metre
                && squad.Any(m => m.Agent.CanSee(m.Agent.Feet + new Vector3d(0, 0, 1.6 * Metre), node + new Vector3d(0, 0, Metre))))
            {
                return node;
            }
        }

        return null;
    }

    // A node of the guard's graph eight to twenty metres off for a shot to be heard from, and one four to nine metres from that --
    // round a corner -- which neither the guard's own eyes nor a standing eye at the shot can see.
    private static (Vector3d Shot, Vector3d Hiding)? Hideout(Igi1HumanAi guard, GuardMind mind)
    {
        SearchGraph graph = mind.Agent.SearchGraph!;
        Vector3d eye = guard.EyePosition();
        for (int i = 0; i < graph.Count; i++)
        {
            Vector3d shot = graph.Position(i);
            double off = AiScenarioSupport.Horizontal(guard.Position, shot);
            if (off is < 8 * Metre or > 20 * Metre || Math.Abs(shot.Z - guard.Position.Z) > 2 * Metre)
            {
                continue;
            }

            Vector3d shotEye = new(shot.X, shot.Y, shot.Z + (1.6 * Metre));
            for (int j = 0; j < graph.Count; j++)
            {
                Vector3d hiding = graph.Position(j);
                Vector3d mark = hiding + new Vector3d(0.0, 0.0, Igi1HumanAi.DetectionMarkAboveFeet(crouching: false));
                double apart = AiScenarioSupport.Horizontal(shot, hiding);
                if (apart is > 4 * Metre and < 9 * Metre
                    && Math.Abs(hiding.Z - shot.Z) < 2 * Metre
                    && !guard.ProbeDetection(mark).LineOfSightClear
                    && !mind.Agent.CanSee(eye, mark)
                    && !mind.Agent.CanSee(shotEye, mark))
                {
                    return (shot, hiding);
                }
            }
        }

        return null;
    }

    private (GameHost Host, SoldierSimulation Soldiers, Igi1Stealth Stealth) StartMissionOne(RecordingGraphicsDevice device, bool saves) =>
        ModernGuardScenario.StartMissionOne(_support, device, saves);

    private static List<(SoldierView View, Igi1HumanAi Brain, GuardMind Mind)> ActiveGuards(SoldierSimulation soldiers, Igi1Stealth stealth) =>
        ModernGuardScenario.ActiveGuards(soldiers, stealth);

    private static Vector3d SpotSeenBy(Igi1HumanAi guard, double first = 8.0) => ModernGuardScenario.SpotSeenBy(guard, first);
}
