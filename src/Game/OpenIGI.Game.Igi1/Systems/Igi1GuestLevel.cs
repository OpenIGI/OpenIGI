using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Igi1.Weapons;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.Level;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.Systems;

/// <summary>
/// A Project I.G.I. level of soldiers hosted inside another game's level: its tasks made in a guest session of the game, then
/// brought up as the game brings its own -- the bodies, the brains, the weapons and the level's walk.
/// </summary>
/// <remarks>
/// <para>
/// The host decides who stands where; this does what the game's own mission build does with them (<see cref="Igi1MissionSetup"/>):
/// the soldiers stood (<see cref="SoldierSimulation.Load"/>), given brains on the host's graphs (<see cref="SoldierSimulation.Animate"/>)
/// and armed (<see cref="SoldierSimulation.Arm"/>), their rounds marched through the host's world, and the walk that runs them.
/// </para>
/// <para>
/// Each soldier's mind keeps the id the host asks for where the guest has not given it out, else the next spare id from the top:
/// a mind finds its script by its id (<see cref="Igi1GuestContent.Scripts"/>).
/// </para>
/// </remarks>
public sealed class Igi1GuestLevel
{
    /// <summary>The type the game's levels arm a human with, a child of it naming the weapon.</summary>
    public const string GunType = "Gun";

    private readonly Igi1GuestContent _content;
    private readonly GameLoop _loop;
    private readonly GuestTaskIds _ids;

    // The player standing in the host's level, once one does: its rig and what it is hurt and heard in.
    private (PlayerCamera Rig, IIgi1PlayerSurroundings Surroundings, Igi1PlayerLife Life, HumanPlayerTask Task)? _player;

    // What the player walks on: the host's ground, or what the host made of it for the player.
    private IGroundHeightField? _playerGround;

    // The player as the host's title path runs it, whose view frames its climbs and its work by hand.
    private Igi1TitlePlayer? _titlePlayer;

    private Igi1GuestLevel(Igi1GuestContent content, LevelTask root)
    {
        _content = content;
        _loop = content.Guest.Loop;
        _ids = new GuestTaskIds(_loop.Tasks);
        Root = root;
        GunPickups = GunPickupRegistry.Empty(content.Arsenal.Ammunition);
        GunPickups.UseWeaponModels(content.Mission.TryGetModel, content.Guest.Session.Services.Require<MagicObjectRegistry>());
    }

    /// <summary>Gets the level's root, in the guest's task tree.</summary>
    public LevelTask Root { get; }

    /// <summary>
    /// Gets the game's guns lying in the host's level: those the host lays in its own's stead (<see cref="AddGunPickup"/>), and those
    /// the soldiers drop. The player takes them as the game's own; the soldiers' simulation drops and settles them.
    /// </summary>
    public GunPickupRegistry GunPickups { get; }

    /// <summary>Opens a level in the guest session of the game, empty, its soldiers' scripts forgotten.</summary>
    /// <param name="content">What the level's soldiers are made of, in the guest session it was read in.</param>
    /// <returns>The level.</returns>
    public static Igi1GuestLevel Open(Igi1GuestContent content)
    {
        ArgumentNullException.ThrowIfNull(content);
        GameLoop loop = content.Guest.Loop;
        content.Scripts.SoldierScripts.Clear();
        LevelTask root = (LevelTask)loop.Tasks.New(loop.Tasks.Root, loop.Types.Get(EngineTaskTypes.Level));
        return new Igi1GuestLevel(content, root);
    }

    /// <summary>Adds a soldier: its body, its mind on the host's graph, the guns it carries, and the script its orders make.</summary>
    /// <param name="soldier">The soldier.</param>
    /// <returns>Its task, which the host's human it stands for names.</returns>
    public HumanSoldierTask AddSoldier(Igi1GuestSoldier soldier)
    {
        ArgumentNullException.ThrowIfNull(soldier);
        HumanSoldierTask body = (HumanSoldierTask)New(Root, PlayerTaskTypes.HumanSoldier);
        body.Position = soldier.Position;
        body.Gamma = soldier.Gamma;
        body.Model = soldier.Model;
        body.Team = soldier.Team;
        Bind(body, -1);

        HumanAiTask mind = (HumanAiTask)New(body, AiTaskTypes.HumanAi);
        mind.AiTypeName = soldier.AiType;
        mind.GraphId = soldier.GraphId;
        Bind(mind, soldier.PreferredId);

        TaskType gun = GunTaskType();
        foreach (string weapon in soldier.Weapons)
        {
            _loop.Tasks.New(body, gun, new Dictionary<string, object?>
            {
                [PlayerLoadout.IdParameter] = weapon,
                [PlayerLoadout.SlotParameter] = 0,
            });
        }

        if (!soldier.Orders.IsEmpty)
        {
            _content.Scripts.SoldierScripts[mind.Id] = AiGuardScript.Build(soldier.Orders, Igi1GuardScripts.Format);
        }

        return body;
    }

