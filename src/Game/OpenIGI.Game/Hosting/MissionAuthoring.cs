using OpenIGI.Game.Ai;
using OpenIGI.Scripting.Expressions;

namespace OpenIGI.Game.Hosting;

/// <summary>The syntax, level conventions and authoring operations supported by a game.</summary>
/// <param name="Dialect">How the game compiles expressions stored in level parameters.</param>
/// <param name="GuardScripts">How the game creates and edits guard scripts.</param>
public sealed record MissionAuthoring(LevelExpressionDialect Dialect, GuardScriptFormat GuardScripts)
{
    /// <summary>Gets whether a level can be reduced to a playable blank mission.</summary>
    public bool CanCreateBlankMission { get; init; }

    /// <summary>Gets whether the editor can build new guards, patrol routes and navigation graphs.</summary>
    public bool CanBuildGuardPatrols { get; init; }

    /// <summary>Gets whether the game creates reinforcements from a GuardGenerator's first child.</summary>
    public bool UsesGuardGenerators { get; init; }

    /// <summary>Gets whether a guard needs its own mission script to receive orders.</summary>
    public bool RequiresGuardScripts { get; init; }

    /// <summary>Gets whether the editor can add models and build maps in the game's level packs.</summary>
    public bool CanImportGeometry { get; init; }

    /// <summary>Gets whether the editor can cue a conditional sound on a cutscene clock.</summary>
    public bool CanCueConditionalSound { get; init; }

    /// <summary>Gets whether sound definitions in a location directory precede the mission's definitions.</summary>
    public bool UsesLocationSounds { get; init; }

    /// <summary>Gets whether a playtest can be driven by the mission solver.</summary>
    public bool CanSolveMission { get; init; }

    /// <summary>Gets the team's spawn tasks used when a level has no explicit human player.</summary>
    public MissionSpawnTasks? MultiplayerSpawn { get; init; }
}

/// <summary>The task pair from which the game can create its player at level start.</summary>
/// <param name="Area">Task holding the team's spawn points.</param>
/// <param name="Point">Child task marking a spawn point.</param>
/// <param name="Team">The team chosen for local play.</param>
public sealed record MissionSpawnTasks(string Area, string Point, int Team);
