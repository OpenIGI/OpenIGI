using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Audio;
using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Titles;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Hosting;

/// <summary>Registers a game's natives and services, then scans missions before loading the tables that use them.</summary>
public sealed class SimulationTitle
{
    /// <summary>Creates the catalogue for this installation, including any title-provided side campaigns.</summary>
    public SimulationTitle(SimulationPackage package, IOpenIgiLogger logger, int? campaignLimit = null)
    {
        ArgumentNullException.ThrowIfNull(package);
        ArgumentNullException.ThrowIfNull(logger);
        Runtime = package.Runtime;
        IMissionCatalogue<MissionDescriptor> missions = package.Missions(logger);
        if (Runtime.Campaigns.Count > 0)
        {
            SideCampaigns = new SideCampaignMissionCatalogue(missions, Runtime.Campaigns);
            missions = SideCampaigns;
        }

        Missions = campaignLimit is { } limit ? new CampaignLimitedMissionCatalogue(missions, limit) : missions;
    }

    /// <summary>Gets the registration that owns this catalogue.</summary>
    public IGameTitleRuntime Runtime { get; }

    /// <summary>Gets the mission catalogue in campaign order.</summary>
    public IMissionCatalogue<MissionDescriptor> Missions { get; }

    /// <summary>Gets the unfiltered campaign provider, if the game supplies additional campaigns.</summary>
    public SideCampaignMissionCatalogue? SideCampaigns { get; }

    /// <summary>Installs the shared natives before the game's modules register their own.</summary>
    public TitleSession Register(
        GameLoop loop,
        ResourceRegistry resources,
        GameMissionState state,
        ServiceCatalog services,
        IOpenIgiLogger logger,
        MusicPlayer? music = null)
    {
        ArgumentNullException.ThrowIfNull(loop);
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(services);
        RegisterNatives(loop, Missions, state, music);
        services.Provide(new PlayedMods(Runtime.Mods));
        return TitleSession.Start(Runtime.Modules, loop, resources.FileSystem, resources, logger, loadTables: false, inherited: services);
    }

    /// <summary>Binds the loop's script commands to the state of its current owner, including at preview adoption.</summary>
    public static void RegisterNatives(
        GameLoop loop,
        IMissionCatalogue<MissionDescriptor> missions,
        GameMissionState state,
        MusicPlayer? music = null)
    {
        ArgumentNullException.ThrowIfNull(loop);
        ArgumentNullException.ThrowIfNull(missions);
        ArgumentNullException.ThrowIfNull(state);
        missions.Register(loop.Natives);
        state.Register(loop.Natives);
        GameMusicNatives.Register(loop.Natives, music);
    }

    /// <summary>Loads the mission list and shared data in the same order on every host.</summary>
    public void Load(TitleSession title, GameLoop loop, ResourceRegistry resources, IOpenIgiLogger logger)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(loop);
        ArgumentNullException.ThrowIfNull(resources);
        Missions.Scan(resources.FileSystem, resources, loop.Natives);
        title.LoadTables(loop, resources.FileSystem, resources, logger);
    }
}
