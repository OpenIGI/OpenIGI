using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Vfs;
using OpenIGI.Game.Igi2.Ai;
using OpenIGI.Game.Igi2.Ai.Runtime;
using OpenIGI.Game.Igi2.Animation;
using OpenIGI.Game.Igi2.Detection;
using OpenIGI.Game.Igi2.Humans;
using OpenIGI.Game.Igi2.Player;
using OpenIGI.Game.Igi2.Soldiers;
using OpenIGI.Game.Igi2.Weapons;
using OpenIGI.Game.Igi2.World;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Player;
using OpenIGI.Game.Saves;
using OpenIGI.Game.World;
using OpenIGI.Presentation;
using OpenIGI.Presentation.Igi2;
using OpenIGI.TestSupport;
using Xunit;
using OpenIGI.Rendering.Headless;

namespace OpenIGI.Game.Igi2.Tests;

/// <summary>Mission 1's soldiers given their minds and squads, and run, as <c>HumanAI</c> and <c>AISquad</c> load and run them.</summary>
public sealed partial class RetailIgi2LevelAiTests
{
    /// <summary>A registration-only backdrop must not redirect the playing AI's script namespace.</summary>
    [RequiresTitleDataFact("igi2")]
    public void Preview_registration_keeps_the_playing_ai_namespace()
    {
        RetailIgi2Mission1 m = RetailIgi2Mission1.Load();
        Igi2AiWorld ai = m.Services!.Require<Igi2AiWorld>();
        Assert.Same(m.Run.Natives, ai.Natives);
        Engine.Flow.GameLoop preview = new(new Engine.Time.ManualTimeSource(1000),
            structuralTypes: new Igi2Runtime().Layout.StructuralTaskTypes);
        VirtualFileSystem files = new();
        files.RegisterDevice(new LocalFileDevice(GameDataSource.Igi2.RequireRoot()));
        Engine.Titles.TitleSession.Start(new Igi2Runtime().Modules, preview, files, new ResourceRegistry(files),
            loadTables: false, inherited: m.Services);
        Assert.Same(m.Run.Natives, ai.Natives);
    }

    /// <summary>The desktop gameplay factory starts living minds and advances their animation after skipping the intro.</summary>
    [RequiresTitleDataFact("igi2")]
    public void Gameplay_factory_starts_living_guards()
    {
        RetailIgi2Mission1 m = RetailIgi2Mission1.Load();
        (List<LoadedPack> packs, ResourceRegistry resources) = Igi2LevelScene.Packs(m.Level);
        resources.FileSystem.SetAlias(VirtualFileSystem.MissionAlias, "LOCAL:missions/location1/level1/");
        // The menu builds a second loop with inherited tables, then promotes that loop for play.
        Engine.Flow.GameLoop promoted = new(new Engine.Time.ManualTimeSource(1000),
            structuralTypes: new Igi2Runtime().Layout.StructuralTaskTypes);
        Engine.Titles.TitleSession.Start(new Igi2Runtime().Modules, promoted, resources.FileSystem, resources,
            loadTables: false, inherited: m.Services);
        Engine.Tasks.LevelTask root = (Engine.Tasks.LevelTask)promoted.Tasks.New(promoted.Tasks.Root,
            promoted.Types.Get(Engine.Tasks.EngineTaskTypes.Level));
        new Engine.Level.LevelLoader(root, promoted.TaskCommands, promoted.Natives, resources).LoadScript("MISSION:objects.qvm");
        Assert.Same(m.Run.Natives, m.Services!.Require<Igi2AiWorld>().Natives);
        MissionDescriptor descriptor = new(11, "igi2", string.Empty, string.Empty,
            MissionDescriptor.NextMissionUndefined, "LOCAL:missions/location1/level1/", packs[0].Directory,
            packs[^1].Directory, packs[0].Name, packs[^1].Name, string.Empty);
        LoadedMission mission = new(descriptor, packs[0], packs[^1], [], Packs: packs);
        WorldBuildRequest world = new(mission, root, resources, null,
            Core.Diagnostics.NullLogger.Instance, Services: m.Services);
        WorldBuildResult built = new Igi2WorldBuilder().Build(world);
        // The desktop's shared soldier renderer registers the first game's AI before standing the title player.
        _ = new OpenIGI.Game.Igi1.Ai.AiScriptHost(promoted.Natives);
        Igi2TitlePlayer player = Assert.IsType<Igi2TitlePlayer>(new Igi2Gameplay().CreatePlayer(
            new TitlePlayerRequest(world, built, m.Services, Game.Ai.AiDifficulty.Normal, Natives: promoted.Natives)));
        Assert.NotNull(player.Level);
        Assert.NotNull(player.Ai);
        Assert.Same(promoted.Natives, player.Ai.Natives);
        Igi2HumanAi[] minds = [.. player.Soldiers!.Bodies.Select(static body => body.Mind).OfType<Igi2HumanAi>()];
        Assert.NotEmpty(minds);
        Assert.All(minds, static mind => Assert.NotNull(mind.Script));
        // HumanSoldier_UpdateInternalDataAfterLoadHandler: living soldiers of team 1 are off the detection list in mission 11.
        Assert.All(player.Soldiers.Bodies.Where(static body => body.Team == 1 && !body.IsDead),
            body => Assert.DoesNotContain(body, player.Ai.Detection!.Detectables));
        Assert.Contains(player.Human, player.Ai.Detection!.Detectables);
        player.Human.Damage.MaxDamage = 1000000f;
        Vector3d[] initialPositions = [.. minds.Select(static mind => mind.Soldier.Position)];
        for (int tick = 0; tick < 1200; tick++)
        {
            player.Tick(RetailIgi2Mission1.Idle with { BreakCutscene = true });
        }
        Assert.True(minds.Where((mind, index) => Math.Abs(mind.Soldier.Position.X - initialPositions[index].X)
            + Math.Abs(mind.Soldier.Position.Y - initialPositions[index].Y) > 4096.0).Any(),
            string.Join(Environment.NewLine, player.DescribeActors()) + Environment.NewLine
            + string.Join(Environment.NewLine, minds.Select(static mind => $"{mind.Task.Id}: actions={mind.Actions.Top?.Run?.Method.Name}, patrols={mind.Patrols.Count}, enemies={mind.Detection.Enemies.Count}, team={mind.Soldier.Team}"))
            + $" flowTick={player.Level.LevelFlow?.Tick}, playerTeam={player.Human.Team}");
        Igi2HumanAi facing = Assert.Single(minds, static mind => mind.Task.Parent?.Id == 400);
        Matrix3f orientation = facing.Soldier.Orientation;
        Vector3d soldierAt = facing.Soldier.Position;
        player.Human.Position = new Vector3d(soldierAt.X + (orientation.M12 * 61440.0),
            soldierAt.Y + (orientation.M22 * 61440.0), soldierAt.Z);
        player.Human.UpdateViewBody(updateAnimation: false);
        player.Human.Damage.MaxDamage = 1000000f;
        int ammunition = facing.AmmoInWeapon();
        Assert.True(ammunition > 0);
        bool detected = false;
        int shots = 0, lastAmmo = ammunition;
        bool reloaded = false;
        float damageBefore = player.Human.Damage.Damage;
        for (int tick = 0; tick < 600; tick++)
        {
            player.Tick(RetailIgi2Mission1.Idle with { BreakCutscene = true });
            detected |= facing.Squad!.Targets.Count > 0;
            int ammo = facing.AmmoInWeapon();
            shots += Math.Max(lastAmmo - ammo, 0);
            reloaded |= ammo > lastAmmo;
            lastAmmo = ammo;
        }
        Assert.True(detected);
        Assert.True(reloaded);
        Assert.True(shots > ammunition, $"Guard fired {shots} rounds with an initial magazine of {ammunition}.");
        Assert.True(player.Human.Damage.Damage > damageBefore, "Guard bullets must damage the player.");
        using (RecordingGraphicsDevice device = new())
        {
            OpenIGI.Rendering.SpriteBatch batch = new(device);
            using Presentation.ITitleHudPresenter hud = Assert.IsAssignableFrom<Presentation.ITitleHudPresenter>(
                new Igi2PresentationProvider().Presenters.Create<HudPresentationRequest, ITitleHudPresenter>(new Presentation.HudPresentationRequest(device, Core.Diagnostics.NullLogger.Instance)));
            hud.Load(resources.FileSystem);
            player.GameConfig = new Config.Igi2GameConfig();
            batch.Begin();
            hud.Draw(batch, player, 1280, 720);
            batch.End();
            Assert.NotEmpty(device.Draws);
            Assert.Contains(device.Draws, static draw => draw.Texture.IsValid);
            int withSight = device.Draws.Sum(static draw => draw.Vertices.Length);
            device.Draws.Clear();
            player.GameConfig.Active!.CrossHairAlpha = 0f;
            batch.Begin();
            hud.Draw(batch, player, 1280, 720);
            batch.End();
            Assert.NotEmpty(device.Draws);
            Assert.True(device.Draws.Sum(static draw => draw.Vertices.Length) < withSight);
        }
        Assert.All(minds, static mind => Assert.True(mind.HasStarted,
            $"AI {mind.Task.Id}: graph={mind.Task.GraphId}/{mind.Graph is not null}, active={mind.Soldier.IsActive}, time={mind.Soldier.MissionTime}"));
        // A looping clip can wrap to exactly nought on the last tick; what matters is that its clock runs.
        Assert.All(minds, static mind => Assert.True(mind.Soldier.Animation.MainTime > 0 || mind.Soldier.Animation.MainTimeStep > 0,
            $"AI {mind.Task.Id}: animation={mind.Soldier.Animation.MainTime}, step={mind.Soldier.Animation.MainTimeStep}, state={mind.Soldier.Locomotion.CurrentState}"));
    }