    /// <summary>
    /// Stands Project I.G.I.'s player in the host's level in its own player's stead, as the game's own mission stands it
    /// (<see cref="Igi1PlayerSetup"/>): the rig moving through the host's world and tuned by <c>humanplayer.qvm</c>, its view rig and
    /// what it carries, its life, and the host's player task standing for it -- the level's AI, detectors and scripts find it
    /// there, and the host's rounds and blasts strike it there.
    /// </summary>
    /// <param name="world">The host's world, which the player's grenades and view model meet, and which it stands in.</param>
    /// <param name="start">Who the player is.</param>
    /// <returns>The player, which the host ticks as its title player.</returns>
    public Igi1TitlePlayer AddPlayer(IHostCollisionWorld world, Igi1GuestPlayerStart start)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(start);
        IOpenIgiLogger log = start.Surroundings.Logger;

        // What it walks on: the level's ground, or what the host makes of it for a human of this game.
        IGroundHeightField? footing = start.Ground ?? world.Ground;
        _playerGround = footing;
        PlayerSpawnPoint spawn = PlayerSpawn.Of(start.Task);

        // Its grenades and view model meet the host's world; its view model's forward sweep meets the ground alone.
        WorldTraceCast trace = world.Trace;
        WorldTraceCast ground = (in WorldTraceRequest request, out WorldTraceHit hit) =>
            world.Trace(request with { Mask = WorldTraceMask.Terrain }, out hit);
        Igi1PlayerAnimations animations = _content.PlayerAnimations;
        PlayerCamera rig = Igi1PlayerRig.Build(
            new Igi1PlayerWorld(start.Solids, world.Cast, trace, ground, start.Ladders), animations.Body, log);
        rig.UseMaterials(_content.Arsenal.Materials);

