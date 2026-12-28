using OpenIGI.Core.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Core.Threading;
using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Tasks;
using OpenIGI.Engine.Titles;
using OpenIGI.Engine.Vfs;
using OpenIGI.Formats.Textures;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.World;
using OpenIGI.Host.Lighting;
using OpenIGI.Presentation.Cameras;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;

namespace OpenIGI.Host.Menu;

/// <summary>
/// Builds the menu's backdrop mission on a worker thread and hands the result to the render thread when
/// it is ready, so browsing the campaign never stalls the frame.
/// </summary>
/// <remarks>
/// <para>
/// <b>Why a level load could not simply be moved onto a thread.</b> Loading a mission rebinds the file
/// system's mission alias, registers the level's packs into a resource registry, and builds a task
/// tree by running scripts against a namespace of natives and variables. In the game those three are one
/// each, shared, and the render thread is reading all of them — ticking the live level's tasks, resolving
/// its models — every frame. A worker doing the same work would be rebinding an alias and mutating a tree
/// out from under it. That is the reason <see cref="MissionWarmer"/> only ever pulled the files into the
/// operating system's cache: reading a file races nothing.
/// </para>
/// <para>
/// <b>What makes it safe here.</b> Each preview load gets its <em>own</em> file system, resource registry
/// and task tree — a private <see cref="GameLoop"/> whose only purpose is to own a
/// <see cref="TaskTree"/> and a namespace, and which is never advanced. Nothing the worker writes is
/// visible to the running game, so there is nothing to race. What it does share is read-only and
/// finished being written at start-up: the mission table and the magic-object table are dictionaries
/// nothing mutates after the initial scan, and the probe cache is read, not written. A backdrop needs no
/// ticking anyway — it is static geometry under a slow orbit — so the private tree is simply never run.
/// </para>
/// <para>
/// <b>What is left on the render thread.</b> Only the uploads: a GL texture belongs to the context that
/// made it, so the terrain's tiles, the sky and the world renderer are built in
/// <c>GameHost</c> when the result is collected. That is the same handover
/// <see cref="IrradianceProbeBake"/> and <c>DistanceFieldBake</c> already use.
/// </para>
/// <para>
/// A request supersedes whatever was in flight: the worker's result carries the mission it was for, and a
/// result nobody is waiting for any more is dropped rather than swapped in. There is no way to interrupt a
/// load part-way, so a superseded one is left to finish and discarded — it costs a worker thread for a
/// moment and never touches the game.
/// </para>
/// </remarks>
/// <param name="missions">The live catalogue. The requesting thread captures the selected mission before dispatch.</param>
/// <param name="probeFields">The shipped and per-user probe caches, read for a mission's baked lighting.</param>
/// <param name="cameras">The authored orbit styles each mission's showcase points are based on.</param>
/// <param name="context">What a built preview needs to be promotable into the played mission.</param>
/// <param name="logger">The logger.</param>
/// <param name="work">
/// Where a backdrop is built: beside the menu where the platform can, and inline -- a stall on the frame
/// that asks -- where it cannot.
/// </param>
public sealed class MissionPreviewLoader(
    IMissionCatalogue<MissionDescriptor> missions,
    GiBakeCache probeFields,
    MenuCameraLibrary cameras,
    MissionPreviewContext context,
    IOpenIgiLogger logger,
    IWorkScheduler work) : IDisposable
{
    private const string LogCategory = "Preview";

    /// <summary>How many places in a mission the backdrop cycles between.</summary>
    /// <remarks>
    /// Three of them are the corners of the triangle <see cref="MissionShowcasePoints"/> spreads across the
    /// level; the remaining two are filled from inside it when the level is big enough to have an inside.
    /// </remarks>
    private const int ShowcasePointCount = 5;

    private readonly Lock _gate = new();
    private MissionPreview? _ready;
    private Selection? _wanted;
    private bool _building;
    private bool _disposed;

    // A rescan may replace the active catalogue while the worker is opening the previous selection.
    private sealed record Selection(MissionDescriptor Descriptor, long Revision) : IMissionLookup<MissionDescriptor>
    {
        public bool TryGet(int id, [NotNullWhen(true)] out MissionDescriptor? descriptor)
        {
            descriptor = id == Descriptor.Id ? Descriptor : null;
            return descriptor is not null;
        }
    }

    /// <summary>Gets the snapshot of the title, language and mounted files used for this loader.</summary>
    internal MissionPreviewContext Context => context;

    /// <summary>Gets the last selection so it can be reissued after a session change.</summary>
    internal int? SelectedMissionId
    {
        get
        {
            lock (_gate)
            {
                return _wanted?.Descriptor.Id;
            }
        }
    }

    /// <summary>Gets a value indicating whether a built preview is waiting to be collected.</summary>
    /// <remarks>
    /// What the cross-fade watches. The picture only goes down once there is something ready to replace it,
    /// so the fade is never left holding on a load that has not finished — which is the difference between
    /// a cut and a stall.
    /// </remarks>
    public bool HasResult
    {
        get
        {
            lock (_gate)
            {
                return _ready is not null;
            }
        }
    }

    /// <summary>Asks for a mission to be built, superseding any request that has not been collected.</summary>
    /// <param name="missionId">The mission to build.</param>
    public void Request(int missionId)
    {
        Selection request;
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            long revision = context.Overrides.Revision;
            if (!missions.TryGet(missionId, out MissionDescriptor? descriptor))
            {
                _wanted = null;
                _ready?.PendingDistanceField?.Cancel();
                _ready = null;
                return;
            }

            if (_wanted is not null && ReferenceEquals(_wanted.Descriptor, descriptor) && _wanted.Revision == revision)
            {
                return;
            }

            request = _wanted = new Selection(descriptor, revision);
            _ready?.PendingDistanceField?.Cancel();
            _ready = null;
            if (_building)
            {
                return; // the worker will pick up the newest request when it finishes
            }

            _building = true;
        }

        Start(request);
    }

    /// <summary>Builds a mission on the calling thread and returns it, for tooling rather than for play.</summary>
    /// <param name="missionId">The mission to build.</param>
    /// <returns>The built mission.</returns>
    /// <remarks>
    /// The same work <see cref="Request"/> does on a worker, run to completion in the caller's own time.
    /// It exists for <c>-poidump</c>, which walks every mission and writes out the places it found; a
    /// backdrop must never use it, because the point of this class is that the render thread does not wait.
    /// </remarks>
    public MissionPreview BuildForTooling(int missionId) =>
        missions.TryGet(missionId, out MissionDescriptor? descriptor)
            ? Build(new Selection(descriptor, context.Overrides.Revision), forceDerivedPoints: true)
            : throw new EngineFatalException($"The mission ID {missionId} does not exist.");

    /// <summary>Takes a finished preview, if one is waiting. Call from the render thread.</summary>
    /// <param name="preview">Receives the preview, or <see langword="null"/> when none is ready.</param>
    /// <returns><see langword="true"/> when a preview was collected.</returns>
    public bool TryCollect(out MissionPreview? preview)
    {
        lock (_gate)
        {
            preview = _ready;
            if (preview is null)
            {
                return false;
            }

            _ready = null;
            if (preview.IsCurrent(context) && missions.TryGet(preview.MissionId, out MissionDescriptor? current)
                && ReferenceEquals(preview.Mission.Descriptor, current))
            {
                return true;
            }
        }

        // Content or the descriptor changed after the worker published its result.
        preview.PendingDistanceField?.Cancel();
        Request(preview.MissionId);
        preview = null;
        return false;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            _ready?.PendingDistanceField?.Cancel();
            _ready = null;
            _wanted = null;
        }
    }

    private void Start(Selection request) => _ = work.Run(() =>
    {
        MissionPreview? built = null;
        try
        {
            built = Build(request);
        }
        catch (Exception ex) when (ex is EngineFatalException or IOException or InvalidDataException)
        {
            logger.Warning(LogCategory, $"Mission {request.Descriptor.Id} could not be previewed: {ex.Message}");
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // A content module can throw while registering the preview. Keep later selections usable.
            logger.Error(LogCategory, $"Mission {request.Descriptor.Id} failed during preview preparation.", ex);
        }
        finally
        {
            FinishRequest(request, built);
        }
    });

    private void FinishRequest(Selection request, MissionPreview? built)
    {
        Selection? next;
        lock (_gate)
        {
            if (ReferenceEquals(_wanted, request) && request.Revision != context.Overrides.Revision)
            {
                _wanted = request with { Revision = context.Overrides.Revision };
            }

            next = ReferenceEquals(_wanted, request) ? null : _wanted;
            _building = next is not null;
            if (!_disposed && ReferenceEquals(_wanted, request))
            {
                _ready = built;
                if (built is null)
                {
                    _wanted = null; // allow an explicit retry of a failed load
                }
            }
            else
            {
                built?.PendingDistanceField?.Cancel();
            }
        }

        if (next is not null)
        {
            Start(next);
        }
    }

    /// <param name="request">The selected mission and its effective content revision.</param>
    /// <param name="forceDerivedPoints">
    /// Ignore any hand-authored showcase points and derive them from the level. What <c>-poidump</c> needs:
    /// without it the tool reads back the file it wrote last time and republishes it unchanged, so a change
    /// to how the places are found would never show up in its output.
    /// </param>
    private MissionPreview Build(Selection request, bool forceDerivedPoints = false)
    {
        int missionId = request.Descriptor.Id;
        SimulationPackage package = context.Package;
        IGameTitleRuntime runtime = package.Runtime;
        string titleId = package.Title.Id;
        var clock = System.Diagnostics.Stopwatch.StartNew();

        // The private context. Its own alias table, its own resource registry, its own task tree: none of
        // it is reachable from the running game, which is the whole reason this can run off the render
        // thread.
        //
        // The loop is built the way the SESSION's loop is built — same wall clock, same flow host, same
        // render scheduler — rather than with a throwaway ManualTimeSource, because a backdrop is no
        // longer only looked at. Pressing Play promotes this loop into the game's own, and a loop that
        // measured time from its own origin would make every elapsed reading in the frame loop jump at
        // the moment of the swap. None of the three is called here; the loop's constructor only stores
        // them, and a preview that is never promoted is still never advanced.
        VirtualFileSystem fileSystem = context.Files.Fork();
        var resources = new ResourceRegistry(fileSystem, logger);

        // Before a single Register call, because registering an archive substitutes its entries on the
        // way in and a store attached afterwards would have missed every one of them. This is also the
        // only place it can be attached at all: a preview's registry is private, and promotion hands it
        // to the game wholesale -- so a registry built without it plays the mission from the game's own
        // archives no matter what is in the folder.
        resources.Overrides = context.Overrides;
        GameLoop loop = package.CreateLoop(context.TimeSource, logger, context.Host, context.Scheduler);

        // The archives that belong to the session rather than to this level. Registered from bytes the
        // composition root read at start-up: once promoted, this registry is the one the menus, the
        // mission briefings and the handheld computer resolve their strings through.
        foreach (KeyValuePair<string, byte[]> archive in context.SessionArchives)
        {
            resources.Register(archive.Key, archive.Value);
        }

        // Register in the same order as a direct launch. A preview script may define a mission,
        // select one or change the music, but those commands must never reach the active session.
        SimulationTitle.RegisterNatives(loop, package.Missions(logger), new GameMissionState());
        TitleSession session = TitleSession.Start(
            runtime.Modules, loop, fileSystem, resources, logger, loadTables: false, inherited: context.TitleServices);

        var levelRoot = (LevelTask)loop.Tasks.New(loop.Tasks.Root, loop.Types.Get(EngineTaskTypes.Level));
        ConditionalContainerGate gates = new(loop.Variables, logger);
        LoadedMission loaded = MissionPreparation.Load(
            request, loop, levelRoot, resources, runtime.Formats, missionId, logger, gates: gates);

        // Every section a level streams in by area is in: a backdrop has no player to stand in one, and the last
        // mission -- whose halls and tunnels all wait on areas -- was nothing but fog. Undone before Play.
        Action beforePlay = gates.OpenEveryArea(levelRoot);

        // The ground tiles' derived detail maps, started here and collected at the very end. They need only
        // the terrain, which the load has just produced, so they run alongside everything below rather than
        // after it — and they are per-tile independent, so they also run alongside each OTHER. That matters
        // more than the overlap does: derivation is around three quarters of a backdrop's whole build, and
        // it is the one part of it that divides cleanly.
        // Enhanced and vanilla render with material detail disabled. Deriving maps in those presets is
        // not merely unused work: on the affected machine the eighteen ground tiles held this worker for
        // 211-284 seconds and saturated enough CPU to make the live game appear frozen. Cold mission loads
        // share the same policy through MaterialDetailPack.AttachDerived.
        Task<Bgra32[][]> groundDetail = ShouldDeriveGroundDetail(MaterialCVars.MaterialDetail.Value, FrameCVars.MenuBackdropLite.Value)
            ? DeriveGroundDetailAsync(loaded.Terrain)
            : Task.FromResult<Bgra32[][]>([]);

        PreparedWorld prepared = PreparedWorld.Build(
            package.WorldBuilder, loaded, levelRoot, resources, session.Services, logger);
        WorldScene scene = prepared.Result.Scene;

        TerrainSurface? surface = loaded.Terrain is { IsUsable: true } usable
            ? TerrainSurface.Build(usable, levelRoot, logger)
            : null;

        // The places the backdrop will circle. Derived from the level rather than authored, so every mission
        // has them and a mod's levels get them too, and derived on the worker because searching a level's
        // placements is arithmetic the render thread has no business doing. A mission with a hand-authored
        // set in menu-cameras.json uses that instead.
        IReadOnlyList<ShowcasePoint> pointsOfInterest =
            !forceDerivedPoints && cameras.PointsFor(missionId, titleId) is { Count: > 0 } authored
                ? authored
                : MissionShowcasePoints.Extract(scene, levelRoot, ShowcasePointCount, cameras.For(missionId, titleId), logger);

        DirectionalLightSettings? sun =
            DirectionalLightSettings.TryRead(levelRoot, out DirectionalLightSettings read) ? read : null;

        // A shipped or previously-written bake is a file read and a parse, both of which belong here. A
        // mission with no bake previews unbounced rather than tracing one: the trace is seconds of CPU for
        // a backdrop, and its result could not be cached from this context anyway.
        Vector3f bakeSun = sun is { IsBelowHorizon: false } lit ? lit.Direction : default;
        IrradianceVolume? probeField = GlobalIlluminationCVars.GlobalIllumination.Value
            ? probeFields.TryLoad(missionId, GlobalIlluminationCVars.GlobalIlluminationSpacing.Value, bakeSun)
            : null;

        // The level's lamps, surveyed here for two reasons that happen to coincide. It is the single
        // largest cost promotion used to pay on the render thread -- decoding every emitter texture ran
        // to about 140 ms -- and it is half of what makes a backdrop look like the mission: a lamplit
        // interior previewed with its lamps out is simply a different, darker picture.
        EmissiveLightProposer.Proposal lamps = LocalLightCVars.GlobalIlluminationLamps.Value != 0
            ? prepared.PrepareLamps(missionId, titleId, runtime.Formats, context.Lamps)
            : EmissiveLightProposer.Proposal.None;

        // The other half: the distance field the real-time lighting traces against. Cached, it is a file
        // read and belongs here; missed, the bake is started here and carried, so a mission that is
        // browsed for a few seconds before Play has its field ready and one that is not hands the game
        // the bake in flight rather than starting one from nothing on the way in. Single-threaded, so it
        // takes one core and leaves the frame alone. The same gate the render loop applies -- and none of
        // it for a lite backdrop, which draws without a field: the read is skipped and a missing field is
        // baked when Play is pressed instead of for every mission the player scrolls past.
        int fieldResolution = RayTracingCVars.DistanceFieldResolution.Value;
        SceneDistanceField? distanceField = null;
        DistanceFieldBake? pendingField = null;
        if (RayTracingCVars.DistanceFields.Value && context.ComputeSupported && !FrameCVars.MenuBackdropLite.Value)
        {
            distanceField = context.DistanceFields.TryLoad(missionId, fieldResolution);
            if (distanceField is null)
            {
                pendingField = DistanceFieldBake.Start(scene.Placements, work, fieldResolution, logger);
                logger.Information(
                    LogCategory,
                    $"Mission {missionId} has no cached distance field; baking one at {fieldResolution} voxels behind the menu.");
            }
        }

        Bgra32[][] detail = groundDetail.GetAwaiter().GetResult();

        // The level's textures, decoded on the pool from here on. Started last, after everything that
        // reads the registry on this thread has finished with it: the cache takes the bytes it needs now
        // and touches the registry no further, so nothing races the render thread's own loads later.
        TextureDecodeCache decoded = TextureDecodeCache.StartFor(
            resources,
            TextureDecodeCache.AlphaTestCutoff,
            work,
            FrameCVars.MenuBackdropLite.Value ? null : context.DetailMaps,
            TextureDecodeCache.TexturesUsedBy(scene),
            context.BlockCompressionSupported);

        // And finished before the backdrop is handed over: the swap's surface-cache capture wants nearly
        // every texture on the render thread, and one the pool has not reached is decoded there, in the
        // frame. Waited here instead, the menu goes on showing the old backdrop for that time. A decode
        // that failed is not a reason to lose the backdrop -- the renderer decodes that one itself.
        try
        {
            decoded.Completion.GetAwaiter().GetResult();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.Warning(LogCategory, $"The backdrop's textures did not all decode ahead: {ex.Message}");
        }

        logger.Information(
            LogCategory,
            $"Built the backdrop for mission {missionId} in {clock.ElapsedMilliseconds} ms off the render thread.");

        return new MissionPreview(
            prepared, context, request.Revision, session, loop, surface, detail, pointsOfInterest, sun, probeField, lamps, distanceField,
            pendingField, fieldResolution, decoded, beforePlay);
    }

    /// <summary>Gets whether the selected render preset can consume derived ground detail.</summary>
    /// <param name="materialDetail">The current <c>r_material_detail</c> strength.</param>
    /// <param name="lite">Whether the preview binds only the atlas colour textures.</param>
    /// <returns><see langword="true"/> only when deriving and uploading the maps can affect the picture.</returns>
    internal static bool ShouldDeriveGroundDetail(float materialDetail, bool lite = false) => !lite && materialDetail > 0f;

    /// <summary>Derives every ground tile's detail map, the tiles in parallel with one another.</summary>
    /// <param name="terrain">The level's terrain, or <see langword="null"/> when it has none to speak of.</param>
    /// <returns>A packed detail map per tile in tile order, or an empty set when there are no tiles.</returns>
    /// <remarks>
    /// <para>
    /// A ground tile has no name to look a shipped map up by, so one is derived from its pixels — and that
    /// derivation is the better part of a second across a level's tiles, far and away the largest single
    /// cost in building a backdrop. Each tile is derived from nothing but its own pixels into its own
    /// array, so there is no shared state at all and the work divides perfectly.
    /// </para>
    /// <para>
    /// One core is deliberately left free. The whole point of this class is that a backdrop is built
    /// without the game stuttering, and taking every core to do it would cost the render thread exactly
    /// what moving the work off it was meant to save.
    /// </para>
    /// </remarks>
    private Task<Bgra32[][]> DeriveGroundDetailAsync(TerrainData? terrain)
    {
        if (terrain is not { IsUsable: true } usable || usable.Tiles is not { } atlas || atlas.Tiles.Count == 0)
        {
            return Task.FromResult<Bgra32[][]>([]);
        }

        return work.Run(() =>
        {
            var derived = new Bgra32[atlas.Tiles.Count][];

            work.ForRange(0, derived.Length, Math.Max(1, Environment.ProcessorCount - 1), i =>
            {
                TextureImage tile = atlas.Tiles[i];
                derived[i] = MaterialDetailPack.Derive(tile.GetLevel(0), tile.Width, tile.Height);
            });

            return derived;
        });
    }
}