    /// <summary>
    /// Every squad gets its soldiers as one team, in its children's order, and every soldier with a <c>HumanAI</c> gets a mind: its
    /// script read from <c>MISSION:AI/&lt;id&gt;</c>, its graph and the node nearest it, and its type's tuning.
    /// </summary>
    [RequiresTitleDataFact("igi2")]
    public void Every_soldier_gets_its_mind_and_squad()
    {
        (RetailIgi2Mission1 m, Igi2Soldiers soldiers, Igi2AiWorld ai, _) = Build();
        Igi2HumanSoldierTask[] tasks = [.. m.Tree.OfType<Igi2HumanSoldierTask>()];

        Assert.NotNull(ai.Default);
        Assert.NotNull(ai.SquadDefault);
        Assert.NotEmpty(ai.Squads);
        foreach (Igi2HumanSoldierTask task in tasks.Where(static t => t.Ai is not null))
        {
            Igi2HumanAi mind = Assert.IsType<Igi2HumanAi>(task.Body!.Mind);
            Assert.NotNull(mind.Script);
            Assert.NotNull(mind.Squad);
            if (mind.Graph is not null)
            {
                Assert.Equal(mind.OriginalNode, mind.CurrentNode);
            }
        }

        foreach (Igi2AiSquad squad in ai.Squads)
        {
            Igi2HumanAi[] members = [.. squad.Task.Soldiers.Select(static s => s.Body?.Mind).OfType<Igi2HumanAi>().Take(Igi2AiSquadTeam.Capacity)];
            Assert.Equal(members, squad.Teams[0].Members);
            Assert.Equal(members.Length > 0 ? 1 : 0, squad.TeamCount);
        }

        Assert.All(soldiers.Bodies, body => Assert.Contains(body, ai.Detection!.Detectables));
    }

    /// <summary>
    /// Run ten seconds with the player out of sight, every mind starts, its script having run for its start event, and no
    /// script faults: every native the soldiers' and squads' scripts call is bound.
    /// </summary>
    [RequiresTitleDataFact("igi2")]
    public void The_minds_run_their_scripts()
    {
        (RetailIgi2Mission1 m, Igi2Soldiers soldiers, Igi2AiWorld _, _) = Build();
        for (int tick = 0; tick < 300; tick++)
        {
            m.Run.Tick();
        }

        foreach (Igi2HumanSoldier body in soldiers.Bodies.Where(static b => b.Mind is Igi2HumanAi))
        {
            Igi2HumanAi mind = (Igi2HumanAi)body.Mind!;
            Assert.True(mind.HasStarted, $"the mind of soldier {mind.Task.Id} never started");
        }
    }

