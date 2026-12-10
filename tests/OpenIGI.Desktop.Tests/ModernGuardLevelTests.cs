using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Ai.Stealth;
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
    public void A_magazine_landing_near_a_guard_draws_him_to_it()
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
        GuardMind mind = stealth.MindOf(guard)!;

        // Seven metres off, somewhere he can see to: a magazine lands there.
        Vector3d spot = SpotSeenBy(guard, 7.0);
        double before = AiScenarioSupport.Horizontal(guard.Position, spot);
        soldiers.NotifyDistraction(spot, HearingModel.DistractionRadius);
        Assert.Equal(StealthTier.Suspicious, mind.Tier);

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
        string foundHow = string.Empty;
        (StealthStep lastStep, string lastReason) = (mind.Step, mind.Reason);
        int start = soldiers.TickCount;
        for (int step = 0; step < 2400 * 8 && soldiers.TickCount - start < 2400 && mind.Tier != StealthTier.Combat; step++)
        {
            player.Body.Position = hiding;
            player.Body.Health.Reset();
            Assert.True(host.Step());
            hadGoal |= mind.HasSearchGoal;
            if (mind.Tier == StealthTier.Combat && !hadGoal)
            {
                glanced = mind.HeadTurn != 0f;
                foundHow = $"found at tick {soldiers.TickCount - start} on {lastStep} ({lastReason}), {AiScenarioSupport.Horizontal(guard.Position, hiding) / Metre:F1} m off, " +
                    $"{AiScenarioSupport.Horizontal(guard.Position, shot) / Metre:F1} m from the shot, head {mind.HeadTurn:F2}";
            }

            (lastStep, lastReason) = (mind.Step, mind.Reason);
        }

        Assert.True(
            mind.Tier == StealthTier.Combat,
            $"never found him: {mind.Tier}/{mind.Step} ({mind.Reason}), searched by goal: {hadGoal}, {AiScenarioSupport.Horizontal(guard.Position, hiding) / Metre:F1} m off");
        // Found by searching, or -- the shooter only round the corner from the shot -- by glancing about as he got there: never
        // straight ahead without either.
        Assert.True(hadGoal || glanced, "he found him without searching or glancing about: " + foundHow);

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
        (SoldierView View, Igi1HumanAi Brain, GuardMind Mind) victim = guards.First(g => g.Brain != runner.Brain);
        soldiers.KillForTesting(victim.View);
        Assert.True(host.Step());
        Assert.False(soldiers.AlarmControls!.IsOn(runner.Brain.AlarmControlId));

        Assert.True(runner.Mind.FoundBody(victim.Brain.RuntimeId, victim.View.Position, soldiers.TickCount));
        Assert.Equal(StealthStep.RaiseAlarm, runner.Mind.Step);
        Assert.Equal(BaseAlert.Alert, stealth.Director.Alert);

        int start = soldiers.TickCount;
        for (int step = 0; step < 100_000 && soldiers.TickCount - start < 60 * 30 && !soldiers.AlarmControls.IsOn(runner.Brain.AlarmControlId); step++)
        {
            Assert.True(host.Step());
        }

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

        foreach (GuardMind mind in squad)
        {
            mind.Hear(new StealthStimulus(StealthStimulusKind.Damage, spot, AiDetectionCandidate.PlayerId), soldiers.TickCount);
        }

        GuardMind? flanker = null;
        Vector3d flankFrom = default;
        double flankWalked = 0.0;
        int throughFriend = 0;
        List<string> misses = [];
        int start = soldiers.TickCount;
        for (int step = 0; step < 200_000 && soldiers.TickCount - start < 25 * 30; step++)
        {
            player.Body.Position = spot;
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
        }

        string state = string.Join("; ", squad.Select(static m => $"{m.Agent.Id} {m.Tier}/{m.Step} {m.Role} ({m.Reason})"));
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

        view.TurnHead(0f);
        Matrix3f straight = view.Pose().Rotations[HumanAttachPoints.AiEye];
        Matrix3f straightUnrotated = view.UnrotatedPose().Rotations[HumanAttachPoints.AiEye];
        view.TurnHead(Turn);
        Matrix3f turned = view.Pose().Rotations[HumanAttachPoints.AiEye];
        Matrix3f turnedUnrotated = view.UnrotatedPose().Rotations[HumanAttachPoints.AiEye];
        view.TurnHead(0f);

        // The head looks, across the ground, the way the eye a guard sees by is turned by the same glance.
        static double Heading(Matrix3f eye) => Math.Atan2(eye.M12, eye.M22);
        double expected = Heading(Igi1HumanAi.TurnedBy(Turn, straight));
        double off = Math.IEEERemainder(Heading(turned) - expected, Math.Tau);
        Assert.True(Math.Abs(off) < 0.03, $"the head looks {off:F3} rad off the eye's glance (head {Heading(turned) - Heading(straight):F3}, eye {expected - Heading(straight):F3})");

        // And the eye bone, the head's turn taken back out, is the eye unturned: the turn is the pose's last.
        Matrix3f undone = BonePose.TurnAbout(SoldierView.Up(null), -SoldierView.HeadTurnSign * Turn) * turnedUnrotated;
        Assert.True(Math.Abs(undone.M12 - straightUnrotated.M12) < 1e-4f && Math.Abs(undone.M22 - straightUnrotated.M22) < 1e-4f && Math.Abs(undone.M33 - straightUnrotated.M33) < 1e-4f);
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

    // Brings mission 1 up under the modern mind and plays its first second.
    private (GameHost Host, SoldierSimulation Soldiers, Igi1Stealth Stealth) StartMissionOne(RecordingGraphicsDevice device, bool saves)
    {
        string[] arguments = saves
            ? ["-mission", "1", "-skipcutscene", "-lockstep", "-frames", "1000000"]
            : ["-mission", "1", "-skipcutscene", "-lockstep", "-nosave", "-frames", "1000000"];
        GameHost host = _support.Host(device, new HeadlessGameWindow(), arguments);
        host.Start();
        host.ScriptedViewInput = new InputState();
        SoldierRenderer? renderer = null;
        for (int i = 0; i < 20_000 && (renderer is null || host.Player() is null); i++)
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

        return (host, soldiers, soldiers.Stealth ?? throw new InvalidOperationException("g_ai_model modern attached no modern mind"));
    }

    // The level's awake guards the modern mind runs.
    private static List<(SoldierView View, Igi1HumanAi Brain, GuardMind Mind)> ActiveGuards(SoldierSimulation soldiers, Igi1Stealth stealth) =>
        [.. soldiers.BrainPairsForTesting
            .Where(pair => !pair.Key.IsDead && ConditionalContainerGate.IsTaskActive(pair.Key.Soldier) && stealth.MindOf(pair.Value) is not null)
            .Select(pair => (pair.Key, pair.Value, stealth.MindOf(pair.Value)!))];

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

    // A spot in front of the guard, level with his feet, inside his cone with a clear line of sight.
    private static Vector3d SpotSeenBy(Igi1HumanAi guard, double first = 8.0)
    {
        foreach (double metres in new[] { first, 8.0, 12.0, 6.0, 15.0, 4.0 })
        {
            foreach (double degrees in new[] { 0.0, 15.0, -15.0, 30.0, -30.0 })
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

        Vector3d forward = guard.Orientation.Transposed().Transform(new Vector3d(0.0, 1.0, 0.0));
        return new Vector3d(guard.Position.X + (forward.X * 8 * Metre), guard.Position.Y + (forward.Y * 8 * Metre), guard.Position.Z);
    }
}
