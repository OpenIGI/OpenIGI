using OpenIGI.Core.Numerics;
using OpenIGI.Editor.Core.Commands;
using OpenIGI.Editor.Core.Projects;
using OpenIGI.Game.Hosting;
using OpenIGI.Scripting.Vocabulary;

namespace OpenIGI.Editor.Core.Missions;

/// <summary>Checks an offline script with the same syntax and metadata as a playable level.</summary>
/// <param name="Authoring">The game's level conventions.</param>
/// <param name="Vocabulary">The active modules' vocabulary, when available.</param>
/// <param name="Target">The intended runtime for the mission.</param>
public sealed record ScriptMissionFacts(
    MissionAuthoring Authoring,
    ScriptVocabulary? Vocabulary = null,
    MissionTarget Target = MissionTarget.Retail) : IMissionFacts
{
    /// <inheritdoc/>
    public bool? HasModel(string model) => null;

    /// <inheritdoc/>
    public double? GroundUnder(Vector3d pointMetres) => null;

    /// <inheritdoc/>
    public IEditorCommand? MakeOpenIgiOnly() => null;
}
