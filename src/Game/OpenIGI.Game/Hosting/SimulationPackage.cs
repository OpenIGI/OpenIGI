using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Titles;
using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Time;
using OpenIGI.Engine.Titles;
using OpenIGI.Game.Multiplayer;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Hosting;

/// <summary>One game's statically registered gameplay services. Mutable mission state belongs to the caller.</summary>
/// <param name="Runtime">The game's content modules and formats.</param>
/// <param name="WorldBuilder">Resolves the game's level placements and collision inputs.</param>
/// <param name="Missions">Creates an independent mission catalogue for an installation.</param>
/// <param name="CreateMission">Creates gameplay for a session, without requiring a window or presenter.</param>
/// <param name="GameplayFiles">The files compared or transferred when joining a session.</param>
public sealed record SimulationPackage(
    IGameTitleRuntime Runtime,
    ITitleWorldBuilder WorldBuilder,
    Func<IOpenIgiLogger?, IMissionCatalogue<MissionDescriptor>> Missions,
    Func<IMissionHostServices, IHostedMission> CreateMission,
    GameplayFileLayout GameplayFiles)
{
    /// <summary>Gets the identity used to resolve this game.</summary>
    public GameTitle Title => Runtime.Title;

    /// <summary>Gets the translation from a numeric flow request in the game's scripts to an engine action.</summary>
    public required Func<int, FlowEvent> DecodeFlowEvent { get; init; }

    /// <summary>Gets the player models and room choices supported by this game.</summary>
    public required MultiplayerProfile Multiplayer { get; init; }

    /// <summary>Gets the authoring rules for levels run by this game.</summary>
    public required MissionAuthoring Authoring { get; init; }

    /// <summary>Creates a loop with the game's structural task names and script event numbers.</summary>
    /// <param name="time">The session clock.</param>
    /// <param name="logger">The session log.</param>
    /// <param name="host">Optional client handling for menu and screen requests.</param>
    /// <param name="renderer">Optional client presentation schedule.</param>
    /// <returns>A new loop with its own tasks and script namespace.</returns>
    public GameLoop CreateLoop(ITimeSource time, IOpenIgiLogger logger, IFlowHost? host = null, IRenderScheduler? renderer = null)
    {
        GameLoop loop = new(time, host, renderer: renderer, logger: logger, structuralTypes: Runtime.Layout.StructuralTaskTypes);
        loop.FlowCommands.DecodeEvent = DecodeFlowEvent;
        return loop;
    }
}
