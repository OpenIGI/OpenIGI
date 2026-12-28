using OpenIGI.Core.Diagnostics;
using OpenIGI.Editor.Automation.Tools;
using OpenIGI.Mcp;

namespace OpenIGI.Editor.Automation;

/// <summary>Puts the editor's tools behind the Model Context Protocol.</summary>
public static class AutomationServer
{
    /// <summary>The name a client lists the server under.</summary>
    public const string Name = "openigi-editor";

    /// <summary>What a model is told before it uses the tools.</summary>
    public const string Instructions =
        "You are driving the OpenIGI mission editor for I.G.I. (igi1) and I.G.I. 2 (igi2). The world is measured in metres: x east, y north, z up. "
        + "Angles are degrees; a heading of 0 faces north (+y) and 90 faces west (-x). "
        + "Start with editor_status. Open or create a mission, then read what it can be built from (task_types, task_type, models_find) before making anything. "
        + "Objects are named by the 'ref' tools return (#id or @handle). Every editing call is one undoable step, and a call that fails changes nothing. "
        + "Edits report problems the checks found with what they changed; fix them as you go. Look at your work with view_render and view_overhead, "
        + "run mission_validate before mission_save, and save often. Read the openigi://guide/ resources (conventions first) before designing a mission, a multiplayer map or a cutscene; the prompts design-sp-mission, design-mp-map, direct-cutscene and polish-pass lay out the whole workflow.";

    /// <summary>Gets the standard tools that the selected game supports.</summary>
    /// <param name="authoring">The game's authoring operations.</param>
    /// <returns>The tools.</returns>
    public static IEnumerable<AutomationTool> StandardTools(Game.Hosting.MissionAuthoring authoring)
    {
        ArgumentNullException.ThrowIfNull(authoring);
        return SessionTools.All(authoring.CanCreateBlankMission)
            .Concat(CatalogueTools.All())
            .Concat(ObjectTools.All())
            .Concat(CheckTools.All())
            .Concat(ViewTools.All())
            .Concat(CutsceneTools.All(authoring.CanCueConditionalSound))
            .Concat(RuleTools.All())
            .Concat(MultiplayerTools.All())
            .Concat(authoring.CanImportGeometry ? AssetTools.All() : [])
            .Concat(TextTools.All())
            .Concat(ObjectiveTools.All())
            .Concat(SoundTools.All());
    }

    /// <summary>Makes the server.</summary>
    /// <param name="toolbox">The tools.</param>
    /// <param name="resources">The documents, or <see langword="null"/>.</param>
    /// <param name="prompts">The prompts, or <see langword="null"/>.</param>
    /// <param name="version">The game's version.</param>
    /// <param name="logger">Where failures are logged.</param>
    /// <returns>The server.</returns>
    public static McpServer Create(AutomationToolbox toolbox, IMcpResourceSource? resources, IMcpPromptSource? prompts, string version, IOpenIgiLogger logger) =>
        new(Name, version, Instructions, toolbox, resources, prompts, logger);
}
