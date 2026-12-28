using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Audio;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Igi2.Animation;
using OpenIGI.Game.Igi2.Audio;
using OpenIGI.Game.Igi2.Collision;
using OpenIGI.Game.Igi2.Flow;
using OpenIGI.Game.Igi2.Humans;
using OpenIGI.Game.Igi2.Systems;
using OpenIGI.Game.Igi2.ViewModel;
using OpenIGI.Game.Igi2.Weapons;
using OpenIGI.Game.Igi2.World;
using OpenIGI.Game.Level;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi2.Player;

/// <summary>I.G.I. 2's own player for the host: the ported <c>HumanPlayer</c> over the level's collision.</summary>
/// <remarks>
/// <para>
/// The level's <c>HumanPlayer</c> task says where the player stands and which way it faces. The collision world is
/// built from the same placements and ground the scene walk produced; the tuning is the one <c>humanplayer.qvm</c>
/// declared at start-up. The player is made as <c>HumanPlayer_CreateHandler</c> makes it and ticked as the original
/// ticks it: the channels read, <c>HumanPlayer_Update</c>, then the delayed half.
/// </para>
/// <para>
/// The body plays the clips the level's packs load, picked by state through the held weapon
/// (<see cref="Igi2HumanAnimation"/>), and the view carries the level's first-person model with the weapon in hand,
/// which the host draws through <see cref="ITitleFirstPerson"/>. The level's sound definitions are read as the level is,
/// and the simulation can play its sound cues through an optional mixer.
/// The title's <see cref="Igi2MissionSetup"/> owns activation of the level, actors and event subscriptions.
/// </para>
/// </remarks>
public sealed partial class Igi2Gameplay : ITitleGameplay, Hosting.ITitleCommands
{
    /// <summary>What a terrain hit reports as struck.</summary>
    public const string TerrainOwner = "Terrain";

    /// <summary>The model the first-person view falls back to, <c>005_01_1</c>.</summary>
    public const string FirstPersonFallbackModel = "005_01_1";

