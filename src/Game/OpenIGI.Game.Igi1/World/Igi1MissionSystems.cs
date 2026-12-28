using System.Globalization;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Titles;
using OpenIGI.Engine.Events;
using OpenIGI.Engine.Tasks;
using OpenIGI.Formats;
using OpenIGI.Formats.Ai;
using OpenIGI.Game.Events;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Igi1.Modifiers;
using OpenIGI.Game.Level;
using OpenIGI.Game.Modifiers;

namespace OpenIGI.Game.Igi1.World;

/// <summary>Project I.G.I.'s own steps in bringing a mission up, each set among the host's by the names they stand before.</summary>
/// <remarks>
/// <para>
/// What the game is made of -- the cutscenes and objectives, the vehicles, the interactions, the cameras, the nav graphs, the
/// soldiers' brains and the level's walk -- and nothing of how it is drawn: the host's own systems, which hand what these leave
/// to the picture, run right after each. The order is the one the mission has always come up in.
/// </para>
/// <para>
/// A mod finds them by <see cref="MissionSystemNames"/> like any other, so it can replace the game's half of a step and keep
/// the host's.
/// </para>
/// </remarks>
public static class Igi1MissionSystems
{
    /// <summary>Inserts the game's steps among the host's.</summary>
    /// <param name="systems">The host's systems, the game's to be set among them.</param>
    /// <param name="game">The game the steps bring up.</param>
    /// <param name="host">What the host tells the steps.</param>
    /// <param name="sounds">Where the level's own sounds play.</param>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    public static void AddTo(LevelSystems<MissionLevelBuild> systems, Igi1Gameplay game, IMissionSetupHost host, IMissionSoundHost sounds)
    {
        ArgumentNullException.ThrowIfNull(systems);
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(sounds);

        systems
            .InsertBefore(MissionSystemNames.Terrain, new LevelSystem<MissionLevelBuild>(MissionSystemNames.Modifiers, b =>
            {
                MissionModifiers modifiers = MissionModifiers.Current;
                LevelRewrite rewrite = Igi1LevelModifiers.Rewrite(b.LevelRoot, modifiers, b.Id);
                if (modifiers.Randomizes)
                {
                    host.Logger.Information("Modifiers", $"Seed {modifiers.Seed}: {rewrite}.");
                }
            }))
            .InsertBefore(MissionSystemNames.TestCaptures, new LevelSystem<MissionLevelBuild>(MissionSystemNames.Cutscenes, b =>
            {
                game.World.LevelRoot = b.LevelRoot;
                game.World.MissionId = b.Id;
                b.MissionText = game.Setup.BuildCutscenes(b.Loaded, b.LevelRoot, b.Walker, () => b.Kept<OpenIGI.Game.World.MissionObjectiveRuntime>());
            }))
            .InsertBefore(MissionSystemNames.TestCaptures, new LevelSystem<MissionLevelBuild>(MissionSystemNames.Objectives, b =>
                game.Setup.BuildObjectives(
                    b.LevelRoot,
                    b.MissionText ?? throw Missing(MissionSystemNames.Cutscenes),
                    game.Tick.AreaPlayerNow,
                    made =>
                    {
                        made.PartnerPlayers = game.Tick.PartnerAreaPlayers;
                        b.Keep(made);
                        BringComputerUp(game, b, made, host);
                    })))
            .InsertBefore(MissionSystemNames.SceneView, new LevelSystem<MissionLevelBuild>(MissionSystemNames.LampDamage, b =>
            {
                var world = b.PreparedWorld ?? throw Missing(MissionSystemNames.Scene);
                var lamps = world.PrepareLamps(b.Id, GameTitle.Igi1.Id, AssetFormatProfile.Igi1);
                game.World.LampDamage = new Igi1LampDamage(lamps.Fixtures, b.Id, world.Result.Scene.Placements);
            }))
            .InsertBefore(MissionSystemNames.SceneView, new LevelSystem<MissionLevelBuild>(MissionSystemNames.Vehicles, b =>
                game.Setup.BuildVehicles(
                    b.Loaded,
                    b.LevelRoot,
                    b.Id,
                    b.Scene ?? throw Missing(MissionSystemNames.Scene),
                    b.Solids ?? throw Missing(MissionSystemNames.Scene))))
            .InsertBefore(MissionSystemNames.InteractionsView, new LevelSystem<MissionLevelBuild>(MissionSystemNames.Interactions, b =>
            {
                game.Audio.ForgetAmbience();
                game.Setup.BuildInteractions(
                    b.Loaded, b.LevelRoot, b.Solids ?? throw Missing(MissionSystemNames.Scene), b.Scene?.Placements);
                game.Impacts.ConnectSoldiers();
            }))
            .InsertAfter(MissionSystemNames.Interactions, new LevelSystem<MissionLevelBuild>(MissionSystemNames.MapLogic, b =>
            {
                // The map's working parts (an imported map's doors, traps and buttons) run where the level's walk reaches them.
                game.World.MapWorld = null;
                game.World.MapLogic = null;
                if (b.Scene is { } scene && b.Solids is { } solids)
                {
                    Igi1MapWorld world = new(game.World, solids, scene.Placements, game.Harm, sounds);
                    game.World.MapLogic = OpenIGI.Game.MapLogic.MapLogicLevel.Build(b.LevelRoot, world);
                    game.World.MapWorld = game.World.MapLogic is null ? null : world;
                    if (game.World.MapLogic is { } logic)
                    {
                        logic.Trace = said => host.Logger.Debug("MapLogic", said);
                        host.Logger.Information("MapLogic", string.Create(CultureInfo.InvariantCulture, $"{logic.Tasks.Count} working part(s): {string.Join(", ", logic.Tasks.GroupBy(static t => t.Type.Name).Select(static g => $"{g.Count()} {g.Key}"))}."));
                    }
                }
            }))
            .InsertBefore(MissionSystemNames.CamerasView, new LevelSystem<MissionLevelBuild>(MissionSystemNames.Cameras, b =>
            {
                game.Audio.ForgetCameras();
                host.StopCutsceneSounds();

                // Mission 14 has no live terrain: its cameras see through the placed models alone.
                b.WorldTrace = game.Setup.BuildCameras(
                    b.LevelRoot,
                    b.Scene ?? throw Missing(MissionSystemNames.Scene),
                    b.Solids ?? throw Missing(MissionSystemNames.Scene),
                    b.Loaded.Terrain is { IsUsable: true } terrain ? terrain : null);
            }))
            .InsertBefore(MissionSystemNames.LightBakes, new LevelSystem<MissionLevelBuild>(MissionSystemNames.NavGraphs, b =>
            {
                b.Graphs = game.Setup.ReadNavGraphs(b.Loaded, b.LevelRoot, b.Scene?.Placements);
                host.EndStage("reading the nav graphs");
            }))
            .InsertBefore(MissionSystemNames.AlarmsView, new LevelSystem<MissionLevelBuild>(MissionSystemNames.NavigationAi, b =>
            {
                if (b.Scene is null)
                {
                    throw Missing(MissionSystemNames.Scene);
                }

                if (game.World.Soldiers is null)
                {
                    return;
                }

                Dictionary<int, GraphFile> graphs = b.Graphs ?? throw Missing(MissionSystemNames.NavGraphs);
                game.Audio.ForgetSirens();
                game.Setup.AnimateSoldiers(
                    b.LevelRoot,
                    b.Scene,
                    b.WorldTrace ?? throw Missing(MissionSystemNames.Cameras),
                    graphs,
                    host.Difficulty,
                    host.DifficultySource,
                    Igi1GameplayCVars.AiModel.Value == OpenIGI.Game.Ai.AiModel.Modern && b.Loaded.Terrain is { IsUsable: true } lit ? Igi1GroundLight.Of(lit, b.LevelRoot) : null);
            }))
            .MarkAiSetup(MissionSystemNames.NavigationAi)
            .InsertAfter(MissionSystemNames.AlarmsView, new LevelSystem<MissionLevelBuild>(MissionSystemNames.LevelWalk, b =>
                game.Tick.AttachToLevelWalk(b.LevelRoot)))
            .Add(new LevelSystem<MissionLevelBuild>(MissionSystemNames.Events, b =>
            {
                game.World.EventWatch = null;
                if (b.Services.TryGet(out GameEvents? events))
                {
                    game.World.EventWatch = new Igi1EventWatch(game.World, events);
                    events.Raise(new LevelLoaded(GameTitle.Igi1, b.Id));
                }
            }))
            .Add(new LevelSystem<MissionLevelBuild>(MissionSystemNames.Saves, _ =>
            {
                // A level starts with its clock at nought and its saves unused; a save read onto it brings its own counts. The
                // world outlives its levels -- the menu's backdrop ticked on it, a restart left the last attempt's time on it --
                // so a level started afresh (a restarted mission, one begun from the menu) begins as one loaded cold does, as a
                // run's replay begins it. The missiles' stream with it: drawn by the attempt before, it would not be the stream
                // a replay of this level starts from.
                game.World.PlayerTicks = 0;
                game.World.SceneClock.Reset();
                game.World.SavesUsed = 0;
                game.World.GameLoads = 0;
                game.World.MissileStream.Restart();
                game.Saves = new Saves.Igi1MissionSaves(game.World, game.SaveSession, host, game.MakeReadyForSave);

                // A save game read onto this level may put back a gun or a box of rounds taken since: its task stays to come
                // back to. Not in a session with other players, whose level keeps no saves of its own.
                bool kept = game.SaveGames is not null;
                game.World.GunPickups?.WithdrawsTakenTasks = kept;
                game.World.GenericPickups?.WithdrawsTakenTasks = kept;
                if (game.Saves.ApplyPending())
                {
                    host.Logger.Information("Saves", "The level was put back as a save game kept it.");
                }
            }));
    }