        Igi1PlayerLife life = new();
        int difficulty = (int)start.Difficulty;
        life.Reset(difficulty);
        try
        {
            if (Igi1PlayerRig.Tune(rig, _loop, _content.Guest.Resources, log) is { } tuning)
            {
                life.Tune(tuning, difficulty);
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or KeyNotFoundException)
        {
            log.Warning("Player", $"Could not run humanplayer.qvm: {ex.Message}");
        }

        Igi1HumanPlayer human = new(rig, life, start.Surroundings);
        rig.UseHealth(life.Health);

        // A live fence of the level's it walks into shocks it, as the game's own does.
        rig.ElectrifiedFenceTouched += human.Shock;
        rig.Body.SetFallImpactSink(human.Land);
        if (animations.ViewRig is { } viewRig)
        {
            rig.UseViewRig(viewRig);
        }

        Igi1PlayerRig.Carry(rig, start.Loadout, _content.Arsenal.Weapons, _content.Arsenal.Ammunition, log);
        // Its rounds meet the level's humans body by body; one they do not stop is the level's to take -- its glass, its cameras,
        // its barrels -- through the level's own collision.
        HumanShot bodies = Igi1PlayerRig.Rounds(rig, start.Bodies, () => start.Task);
        Igi1HostStrikes strikes = new(world);
        float toHost = start.DamageToHost;
        rig.Humans = (
            Core.Numerics.Vector3d origin,
            Core.Numerics.Vector3d end,
            float damageFactor,
            Game.Weapons.WeaponCategory category,
            double stopDistance,
            bool alreadyHeard,
            out HumanHit hit) =>
        {
            if (bodies(origin, end, damageFactor, category, stopDistance, alreadyHeard, out hit))
            {
                return true;
            }

            strikes.Strike(origin, end, damageFactor * toHost, start.Task, category);
            return false;
        };

        if (start.Surroundings is Igi1GuestPlayerSurroundings heard)
        {
            heard.Stage.Player = rig;
        }

        _player = (rig, start.Surroundings, life, start.Task);

        // It takes the game's guns lying in the level as it reaches them, with the game's cue.
        rig.UseGunPickups(GunPickups);
        rig.GunPickedUp += _ => start.Surroundings.PlayDefinition(Igi1MissionAudio.GunPickupSound, Igi1MissionAudio.GunPickupSoundPriority);
        rig.PlaceAt(footing, spawn, start.Solids.PlayerRegistrationCaster());

        // The host's player task stands for it: its body is the rig, its events the player's, and it is the human the host's
        // world, AI and scripts meet.
        HumanPlayerTask task = start.Task;
        task.Driver = Core.Titles.GameTitle.Igi1;
        task.Body = new Igi1PlayerBody(() => rig, task)
        {
            // The host's scripts put its player where they will (Human_PopPosition): the rig goes there, onto the ground below.
            Placement = (held, feet) => held.Place(
                footing,
                new Core.Numerics.Vector3d(feet.X, feet.Y, feet.Z + PlayerBody.StandingEyeHeight) / WorldScene.UnitsPerMetre,
                held.Yaw),
        };
        task.Events = human;
        task.StandIn = task;
        world.AddCollider(new Igi1HumanLineCollider(task, start.HumanGroup, start.HumanMaterial));
        Igi1TitlePlayer player = new(human, footing);
        _titlePlayer = player;

        // As it dies, the camera pulls back from where it falls, kept off the host's walls.
        if (start.Surroundings is Igi1GuestPlayerSurroundings surroundings)
        {
            surroundings.DeathCamera = (feet, facing) => player.BeginDeathView(feet, facing, CameraWalls(world));
        }

        return player;
    }

    /// <summary>Lays one of the game's guns where the host laid one of its own, for the player to take.</summary>
    /// <param name="weaponId">The weapon, a <c>WEAPON_ID_*</c> name of the game's.</param>
    /// <param name="position">Where it lies, in world units.</param>
    /// <param name="orientation">How it lies.</param>
    /// <returns>The pickup; <see langword="null"/> where the game has no such weapon.</returns>
    public GunPickup? AddGunPickup(string weaponId, Core.Numerics.Vector3d position, Core.Numerics.Matrix3f orientation)
    {
        ArgumentException.ThrowIfNullOrEmpty(weaponId);
        return _content.Arsenal.Weapons.TryGetByScriptId(weaponId, out Game.Weapons.WeaponType weapon)
            ? GunPickups.Lay(position, orientation, weapon)
            : null;
    }

    /// <summary>
    /// Adds a patrol path under the id the host gives it, which a soldier's script sends it on by (<c>AIAction_Patrol</c>): its
    /// commands in order, as the game keeps them.
    /// </summary>
    /// <param name="id">The path's id.</param>
    /// <param name="commands">Its commands.</param>
    /// <returns>The path; <see langword="null"/> where the id is the guest's already, and no script could reach the path by it.</returns>
    public PatrolPathTask? AddPatrolPath(int id, IEnumerable<AiPatrolCommand> commands)
    {
        ArgumentNullException.ThrowIfNull(commands);
        TaskTree tasks = _loop.Tasks;
        if (tasks.FromId(id) is not null)
        {
            return null;
        }

        PatrolPathTask path = (PatrolPathTask)New(Root, AiTaskTypes.PatrolPath);
        if (!tasks.TryBindId(id, path))
        {
            tasks.Delete(path);
            return null;
        }

        foreach (AiPatrolCommand command in commands)
        {
            PatrolPathCommandTask step = (PatrolPathCommandTask)New(path, AiTaskTypes.PatrolPathCommand);
            step.Command = (int)command.Kind;
            step.CommandParameter = command.Operand;
        }

        return path;
    }

