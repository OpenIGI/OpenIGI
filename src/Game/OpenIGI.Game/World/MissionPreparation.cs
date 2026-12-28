using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Audio;
using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Level;
using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Tasks;
using OpenIGI.Engine.Titles;
using OpenIGI.Formats;

namespace OpenIGI.Game.World;

/// <summary>Loads a mission into the caller's level tree and resource namespace.</summary>
public static class MissionPreparation
{
    /// <summary>Opens the mission, runs its level script and evaluates its initial conditional containers.</summary>
    /// <param name="missions">The active title's catalogue or the mission captured from it before dispatch.</param>
    /// <param name="loop">The loop whose title modules registered the task types and script functions.</param>
    /// <param name="root">A new level root in that loop.</param>
    /// <param name="resources">The registry whose file system owns this load's mission alias and content layers.</param>
    /// <param name="formats">The title's asset formats.</param>
    /// <param name="missionId">The mission to load.</param>
    /// <param name="logger">Receives load diagnostics.</param>
    /// <param name="soundBank">An optional bank to mount the mission's sounds into.</param>
    /// <param name="gates">The gate to retain when temporarily opening areas for a preview.</param>
    /// <returns>The loaded data, ready for mode edits before <see cref="PreparedWorld.Build"/> walks it.</returns>
    public static LoadedMission Load(
        IMissionLookup<MissionDescriptor> missions,
        GameLoop loop,
        LevelTask root,
        ResourceRegistry resources,
        AssetFormatProfile formats,
        int missionId,
        IOpenIgiLogger logger,
        SoundBank? soundBank = null,
        ConditionalContainerGate? gates = null)
    {
        ArgumentNullException.ThrowIfNull(loop);
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(formats);

        LevelLoader level = new(root, loop.TaskCommands, loop.Natives, resources, logger);
        TerrainLoader terrain = new(resources, loop.Natives, logger);
        MissionLoader loader = new(missions, resources.FileSystem, resources, level, logger, terrain, soundBank, formats);
        LoadedMission loaded = loader.Load(missionId);

        // The script has exported the variables used by the gates. No placement, spawn or soldier walk has run yet.
        (gates ?? new ConditionalContainerGate(loop.Variables, logger)).Prepare(root);
        return loaded;
    }

    /// <summary>Opens co-op models on demand. The cache belongs to one mission or menu preview.</summary>
    /// <param name="into">The level whose models are being supplemented.</param>
    /// <param name="missions">The active title's catalogue.</param>
    /// <param name="resources">The registry for this load.</param>
    /// <param name="logger">Receives optional pack failures.</param>
    /// <param name="ready">A streaming client can defer opening until the asset arrives.</param>
    /// <returns>A lookup which can be discarded with the level.</returns>
    public static Func<int, LoadedMission?> CreateModelSource(
        LoadedMission into,
        IMissionLookup<MissionDescriptor> missions,
        ResourceRegistry resources,
        IOpenIgiLogger logger,
        Func<MissionDescriptor, bool>? ready = null)
    {
        ArgumentNullException.ThrowIfNull(into);
        ArgumentNullException.ThrowIfNull(missions);
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(logger);

        Dictionary<int, LoadedMission?> opened = [];
        return level =>
        {
            if (opened.TryGetValue(level, out LoadedMission? known))
            {
                return known;
            }

            if (!missions.TryGet(level, out MissionDescriptor? descriptor) || descriptor.PacksToOpen.Count == 0
                || ready?.Invoke(descriptor) == false)
            {
                return null;
            }

            return opened[level] = OpenModelPack(into, descriptor, resources, logger);
        };
    }

    private static LoadedMission? OpenModelPack(
        LoadedMission into, MissionDescriptor descriptor, ResourceRegistry resources, IOpenIgiLogger logger)
    {
        int level = descriptor.Id;
        PackReference home = descriptor.PacksToOpen[^1];
        try
        {
            return into with { LevelPack = LoadedPack.Open(home.Directory, home.Name, resources, logger), Packs = null };
        }
        catch (Exception ex) when (ex is EngineFatalException or IOException or InvalidDataException)
        {
            logger.Warning("Coop", $"Level {level}'s pack would not open for a co-op look. {ex.Message}");
            return null;
        }
    }
}