    // A step ran before the one it depends on.
    private static InvalidOperationException Missing(string name) => new($"The mission system '{name}' has not run.");

    /// <summary>Gives the computer the level's text, variables, objectives and limit, closed, as each level comes up.</summary>
    private static void BringComputerUp(Igi1Gameplay game, MissionLevelBuild b, OpenIGI.Game.World.MissionObjectiveRuntime objectives, IMissionSetupHost host)
    {
        game.ComputerWorld.BindLayout(host.Resources.FileSystem, host.Logger);
        game.ComputerWorld.Strings = b.MissionText;
        game.ComputerWorld.Variables = host.Game.Variables;
        if (game.World.Computer is not { } computer)
        {
            return;
        }

        computer.Close();
        computer.Objectives = objectives;
        computer.Limit = null;
        computer.MapPosition = default;

        // 0x466F60: the last DefineComputerLimit made is the computer's.
        foreach (GameTask limit in b.LevelRoot.DescendantsOfType("DefineComputerLimit"))
        {
            if (limit.TryGetScriptValue("Position", out OpenIGI.Core.Numerics.Vector3d centre))
            {
                float size = limit.GetScriptValueOrDefault("Quadrant Size (m)", 0f);
                computer.Limit = new OpenIGI.Game.Computer.ComputerMapLimit(centre, size);
            }
        }
    }
}