    /// <summary>
    /// A living soldier with a mind stands on its graph, not on the world (<c>human.c Human_GroundCollision</c>): the graph is its
    /// ground, the footing faces straight up, and its feet and its light lie between those of the nodes around the one it stands on.
    /// </summary>
    [RequiresTitleDataFact("igi2")]
    public void A_soldier_with_a_mind_stands_on_its_graph()
    {
        (RetailIgi2Mission1 m, Igi2Soldiers soldiers, Igi2AiWorld _, _) = Build();
        m.Tree.OfType<OpenIGI.Game.Flow.EditVariableTask>().Single(static v => v.Id == 2112).Value = 1;
        for (int tick = 0; tick < 600; tick++)
        {
            m.Run.Tick();
        }

        int checkedSoldiers = 0;
        foreach (Igi2HumanSoldier body in soldiers.Bodies.Where(static b => !b.IsDead && b.Mind is Igi2HumanAi { Graph: not null }))
        {
            Igi2HumanAi mind = (Igi2HumanAi)body.Mind!;
            Igi2AiGraph graph = mind.Graph!;
            Assert.Same(graph.Ground, body.GroundCollider);
            Assert.Equal(new Vector3f(0f, 0f, 1f), body.GroundIntersection.Normal);
            Igi2AiGraphNode node = graph.NodeAt(mind.CurrentNode)!;
            List<Igi2AiGraphNode> around = [node, .. node.Links.Select(link => graph.NodeAt(link.Other(node.Id))).OfType<Igi2AiGraphNode>()];
            if (graph.NodeAt(mind.PreviousNode) is { } previous)
            {
                around.Add(previous);
                around.AddRange(previous.Links.Select(link => graph.NodeAt(link.Other(previous.Id))).OfType<Igi2AiGraphNode>());
            }

            Assert.InRange(body.Position.Z, around.Min(static n => n.Position.Z) - 1.0, around.Max(static n => n.Position.Z) + 1.0);
            Assert.InRange(body.Lightmap, around.Min(static n => n.LightValue), around.Max(static n => n.LightValue));
            checkedSoldiers++;
        }

        Assert.True(checkedSoldiers > 0);
    }

    /// <summary>
    /// While the intro holds mission 1's guards' containers out of the world, their bodies are out too (<c>ConditionalContainer_RemoveChildren</c>,
    /// <c>Human_RemoveDynCubeObjHandler</c>): not drawn, not among the bodies lines meet, not in the world. Once the intro is skipped
    /// and the containers run, they are put back (<c>ConditionalContainer_RegisterChildren</c>) and drawn posed.
    /// </summary>
    [RequiresTitleDataFact("igi2")]
    public void Guards_held_out_by_their_container_are_out_of_the_world_until_it_runs()
    {
        (RetailIgi2Mission1 m, Igi2Soldiers soldiers, _, Igi2TitlePlayer player) = Build();
        for (int tick = 0; tick < 3; tick++)
        {
            m.Run.Tick();
            player.Tick(RetailIgi2Mission1.Idle);
        }

        Igi2HumanSoldier[] held = [.. m.Tree.OfType<Igi2HumanSoldierTask>()
            .Where(static t => !OpenIGI.Game.World.ConditionalContainerGate.IsTaskActive(t))
            .Select(static t => t.Body).OfType<Igi2HumanSoldier>()];
        Assert.NotEmpty(held);
        Assert.All(held, body =>
        {
            Assert.False(body.IsActive);
            Assert.DoesNotContain(body.Collider!, m.Collision!.Bodies);
            Assert.DoesNotContain(soldiers.Models(m.Run.Ticks + 1000), model => ReferenceEquals(model.Instance, body));
        });

        m.Tree.OfType<OpenIGI.Game.Flow.EditVariableTask>().Single(static v => v.Id == 2112).Value = 1;
        for (int tick = 0; tick < 30; tick++)
        {
            m.Run.Tick();
            player.Tick(RetailIgi2Mission1.Idle);
        }

        Igi2HumanSoldier[] back = [.. held.Where(static b => b.IsActive)];
        Assert.NotEmpty(back);
        Assert.All(back, body =>
        {
            Assert.Contains(body.Collider!, m.Collision!.Bodies);
            Assert.Contains(soldiers.Models(m.Run.Ticks + 2000), model => ReferenceEquals(model.Instance, body) && model.Pose is not null);
        });
    }

    /// <summary>
    /// With the intro skipped (<c>EditVariable_2112</c>, which ends <c>ConditionalContainer_3532</c> and lets the soldiers' containers
    /// run) and the player fifteen metres in front of soldier 400, his squad lists the player as a target and he fires his
    /// Makarov, reloads from the soldier's unlimited reserve and resumes firing.
    /// </summary>
    [RequiresTitleDataFact("igi2")]
    public void A_soldier_fights_the_player_in_front_of_him()
    {
        (RetailIgi2Mission1 m, _, _, Igi2TitlePlayer player) = Build(facing: 400);
        m.Tree.OfType<OpenIGI.Game.Flow.EditVariableTask>().Single(static v => v.Id == 2112).Value = 1;
        Igi2HumanAi mind = (Igi2HumanAi)m.Tree.OfType<Igi2HumanSoldierTask>().Single(static t => t.Id == 400).Body!.Mind!;
        bool seen = false, held = false;
        int shots = 0, last = mind.AmmoInWeapon();
        for (int tick = 0; tick < 1800; tick++)
        {
            m.Run.Tick();
            player.Tick(RetailIgi2Mission1.Idle);
            seen |= mind.Squad!.Targets.Count > 0;
            int ammo = mind.AmmoInWeapon();
            shots += Math.Max(last - ammo, 0);
            held |= ammo < last && mind.Soldier.WeaponObjectCount() > 0;
            last = ammo;
        }

        Assert.True(seen);
        Assert.True(held, "The guard fired with no weapon object on his body: his flashes and casings were skipped.");
        Assert.True(shots > 8, $"The guard must fire again after his first magazine; shots={shots}.");
    }

    /// <summary>
    /// A save written before any soldier knew of the player, loaded over the running mission after a squad has made him its target,
    /// leaves nobody onto him: <c>AISquad_DeSerializeHandler</c> lets go of each squad's enemy targets and
    /// <c>HumanAI_DeSerializeHandler</c> clears each readied detection, so the display no longer says anyone is searching.
    /// </summary>
    [RequiresTitleDataFact("igi2")]
    public void A_save_loaded_over_a_fight_forgets_the_player()
    {
        (RetailIgi2Mission1 m, Igi2Soldiers soldiers, _, Igi2TitlePlayer player) = Build(facing: 400);
        player.MapHumans = [player.Human, .. soldiers.Bodies];
        m.Tree.OfType<OpenIGI.Game.Flow.EditVariableTask>().Single(static v => v.Id == 2112).Value = 1;
        string script = SaveScript.Create(m.Tree[0], Saves.Igi2SaveFormat.Info(11, 0), Saves.Igi2SaveFormat.Context())!;
        Igi2AiSquad[] squads = [.. m.Tree.OfType<Igi2AiSquadTask>().Select(static t => t.Squad).OfType<Igi2AiSquad>()];
        for (int tick = 0; tick < 1800 && !squads.Any(static s => s.Targets.Count > 0); tick++)
        {
            m.Run.Tick();
            player.Tick(RetailIgi2Mission1.Idle);
        }

        Assert.Contains(squads, static s => s.Targets.Count > 0);
        Assert.NotEqual(PlayerAlertStatus.None, player.AlertStatus());

        SaveScript.Load(script, m.Tree[0], Saves.Igi2SaveFormat.Context());

        Assert.All(squads, static s => Assert.Empty(s.Targets));
        Assert.Equal(PlayerAlertStatus.None, player.AlertStatus());
    }

