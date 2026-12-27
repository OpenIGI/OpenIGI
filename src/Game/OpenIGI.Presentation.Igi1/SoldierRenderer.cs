using System.Runtime.InteropServices;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Tasks;
using OpenIGI.Formats.Animation;
using OpenIGI.Formats.Textures;
using OpenIGI.Formats.World;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Physics;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Igi1.Weapons;
using OpenIGI.Game.Player;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Igi1;

/// <summary>Draws a level's placed soldiers — each the model, skeleton and stand animation its own task declares.</summary>
/// <remarks>
/// <para>
/// The spawn is <c>0x456E50</c> + <c>0x45F890</c>: the bone object
/// on the declared <c>Bone Heirachy</c> skeleton, the declared <c>Stand Animation</c> (or 2) on bone 0,
/// the ordinary <c>Model</c> parameter resolved by name, and the facing a pure <c>Z(Gamma)</c>. The body
/// draws through <c>Human</c>'s ordinary render handler under the <b>world</b> projection —
/// <c>0x4D9620</c> leaves <c>+212</c> at 1, so <c>0x49F700</c>'s view-model block never rebuilds for it.
/// </para>
/// <para>
/// Soldiers sharing a <c>(model, skeleton, stand animation)</c> triple stand in the same pose, so the
/// CPU skin runs once per distinct triple and each soldier draws that mesh at its own position and
/// facing. The facing can live in the per-soldier model matrix because the pose is skinned with an
/// identity root — the root rotation only ever left-multiplies every bone (see
/// <see cref="IViewModelPresenter"/>).
/// </para>
/// </remarks>
public sealed partial class SoldierRenderer : ISoldierPresenter, IDisposable
{
    internal const string LogCategory = "Soldier";

    private readonly IGraphicsDevice _device;

    /// <summary>Scratch for the selection glow's subset ranges, so outlining allocates nothing.</summary>
    private readonly List<MeshDrawRange> _outlineRanges = [];
    private readonly Dictionary<object, BinocularMarkerColor> _markedOthers = [];
    private readonly ResourceRegistry _resources;
    private readonly IOpenIgiLogger _logger;
    private TexTextureCache? _textureCache;
    private readonly List<SoldierGroup> _groups = [];

    // What each soldier, stationary gun and vehicle gun is armed with.
    private readonly SoldierArmoury _armoury;

    // Where each body is drawn between ticks, and its corpse.
    private readonly SoldierFrameInterpolator _frames;

    // What the rounds and the pick meet.
    private readonly SoldierHitTesting _hits;

    // What draws the bodies, the guns and the flames.
    private readonly SoldierWeaponDrawer _drawer;

    // The sound 0x45D3C0 adds to a soldier's grunt when a knife made the hit.

    private bool _disposed;

    // The soldiers' simulation: their brains, their bodies' state, their weapons and what they hear and see.
    private readonly SoldierSimulation _sim;

    // Whether the renderer made the simulation, and so retires it and forgets its level with its own drawing.
    private readonly bool _ownsSimulation;

    // What is drawn of the player's own body.
    private readonly PlayerBodyRenderer _playerBody;

    // What builds the groups', soldiers' and weapons' meshes.
    private readonly SoldierMeshBuilder _meshes;

    /// <inheritdoc/>
    public SoldierSimulation Simulation => _sim;

    /// <summary>Gets or sets the derived surface-detail maps, or <see langword="null"/> for none.</summary>
    /// <remarks>Owned by the shell: one pack serves every renderer that loads a texture.</remarks>
    public MaterialDetailPack? DetailMaps { get; set; }

    /// <summary>
    /// Gets or sets where the level's fixed-function light is read from: the original draws a soldier's body (<c>0x49F700</c>)
    /// and the gun in its hand (<c>0x49DF60</c>) through the lit state, the object ambient plus the Dirlight.
    /// </summary>
    public Func<FixedFunctionSun?>? Sun
    {
        get => _drawer.Sun;
        set => _drawer.Sun = value;
    }

    /// <summary>
    /// Gets or sets where the level's detail settings are read from: the original draws a distant soldier from its model's lower
    /// levels (<c>0x49F700</c>), and past its cutoff not at all. None draws every body whole.
    /// </summary>
    public Func<ModelLodPolicy?>? Lod
    {
        get => _drawer.Lod;
        set => _drawer.Lod = value;
    }

    /// <inheritdoc/>
    /// <remarks>Project I.G.I.'s sector cull gates each soldier as <c>QCube_CallHandlers</c> gates every queued object.</remarks>
    public IPlacementVisibility? Visibility
    {
        get => _drawer.Visibility;
        set => _drawer.Visibility = value as Game.Igi1.World.Igi1SectorVisibility;
    }

    /// <inheritdoc/>
    public bool PlayerBodyFollowVisible
    {
        get => _playerBody.FollowVisible;
        set => _playerBody.FollowVisible = value;
    }

    /// <inheritdoc/>
    public Action<object, Vector3d, Vector3f>? BloodSpray
    {
        get => _sim.BloodSpray;
        set => _sim.BloodSpray = value;
    }

