using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Audio;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Igi2.Animation;
using OpenIGI.Game.Igi2.Audio;
using OpenIGI.Game.Igi2.Collision;
using OpenIGI.Game.Igi2.Humans;
using OpenIGI.Game.Igi2.Player;
using OpenIGI.Game.Igi2.ViewModel;
using OpenIGI.Game.Igi2.Weapons;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi2.World;

/// <summary>One attempt to start a level. The order fixes when scripts run and what consumes the run's random stream.</summary>
internal sealed partial class Igi2MissionSetup(
    TitlePlayerRequest request,
    Igi2CollisionWorld world,
    Func<string, Formats.World.MefModel?> models,
    Igi2AnimationLibrary clips,
    Igi2PlayerTuning? tuning,
    Igi2Sounds sounds)
{
    internal static Igi2TitlePlayer? Start(in TitlePlayerRequest request, SoundBank? samples)
    {
        ArgumentNullException.ThrowIfNull(request.Services);
        Igi2WorldGeometry geometry = Igi2WorldGeometry.For(request.World, request.Built);
        Func<string, Formats.World.MefModel?> models = geometry.Models;
        if (!PlayerSpawn.TryFindGameplay(request.World.LevelRoot, out PlayerSpawnPoint spawn)
            && !Igi2Gameplay.TryFindMultiplayerSpawn(request.World.LevelRoot, models, out spawn))
        {
            return null;
        }

        Igi2CollisionWorld world = Igi2Gameplay.BuildCollision(request.World, request.Built, geometry);
        request.Services.TryGet(out Igi2PlayerTuning? tuning);
        ArgumentNullException.ThrowIfNull(request.World.Mission);
        Igi2AnimationLibrary clips = geometry.Clips;
        Igi2PlayerWeapons? weapons = Igi2Gameplay.Arm(request.Services, request.World.LevelRoot, tuning, clips);
        Igi2MissionSetup setup = new(request, world, models, clips, tuning, Igi2Gameplay.LoadLevelSounds(request, samples));
        Igi2TitlePlayer player = setup.PlacePlayer(spawn, weapons);
        setup.PrepareCombat(player, weapons);
        setup.PrepareAnimation(player, spawn);
        setup.SpawnActors(player);
        setup.ConnectHumans(player);
        setup.BeginLevel(player);
        return player;
    }

    // These are registered once per installation. Their callbacks and roster entries refer to one task tree.
    internal static void Release(Engine.Titles.IServiceCatalog services)
    {
        if (services.TryGet(out Scripting.Igi2ScriptFunctions? scripts))
        {
            scripts.Level = null;
        }

        if (services.TryGet(out Ai.Runtime.Igi2AiWorld? ai))
        {
            ai.ReleaseLevel();
        }

        if (services.TryGet(out Flow.Igi2LevelNatives? natives))
        {
            natives.StandIn = null;
            natives.Bind(null, static _ => null, null);
        }

        if (services.TryGet(out Igi2Water? water))
        {
            water.Clear();
            water.FlowTicks = static () => 0;
        }

        if (services.TryGet(out Computer.Igi2Computer? computer))
        {
            computer.BeginLevel();
        }

        if (services.TryGet(out Menus.Igi2InGameMenu? menu))
        {
            menu.ReleaseLevel();
        }
    }

    private Igi2TitlePlayer PlacePlayer(PlayerSpawnPoint spawn, Igi2PlayerWeapons? weapons)
    {
        Igi2HumanPlayerGeneral general = tuning?.General ?? Igi2HumanPlayerGeneral.Unset;
        Igi2BoneHierarchy? rig = models(spawn.Model)?.BoneHierarchy;
        string? armsModel = Igi2Gameplay.FirstPersonModel(models, PlayerSpawn.FindGameplayTask(request.World.LevelRoot) as Igi2HumanPlayerTask);
        Igi2BoneHierarchy? arms = armsModel is null ? null : models(armsModel)?.BoneHierarchy;
        Igi2TitlePlayer player = Igi2TitlePlayer.Spawn(world, general, spawn.Position, spawn.Gamma, request.Difficulty, clips, rig, weapons, arms, sounds);
        player.ComputerFonts = Igi2ScreenResources.ComputerLayout(request.World.Resources.FileSystem, request.World.Logger);
        player.GameConfig = request.Services.TryGet(out Config.Igi2GameConfig? gameConfig) ? gameConfig : null;
        player.ModelAttachments = new Igi2ModelAttachments(models,
            request.Services.TryGet(out Igi2MagicObjTypes? attachmentTypes) ? attachmentTypes : null);
        player.Casings = new Igi2GunCasings(models);
        player.OverlayTypeNames = Igi2Gameplay.OverlayTypeNames(request.Natives);
        if (request.Services.TryGet(out Igi2WhizzbyClock? clock))
        {
            player.Human.WhizzbyClock = clock;
        }

        if (request.Services.TryGet(out Igi2DeadBodySoundCycle? deadBodySounds))
        {
            player.Human.DeadBodySounds = deadBodySounds;
        }

        player.MapModels = models;
        player.SpawnKit = new Igi2PlayerSpawnKit(
            world, general, request.Difficulty, clips, models, tuning, sounds, request.Services, Multiplayer.Igi2LookPacks.WithLooks(models, request.World.Resources));
        player.Human.Model = Igi2BodyModel.From(spawn.Model, models(spawn.Model));
        player.Human.Collider = new Igi2BoneCollider(player.Human, player.Human);

        // Another game's player standing for the level's own: this one is not in the world, nor struck by its blasts.
        player.StoodFor = PlayerSpawn.FindGameplayTask(request.World.LevelRoot) is Igi2HumanPlayerTask { Driver: not null } claimed ? claimed : null;
        if (player.StoodFor is null)
        {
            world.AddBody(player.Human.Collider);
        }
        player.Human.View.ObjectModel = armsModel ?? string.Empty;
        return player;
    }

    private void PrepareAnimation(Igi2TitlePlayer player, PlayerSpawnPoint spawn)
    {
        if (request.Services.TryGet(out Igi2AnimTriggers? triggers))
        {
            player.Human.AnimTriggers = triggers;
        }

        if (models(spawn.Model) is { } body)
        {
            // BoneDynCubeObj_SetLODVirModel (igi2 0x567BE0): the root's bind translation and the mesh's radius.
            player.Human.ModelRadius = body.NativeMarkerBound;
            if (body.BoneHierarchy is { BoneCount: > 0 } bones)
            {
                player.Human.RootTranslation = bones.Translations[0];
            }
        }
        player.Human.WeaponCycle = tuning?.WeaponCycle ?? [];
    }

    private void SpawnActors(Igi2TitlePlayer player)
    {
        IReadOnlyDictionary<Engine.Tasks.GameTask, string>? worn = request.World.LevelRoot is { } facesRoot ? Igi2HumanFaces.Assign(facesRoot) : null;
        player.Soldiers = request.World.LevelRoot is { } levelRoot
            ? Igi2Gameplay.SpawnSoldiers(
                levelRoot,
                request.Services,
                world,
                clips,
                models,
                tuning,
                sounds,
                player.Human.Random,
                player.Human.Difficulty,
                player.Human.Pickups,
                player.Grenades,
                request.Natives,
                request.Services.TryGet(out Scripting.Igi2ScriptFunctions? lineFunctions) ? lineFunctions : null,
                worn,
                player.Casings)
            : null;

        // The level's figures: each its face, its clips and its first pause, from the module's blink stream; then its weapon expression.
        if (request.World.LevelRoot is { } figuresRoot && worn is not null)
        {
            IgiRandom blink = new(unchecked((uint)-912896271), unchecked((uint)-463112362), unchecked((uint)-1522052915));
            List<Igi2EditBoneObjTask> figures = [];
            foreach (Igi2EditBoneObjTask figure in figuresRoot.Descendants().OfType<Igi2EditBoneObjTask>())
            {
                figure.Prepare(clips, models, worn.TryGetValue(figure, out string? face) ? face : figure.Model, blink);
                if (request.Natives is { } figureNatives && request.Services.TryGet(out Scripting.Igi2ScriptFunctions? figureFunctions))
                {
                    figure.AfterLoad(figureNatives, figureFunctions);
                }

                figures.Add(figure);
            }

            player.Figures = figures;
        }
        // The soldiers are who a face-to-face fight can be had with.
        player.Human.FrontTargets = () => player.Soldiers?.Bodies ?? [];

        if (player.Soldiers is { } soldiers && player.Explosions is { } blasts)
        {
            foreach (Soldiers.Igi2HumanSoldier soldier in soldiers.Bodies)
            {
                blasts.AddTarget(soldier);
            }
        }
    }

    private void ConnectHumans(Igi2TitlePlayer player)
    {
        // Human_ptQTaskList: every human registered in the world, the bodies each move is kept out of.
        List<Igi2Human> humans = Igi2Gameplay.LevelHumans(request.World.LevelRoot, player);

        // Particle2DDynCubeObj's module: one stream and collision phase for every system the level makes.
        Igi2Particles particles = new(world, player.Dynamic, new OpenIGI.Game.World.Particles.Particle2DSprites(request.World.Resources.FileSystem).FramesOf);
        if (player.Explosions is { } grenadeEffects)
        {
            grenadeEffects.Humans = humans;
            grenadeEffects.Particles = particles;
        }
        // Human_s.ptGroundQTaskRef as a save names it: the level's tasks, and its AI's graphs once they are made.
        Collision.Igi2LevelGrounds? grounds = request.World.LevelRoot is { } groundsRoot
            ? new Collision.Igi2LevelGrounds(groundsRoot, world, () => player.Ai?.Graphs)
            : null;
        foreach (Igi2Human human in humans)
        {
            if (human.Surroundings is Igi2LevelSurroundings surroundings)
            {
                surroundings.Humans = humans;
                surroundings.Particles = particles;
                surroundings.Grounds = grounds;
            }
        }

        player.MapHumans = humans;
    }

    private void BeginLevel(Igi2TitlePlayer player)
    {
        player.MissionId = request.World.Mission.Descriptor.Id;
        player.Quirks = request.Services.TryGet(out Igi2Quirks? quirks) ? quirks : new Igi2Quirks();
        Engine.Tasks.GameTask? taskRoot = request.World.LevelRoot;
        player.LevelRoot = taskRoot;
        player.TaskById = id => taskRoot?.Tree.FromId(id);
        player.Level = Igi2Gameplay.LevelRun(request, player);
        player.Saves = MissionSaves(request, player);
        if (taskRoot is not null && request.Services.TryGet(out Engine.Events.GameEvents? events))
        {
            player.EventWatch = new Igi2EventWatch(player, taskRoot, events);
            events.Raise(new Events.LevelLoaded(Core.Titles.GameTitle.Igi2, player.MissionId));
        }
    }

    /// <summary>
    /// The mission's save games, kept where retail keeps them, in the game's own <c>savegames</c> folder, so each game reads the
    /// other's; and the weapons the last mission left, given to the player as the level starts when it asks for them
    /// (<c>Game_LoadCarryOver</c>, after the level's objects).
    /// </summary>
    private static Saves.Igi2MissionSaves? MissionSaves(in TitlePlayerRequest request, Igi2TitlePlayer player)
    {
        if (player.Level is not { } level)
        {
            return null;
        }

        string folder = request.World.Resources.FileSystem.TryGetDevice(Engine.Vfs.LocalFileDevice.DeviceName, out Engine.Vfs.IFileDevice? device)
            && device is Engine.Vfs.LocalFileDevice local
            ? local.RootDirectory
            : Path.Combine(Core.Configuration.SettingsPaths.GetUserDirectory(), "igi2");
        request.Services.TryGet(out Config.Igi2GameConfig? config);
        int mission = request.World.Mission.Descriptor.Id;
        Saves.Igi2MissionSaves saves = new(
            new Saves.Igi2SaveSlots(folder),
            () => new SaveOwner(config?.ActiveIndex ?? 0, config?.Active?.Difficulty ?? (int)player.Human.Difficulty, mission),
            level,
            player.Human)
        {
            Glass = player.Glass,
            Pickups = player.Human.Pickups,
            Mines = () => player.Mines,
            Sounds = player.Sounds,
            Loaded = player.ResetLook,
            Reported = player.TellSaveReport,
            StatusMessages = player.StatusMessages,
            OwnSections = [Soldiers.Igi2Soldiers.CloseCombatSection(() => player.Soldiers)],
            PlayedMods = request.Services.TryGet(out Engine.Titles.PlayedMods? played) ? played.Mods : [],
        };
        if (PlayerSpawn.FindGameplayTask(request.World.LevelRoot) is Igi2HumanPlayerTask task)
        {
            saves.LoadCarryOver(task);
        }

        // The menus answer from these slots; a slot the load list asked for is loaded once the level is made (Game_CreateHandler).
        if (request.Services.TryGet(out Saves.Igi2SaveSession? session))
        {
            session.Slots = saves.SlotStore;
            session.Owner = saves.Owner;
            if (session.TakePendingLoadSlot() is var slot and >= 0)
            {
                saves.Load(slot);
            }
        }

        return saves;
    }
}