    /// <summary>
    /// From behind, an enemy soldier is offered to the activate search and, first on the action menu, the activate key kills him
    /// silently: he goes to his silent death and the kill is the player's (<c>HumanSoldier_EvaluateActivateHandler</c>,
    /// <c>HumanPlayer_InitStateSilentKill</c>).
    /// </summary>
    [RequiresTitleDataFact("igi2")]
    public void The_player_kills_a_soldier_silently_from_behind()
    {
        (RetailIgi2Mission1 m, Igi2Soldiers soldiers, _, Igi2TitlePlayer player) = Build(behind: 400);
        Igi2HumanSoldier target = m.Tree.OfType<Igi2HumanSoldierTask>().Single(static t => t.Id == 400).Body!;
        player.Activatables.AddRange(soldiers.Bodies);
        for (int tick = 0; tick < 4; tick++)
        {
            player.Tick(RetailIgi2Mission1.Idle);
        }

        Assert.Same(target, player.Human.EvaluateTarget);
        player.Tick(RetailIgi2Mission1.Idle with { Held = PlayerAction.Activate, Pressed = PlayerAction.Activate });

        Assert.True(target.IsDead);
        Assert.Equal(Igi2SoldierState.SilentKill, target.Locomotion.CurrentState);
        Assert.Equal(1, player.Human.MissionKills);
    }

    /// <summary>
    /// Three hundred ticks in with the intro skipped, the soldiers, their minds and their squads are saved, and loaded into the mission built afresh: each
    /// soldier stands where it stood, alive or dead as it was; each mind is on its node with its flags and its patrols at the same
    /// commands; each squad has its flags, suspicion and actions.
    /// </summary>
    [RequiresTitleDataFact("igi2")]
    public void Soldiers_and_squads_saved_and_loaded_are_as_they_were()
    {
        (RetailIgi2Mission1 played, Igi2Soldiers bodies, _, _) = Build();
        played.Tree.OfType<OpenIGI.Game.Flow.EditVariableTask>().Single(static v => v.Id == 2112).Value = 1;
        for (int tick = 0; tick < 300; tick++)
        {
            played.Run.Tick();
        }

        string script = SaveScript.Create(played.Tree[0], Saves.Igi2SaveFormat.Info(11, 0), Saves.Igi2SaveFormat.Context())!;
        Assert.Contains("\"HumanAI\"", script, StringComparison.Ordinal);
        Assert.Contains("\"AISquad\"", script, StringComparison.Ordinal);

        (RetailIgi2Mission1 fresh, _, _, _) = Build();
        SaveScript.Load(script, fresh.Tree[0], Saves.Igi2SaveFormat.Context());
        Assert.Equal(Soldiers(played), Soldiers(fresh));
        Assert.Equal(Squads(played), Squads(fresh));
        Assert.Contains(bodies.Bodies, static b => b.Mind is Igi2HumanAi { Patrols.Count: > 0 });

        static IEnumerable<string> Soldiers(RetailIgi2Mission1 m) =>
            m.Tree.OfType<Igi2HumanSoldierTask>().Where(static t => t.Body is not null).Select(static t =>
            {
                Igi2HumanSoldier body = t.Body!;
                Igi2HumanAi? mind = body.Mind as Igi2HumanAi;
                return string.Join(
                    ' ',
                    t.Id,
                    body.Position,
                    body.IsDead,
                    mind?.CurrentNode,
                    mind?.Flags,
                    string.Join(',', mind?.Patrols.Items.Select(static p => p.Current?.Id) ?? []));
            });

        static IEnumerable<string> Squads(RetailIgi2Mission1 m) =>
            m.Tree.OfType<Igi2AiSquadTask>().Where(static t => t.Squad is not null).Select(static t =>
                string.Join(' ', t.Id, t.Squad!.Flags, t.Squad.SuspicionLevel, t.Squad.TenseTimer, string.Join(',', t.Squad.Actions.Select(static a => a.Kind))));
    }

    /// <summary>
    /// Load each installed mission 11 save into a fresh level with a player and soldiers. Compiled saves
    /// and the text files left by the retail game use the same fields.
    /// </summary>
    [RequiresIgi2SaveFact(RetailSaveFiles.Mission11)]
    public void A_retail_save_loads_into_its_mission()
    {
        string[] files = RetailSaveFiles.Find(RetailSaveFiles.Mission11);
        Assert.NotEmpty(files);
        foreach (string file in files)
        {
            byte[] bytes = File.ReadAllBytes(file);
            SaveInfo header = SaveScript.Check(bytes, Saves.Igi2SaveFormat.Context());
            Assert.True(header.IsValid);
            Assert.Equal(63, header.Version);
            Assert.Equal(11, header.MissionId);

            (RetailIgi2Mission1 m, _, _, Igi2TitlePlayer player) = Build();
            m.Tree.OfType<Igi2HumanPlayerTask>().Single().Human = player.Human;
            m.Run.LevelFlow!.Tick = -1;
            List<string> misread = [];
            SaveInfo loaded = SaveScript.Load(bytes, m.Tree[0], Saves.Igi2SaveFormat.Context(), misread);
            Assert.Equal(header, loaded);
            Assert.NotEqual(-1, m.Run.LevelFlow.Tick);
            Assert.Empty(misread);
        }
    }

