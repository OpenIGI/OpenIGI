using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Tasks;
using OpenIGI.Engine.Titles;
using OpenIGI.Formats;

namespace OpenIGI.Game.World;

/// <summary>The inputs and result of one level's CPU world build, shared by its simulation and optional views.</summary>
public sealed class PreparedWorld
{
    private EmissiveLightProposer.Proposal? _lamps;

    private PreparedWorld(WorldBuildRequest request, WorldBuildResult result)
    {
        Request = request;
        Terrain = request.Mission.Terrain is { IsUsable: true } terrain ? terrain : null;
        Result = result with
        {
            Ground = result.Ground ?? Terrain,
            Solids = result.Solids ?? ObjectCollisionIndex.Build([]),
        };
    }

    /// <summary>Gets the exact resources, level tree and title services used to place the world.</summary>
    public WorldBuildRequest Request { get; }

    /// <summary>Gets all of the title's bindings, with ground and collision resolved for play.</summary>
    public WorldBuildResult Result { get; }

    /// <summary>Gets the usable terrain from the mission files, when present.</summary>
    public TerrainData? Terrain { get; }

    /// <summary>Gets the title's ground, which can be absent on levels made entirely of placed models.</summary>
    public IGroundHeightField? Ground => Result.Ground;

    /// <summary>Gets the placed collision index, empty for titles without one.</summary>
    public ObjectCollisionIndex Solids => Result.Solids!;

    /// <summary>Surveys a level once so combat and lighting agree on the fixtures and their order.</summary>
    /// <param name="missionId">Level number in this title.</param>
    /// <param name="titleId">Owner of the fixture data.</param>
    /// <param name="formats">Formats for the level's baked lights.</param>
    /// <param name="manifest">Optional preloaded lamp definitions shared by a preview session.</param>
    /// <returns>The fixtures and the surfaces that emit light.</returns>
    public EmissiveLightProposer.Proposal PrepareLamps(
        int missionId, string titleId, AssetFormatProfile? formats, LampManifest? manifest = null) =>
        _lamps ??= EmissiveLightProposer.Propose(
            Result.Scene,
            Request.Resources,
            manifest ?? LampManifest.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "lamps.json"), Request.Logger),
            missionId,
            titleId,
            Request.Logger,
            formats);

    /// <summary>Walks a loaded level after any mode-specific changes to its task tree.</summary>
    /// <param name="builder">The active title's placement and model binding rules.</param>
    /// <param name="mission">The loaded mission.</param>
    /// <param name="root">The level root populated by the mission script.</param>
    /// <param name="resources">The registry used to load the level.</param>
    /// <param name="services">The effective title services, including content supplied by mods.</param>
    /// <param name="logger">Receives placement diagnostics.</param>
    /// <returns>A world ready to adopt into a mission or inspect in isolation.</returns>
    public static PreparedWorld Build(
        ITitleWorldBuilder builder,
        LoadedMission mission,
        LevelTask root,
        ResourceRegistry resources,
        IServiceCatalog services,
        IOpenIgiLogger logger)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(services);

        services.TryGet(out MagicObjectRegistry? magic);
        services.TryGet(out VehiclePhysicsRegistry? vehicles);
        WorldBuildRequest request = new(mission, root, resources, magic, logger, vehicles, services);
        return new PreparedWorld(request, builder.Build(request));
    }

    /// <summary>Installs the complete set of level bindings when the mission begins play.</summary>
    /// <param name="mission">The mission taking ownership of this world's level data.</param>
    public void ApplyTo(MissionState mission)
    {
        ArgumentNullException.ThrowIfNull(mission);
        mission.Terrain = Terrain;
        mission.Ground = Ground;
        mission.Solids = Solids;
        mission.Geometry = Result.Geometry;
        mission.Spins = Result.Spins;
        mission.Models = Result.Models;
        mission.Animators = Result.Animators;
        mission.AnimationFiles = Result.AnimationFiles;
        mission.SectorCull = Result.Visibility;
    }
}