    /// <inheritdoc/>
    /// <remarks>
    /// config.c Config_Open; humanplayer.c HumanPlayer_StateSignalHandler: held crouch and the three stance edges are separate actions.
    /// The keys are the shared layout's standard (PlayerProfile.TitleRowMoves brings an older profile over): crouch on the left
    /// Ctrl and walk/run on the left Shift as in Project I.G.I., prone on Z, the stance steps on Insert and Delete, the thermal
    /// goggles on N (night vision's key, clear of the co-op mark's T) and the inventory on I. The weapon categories' numpad
    /// alternates are the original's, the number row being the shared actions'. A touch screen offers the goggles, going
    /// prone and the title's own crouch as buttons of their own.
    /// </remarks>
    public IReadOnlyList<TitleInputBinding> InputBindings { get; } =
    [
        new((ulong)Igi2PlayerAction.LowerStance, new("Title_igi2_LowerStance", Game.Config.InputBindingKeyNames.KeyboardDevice, "KEY_DELETE"), "Lower stance"),
        new((ulong)Igi2PlayerAction.LowerStance, new("Title_igi2_LowerStanceAlt", Game.Config.InputBindingKeyNames.KeyboardDevice, Game.Config.PlayerProfile.UnboundKey), "Lower stance (alternate)"),
        new((ulong)Igi2PlayerAction.RaiseStance, new("Title_igi2_RaiseStance", Game.Config.InputBindingKeyNames.KeyboardDevice, "KEY_INSERT"), "Raise stance"),
        new((ulong)Igi2PlayerAction.RaiseStance, new("Title_igi2_RaiseStanceAlt", Game.Config.InputBindingKeyNames.KeyboardDevice, Game.Config.PlayerProfile.UnboundKey), "Raise stance (alternate)"),
        new((ulong)Igi2PlayerAction.ToggleStandLie, new("Title_igi2_ToggleStandLie", Game.Config.InputBindingKeyNames.KeyboardDevice, "KEY_Z"), "Toggle stand/prone", Touch: TitleTouchControl.Prone),
        new((ulong)Igi2PlayerAction.Crouch, new("Title_igi2_Crouch", Game.Config.InputBindingKeyNames.KeyboardDevice, "KEY_LEFT_CTRL"), "Crouch", PlayerAction.Crouch, TitleTouchControl.Crouch),
        new((ulong)Igi2PlayerAction.Crouch, new("Title_igi2_CrouchAlt", Game.Config.InputBindingKeyNames.KeyboardDevice, "KEY_RIGHT_CTRL"), "Crouch (alternate)"),
        new((ulong)Igi2PlayerAction.ToggleWalkRun, new("Title_igi2_ToggleWalkRun", Game.Config.InputBindingKeyNames.KeyboardDevice, "KEY_LEFT_SHIFT"), "Toggle walk/run", PlayerAction.ToggleWalkRun),
        new((ulong)Igi2PlayerAction.ToggleWalkRun, new("Title_igi2_ToggleWalkRunAlt", Game.Config.InputBindingKeyNames.KeyboardDevice, "KEY_CAPITAL"), "Toggle walk/run (alternate)"),
        new((ulong)Igi2PlayerAction.Thermal, new("Title_igi2_Thermal", Game.Config.InputBindingKeyNames.KeyboardDevice, "KEY_N"), "Thermal goggles", Touch: TitleTouchControl.Thermal),
        new((ulong)Igi2PlayerAction.Thermal, new("Title_igi2_ThermalAlt", Game.Config.InputBindingKeyNames.KeyboardDevice, "KEY_PAGEUP"), "Thermal goggles (alternate)"),
        new((ulong)Igi2PlayerAction.Inventory, new("Title_igi2_Inventory", Game.Config.InputBindingKeyNames.KeyboardDevice, "KEY_I"), "Show/hide inventory"),
        new((ulong)Igi2PlayerAction.Inventory, new("Title_igi2_InventoryAlt", Game.Config.InputBindingKeyNames.KeyboardDevice, "KEY_DIVIDE"), "Show/hide inventory (alternate)"),
        new((ulong)Igi2PlayerAction.WeaponCategory3, new("Title_igi2_WeaponCategory3Alt", Game.Config.InputBindingKeyNames.KeyboardDevice, "KEY_NUMPAD1"), "Main weapons (numpad)"),
        new((ulong)Igi2PlayerAction.WeaponCategory2, new("Title_igi2_WeaponCategory2Alt", Game.Config.InputBindingKeyNames.KeyboardDevice, "KEY_NUMPAD2"), "Pistols (numpad)"),
        new((ulong)Igi2PlayerAction.WeaponCategory1, new("Title_igi2_WeaponCategory1Alt", Game.Config.InputBindingKeyNames.KeyboardDevice, "KEY_NUMPAD3"), "Knife (numpad)"),
        new((ulong)Igi2PlayerAction.WeaponCategory4, new("Title_igi2_WeaponCategory4Alt", Game.Config.InputBindingKeyNames.KeyboardDevice, "KEY_NUMPAD4"), "Weapon category 4 (numpad)"),
        new((ulong)Igi2PlayerAction.WeaponCategory5, new("Title_igi2_WeaponCategory5Alt", Game.Config.InputBindingKeyNames.KeyboardDevice, "KEY_NUMPAD5"), "Weapon category 5 (numpad)"),
        new((ulong)Igi2PlayerAction.WeaponCategory6, new("Title_igi2_WeaponCategory6Alt", Game.Config.InputBindingKeyNames.KeyboardDevice, "KEY_NUMPAD6"), "Weapon category 6 (numpad)"),
        new((ulong)Igi2PlayerAction.WeaponCategory7, new("Title_igi2_WeaponCategory7Alt", Game.Config.InputBindingKeyNames.KeyboardDevice, "KEY_NUMPAD7"), "Weapon category 7 (numpad)"),
        new((ulong)Igi2PlayerAction.WeaponCategory9, new("Title_igi2_WeaponCategory9Alt", Game.Config.InputBindingKeyNames.KeyboardDevice, "KEY_NUMPAD9"), "Weapon category 9 (numpad)"),
    ];