    /// <summary>
    /// A save made here of mission 11 as it starts keeps the state of the tasks retail's own save of the mission keeps, and of no
    /// others: the types each <c>DefineTaskState</c> names, the ancestor's and each step's down, and how many of each, are the same
    /// -- the weapons lying in the level against the buildings they lie in, the player's weapons and view against the player, and
    /// nothing of a soldier's but the soldier and its mind. The weapons dropped since, which retail keeps beneath the level's
    /// <c>Dynamic</c> task, are the one kind a level just started has none of.
    /// </summary>
    [RequiresIgi2SaveFact(RetailSaveFiles.Mission11)]
    public void A_save_keeps_the_tasks_a_retail_save_keeps()
    {
        string[] files = RetailSaveFiles.Find(RetailSaveFiles.Mission11);
        Assert.NotEmpty(files);

        (RetailIgi2Mission1 m, _, _, _) = Build();
        Igi2PlayerWeapons weapons = Igi2Gameplay.Arm(m.Services!, m.Tree[0], m.Services!.Require<Igi2PlayerTuning>())!;
        (Igi2HumanPlayer armed, _, _) = Igi2PlayerFakes.OnFloor(weapons);
        m.Tree.OfType<Igi2HumanPlayerTask>().Single().Human = armed;
        Pickups.Igi2PickupList pickups = Pickups.Igi2PickupList.Build(
            m.Tree[0], m.Services.Require<Igi2HumanWeapons>().Tables, m.Level.ModelFor, m.Collision!, m.Materials);
        SaveContext context = Saves.Igi2SaveFormat.Context(null, pickups, m.Tree[0]);

        string script = SaveScript.Create(m.Tree[0], Saves.Igi2SaveFormat.Info(11, 0), context)!;
        string[] initial = Kinds(System.Text.Encoding.Latin1.GetBytes(script));

        // Game_LoadFromSlot deletes every pickup, and the load makes each the save holds again: saved once more, each weapon is
        // written as it was, under the id it had.
        int lying = pickups.Items.Count;
        Assert.NotEqual(0, lying);
        pickups.DeleteAll();
        Assert.Empty(pickups.Items);
        List<string> misread = [];
        SaveScript.Load(script, m.Tree[0], context, misread);
        Assert.Empty(misread);
        Assert.Equal(lying, pickups.Items.Count);
        Assert.Equal(Lines(script), Lines(SaveScript.Create(m.Tree[0], Saves.Igi2SaveFormat.Info(11, 0), context)!));

        if (Environment.GetEnvironmentVariable("SAVE_DUMP") is { Length: > 0 } dump)
        {
            File.WriteAllText(dump + ".a", script);
            File.WriteAllText(dump + ".b", SaveScript.Create(m.Tree[0], Saves.Igi2SaveFormat.Info(11, 0), context)!);
        }

        // Placed weapons are held by buildings. Those dropped while playing are children of Dynamic,
        // and must be reconstructed with no holder even when their count varies between saves.
        foreach (string file in files)
        {
            byte[] retail = File.ReadAllBytes(file);
            Assert.Equal(Kinds(retail), initial);
            IReadOnlyList<string> paths = SaveScript.TaskPaths(retail);
            pickups.DeleteAll();
            Assert.True(SaveScript.Load(retail, m.Tree[0], context, misread).IsValid);
            Assert.Empty(misread);
            Assert.Equal(paths.Count(static p => p.EndsWith("/GunPickup", StringComparison.Ordinal)), pickups.Items.Count);
            Assert.Equal(paths.Count(static p => p == "Dynamic/GunPickup"), pickups.Items.Count(static p => p.Holder is null));
        }

        static string[] Kinds(byte[] file) =>
        [
            .. SaveScript.TaskPaths(file)
                .Where(static p => !p.StartsWith("Dynamic/", StringComparison.Ordinal))
                .GroupBy(static p => p, StringComparer.Ordinal)
                .OrderBy(static g => g.Key, StringComparer.Ordinal)
                .Select(static g => $"{g.Count()} {g.Key}"),
        ];

        // A frame is written as its three angles and read back as a frame, which moves an angle in its last place: reals are
        // compared to five figures.
        static string[] Lines(string text) =>
        [
            .. text.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Where(static l => l.Contains("\"GunPickup\"", StringComparison.Ordinal))
                .Select(static l => string.Join(", ", l.Split(", ").Select(static f =>
                    f.Contains('.', StringComparison.Ordinal)
                    && double.TryParse(f, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double real)
                        ? real.ToString("G5", System.Globalization.CultureInfo.InvariantCulture)
                        : f)))
                .Order(StringComparer.Ordinal),
        ];
    }