    /// <inheritdoc/>
    public bool IsPlayerBodyActive => _playerBody.IsActive;

    /// <summary>Gets how far this frame sits between the last two ticks, as <see cref="BeginFrame"/> resolved it.</summary>
    internal float FrameAlpha => _frames.FrameAlpha;

    /// <summary>Gets whether this frame is drawn between ticks rather than at the last one.</summary>
    internal bool FrameSmooth => _frames.FrameSmooth;

    /// <summary>Gets what builds the soldiers' meshes.</summary>
    internal SoldierMeshBuilder Meshes => _meshes;

    /// <summary>Gets whether the renderer has been disposed.</summary>
    internal bool IsDisposed => _disposed;

    /// <summary>Initializes a new instance of the <see cref="SoldierRenderer"/> class.</summary>
    /// <param name="device">The device to upload to and draw with.</param>
    /// <param name="resources">Where texture bytes are read from.</param>
    /// <param name="logger">Where to report problems.</param>
    /// <param name="magic">The retail multipart-object table, used to attach gun-flame tasks.</param>
    /// <param name="heldWeapons">
    /// Builds a presenter for a weapon a soldier holds, or null for a renderer that draws none. A
    /// factory rather than a type because the renderer behind it is title content and lives in the
    /// title's own project.
    /// </param>
    /// <param name="simulation">
    /// The simulation whose soldiers are drawn, when another owns it -- a guest level of the game's soldiers in another game's
    /// level, which stands and runs them itself (<see cref="Present"/>); or <see langword="null"/> for the renderer to make
    /// and own its own, as the game's own missions have it (<see cref="Load"/>).
    /// </param>
    /// <exception cref="ArgumentNullException">A required argument is <see langword="null"/>.</exception>
    public SoldierRenderer(
        IGraphicsDevice device,
        ResourceRegistry resources,
        IOpenIgiLogger? logger = null,
        MagicObjectRegistry? magic = null,
        Func<IHeldWeaponPresenter>? heldWeapons = null,
        SoldierSimulation? simulation = null)
    {
        ArgumentNullException.ThrowIfNull(device);
        ArgumentNullException.ThrowIfNull(resources);

        _device = device;
        _resources = resources;
        _logger = logger ?? NullLogger.Instance;
        _ownsSimulation = simulation is null;
        _sim = simulation ?? new SoldierSimulation(_logger);

        // A GunPickup simulates independently after a dead human drops it, including when the optional visual corpse ragdoll
        // is off. Stepping the corpses between, as the simulation closes its tick, keeps its walls and floor identical to the
        // ones that stop the body.
        _sim.CorpsesMove += StepCorpses;
        _sim.CorpseBlast += BlastCorpses;
        _sim.TickClosed += FollowTick;
        _meshes = new SoldierMeshBuilder(_device, _logger, magic, heldWeapons);
        _frames = new SoldierFrameInterpolator(_groups, _sim, _logger);
        _hits = new SoldierHitTesting(_groups, _sim, _logger);
        _armoury = new SoldierArmoury(_groups, _sim, _meshes, _logger);
        _drawer = new SoldierWeaponDrawer(_groups, _device, _armoury, _frames, () => Textures, _logger);
        _playerBody = new PlayerBodyRenderer(this, _device, _sim, _logger);
        _sim.SpawnedBody = (asker, roster, fresh, dead) =>
        {
            SoldierGroup group = _groups.First(candidate => ReferenceEquals(candidate.Roster, roster));
            SoldierMember member;
            try
            {
                member = _meshes.NewMember(group, fresh);
            }
            catch (Exception ex) when (ex is ArgumentException or GraphicsDeviceException or InvalidOperationException)
            {
                _logger.Warning(LogCategory, $"{asker} could not upload its cloned Human: {ex.Message}");
                return false;
            }

            // The template's gun, which the dead guard let fall: the replacement carries a fresh one.
            SoldierHeldWeapon? weapon = null;
            if (fresh.CarriedWeaponType is { } weaponType)
            {
                _armoury.TryGetHeldWeapon(weaponType.GunModel, out weapon);
            }

            member.Weapon = weapon;
            member.CarriedWeapon = weapon;
            group.AddDrawn(member);
            Count++;
            return true;
        };

        // A generated guard's body leaves the world before its replacement comes (0x44F410's unregister): it is drawn no more.
        _sim.BodyRemoved = agent =>
        {
            foreach (SoldierGroup group in _groups)
            {
                if (group.Soldiers.Find(candidate => ReferenceEquals(candidate.Agent, agent)) is { } corpse)
                {
                    group.Soldiers.Remove(corpse);
                    DropStyledBody(corpse);
                    if (corpse.Mesh.IsValid)
                    {
                        _device.DestroyMesh(corpse.Mesh);
                    }

                    SoldierLevelOfDetail.Drop(_device, corpse);

                    Count--;
                    return;
                }
            }
        };
        _sim.BodyFell = fall =>
        {
            if (FindMember(fall.View) is not { } member)
            {
                return;
            }

            // A body killed or put out in someone's hands is a body whatever the setting, let down rather than thrown: it goes on
            // from the hands' hold, its muscles holding that pose as their tone goes, and the drag that may follow pulls it.
            bool held = fall.Held != HeldFall.None;
            member.Ragdoll = SeedRagdoll(
                fall.View,
                fall.Origin,
                fall.Heading ?? fall.View.Orientation,
                fall.Bone,
                held ? Vector3d.Zero : fall.Travel,
                fall.Category,
                fall.Velocity,
                _sim.FindModel(fall.View),
                weapon: null,
                fall.Struck,
                always: held,
                livingPose: fall.LivingPose);
            member.Ragdoll?.RememberStandingFloor(_sim.RagdollWorldForCorpses(), fall.View.Position);
            if (held)
            {
                member.Ragdoll?.HoldOwnPose(fall.Held == HeldFall.KnockedOut ? RagdollBody.KnockedOutMuscle : 1.0);
            }

            if (fall.DroppedWeapon)
            {
                member.Weapon = null;
            }

            if (member.Styled is { } styled)
            {
                RunStyled(_logger, member, "A mod's soldier body's Fell", (styled, fall), static fell => fell.styled.Fell(fell.fall));
            }
        };
    }