    /// <inheritdoc/>
    public ITitlePlayer? CreatePlayer(in TitlePlayerRequest request) => CreatePlayerWithSounds(request, null);

    internal ITitlePlayer? CreatePlayerWithSounds(in TitlePlayerRequest request, SoundBank? samples) =>
        _lastPlayer = Igi2MissionSetup.Start(request, samples);

    internal void ReleasePlayer() => _lastPlayer = null;

    /// <summary>The overlay task types' names by the ids the session's <c>TASKTYPE_*</c> constants give them.</summary>
    internal static Dictionary<int, string> OverlayTypeNames(OpenIGI.Scripting.Runtime.NativeRegistry? natives)
    {
        Dictionary<int, string> names = [];
        if (natives is null)
        {
            return names;
        }

        foreach ((string constant, string type) in Weapons.Igi2WeaponConstants.TaskTypes)
        {
            if (type.EndsWith("Overlay", StringComparison.Ordinal)
                && natives.TryResolve(constant, out OpenIGI.Scripting.Runtime.QvmSymbol? symbol))
            {
                names.TryAdd(symbol.Read().ToInt32(), type);
            }
        }

        return names;
    }

    internal static Ai.Runtime.Igi2AiWorld? LevelAi(Engine.Titles.IServiceCatalog services) =>
        services.TryGet(out Ai.Runtime.Igi2AiWorld? ai) ? ai : null;