    /// <summary>
    /// The slots: a save to slot 1 is listed with its mission time and found as the newest, its header checks, and it loads back; the
    /// load list ends with the restart line (12345678); the quick save is tagged; hard allows no slots.
    /// </summary>
    [RequiresTitleDataFact("igi2")]
    public void Slots_save_list_and_load()
    {
        string folder = Path.Combine(Path.GetTempPath(), "openigi-igi2-slots-" + Guid.NewGuid().ToString("N"));
        try
        {
            (RetailIgi2Mission1 m, _, _, Igi2TitlePlayer player) = Build();
            m.Tree.OfType<Igi2HumanPlayerTask>().Single().Human = player.Human;
            Saves.Igi2SaveSlots slots = new(folder);
            SaveOwner owner = new(0, 1, 11);
            Assert.True(slots.Save(owner, 1, m.Tree[0], 30 * 3725, Saves.Igi2SaveFormat.Context()));
            Assert.True(slots.Save(owner, SaveRules.QuickSave, m.Tree[0], 30, Saves.Igi2SaveFormat.Context()));
            File.SetLastWriteTimeUtc(slots.PathOf(Saves.Igi2SaveSlots.SlotFileName(owner, SaveRules.QuickSave)), DateTime.UtcNow.AddHours(-1));
            Assert.True(File.Exists(Path.Combine(folder, "savegames", "0-1-11-1.igi2save")));

            Assert.Equal(new SaveInfo(63, 11, 30 * 3725, true), slots.Check(owner, 1));
            Assert.Equal(1, slots.CountValid(owner));
            Assert.True(slots.TryFindNewest(owner, out int newest));
            Assert.Equal(1, newest);
            IReadOnlyList<Saves.Igi2SaveListing> lines = slots.Listings(owner, static key => key == Saves.Igi2SaveSlots.QuickSaveKey ? "Quicksave" : "Mission Time");
            Assert.Equal([1, SaveRules.QuickSave, 12345678], lines.Select(static l => l.Slot));
            Assert.EndsWith(" Mission Time: 1:02:05", lines[0].Text, StringComparison.Ordinal);
            Assert.Contains("[Quicksave]", lines[1].Text, StringComparison.Ordinal);
            Assert.Equal(new Saves.Igi2SaveListing(12345678, "menusystem/Restart Mission", true), lines[2]);

            (RetailIgi2Mission1 fresh, _, _, Igi2TitlePlayer again) = Build();
            fresh.Tree.OfType<Igi2HumanPlayerTask>().Single().Human = again.Human;
            Assert.True(slots.Load(owner, 1, fresh.Tree[0], Saves.Igi2SaveFormat.Context()).IsValid);
            Assert.False(slots.Load(owner, 2, fresh.Tree[0], Saves.Igi2SaveFormat.Context()).IsValid);
            Assert.True(Saves.Igi2SaveSlots.TryParseSlotFileName("savegames/0-1-11-5.igi2save", out SaveOwner parsed, out int slot));
            Assert.Equal((owner, 5), (parsed, slot));
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    /// <summary>
    /// List an isolated profile populated from an installed save. The number of slots a player has
    /// used in their own profile and the date of their last save are independent of this check.
    /// </summary>
    [RequiresIgi2SaveFact(RetailSaveFiles.Mission11)]
    public void Retail_slot_list_orders_saves_and_finds_the_newest()
    {
        string source = RetailSaveFiles.Find(RetailSaveFiles.Mission11).First();
        DirectoryInfo profile = Directory.CreateTempSubdirectory("openigi-igi2-slots-");
        try
        {
            Saves.Igi2SaveSlots slots = new(profile.FullName);
            SaveOwner owner = new(0, 0, 11);
            profile.CreateSubdirectory(Saves.Igi2SaveSlots.Folder);
            int[] occupied = [0, 1, 3, SaveRules.QuickSave];
            foreach (int slot in occupied)
            {
                string path = slots.PathOf(Saves.Igi2SaveSlots.SlotFileName(owner, slot));
                File.Copy(source, path);
                File.SetLastWriteTimeUtc(path, DateTime.UnixEpoch.AddDays(slot == 1 ? 10 : slot));
                Assert.Equal(11, slots.Check(owner, slot).MissionId);
            }

            Assert.Equal(3, slots.CountValid(owner));
            Assert.Equal([.. occupied, Saves.Igi2SaveSlots.RestartMission],
                slots.Listings(owner, static key => key).Select(static listing => listing.Slot));
            Assert.True(slots.TryFindNewest(owner, out int newest));
            Assert.Equal(1, newest);
        }
        finally
        {
            profile.Delete(recursive: true);
        }
    }

    /// <summary>The installed carry-over arms the player and survives a round trip through a fresh profile.</summary>
    [RequiresIgi2SaveFact("missions/co000012.qsc")]
    public void Retail_carry_over_reads_and_round_trips()
    {
        string root = GameDataSource.Igi2.RequireRoot();
        RetailIgi2Mission1 m = RetailIgi2Mission1.Load();
        Igi2PlayerWeapons weapons = Igi2Gameplay.Arm(m.Services!, m.Tree[0], m.Services!.Require<Igi2PlayerTuning>())!;
        (Igi2HumanPlayer armed, _, _) = Igi2PlayerFakes.OnFloor(weapons);
        m.Tree.OfType<Igi2HumanPlayerTask>().Single().Human = armed;
        List<string> misread = [];
        byte[] carry = File.ReadAllBytes(Path.Combine(root, "savegames", "missions", "co000012.qsc"));
        Assert.Equal(12, SaveScript.Check(carry, Saves.Igi2SaveFormat.Context()).MissionId);
        SaveScript.Load(carry, m.Tree[0], Saves.Igi2SaveFormat.Context(), misread);
        Assert.Empty(misread);
        Assert.Contains(weapons.Inventory.Weapons, static w => w.IsActive);

        string folder = Path.Combine(Path.GetTempPath(), "openigi-igi2-carry-" + Guid.NewGuid().ToString("N"));
        try
        {
            Saves.Igi2SaveSlots slots = new(folder);
            SaveOwner next = new(0, 0, 12);
            Assert.True(slots.SaveCarryOver(next, m.Tree.OfType<Igi2HumanPlayerTask>().Single()));
            byte[] written = File.ReadAllBytes(slots.PathOf(Saves.Igi2SaveSlots.CarryOverFileName(next)));
            Assert.EndsWith("co000012.qsc", Saves.Igi2SaveSlots.CarryOverFileName(next), StringComparison.Ordinal);
            SaveScript.Load(written, m.Tree[0], Saves.Igi2SaveFormat.Context(), misread);
            Assert.Empty(misread);
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    /// <summary>
    /// The mission's saves: on normal three saves a mission to the computer's five slots, each save using one and none once they are
    /// spent; a load puts the mission back and counts itself; hard has the slots and no saves.
    /// </summary>
    [RequiresTitleDataFact("igi2")]
    public void Mission_saves_spend_the_battery_and_count_loads()
    {
        string folder = Path.Combine(Path.GetTempPath(), "openigi-igi2-mission-saves-" + Guid.NewGuid().ToString("N"));
        try
        {
            (RetailIgi2Mission1 m, _, _, Igi2TitlePlayer player) = Build();
            m.Tree.OfType<Igi2HumanPlayerTask>().Single().Human = player.Human;
            int difficulty = 1;
            Saves.Igi2MissionSaves saves = new(new Saves.Igi2SaveSlots(folder), () => new SaveOwner(0, difficulty, 11), m.Run, player.Human);
            Assert.Equal(SaveRules.MenuSlots + 1, saves.Slots.Count);
            Assert.Equal(3, saves.SavesLeft);
            Assert.False(saves.Slots[0].IsUsed);

            Assert.True(saves.Save(0));
            Assert.True(saves.Save(1));
            Assert.False(saves.Save(SaveRules.MenuSlots));
            Assert.Equal(1, saves.SavesLeft);
            Assert.True(saves.Slots[0].IsUsed);
            Assert.True(saves.Save(0));
            Assert.Equal(0, saves.SavesLeft);
            Assert.False(saves.Save(1));

            Assert.True(saves.Load(1));
            Assert.Equal(1, player.Human.GameLoads);
            Assert.False(saves.Load(4));

            difficulty = 2;
            Assert.DoesNotContain(saves.Slots, static s => s.IsUsed);
            Assert.Equal(0, saves.SavesLeft);
            Assert.Equal(0f, saves.BatteryLevel);
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    /// <summary>
    /// The panes of glass mission 11's buildings hang are keyed as retail keys them (<c>GlassContainer_MakeHashKey</c>): exactly the
    /// keys a retail save of the mission lists.
    /// </summary>
    [RequiresIgi2SaveFact(RetailSaveFiles.Mission11)]
    public void Glass_panes_are_keyed_as_retail_keys_them()
    {
        string file = RetailSaveFiles.Find(RetailSaveFiles.Mission11).First();
        RetailIgi2Mission1 m = RetailIgi2Mission1.Load();
        GlassKeys retail = new();
        SaveContext context = Saves.Igi2SaveFormat.Context(guests: [retail]);
        Assert.True(SaveScript.Load(File.ReadAllBytes(file), m.Tree[0], context).IsValid);

        Collision.Igi2CollisionWorld world = Collision.Igi2CollisionWorld.Build(
            m.Level.Scene, m.Level.ModelFor, null, Igi2Gameplay.TerrainOwner, magic: m.Services!.Require<Igi2MagicObjTypes>());
        string[] ours = [.. world.Objects.Select(static o => (o.Owner as Collision.Igi2CollisionOwner)?.GlassKey).OfType<string>()];
        Assert.NotEmpty(retail.Keys);
        Assert.Equal(retail.Keys.Order(StringComparer.Ordinal), ours.Order(StringComparer.Ordinal));
    }

    private sealed class GlassKeys : ISaveSection
    {
        public List<string> Keys { get; } = [];

        public string CallName => "GlassContainer";

        public string Write() => string.Empty;

        public void Read(ISaveArguments arguments)
        {
            Assert.Equal(2, arguments.Count);
            Keys.Add(arguments.GetText(0));
        }

        public void LoadDone() { }
    }

    /// <summary>
    /// A pane takes a bullet's damage and holds until it reaches its threshold, between three quarters and one and a half; then it
    /// breaks, says so once, leaves the world on its glass tick (no solid, gone from the drawing, a 1 in the save) and is whole again
    /// when a save does not name it.
    /// </summary>
    [RequiresTitleDataFact("igi2")]
    public void A_pane_of_glass_breaks_and_comes_back()
    {
        RetailIgi2Mission1 m = RetailIgi2Mission1.Load();
        Collision.Igi2CollisionWorld world = Collision.Igi2CollisionWorld.Build(
            m.Level.Scene, m.Level.ModelFor, null, Igi2Gameplay.TerrainOwner, magic: m.Services!.Require<Igi2MagicObjTypes>());
        Interaction.Igi2GlassContainer glass = Interaction.Igi2GlassContainer.Build(world, m.Level.ModelFor, new IgiRandom(), explosions: null);
        Assert.NotEmpty(glass.Panes);
        Assert.All(glass.Panes, static p => Assert.InRange(p.Threshold, 0.75f, 1.5f));

        Interaction.Igi2Glass pane = glass.Panes[0];
        List<Interaction.Igi2GlassShatter> shattered = [];
        pane.Shattered = shattered.Add;
        OpenIGI.Game.Physics.WorldIntersection at = new() { Position = pane.Solid.Position };
        Weapons.Igi2WeaponTypeTask weapon = new();
        pane.WeaponHit(new Weapons.Igi2WeaponHit(at, 0.5f, new Vector3f(1000f, 0f, 0f), null, weapon, null));
        Assert.False(pane.IsBroken);
        pane.WeaponHit(new Weapons.Igi2WeaponHit(at, 1f, new Vector3f(1000f, 0f, 0f), null, weapon, null));
        Assert.True(pane.IsBroken);
        pane.WeaponHit(new Weapons.Igi2WeaponHit(at, 1f, new Vector3f(1000f, 0f, 0f), null, weapon, null));
        Interaction.Igi2GlassShatter shatter = Assert.Single(shattered);
        Assert.True(shatter.IsLocalImpact);
        Assert.Equal(7f, shatter.Velocity.X, 3);

        Assert.NotNull(pane.Solid.Mesh(0));
        glass.Run();
        Assert.True(pane.IsRemoved);
        Assert.Null(pane.Solid.Mesh(0));
        Assert.True(glass.IsGone(((Collision.Igi2CollisionOwner)pane.Solid.Owner).LevelId, pane.Solid.Position));
        Assert.Contains($"GlassContainer(\"{pane.Key}\", 1);", glass.SaveLines(), StringComparison.Ordinal);

        glass.Restore(new Dictionary<string, int>());
        Assert.False(pane.IsBroken);
        Assert.False(pane.IsRemoved);
        Assert.NotNull(pane.Solid.Mesh(0));
    }

    private const string Mission12Pane = "0-603_08_1-450";

    [RequiresTitleDataFact("igi2")]
    public void Mission_12_preserves_a_shattered_pane_through_a_save_and_fresh_load()
    {
        (RetailIgi2Mission1 mission, Interaction.Igi2GlassContainer glass) = Mission12Glass();
        Interaction.Igi2Glass pane = Assert.IsType<Interaction.Igi2Glass>(glass.Find(Mission12Pane));
        OpenIGI.Game.Physics.WorldIntersection at = new() { Position = pane.Solid.Position };
        pane.WeaponHit(new Weapons.Igi2WeaponHit(at, 2f, new Vector3f(1000f, 0f, 0f), null, new Igi2WeaponTypeTask(), null));
        glass.Run();
        Assert.True(pane.IsRemoved);

        SaveInfo info = Saves.Igi2SaveFormat.Info(12, 300);
        string script = Assert.IsType<string>(SaveScript.Create(mission.Tree[0], info, Saves.Igi2SaveFormat.Context(glass)));
        Assert.Contains($"GlassContainer(\"{Mission12Pane}\", 1);", script, StringComparison.Ordinal);
        (RetailIgi2Mission1 fresh, Interaction.Igi2GlassContainer restored) = Mission12Glass();
        Assert.DoesNotContain(restored.Panes, static p => p.IsBroken);
        Assert.Equal(info, SaveScript.Load(script, fresh.Tree[0], Saves.Igi2SaveFormat.Context(restored)));
        AssertBrokenPane(restored);
    }

    // A minimal reconstruction using the retail format and the key recorded in the original regression.
    // Keep this independent of SaveScript.Create so a writer and reader bug cannot cancel each other out.
    [RequiresTitleDataFact("igi2")]
    public void Mission_12_reads_a_broken_pane_from_a_retail_format_fragment()
    {
        ReadOnlySpan<byte> fragment = """
            SaveGameInfo(63, 12, 300);
            BreakScript();
            GlassContainer("0-603_08_1-450", 1);
            """u8;

        (RetailIgi2Mission1 mission, Interaction.Igi2GlassContainer glass) = Mission12Glass();
        SaveInfo header = SaveScript.Load(fragment.ToArray(), mission.Tree[0], Saves.Igi2SaveFormat.Context(glass));
        Assert.Equal(Saves.Igi2SaveFormat.Info(12, 300), header);
        AssertBrokenPane(glass);
    }

    /// <summary>The pane retail's save of mission 12 says is broken is broken once loaded, and gone after its tick.</summary>
    [RequiresIgi2SaveFact("0-0-12-2.igi2save")]
    public void A_retail_save_breaks_its_broken_glass()
    {
        string file = Path.Combine(GameDataSource.Igi2.RequireRoot(), "savegames", "0-0-12-2.igi2save");
        (RetailIgi2Mission1 mission, Interaction.Igi2GlassContainer glass) = Mission12Glass();
        SaveInfo header = SaveScript.Load(File.ReadAllBytes(file), mission.Tree[0], Saves.Igi2SaveFormat.Context(glass));
        Assert.True(header.IsValid);
        Assert.Equal(12, header.MissionId);
        AssertBrokenPane(glass);
    }

    private static (RetailIgi2Mission1, Interaction.Igi2GlassContainer) Mission12Glass()
    {
        RetailIgi2Mission1 m = RetailIgi2Mission1.Load(levelName: "level2");
        Collision.Igi2CollisionWorld world = Collision.Igi2CollisionWorld.Build(
            m.Level.Scene, m.Level.ModelFor, null, Igi2Gameplay.TerrainOwner, magic: m.Services!.Require<Igi2MagicObjTypes>());
        return (m, Interaction.Igi2GlassContainer.Build(world, m.Level.ModelFor, new IgiRandom(), explosions: null));
    }

    private static void AssertBrokenPane(Interaction.Igi2GlassContainer glass)
    {
        Interaction.Igi2Glass broken = Assert.Single(glass.Panes, static p => p.IsBroken);
        Assert.Equal(Mission12Pane, broken.Key);
        glass.Run();
        Assert.True(broken.IsRemoved);
        Assert.Null(broken.Solid.Mesh(0));
    }

    private static (RetailIgi2Mission1 Mission, Igi2Soldiers Soldiers, Igi2AiWorld Ai, Igi2TitlePlayer Player) Build(int? facing = null, int? behind = null)
    {
        RetailIgi2Mission1 m = RetailIgi2Mission1.Load(collision: true);
        (List<LoadedPack> packs, ResourceRegistry packResources) = Igi2LevelScene.Packs(m.Level);
        Igi2AnimationLibrary clips = Igi2AnimationLibrary.Load(packs, packResources);
        IgiRandom random = new();
        Igi2Soldiers soldiers = Igi2Gameplay.SpawnSoldiers(
            m.Tree[0],
            m.Services!,
            m.Collision!,
            clips,
            m.Level.ModelFor,
            m.Services!.Require<Igi2PlayerTuning>(),
            m.Sounds,
            random,
            Game.Ai.AiDifficulty.Normal,
            natives: m.Run.Natives,
            functions: m.Run.Functions);
        Assert.True(PlayerSpawn.TryFindGameplay(m.Level.Root, out PlayerSpawnPoint spawn));
        (Vector3d at, float gamma) = (spawn.Position, spawn.Gamma);
        if (facing is { } id)
        {
            // Fifteen metres along the soldier's view (the second column of his frame), turned to face him.
            Igi2HumanSoldierTask soldier = m.Tree.OfType<Igi2HumanSoldierTask>().Single(t => t.Id == id);
            float[] frame = EngineEuler.Rotation(0f, 0f, soldier.Gamma);
            at = new Vector3d(soldier.Position.X + (frame[1] * 61440.0), soldier.Position.Y + (frame[4] * 61440.0), soldier.Position.Z);
            gamma = soldier.Gamma + MathF.PI;
        }

        if (behind is { } back)
        {
            // A metre and a half behind the soldier, facing the way he faces.
            Igi2HumanSoldierTask soldier = m.Tree.OfType<Igi2HumanSoldierTask>().Single(t => t.Id == back);
            float[] frame = EngineEuler.Rotation(0f, 0f, soldier.Gamma);
            at = new Vector3d(soldier.Position.X - (frame[1] * 3072.0), soldier.Position.Y - (frame[4] * 3072.0), soldier.Position.Z);
            gamma = soldier.Gamma;
        }

        Formats.World.MefModel model = m.Level.ModelFor(spawn.Model)!;
        Igi2TitlePlayer player = Igi2TitlePlayer.Spawn(
            m.Collision!, Igi2Session.Start().Require<Igi2PlayerTuning>().General, at, gamma, Game.Ai.AiDifficulty.Normal, null, model.BoneHierarchy);
        player.Human.ModelRadius = model.NativeMarkerBound;
        player.Human.RootTranslation = model.BoneHierarchy!.Translations[0];
        player.Human.Model = Igi2BodyModel.From(spawn.Model, model);
        player.Human.Collider = new Collision.Igi2BoneCollider(player.Human, player.Human);
        m.Collision!.AddBody(player.Human.Collider);

        Igi2DetectionWorld detection = new(m.Collision, m.Materials)
        {
            FlowTicks = () => m.Run.Ticks,
            LevelTick = () => m.Run.LevelFlow?.Tick ?? 0,
        };
        foreach (Engine.Tasks.GameTask node in m.Tree)
        {
            if (node is Igi2HumanSoldierTask { Body: { } soldier })
            {
                detection.Detectables.Add(soldier);
            }
            else if (node is Igi2HumanPlayerTask)
            {
                detection.Detectables.Add(player.Human);
            }
        }

        VirtualFileSystem files = new();
        files.RegisterDevice(new LocalFileDevice(GameDataSource.Igi2.RequireRoot()));
        files.SetAlias(VirtualFileSystem.MissionAlias, "LOCAL:missions/location1/level1/");
        List<Igi2Human> humans = [player.Human, .. soldiers.Bodies];
        Igi2AiWorld ai = Igi2LevelAi.Build(new Igi2LevelAiSetup(
            m.Tree[0],
            new ResourceRegistry(files),
            m.Run.Natives,
            m.Run.Functions,
            player.Human,
            humans,
            random,
            () => m.Run.LevelFlow?.Tick ?? 0)
        {
            Detection = detection,
            FireTaskTypes = m.Services.Require<Igi2HumanWeapons>().FireTaskTypes,
            Config = m.Services.TryGet(out Igi2HumanAiConfig? config) ? config : null,
            Difficulty = 1,
            World = m.Services.Require<Igi2AiWorld>(),
        });
        return (m, soldiers, ai, player);
    }
}