    /// <inheritdoc/>
    public int Count { get; private set; }

    /// <inheritdoc/>
    public bool DrawOutline(int index, in Camera3D camera, Bgra32 colour, float radius, bool throughWalls)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (index < 0)
        {
            return false;
        }

        int seen = 0;

        foreach (SoldierGroup group in _groups)
        {
            foreach (SoldierMember member in group.Soldiers)
            {
                if (seen++ != index)
                {
                    continue;
                }

                if (!member.HasFrameState)
                {
                    return false;
                }

                _outlineRanges.Clear();
                foreach (MeshSubset subset in group.Geometry.Subsets)
                {
                    if (subset.IndexCount > 0)
                    {
                        _outlineRanges.Add(new MeshDrawRange(subset.IndexOffset, subset.IndexCount));
                    }
                }

                if (_outlineRanges.Count == 0)
                {
                    return false;
                }

                SoldierSkinning.Flush(_device, member, group.Geometry, group.Body.Model);
                _device.SetPoseInterpolation(member.PoseBlend, member.PreviousPoseBlend);
                _device.DrawOutline(
                    member.Mesh,
                    CollectionsMarshal.AsSpan(_outlineRanges),
                    camera.CreateModelView(member.DrawnWhere, member.DrawnOrientation),
                    colour,
                    radius,
                    throughWalls);
                _device.ClearPoseInterpolation();
                return true;
            }
        }