    /// <summary>Brings the level up, as the game brings its own: the bodies, the brains, the weapons, their rounds and the walk.</summary>
    /// <param name="start">What the host gives it.</param>
    /// <returns>The level, running, for the host to have its soldiers stand for its humans (<see cref="Igi1HostedLevel.StandFor"/>).</returns>
    public Igi1HostedLevel Start(Igi1GuestLevelStart start)
    {
        ArgumentNullException.ThrowIfNull(start);
        Igi1Arsenal arsenal = _content.Arsenal;
        IHostCollisionWorld world = start.World;
        SoldierSimulation soldiers = new(start.Logger);
        soldiers.UseRandom(start.Random);
        soldiers.UseMaterials(arsenal.Materials);

        // Their sight, the same trace as their rounds: the host's world, its materials read as the game's own rows.
        Func<int, int?> materialOf = start.MaterialOf;
        WorldTraceCast sight = (in WorldTraceRequest request, out WorldTraceHit hit) =>
        {
            if (!world.Trace(request, out hit))
            {
                return false;
            }

            hit = hit with { Material = materialOf(hit.Material) ?? 0 };
            return true;
        };

        IReadOnlyList<SoldierLoadedGroup> groups = soldiers.Load(_content.Mission, Root, world.Ground, world.Cast);
        soldiers.UseHostDoors(start.Doors);
        soldiers.UseHostTasks(start.AlarmIsOn, start.TaskPosition);
        soldiers.SetAiTaskActivator(start.ActivateTask);
        soldiers.Animate(
            start.Graphs,
            sight,
            _content.Guest.Resources,
            _loop.Natives,
            Root,
            _content.Guest.Session.Services.TryGet(out HumanAiConfigRegistry? config) ? config : null,
            start.Difficulty,
            _loop.Variables);
        soldiers.Arm(_content.Mission, arsenal.Weapons);

        // Their steps sound through the host's audio, on the ground they walk.
        Igi1HostedLevel? hosted = null;
        Igi1GuestSoundStage steps = new(start.Audio, arsenal.Materials, start.Random, () => hosted?.Ticks ?? 0, static () => default);
        soldiers.SetFootstepSound(step => Igi1HumanSounds.PlayFootstep(steps, step, raining: false));

        // A gun a soldier drops falls through the host's world into the level's pickups, for the player to take.
        soldiers.UseDroppedWeaponPickups(GunPickups);
        soldiers.SetWeaponDropSink((weapon, position, orientation, velocity) => GunPickups.Spawn(position, orientation, weapon, velocity));
        soldiers.SetDroppedWeaponWorld(null, world.Cast);

        // Each soldier stands in the host's world as a human the host's rounds and sight meet, and takes their hits as its stand-in.
        HashSet<object> own = new(ReferenceEqualityComparer.Instance);
        Dictionary<HumanSoldierTask, Igi1StandIn> standIns = new(ReferenceEqualityComparer.Instance);
        List<Igi1HumanLineCollider> colliders = [];
        foreach (HumanSoldierTask soldier in Root.Descendants().OfType<HumanSoldierTask>())
        {
            Igi1StandIn standIn = new(soldier, start.DamageFromHost) { Simulation = soldiers };
            Igi1HumanLineCollider collider = new(soldier, start.HumanGroup, start.HumanMaterial) { Handler = standIn };
            world.AddCollider(collider);
            standIns[soldier] = standIn;
            colliders.Add(collider);
            own.Add(soldier);
        }

        // Their rounds march through the host's world, and strike their own as the game's do.
        Igi1HostRounds rounds = new(world, soldiers, arsenal, materialOf, owner => own.Contains(owner))
        {
            DamageScale = start.DamageToHost,
            Sound = start.Audio is { } audio ? (name, at) => audio.Play(name, at) : null,

            // The game's own player is met as the game's own missions meet theirs: posed, through the shooter's two rolls.
            Rolls = start.Random,
            Player = () => _player is { } own && !own.Life.Health.IsDead
                ? new Igi1HostedPlayerTarget(own.Task, own.Rig.Body.Position, own.Rig.Body.Yaw)
                : null,
        };
        soldiers.SetGunShotWorld(rounds, new GunShotSoundWindows(), afterMarch: null);
        // Their weapons' reports, and the player's, through the host's audio by the game's own rule.
        Igi1GuestWeaponSounds? reports = start.Audio is { } reportsThrough
            ? new Igi1GuestWeaponSounds(reportsThrough, () => _player?.Rig.EyeUnits ?? default)
            : null;
        if (reports is not null)
        {
            soldiers.SetWeaponSound(reports.TickSoldier);
        }

        if (start.Audio is { } voices)
        {
            soldiers.SetScriptSound((name, at, _) => voices.Play(name, at));
            soldiers.SetDeathSound(at => voices.Play(HumanVariantSound.AiDeathPrefix + "1", at));
        }

        LevelUpdateWalker walker = new(Root);
        soldiers.AttachTo(walker);
        hosted = new Igi1HostedLevel(_loop.Tasks, Root, soldiers, walker, groups, standIns, colliders, world, start.Player, GunPickups);
        hosted.WeaponAt = index => index >= 0 && index < arsenal.Weapons.Weapons.Count ? arsenal.Weapons.Weapons[index] : null;
        if (_player is { } player)
        {
            hosted.PlayerSave = Saves.Igi1PlayerSave.GuestSection(player.Rig, player.Life, arsenal.Weapons, arsenal.Ammunition);
            HearPlayer(hosted, player.Rig, player.Surroundings, steps);
            KeepPlayer(hosted, player.Rig, player.Life, player.Surroundings, reports);
            RunClimbs(hosted, player.Rig, _titlePlayer, _playerGround ?? world.Ground, CameraWalls(world));
        }

        return hosted;
    }