    /// <summary>Makes the level's soldiers over its collision, each armed by its own weapon script.</summary>
    /// <param name="root">The level.</param>
    /// <param name="services">The session's tables.</param>
    /// <param name="world">The level's collision.</param>
    /// <param name="clips">The level's clips.</param>
    /// <param name="models">Resolves a placed model to its mesh.</param>
    /// <param name="tuning">The player tuning, whose ammunition limits bound every human's inventory, or <see langword="null"/>.</param>
    /// <param name="sounds">The level's sounds.</param>
    /// <param name="random">The session's run stream.</param>
    /// <param name="difficulty">The session's difficulty, which tunes the soldiers' hit points.</param>
    /// <param name="pickups">The level's pickups, which a dying soldier's weapon joins; <see langword="null"/> for none.</param>
    /// <param name="grenades">The level's grenades, which a soldier's throw joins; <see langword="null"/> for none.</param>
    /// <param name="natives">The session's script namespace, which the minds' type names are read in; <see langword="null"/> to leave them unread.</param>
    /// <param name="functions">The natives those names may call.</param>
    /// <param name="worn">The model each soldier wears, its face given (<see cref="Igi2HumanFaces.Assign"/>).</param>
    /// <param name="casings">Where the soldiers' spent casings fly, or <see langword="null"/> for nowhere.</param>
    /// <returns>The soldiers.</returns>
    /// <remarks>
    /// Every human's inventory is made within the ammunition limits (<c>Human_CreateHandler</c>, <c>igi2 0x4FDC90</c>) and filled by
    /// its <c>Weapon</c> script once loaded (<c>Human_UpdateInternalDataAfterCarryoverHandler</c>, <c>0x4FF440</c>). Each soldier
    /// stands (<see cref="Soldiers.Igi2StandingSoldierMind"/>) until the level's AI gives it its mind (<see cref="Ai.Runtime.Igi2LevelAi"/>).
    /// </remarks>
    public static Soldiers.Igi2Soldiers SpawnSoldiers(
        Engine.Tasks.GameTask root,
        Engine.Titles.IServiceCatalog services,
        Igi2CollisionWorld world,
        Igi2AnimationLibrary? clips,
        Func<string, Formats.World.MefModel?> models,
        Igi2PlayerTuning? tuning,
        Igi2Sounds sounds,
        IgiRandom random,
        OpenIGI.Game.Ai.AiDifficulty difficulty,
        Pickups.Igi2PickupList? pickups = null,
        Weapons.Igi2Grenades? grenades = null,
        OpenIGI.Scripting.Runtime.NativeRegistry? natives = null,
        Scripting.Igi2ScriptFunctions? functions = null,
        IReadOnlyDictionary<Engine.Tasks.GameTask, string>? worn = null,
        Weapons.Igi2GunCasings? casings = null)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(models);
        ArgumentNullException.ThrowIfNull(sounds);
        ArgumentNullException.ThrowIfNull(random);
        services.TryGet(out Igi2HumanWeapons? armoury);
        services.TryGet(out Igi2GameMaterials? materials);
        services.TryGet(out Igi2AnimTriggers? triggers);
        services.TryGet(out Igi2DeadBodySoundCycle? deadBodySounds);
        services.TryGet(out Soldiers.Igi2DeathAnimCycle? deathCycle);
        Soldiers.Igi2Soldiers soldiers = Soldiers.Igi2Soldiers.Spawn(
            root,
            (task, rig) =>
            {
                Igi2LevelSurroundings surroundings = new(world, sounds) { Materials = materials, Pickups = pickups, Models = models, Grenades = grenades };
                IIgi2PlayerWeaponControl weapon = new Igi2NoWeaponControl();
                if (armoury is not null)
                {
                    Igi2Inventory inventory = armoury.CreateInventory(tuning?.AmmoLimits ?? []);
                    armoury.RunWeaponScript(inventory, task.WeaponScript);
                    weapon = new Igi2PlayerWeapons(inventory, armoury.FireTaskTypes, clips);
                }

                IIgi2PlayerWeaponControl held = weapon;
                Igi2HumanAnimation animation = new(clips, rig, Soldiers.Igi2SoldierStateAnimations.Table, () => held.BodyClips(rig));
                return (surroundings, weapon, animation);
            },
            models,
            random,
            worn);
        // A double is readied as a body is (Igi2HumanSoldierTask.Double), but has no collider for the world to hold.
        foreach (Soldiers.Igi2HumanSoldier body in soldiers.Bodies.Concat(soldiers.Doubles))
        {
            ((Igi2LevelSurroundings)body.Surroundings).Owner = body;

            // A soldier's rounds go into the same world as the player's, its weapon sounds at its head.
            if (body.Weapon is Igi2PlayerWeapons arms)
            {
                Soldiers.Igi2HumanSoldier shooter = body;
                arms.Effects = new Igi2LevelWeaponEffects(sounds, body.CheapHeadBonePosition, LevelAi(services), casing =>
                {
                    if (casings is not null && shooter.Model is { } dress && arms.Inventory?.Current?.WeaponType.FixedModel is { } held)
                    {
                        Igi2TitlePlayer.EjectFrom(casings, casing, Igi2BodyFrame.Build(shooter, shooter.PresentedPose(), dress.Name, held, 0), held, shooter.TotalSpeed);
                    }
                });
                arms.ImpactEffects = new Igi2LevelImpactEffects(sounds, LevelAi(services)) { Explosions = grenades?.Explosions };
                if (materials is not null)
                {
                    arms.World = new Igi2LevelGunShotWorld(world, materials, LevelAi(services));
                }
            }

            body.Mind = new Soldiers.Igi2StandingSoldierMind();
            body.Difficulty = difficulty;
            body.AnimTriggers = triggers;
            if (deadBodySounds is not null)
            {
                body.DeadBodySounds = deadBodySounds;
            }

            if (deathCycle is not null)
            {
                body.DeathCycle = deathCycle;
            }

            if (body.Animation is Igi2HumanAnimation animation)
            {
                animation.TriggerTarget = new Soldiers.Igi2SoldierBodyTriggers(body);
            }
            if (body.Collider is { } collider)
            {
                // BoneDynCubeObj_RegisterHandler / its remove: the body is among the world's objects only while it is in the world.
                world.AddBody(collider);
                body.InWorldChanged += (_, inWorld) =>
                {
                    if (inWorld)
                    {
                        world.AddBody(collider);
                    }
                    else
                    {
                        world.RemoveBody(collider);
                    }
                };
            }
        }

