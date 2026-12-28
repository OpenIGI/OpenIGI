using OpenIGI.Core.Titles;
using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Titles;
using OpenIGI.Formats;
using OpenIGI.Game.World;
using OpenIGI.Scripting.Expressions;
using OpenIGI.Scripting.Qvm;
using OpenIGI.Scripting.Vocabulary;

namespace OpenIGI.Game.Igi2;

/// <summary>The IGI 2 installation layout, formats, task handlers and gameplay services.</summary>
/// <remarks>The package selects the world builder and supported modes for both client and standalone sessions.</remarks>
public sealed class Igi2Runtime : IGameTitleRuntime
{
    private static readonly IReadOnlyList<string> MatchMapModes =
        [MatchModes.Objective, MatchModes.TeamDeathmatch, MatchModes.FreeForAll];

    /// <summary>Creates this title's gameplay registration without attaching client services.</summary>
    /// <returns>The gameplay entry points used by applications and the mod SDK.</returns>
    public Hosting.SimulationPackage CreatePackage() => new(
        this,
        new World.Igi2WorldBuilder(),
        static log => new World.Igi2MissionCatalogue(log),
        static services => new World.Igi2Mission(services),
        Multiplayer.Igi2GameplayFiles.Layout)
    {
        // IGI 2 v1.0, Flow's pending-event switch. Both exits tear down the game and return to
        // the menu. The retail network menu distinguishes which submenu reopens after leaving.
        DecodeFlowEvent = static raw => raw switch
        {
            7 => FlowEvent.EndGame,
            8 => FlowEvent.Outro,
            9 => FlowEvent.AttractScreens,
            11 => FlowEvent.Quit,
            _ => (FlowEvent)raw,
        },
        // The sequel's versus modes are not available in the room browser yet.
        Multiplayer = new(Game.Multiplayer.PlayerSkins.Igi2, [MatchModes.Coop])
        {
            MapModes = static mission => mission.GameMode == World.Igi2MissionCatalogue.MultiplayerMode ? MatchMapModes : null,
        },
        Authoring = new(LevelExpressionDialect.Igi2, new(QvmProgram.Igi2Version, UsesSquads: true))
        {
            UsesLocationSounds = true,
            MultiplayerSpawn = new(Multiplayer.Igi2SpawnAreaTask.TypeName, Multiplayer.Igi2SpawnPointTask.TypeName, Game.Multiplayer.TeamRoster.Good),
        },
    };

    /// <inheritdoc/>
    public GameTitle Title => GameTitle.Igi2;

    /// <inheritdoc/>
    public ITitleDataLayout Layout { get; } = new Igi2DataLayout();

    /// <inheritdoc/>
    public AssetFormatProfile Formats => AssetFormatProfile.Igi2;

    /// <inheritdoc/>
    public IReadOnlyList<IContentModule> Modules => Igi2ContentModules.All;

    /// <inheritdoc/>
    public ScriptVocabulary CreateScriptVocabulary() => new ScriptVocabulary()
        .Add(Ai.Igi2AiScriptApi.Signatures)
        .Add(Flow.Igi2MissionScriptVocabulary.Signatures)
        .Add(Ai.Igi2AiScriptApi.Families)
        .Add(MissionScriptVocabulary.Families)
        .Add(TitleScriptVocabulary.RecordTaskFields(Modules))
        .Add(Flow.Igi2TaskFields.Fields)
        .Add(Flow.Igi2MissionScriptVocabulary.Families)
        .Add(Flow.Igi2AreaCriteria.Family)
        .AddHelp(OpenIGI.Game.GeneratedTaskDocs.All)
        .AddHelp(GeneratedTaskDocs.All)
        .AddStates(MissionWording.States)
        .AddGlobals(Flow.Igi2MissionScriptVocabulary.Globals);
}