    // The soldiers hear the player standing in the host's level as the game's own hear theirs: its rounds landing, the noises its
    // doings make, its gunfire and its steps, each tick as the level's closes, and its landings; and its steps and its rounds'
    // impacts are heard by the player.
    private static void HearPlayer(Igi1HostedLevel hosted, PlayerCamera rig, IIgi1PlayerSurroundings surroundings, Igi1GuestSoundStage steps)
    {
        SoldierSimulation soldiers = hosted.Soldiers;
        Igi1PlayerHearing.Attach(rig, soldiers);
        Igi1GuestPlayerSurroundings? heard = surroundings as Igi1GuestPlayerSurroundings;
        heard?.Heard = (feet, radius) => soldiers.NotifyGroundImpact(feet, feet, radius);
        hosted.EachTick(() =>
        {
            Igi1PlayerHearing.Gunshot(rig, soldiers);
            if (rig.TakeFootstep() is { } step)
            {
                Igi1HumanSounds.PlayFootstep(steps, step, raining: false);
                Igi1PlayerHearing.Step(rig, step, soldiers);
            }

            heard?.Sounds.PlayPlayerImpacts();
        });
    }

    // What the game's own mission does for its player as each tick closes (Igi1MissionTick.EndTick and its audio): the weapon in
    // its hands sounds, the red wash of a hit and a flashbang's white fade, and its body, once it has fallen, plays its fall out.
    // And the original's render of the tick (Igi1MissionTick.ObserveSoldiers), from the player's own eye: which soldiers it would
    // draw and re-skin. A soldier's eye is the one its last re-skin left, so without it a guard that turned to the player still
    // looked the way it used to, never saw the player before it, and stood there. The host's level has no sector cull of the
    // game's; the frustum and the re-skin distance decide alone.
    private void KeepPlayer(
        Igi1HostedLevel hosted, PlayerCamera rig, Igi1PlayerLife life, IIgi1PlayerSurroundings surroundings, Igi1GuestWeaponSounds? reports)
    {
        hosted.PlayerRig = rig;
        if (_content.PlayerAnimations.Body is { } bodyClips)
        {
            hosted.Soldiers.LoadPlayerBody(_content.Mission, Igi1GuestContent.PlayerModel, bodyClips, rig.Body.Position, -rig.Body.Yaw);
        }

        AnimTriggerRegistry? triggers = _content.Guest.Session.Services.TryGet(out AnimTriggerRegistry? table) ? table : null;
        if (surroundings is Igi1GuestPlayerSurroundings own)
        {
            own.Soldiers = hosted.Soldiers;
            hosted.OnLeave(() => own.Soldiers = null);
        }

        hosted.EachTick(() =>
        {
            reports?.TickPlayer(rig, triggers);
            life.DamageFlash.Tick();
            life.FlashbangFlash.Tick();
            hosted.Soldiers.PlayerBodyState.Tick();
            hosted.Soldiers.ObserveFrom(rig.Camera, rig.SmoothedSightZoom(1f).TanX, cull: null);
        });
        if (reports is not null)
        {
            hosted.OnLeave(reports.Reset);
        }
    }