        // HumanAI_UpdateInternalDataHandler reads each mind's AI and animation types from their names.
        if (natives is not null && functions is not null)
        {
            foreach (Ai.Igi2HumanAiTask ai in root.Descendants().OfType<Ai.Igi2HumanAiTask>())
            {
                ai.ResolveTypes(natives, functions);
            }
        }

        if (services.TryGet(out Ai.Igi2HumanAiConfig? config))
        {
            Soldiers.Igi2Soldiers.AfterLoad(root, config, (int)difficulty);
        }

        return soldiers;
    }

    /// <summary>
    /// Every human of the level in <c>Human_ptQTaskList</c>'s order: each registers as it is made (<c>Human_CreateHandler</c>),
    /// so in the tree's order, the player where its <c>HumanPlayer</c> task stands -- unless another game's player stands for it
    /// (<see cref="Igi2TitlePlayer.StoodFor"/>), which is no human of this game's.
    /// </summary>
    internal static List<Igi2Human> LevelHumans(Engine.Tasks.GameTask? root, Igi2TitlePlayer player)
    {
        List<Igi2Human> humans = [];
        bool own = player.StoodFor is null;
        if (root is not null)
        {
            foreach (Engine.Tasks.GameTask node in root.Descendants())
            {
                if (node is Igi2HumanPlayerTask && own && !humans.Contains(player.Human))
                {
                    humans.Add(player.Human);
                }
                else if (node is Ai.Igi2HumanSoldierTask { Body: { } soldier })
                {
                    humans.Add(soldier);
                }
            }
        }

        if (own && !humans.Contains(player.Human))
        {
            humans.Insert(0, player.Human);
        }

        return humans;
    }

    /// <summary>The level's tick, with the player bound to its <c>HumanPlayer</c> task, as <c>Flow_RunChildren</c> (<c>igi2 0x401A50</c>) runs it.</summary>
    /// <param name="request">The level and the session.</param>
    /// <param name="player">The player.</param>
    /// <param name="systems">
    /// The systems that bring the level up, in order; when none, the title's own (<see cref="Igi2LevelSystems.Create"/>) with
    /// the session's <see cref="LevelSystemEdits"/> made to them.
    /// </param>
    /// <returns>The level's run, or <see langword="null"/> when the level's scripts are not at hand or it places no player in its tree.</returns>
    /// <remarks>
    /// Everything the level's tasks are handed before the first tick is a <see cref="ILevelSystem{TBuild}"/> of
    /// <see cref="Igi2LevelSystems"/>, run in the list's order over one <see cref="Igi2LevelBuild"/>.
    /// </remarks>
    public static Igi2LevelRun? LevelRun(in TitlePlayerRequest request, Igi2TitlePlayer player, LevelSystems<Igi2LevelBuild>? systems = null)
    {
        ArgumentNullException.ThrowIfNull(request.Services);
        ArgumentNullException.ThrowIfNull(player);
        if (request.Natives is not { } natives
            || request.World.LevelRoot is not { } root
            || !request.Services.TryGet(out Scripting.Igi2ScriptFunctions? functions)
            || PlayerSpawn.FindGameplayTask(root) is not { } task)
        {
            return null;
        }

        Igi2LevelRun level = new(root, natives, functions) { Dynamic = player.Dynamic };
        level.Joined.PlayerStandsIn = player.StoodFor is not null;
        Func<string, Formats.World.MefModel?> models = player.MapModels ?? Igi2WorldGeometry.For(request.World, request.Built).Models;
        Igi2LevelBuild build = new(request, player, level, natives, functions, task, models) { Logger = request.World.Logger };
        if (systems is null)
        {
            systems = Igi2LevelSystems.Create();
            if (request.Services.TryGet(out LevelSystemEdits? edits))
            {
                edits.Apply(systems);
            }
        }

        systems.BuildAll(build);
        return level;
    }

    /// <summary>Gives a human the detectors it is seen and sees through, as the level's detection system makes them.</summary>
    /// <param name="human">The human, as a level's spawn made it.</param>
    /// <param name="detection">The level's detectors.</param>
    public static void SeeThrough(Igi2Human human, Detection.Igi2DetectionWorld detection)
    {
        ArgumentNullException.ThrowIfNull(human);
        ArgumentNullException.ThrowIfNull(detection);
        if (human.Surroundings is Igi2LevelSurroundings around)
        {
            around.Detection = detection;
        }
    }

    /// <summary>Sends the AI events humans raise to a level's AI, once it is made (<c>HumanAI_SendEvent</c>).</summary>
    /// <param name="humans">The humans, as a level's spawn made them.</param>
    /// <param name="ai">The level's AI, read as each event is raised.</param>
    public static void HearAiEvents(IEnumerable<Igi2Human> humans, Func<Ai.Runtime.Igi2AiWorld?> ai)
    {
        ArgumentNullException.ThrowIfNull(humans);
        ArgumentNullException.ThrowIfNull(ai);
        foreach (Igi2Human human in humans)
        {
            if (human.Surroundings is Igi2LevelSurroundings heard)
            {
                heard.AiEvents = e => ai()?.SendEvent(e);
            }
        }
    }

    /// <summary>Reads the level's sound definitions and hands them to the host's mixer, as <c>Game_CreateHandler</c> (<c>igi2 0x4070E0</c>) does.</summary>
    /// <param name="request">The level and the session.</param>
    /// <returns>The level's sounds.</returns>
    public static Igi2Sounds LevelSounds(in TitlePlayerRequest request) => LoadLevelSounds(request, null);

    internal static Igi2Sounds LoadLevelSounds(in TitlePlayerRequest request, SoundBank? samples)
    {
        ArgumentNullException.ThrowIfNull(request.Services);
        ArgumentNullException.ThrowIfNull(request.World.Mission);
        if (!request.Services.TryGet(out Igi2SoundDefinitions? definitions))
        {
            definitions = new Igi2SoundDefinitions(request.World.Logger);
        }

        IReadOnlyList<string> directories = Igi2SoundDefinitions.Directories(request.World.Mission.Descriptor);
        definitions.Load(request.World.Resources, directories);
        IReadOnlyList<string> banks = Igi2SoundDefinitions.BankDirectories(request.World.Mission.Descriptor);
        request.Audio?.UseDefinitions(definitions, banks);

        samples ??= SoundBank.ForSimulation(request.World.Resources.FileSystem, request.World.Logger);

        // SoundSys_RegisterSampleCallback files a .syn it lists among the samples as a lip-sync track.
        return new Igi2Sounds(definitions, request.Audio)
        {
            SampleLengths = Igi2SoundDefinitions.SampleLengths(samples, banks),
            LipSync = Igi2LipSync.Load(request.World.Resources.FileSystem, banks),
        };
    }

    /// <summary>The rig of the model the first-person view carries.</summary>
    /// <param name="models">The level's models, by name.</param>
    /// <param name="player">The level's player, whose <c>1st Person Model</c> names it.</param>
    /// <returns>The rig, or <see langword="null"/> when neither that model nor the fallback has bones.</returns>
    /// <remarks><c>HumanView_CreateHandler</c> (<c>igi2 0x4D5A30</c>): a missing or unboned model falls back to <c>005_01_1</c>.</remarks>
    public static Igi2BoneHierarchy? FirstPersonRig(Func<string, Formats.World.MefModel?> models, Igi2HumanPlayerTask? player)
    {
        ArgumentNullException.ThrowIfNull(models);
        return FirstPersonModel(models, player) is { } name ? models(name)?.BoneHierarchy : null;
    }

    /// <summary>The model the first-person view carries.</summary>
    /// <param name="models">The level's models, by name.</param>
    /// <param name="player">The level's player, whose <c>1st Person Model</c> names it.</param>
    /// <returns>Its name, or <see langword="null"/> when neither that model nor the fallback has bones.</returns>
    /// <remarks><c>HumanView_CreateHandler</c> (<c>igi2 0x4D5A30</c>): a missing or unboned model falls back to <c>005_01_1</c>.</remarks>
    public static string? FirstPersonModel(Func<string, Formats.World.MefModel?> models, Igi2HumanPlayerTask? player)
    {
        ArgumentNullException.ThrowIfNull(models);
        if (player is { FirstPersonModel.Length: > 0 } && models(player.FirstPersonModel)?.BoneHierarchy is not null)
        {
            return player.FirstPersonModel;
        }

        return models(FirstPersonFallbackModel)?.BoneHierarchy is not null ? FirstPersonFallbackModel : null;
    }

    /// <summary>Makes the player's inventory, fills it from the level's <c>Weapon</c> script and puts it behind the weapon control.</summary>
    /// <param name="services">The session's tables.</param>
    /// <param name="levelRoot">The level, whose <c>HumanPlayer</c> carries the script.</param>
    /// <param name="tuning">The player tuning, whose ammunition limits bound the inventory.</param>
    /// <param name="clips">The level's clips, which the held weapon's body clips come from.</param>
    /// <returns>The weapons, or <see langword="null"/> when the session has none.</returns>
    /// <remarks>
    /// <c>Human_CreateHandler</c> (<c>igi2 0x4FDC90</c>) makes the inventory within the limits; the script runs once the level
    /// is loaded (<c>Human_UpdateInternalDataAfterCarryoverHandler</c>, <c>0x4FF440</c>).
    /// </remarks>
    public static Igi2PlayerWeapons? Arm(
        Engine.Titles.IServiceCatalog services,
        Engine.Tasks.GameTask? levelRoot,
        Igi2PlayerTuning? tuning,
        Igi2AnimationLibrary? clips = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        if (!services.TryGet(out Igi2HumanWeapons? weapons))
        {
            return null;
        }

        Igi2Inventory inventory = weapons.CreateInventory(tuning?.AmmoLimits ?? []);
        if (levelRoot is not null && PlayerSpawn.FindGameplayTask(levelRoot) is Igi2HumanPlayerTask player)
        {
            weapons.RunWeaponScript(inventory, player.WeaponScript);
        }

        return new Igi2PlayerWeapons(inventory, weapons.FireTaskTypes, clips);
    }

    /// <summary>Builds the collision a level's player moves through: its solid placements and its ground.</summary>
    /// <param name="world">The request the scene was built from.</param>
    /// <param name="built">What the scene walk produced; its ground is reused.</param>
    /// <returns>The collision world.</returns>
    public static Igi2CollisionWorld BuildCollision(in WorldBuildRequest world, in WorldBuildResult built)
    {
        ArgumentNullException.ThrowIfNull(world.Mission);
        ArgumentNullException.ThrowIfNull(world.LevelRoot);
        return BuildCollision(world, built, Igi2WorldGeometry.For(world, built));
    }

    internal static Igi2CollisionWorld BuildCollision(in WorldBuildRequest world, in WorldBuildResult built, Igi2WorldGeometry geometry)
    {
        Igi2TerrainSurface? ground = built.Ground is Igi2Ground level ? level.Surface : null;
        World.Igi2MagicObjTypes? magic = world.Services is { } services && services.TryGet(out World.Igi2MagicObjTypes? table) ? table : null;
        Igi2CollisionWorld collision = Igi2CollisionWorld.Build(
            geometry.Placed, geometry.Models, ground, TerrainOwner, geometry.Forest, magic);
        collision.Ground = built.Ground;
        return collision;
    }
}