        return false;
    }

    /// <inheritdoc/>
    public IReadOnlyDictionary<object, BinocularMarkerColor> BinocularMarkedOthers
    {
        get
        {
            _markedOthers.Clear();
            foreach ((IAiDetectable human, BinocularMarkerColor marker) in _sim.BinocularJoinedDetected)
            {
                _markedOthers[human] = marker;
            }

            return _markedOthers;
        }
    }

    /// <inheritdoc/>
    public void DrawBinocularOutlines(in Camera3D camera, float radiusPixels)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_sim.BinocularDetected.Count == 0)
        {
            return;
        }

        foreach (SoldierGroup group in _groups)
        {
            foreach (SoldierMember member in group.Soldiers)
            {
                if (!member.HasFrameState
                    || !_sim.BinocularDetected.TryGetValue(member.Agent.View, out BinocularMarkerColor marker))
                {
                    continue;
                }

                _outlineRanges.Clear();
                foreach (MeshSubset subset in group.Geometry.Subsets)
                {
                    if (subset.IndexCount > 0)
                    {
                        _outlineRanges.Add(new MeshDrawRange(subset.IndexOffset, subset.IndexCount));
                    }
                }

                if (_outlineRanges.Count == 0)
                {
                    continue;
                }

                SoldierSkinning.Flush(_device, member, group.Geometry, group.Body.Model);
                _device.SetPoseInterpolation(member.PoseBlend, member.PreviousPoseBlend);
                BinocularMarking.Draw(
                    _device,
                    member.Mesh,
                    CollectionsMarshal.AsSpan(_outlineRanges),
                    camera.CreateModelView(member.DrawnWhere, member.DrawnOrientation),
                    marker,
                    radiusPixels);
                _device.ClearPoseInterpolation();
            }
        }
    }

    /// <summary>Where the player's body model is drawn, in engine units: retail's <c>Human+32</c>, for scenario runs.</summary>
    internal Vector3d PlayerBodyDrawnOriginForTesting => _playerBody.DrawnOriginForTesting;

    /// <summary>The player body clip's current root sample height (<c>Human+1308</c>), for scenario runs.</summary>
    internal double PlayerBodyRootSampleZForTesting => _sim.PlayerBodyView?.RootSample.Z ?? 0.0;

    internal bool IsInViewForTesting(SoldierView view) => FindMember(view)?.Agent.InView ?? false;

    /// <summary>Gets the groups the renderer draws, each with its soldiers, for the suites that inspect them.</summary>
    internal IReadOnlyList<SoldierGroup> GroupsForTesting => _groups;

    /// <summary>Where one soldier's body is placed for the current tick, as the tick capture places it.</summary>
    /// <param name="member">The soldier.</param>
    /// <returns>The placement, in metres, and the orientation.</returns>
    internal (Vector3d Where, Matrix3f Orientation) TickPlacementOfForTesting(SoldierMember member) => _frames.TickPlacementOf(member);

    internal string DescribeViewForTesting(SoldierView view)
    {
        foreach (SoldierGroup group in _groups)
        {
            foreach (SoldierMember member in group.Soldiers)
            {
                if (ReferenceEquals(member.Agent.View, view) && _lastObservedCamera is { } camera)
                {
                    Matrix4f mv = camera.CreateModelView(member.DrawnWhere, member.DrawnOrientation);
                    BonePose pose = view.Pose();
                    string eye = HumanAttachPoints.AiEye < pose.BoneCount ? pose.Positions[HumanAttachPoints.AiEye].ToString() : "-";
                    return $"lowestZ={group.Body.LowestVertexZ:0.000} eyeOffset={eye} viewZ={view.Position.Z / 4096.0:0.000} drawnZ={member.DrawnWhere.Z:0.000} " +
                        $"cam={camera.Position} viewPos=({mv.M41:0.0},{mv.M42:0.0},{mv.M43:0.0})";
                }
            }
        }

        return "-";
    }

    private Camera3D? _lastObservedCamera;

    /// <inheritdoc/>
    public int Load(LoadedMission mission, GameTask levelRoot, IGroundHeightField? terrain = null, WorldRayCast? cast = null)
    {
        ArgumentNullException.ThrowIfNull(mission);
        ArgumentNullException.ThrowIfNull(levelRoot);
        ObjectDisposedException.ThrowIf(_disposed, this);

        Release();
        return Present(mission, _sim.Load(mission, levelRoot, terrain, cast));
    }

    /// <summary>Draws soldiers the simulation has stood (<see cref="SoldierSimulation.Load"/>): a mesh for each group and each soldier.</summary>
    /// <param name="mission">The packs the soldiers' models came from.</param>
    /// <param name="loaded">The groups, as the simulation stood them.</param>
    /// <returns>How many soldiers are drawn.</returns>
    public int Present(LoadedMission mission, IReadOnlyList<SoldierLoadedGroup> loaded)
    {
        ArgumentNullException.ThrowIfNull(mission);
        ArgumentNullException.ThrowIfNull(loaded);
        ObjectDisposedException.ThrowIf(_disposed, this);

        ReleaseDrawing();
        foreach (SoldierLoadedGroup stood in loaded)
        {
            if (_meshes.BuildGroup(mission, stood) is not { } group)
            {
                continue;
            }

            _groups.Add(group);
            foreach (SoldierAgent agent in stood.Roster.Agents)
            {
                SoldierMember member;
                try
                {
                    member = _meshes.NewMember(group, agent);
                }
                catch (InvalidOperationException)
                {
                    continue;
                }

                group.AddDrawn(member);
                Count++;
            }

            // Upload the roster's body maps during hand-over. A previously unseen uniform
            // otherwise creates textures synchronously when the player rounds a corner.
            if (group.Soldiers.Count != 0 && DetailMaps is not null && AuthoredSurface.Enabled)
            {
                _drawer.WarmBodyTextures(group);
            }
        }

        // The first player round must not pay for parsing every candidate's collision mesh, and the
        // first lethal round must not pay for measuring the animation corpus and preparing a ragdoll
        // rig. Both operations are immutable mission data; doing them here moves their cost to the
        // already-visible mission hand-over instead of turning a Dragunov hit into a 2–5 FPS hitch.
        _hits.WarmHitTestCaches();
        return Count;
    }

    // Every textured subset of a body's own mesh, opaque, through the material the caller set.
    internal void DrawSubsets(SoldierGroup group, SoldierMember member, in Matrix4f modelView) =>
        _drawer.DrawSubsets(group, member, modelView, player: true);

    /// <inheritdoc/>
    public bool TryPick(
        Vector3d originUnits,
        Vector3d direction,
        double reachUnits,
        out string name,
        out double distanceUnits,
        out Vector3d feetUnits,
        out int zone) =>
        _hits.TryPick(originUnits, direction, reachUnits, out name, out distanceUnits, out feetUnits, out zone);

    /// <inheritdoc/>
    public int Arm(LoadedMission mission, WeaponTypeRegistry roster)
    {
        ArgumentNullException.ThrowIfNull(mission);
        ArgumentNullException.ThrowIfNull(roster);
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_ownsSimulation)
        {
            _sim.Arm(mission, roster);
        }

        return _armoury.Dress(mission, Count);
    }

    /// <inheritdoc/>
    public void ArmVehicleGuns(
        LoadedMission mission,
        IEnumerable<string> weaponModels,
        Func<IEnumerable<VehicleGunVisual>> guns)
    {
        ArgumentNullException.ThrowIfNull(mission);
        ArgumentNullException.ThrowIfNull(weaponModels);
        ArgumentNullException.ThrowIfNull(guns);
        ObjectDisposedException.ThrowIf(_disposed, this);
        _armoury.ArmVehicleGuns(mission, weaponModels, guns);
    }

    private SoldierMember? FindMember(SoldierView view)
    {
        foreach (SoldierGroup group in _groups)
        {
            foreach (SoldierMember member in group.Soldiers)
            {
                if (ReferenceEquals(member.Agent.View, view))
                {
                    return member;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Starts a simulated corpse from the pose a body was last drawn in, and pushes it with the round.
    /// </summary>
    /// <returns>The body, or <see langword="null"/> when ragdolls are off or the rig cannot drive one.</returns>
    /// <remarks>See <see cref="SoldierFrameInterpolator.SeedRagdoll"/>.</remarks>
    internal RagdollBody? SeedRagdoll(
        SoldierView view,
        Vector3d originInUnits,
        Matrix3f orientation,
        int bone,
        Vector3d travel,
        WeaponCategory category,
        Vector3d carriedVelocity,
        MefModel? model,
        SoldierHeldWeapon? weapon,
        Vector3d? struck = null,
        bool always = false,
        BonePose? livingPose = null) =>
        _frames.SeedRagdoll(view, originInUnits, orientation, bone, travel, category, carriedVelocity, model, weapon, struck, always, livingPose);

    internal RagdollBody? CreateLimp(SoldierView view, Vector3d origin, Matrix3f orientation, MefModel model) =>
        _frames.CreateLimp(view, origin, orientation, model);

    /// <inheritdoc/>
    /// <remarks>
    /// Only remembers the camera, for what the picture itself needs of it. Which soldiers the original's render drew and
    /// re-skinned is the simulation's own look, once a tick from the original's camera (<see cref="SoldierSimulation.ObserveFrom"/>):
    /// read from this one, the level would play by how it was watched -- smoothed, over the shoulder, or not at all on a server.
    /// </remarks>
    public void ObserveView(in Camera3D camera, in Matrix4f projection) => _lastObservedCamera = camera;

    /// <inheritdoc/>
    public float? ShotViewBlend
    {
        set => _hits.ShotBlend = value;
    }

    /// <inheritdoc/>
    public void BeginFrame(float tickFraction, bool smooth)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        _frames.BeginFrame(tickFraction, smooth);
        FrameStyledBodies(tickFraction, smooth);

        // The player's own body is not in _groups, so it resolves here rather than in the loop -- and it
        // has to resolve HERE rather than inside its draw, because its draw now runs once per shadow
        // cascade as well as once for the geometry pass, and the frame bookkeeping below records what was
        // on screen LAST frame. Doing it per draw would make a body cast three shadows' worth of history
        // and report itself as never having moved.
        _playerBody.ResolveFrameState();
        ResolvePartnerFrameStates();
        _preview?.ResolveFrameState();
    }

    /// <inheritdoc/>
    public void Draw(in Camera3D camera, in Matrix4f projection)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _drawer.Draw(camera, projection);
    }

    /// <inheritdoc/>
    public bool LoadPlayerBody(LoadedMission mission, string model, BoneAnimationSet animations, Vector3d position, float gamma, string? look = null)
    {
        RememberPartnerLoad(mission, model, animations);
        if (look is null)
        {
            return _playerBody.Load(mission, model, animations, position, gamma);
        }

        // The look a co-op player is seen in, the same way its partners' are found: this level's, or another's.
        (LoadedMission lookMission, string resolved) = ResolveLook(mission, look, model);
        return _playerBody.Load(lookMission, resolved, AnimationsFor(resolved, lookMission, animations), position, gamma);
    }

    /// <inheritdoc/>
    public void RevivePlayerBody() => _playerBody.Revive();

    /// <inheritdoc/>
    public void KillPlayerBody(int deathAnimation, Vector3d feet, float gamma, int bone = -1, Vector3d travel = default, WeaponCategory category = WeaponCategory.Gun, Vector3d velocity = default) =>
        _playerBody.Kill(deathAnimation, feet, gamma, bone, travel, category, velocity);

    /// <inheritdoc/>
    public void TickPlayerBody() =>
        _playerBody.Tick();

    /// <inheritdoc/>
    public void StandPlayerBodyAt(Vector3d feetUnits, float facing) =>
        _playerBody.StandAt(feetUnits, facing);

    /// <inheritdoc/>
    public void FollowPlayerBody(Vector3d feetUnits, float facing, int animation, bool loops, in PlayerBodyPose pose) =>
        _playerBody.Follow(feetUnits, facing, animation, loops, in pose);

    /// <inheritdoc/>
    public BoneAttachment? PlayerBodyHandAttachment() =>
        _playerBody.HandAttachment();

    /// <inheritdoc/>
    public void StartPlayerLadderAnimation(int animation, bool loops, bool backwards = false, bool paused = false) =>
        _playerBody.StartLadderAnimation(animation, loops, backwards, paused);

    /// <inheritdoc/>
    public void StartPlayerInteractionAnimation(int animation, bool loops, float blendSeconds = 0f) =>
        _playerBody.StartInteractionAnimation(animation, loops, blendSeconds);

    /// <inheritdoc/>
    public void AdvancePlayerLadderAnimation(float facing, out Vector3d rootDelta, out float? rungEventTime, out bool ended) =>
        _playerBody.AdvanceLadderAnimation(facing, out rootDelta, out rungEventTime, out ended);

    /// <inheritdoc/>
    public void PlacePlayerBodyClimbing(Vector3d taskPosition, float facing) =>
        _playerBody.PlaceClimbing(taskPosition, facing);

    /// <inheritdoc/>
    public void DrawPlayerBody(in Camera3D camera, in Matrix4f projection)
    {
        _playerBody.Draw(in camera, in projection);
        DrawGarrote(_playerBody, in camera, in projection);
        DrawPartners(in camera, in projection);
    }

    // The garrote between a body's hands while it plays one of the garrote's clips.
    private void DrawGarrote(PlayerBodyRenderer body, in Camera3D camera, in Matrix4f projection)
    {
        int clip = body.CurrentAnimation;
        if (!Game.CloseCombat.Animation.CloseCombatChoreography.IsGarroteClip(clip)
            || body.BoneAttachmentOf(Game.Igi1.Physics.HumanRagdollProfile.LeftHand) is not { } left
            || body.BoneAttachmentOf(Game.Igi1.Physics.HumanRagdollProfile.RightHand) is not { } right)
        {
            return;
        }

        _garrote ??= new GarroteRenderer(_device);
        _garrote.Sun = Sun?.Invoke();
        // The body rig's hand bones start at the wrists. Its next joints are
        // the knuckles, so use the centre of each glove for the rigid meshes.
        _garrote.Draw(Palm(left, Game.Igi1.Physics.HumanRagdollProfile.LeftHand),
            Palm(right, Game.Igi1.Physics.HumanRagdollProfile.RightHand), camera, projection);

        Vector3d Palm(BoneAttachment wrist, int bone) => body.BoneAttachmentOf(bone + 1) is { } knuckle
            ? Vector3d.Lerp(wrist.Position, knuckle.Position, 0.58) : wrist.Position;
    }

    /// <inheritdoc/>
    public void DrawMuzzleFlashes(in Camera3D camera, in Matrix4f projection)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _drawer.DrawMuzzleFlashes(camera, projection);
        DrawPartnerMuzzleFlashes(camera, projection);
        DrawGhostMuzzleFlash(camera, projection);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The player's round, as the shot's trace offers it to the humans it meets: each living soldier weighs it
    /// (<c>Human</c>'s <c>WeaponCollisionEvaluate</c>, <c>0x45E3E0</c>), the nearest that agrees takes its
    /// <c>WeaponHit</c>, and the rest hear it pass. The round is cast at the body the crosshair was drawn over.
    /// </remarks>
    public bool TryShoot(
        Vector3d origin,
        Vector3d rayEnd,
        float damageFactor,
        WeaponCategory category,
        out HumanHit hit) =>
        TryShoot(origin, rayEnd, damageFactor, category, double.PositiveInfinity, alreadyHeard: false, out hit);

    /// <summary>Offers the player's round to the soldiers short of the surface that stops it.</summary>
    /// <param name="origin">Where the round starts, in world units.</param>
    /// <param name="rayEnd">Where it stops.</param>
    /// <param name="damageFactor">The weapon's <c>Damage Factor</c>.</param>
    /// <param name="category">The firing weapon's category.</param>
    /// <param name="stopDistance">The distance to the surface the round's trace met first; see <see cref="HumanShot"/>.</param>
    /// <param name="alreadyHeard">Whether this round's near miss was already offered; see <see cref="HumanShot"/>.</param>
    /// <param name="hit">The nearest crossing of a soldier's skin; an exit is reported without damage.</param>
    /// <returns><see langword="false"/> when the round meets nobody short of the stop.</returns>
    public bool TryShoot(
        Vector3d origin,
        Vector3d rayEnd,
        float damageFactor,
        WeaponCategory category,
        double stopDistance,
        bool alreadyHeard,
        out HumanHit hit)
    {
        bool met = LevelBodies.Shoot(
            [this],
            origin,
            rayEnd,
            _sim.PlayerTask,
            stopDistance,
            alreadyHeard,
            struck => new Igi1WeaponHit(struck, origin, rayEnd, damageFactor, category, Shooter: null, FromPlayer: true).ToShared(),
            out hit, category);

        // The direct inspection shot suppresses the normal first-segment notifications.
        if (alreadyHeard && damageFactor == 0f)
        {
            RoundTravelled(origin, rayEnd, met ? hit.Distance : stopDistance, _sim.PlayerTask, category, 1);
        }

        return met;
    }

    /// <inheritdoc/>
    public HumanShot Shooter() => TryShoot;

    /// <inheritdoc/>
    public IEnumerable<IShootableBody> Bodies() => _hits.Bodies();

    /// <inheritdoc/>
    public void RoundCast(Vector3d origin, Vector3d target, GameTask? shooter) => _sim.RefreshEyesAlongPlayerRound(origin, target);

    /// <inheritdoc/>
    /// <remarks>
    /// <c>Human_EvaluateGunShotHandler</c> evaluates each live projectile segment independently of ordinary shot
    /// audibility, after the nearest collision is chosen, so the struck guard gets the TAKINGDAMAGE path while nearby
    /// guards get GUNSHOTMISS.
    /// </remarks>
    public void RoundPassed(Vector3d origin, Vector3d target, GameTask? struck) =>
        _sim.NotifyGunshotMiss(origin, target, struck is HumanTask human ? _sim.ViewOf(human) : null, origin);

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _sim.CorpsesMove -= StepCorpses;
        _sim.CorpseBlast -= BlastCorpses;
        _sim.TickClosed -= FollowTick;
        if (_ownsSimulation)
        {
            _sim.Retire();
        }

        Release();
        _gunShotTracers?.Dispose();
        _gunShotTracers = null;
        if (_scopeGlints.Mesh.IsValid)
        {
            _device.DestroyMesh(_scopeGlints.Mesh);
        }

        if (_glintTexture.IsValid)
        {
            _device.DestroyTexture(_glintTexture);
        }

        _textureCache?.Clear();
        ReleaseShadows();
    }

    // What the renderer drew of the last level, and the simulation's hold on it when the simulation is the renderer's own.
    private void Release()
    {
        ReleaseDrawing();
        if (_ownsSimulation)
        {
            _sim.Clear();
        }
    }

    private void ReleaseDrawing()
    {
        _bloodMarks?.Dispose();
        _bloodMarks = null;
        _pools.Clear();
        _drops.Clear();

        foreach (SoldierGroup group in _groups)
        {
            if (group.Mesh.IsValid)
            {
                _device.DestroyMesh(group.Mesh);
            }

            // Each soldier owns a mesh of its own now, and every one of them has to go back.
            foreach (SoldierMember member in group.Soldiers)
            {
                if (member.Mesh.IsValid)
                {
                    _device.DestroyMesh(member.Mesh);
                }

                SoldierLevelOfDetail.Drop(_device, member);
                DropStyledBody(member);
            }
        }

        _meshes.ReleaseWeapons();
        _armoury.Release();
        _groups.Clear();
        _playerBody.Release();
        ReleasePartners();
        Count = 0;
    }

    /// <summary>Where a soldier's gun muzzle is drawn this frame, in world units.</summary>
    /// <param name="shooter">The round's shooter, as the march records it.</param>
    /// <returns>
    /// The held weapon's gun-flame part on the hand that holds it -- where the muzzle flash is drawn -- or the hand
    /// itself for a model without one; <see langword="null"/> for anything that is not a soldier with a drawn gun.
    /// </returns>
    public Vector3d? MuzzleOf(object? shooter)
    {
        if (shooter is SoldierView gunner && _sim.Brains.TryGetValue(gunner, out Igi1HumanAi? brain) && brain.MountedGun is { } gun)
        {
            return gun.MuzzlePosition;
        }

        if (shooter is not SoldierView view || FindMember(view) is not { HasWeaponFrameState: true } member)
        {
            return null;
        }

        Vector3d hand = member.DrawnWeaponOrigin;
        Vector3f offset = member.Weapon?.Presentation?.MuzzleMetres is { } muzzle
            ? member.DrawnWeaponRotation.Transposed().Transform(muzzle)
            : default;
        return new Vector3d(hand.X + offset.X, hand.Y + offset.Y, hand.Z + offset.Z) * WorldScene.UnitsPerMetre;
    }

    /// <summary>Gets every soldier gun's live tracers, in the order the guns were made, for the tracer draw.</summary>
    public IEnumerable<GunShotTracer> GunShotTracers => _sim.GunShotTracers;

    /// <inheritdoc/>
    public void DrawGunShotTracers(in Camera3D camera, in Matrix4f projection, int renderHeight, bool retailLine)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _gunShotTracers ??= new GunShotTracerRenderer(_device);
        _gunShotTracers.Draw(
            GunShotTracers,
            camera,
            projection,
            renderHeight,
            retailLine ? TracerStyle.Retail : TracerStyle.Remastered,
            MuzzleOf);
    }

    // The rounds' tracers, made on the first frame that draws any.
    private GunShotTracerRenderer? _gunShotTracers;

    /// <inheritdoc/>
    public void Tick(
        Vector3d enemy = default,
        bool enemyAlive = true,
        Vector3d? enemyFeet = null,
        bool enemyCrouching = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        // Standalone (a renderer outside a level walk: the menu backdrop, tests): the same per-task updates, run
        // in one pass. Inside a mission the level walk runs each where the tree places it (AttachTo).
        _sim.TickStandalone(new SoldierEnemy(enemy, enemyAlive, enemyFeet, enemyCrouching));
        EndTick();
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The simulation closes the tick (<see cref="SoldierSimulation.EndTick"/>); the renderer steps the corpses and skins the
    /// bodies as it does, whoever ends the tick -- a guest level runs a simulation the renderer does not own.
    /// </remarks>
    public void EndTick()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _sim.EndTick();
    }

    // The tick's bodies, once the simulation has closed it: each skinned in the pose it is drawn in, then recorded where it stands.
    private void FollowTick()
    {
        if (_disposed)
        {
            return;
        }

        _shadowTick++;
        _drops.Tick(_shadowTick, _sim.Cast, _sim.Terrain);
        foreach (BloodPool pool in _pools)
        {
            pool.Film.Tick();
        }

        foreach (SoldierGroup group in _groups)
        {
            if (group.Body.Model is null)
            {
                continue;
            }

            foreach (SoldierMember member in group.Soldiers)
            {
                BonePose drawn = SoldierFrameInterpolator.PoseToDraw(member);
                member.DrawnPose = drawn;
                if (member.Wounds is { } wounds)
                {
                    if (_sim.HealthOf(member.Agent.View).IsDead)
                    {
                        if (wounds.PendingFeeds.Count > 0)
                        {
                            FollowBleeding(group, member, wounds, drawn);
                        }
                    }
                    else if (wounds.DeadTicks > 0 || wounds.PostDeathFeeds > 0)
                    {
                        member.Wounds = null;
                    }
                }

                TickStyledBody(group, member);

                // A stopped one-shot (death, interaction or paused ladder pose) needs one duplicate
                // upload to settle both interpolation streams, then no more skinning or driver traffic.
                bool streamed = member.PoseUploads.ShouldUpload(drawn) && Game.Igi1.World.MefSkinner.IsSkinned(group.Body.Model);
                if (!streamed)
                {
                    SoldierSkinning.NoteTick(member, moved: false);
                    FollowLevel(group, member, posed: false);
                    continue;
                }

                // The upload moves the old current stream into the previous stream before it writes this pose. The matching
                // collision-pose pair is kept from the model and the pose alone -- drawn or not, a device's mesh or none -- so a
                // player's round traces the very blend the picture presents, on a server and in a replay as on the screen.
                if (member.SkinnedPose is null)
                {
                    // A malformed model began with raw geometry. The first successful upload gives us a
                    // current pose but not a trustworthy previous one; wait for the next upload before
                    // claiming a blend pair that would disagree with the device.
                    member.SkinnedPose = drawn;
                    member.PreviousSkinnedPose = null;
                }
                else
                {
                    member.PreviousSkinnedPose = member.SkinnedPose;
                    member.SkinnedPose = drawn;
                }

                SoldierSkinning.NoteTick(member, moved: true);

                // Queued rather than skinned: the mesh takes it when a pass first draws the body, so a guard nobody sees costs
                // nothing (see SoldierSkinning.Defer).
                FollowLevel(group, member, posed: SoldierSkinning.Defer(member, group.Body.Model, drawn));
            }
        }

        // With the poses settled, record where each body stands and faces THIS tick. The presentation
        // draws between the last two of these records, so they are the whole interface between the
        // 30 Hz simulation and however fast the display runs.
        _frames.CaptureTickStates();
    }

    private void StepCorpses()
    {
        if (!_disposed)
        {
            _frames.StepRagdolls();
        }
    }

    // Poses a soldier's lower level for the eye it was last drawn from, or frees it once the body is drawn whole again.
    private void FollowLevel(SoldierGroup group, SoldierMember member, bool posed)
    {
        int level = _drawer.Lod?.Invoke() is { HasBoneSettings: true } lod && _drawer.LastEye is { } eye
            ? SoldierLevelOfDetail.Select(lod, group, member, eye, _drawer.LastFieldOfView)
            : 0;
        SoldierLevelOfDetail.Follow(_device, group, member, level, posed);
    }

    // A model texture just uploaded gets the detail map derived from it, keyed by its name and its override's stamp.
    private void AttachDetail(string name, TextureHandle handle, TextureImage image) =>
        DetailMaps?.Attach(
            MaterialDetailPack.KeyFor(name, _resources.OverrideStamp(LoadedPack.TextureResourceName(name))),
            handle,
            image.GetLevel(0),
            image.Width,
            image.Height);

    // The textures the models name, loaded on first use.
    internal PlayerSkin? LoadPlayerSkin(string model, MeshGeometry geometry) =>
        PlayerSkin.Load(_resources.Overrides, model, geometry, _logger);

    internal TexTextureCache Textures =>
        (_textureCache ??= new(_device, _resources, _logger, LogCategory) { Loaded = AttachDetail, DetailMaps = DetailMaps }).Current();
}