    // The player's climbs and its work by hand, which the game's own mission runs beside the rig each tick
    // (Igi1MissionTick.TickClimbsAndInteractions): the ladder's rungs and slide, the clip that carries the body over a fence or
    // along a wire, and the clip it works a lock, a computer or a cabinet with. A missing model still allows clip-only traversal.
    private static void RunClimbs(
        Igi1HostedLevel hosted, PlayerCamera rig, Igi1TitlePlayer? view, IGroundHeightField? ground, WorldRayCast? walls)
    {
        LadderClimb climb = new();
        InteractionMotion motion = new();
        ILadderBody? simulated = null;
        ILadderBody? Body() => hosted.Soldiers.PlayerBodyState is { View: not null } loaded
            ? loaded
            : simulated ??= rig.BodyAnimations is { } set ? new SimulatedLadderBody(set) : null;

        // Mode 3 round the climbing or working body: begun as it gets on, then following it.
        void Frame(Core.Numerics.Vector3d origin, float facing)
        {
            if (view is null)
            {
                return;
            }

            if (view.IsInteractionViewActive)
            {
                view.FollowInteractionView(origin);
            }
            else
            {
                view.BeginInteractionView(origin, facing, walls);
            }
        }

        hosted.EachTick(() =>
        {
            if (rig.IsOnLadder && ground is not null)
            {
                ILadderBody? body = Body();
                PlayerInputFrame frame = rig.LastFrame;
                climb.Tick(
                    rig,
                    body,
                    frame[(int)PlayerInputSlot.MoveUp] > 0.5f,
                    frame[(int)PlayerInputSlot.MoveDown] > 0.5f,
                    frame[(int)PlayerInputSlot.Activate] > 0.5f,
                    ground,
                    static _ => { });
                if (rig.IsOnLadder)
                {
                    Frame(rig.LadderFeet, rig.LadderFacing);
                }
            }

            if (rig.IsInWorldInteraction)
            {
                motion.Tick(rig, Body());

                // A mounted gun keeps the eye on its sight, and draws no body (Igi1MissionTick.TickClimbsAndInteractions).
                if (rig.IsMountedStationaryGun)
                {
                    hosted.Soldiers.HidePlayerBodyClimbing();
                    view?.ResetInteractionView();
                }
                else
                {
                    Frame(hosted.Soldiers.PlayerInteractionCameraFeet(rig.InteractionFeet), rig.InteractionFacing);
                }
            }

            if (!rig.IsOnLadder && !rig.IsInWorldInteraction && (climb.IsActive || motion.IsActive || view?.IsInteractionViewActive == true))
            {
                hosted.Soldiers.HidePlayerBodyClimbing();
                view?.ResetInteractionView();
                climb.Reset();
                motion.Reset();
            }
        });
    }

    // What the player's orbit cameras keep off: the level's ground and objects, as the game's own missions give theirs
    // (Igi1MissionTick, GameHost's death view). Not its humans: the player's own body stands among them, and a line from the
    // body to the camera met it, so the camera took the body for a wall and was pulled in onto it.
    private static WorldRayCast CameraWalls(IHostCollisionWorld world) =>
        (Core.Numerics.Vector3d origin, Core.Numerics.Vector3d end, out WorldRayHit hit) =>
        {
            if (world.Trace(new WorldTraceRequest(origin, end, WorldTraceMask.World), out WorldTraceHit met))
            {
                hit = met.RayHit;
                return true;
            }

            hit = default;
            return false;
        };

    // The type a soldier's guns are made as: the game's levels declare it, and a guest session of it, which reads no level, has
    // it declared with what the game reads of a gun (PlayerLoadout.WeaponsOf).
    private TaskType GunTaskType() =>
        _loop.Types.TryGet(GunType, out TaskType? declared) && declared.IsDeclared
            ? declared
            : _loop.Types.Declare(GunType, [new(PlayerLoadout.IdParameter, ScriptParamType.String32), new(PlayerLoadout.SlotParameter, ScriptParamType.Int32)]);

    private GameTask New(GameTask parent, string typeName) => _loop.Tasks.New(parent, _loop.Types.Get(typeName));

    private void Bind(GameTask task, int preferred) => _ids.Bind(task, preferred);
}
