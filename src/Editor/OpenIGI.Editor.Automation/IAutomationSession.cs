using OpenIGI.Core.Numerics;
using OpenIGI.Editor.Core.Commands;
using OpenIGI.Editor.Core.Missions;

namespace OpenIGI.Editor.Automation;

/// <summary>One mission of the running title, as automation lists it.</summary>
/// <param name="Id">Its id, as <c>DefineMission</c> numbers it.</param>
/// <param name="Name">Its name as the menus show it.</param>
/// <param name="Directory">Its folder, such as <c>missions/location0/level1</c>.</param>
/// <param name="GameMode">I.G.I. 2's four-letter mode (<c>SNGL</c>, <c>MULT</c>), or empty.</param>
/// <param name="LevelPack">
/// The level's own pack, as the game opens it: its path without the <c>.mtp</c> (<c>missions/location0/level104/level1</c>
/// for a mission copied from the first); null when unknown.
/// </param>
public sealed record AutomationMission(int Id, string Name, string Directory, string GameMode, string? LevelPack = null);

/// <summary>A new mission to make from an existing one.</summary>
/// <param name="FromMissionId">The mission whose level (ground, sky, light) it starts from.</param>
/// <param name="Name">Its name, 31 characters at most.</param>
/// <param name="Blank">Whether to keep only the ground and the player, rather than everything.</param>
/// <param name="Ground">For a blank mission: <c>keep</c> the level's ground, <c>flat</c>, or <c>seeded</c> rolling ground.</param>
/// <param name="Seed">The seed seeded ground grows from.</param>
/// <param name="OpenIgiOnly">Whether it may use what OpenIGI adds, rather than staying loadable by the original game.</param>
/// <param name="JoinCampaign">Whether the campaign goes on to it after its last mission.</param>
public sealed record MissionCreation(int FromMissionId, string Name, bool Blank, string Ground, int Seed, bool OpenIgiOnly, bool JoinCampaign);

/// <summary>
/// The editor as automation drives it: the title, its missions, the open mission's document and history, and the
/// selection the person at the editor sees. Every member is called on the editor's own thread.
/// </summary>
public interface IAutomationSession
{
    /// <summary>Gets the running title's id: <c>igi1</c> or <c>igi2</c>.</summary>
    string TitleId { get; }

    /// <summary>Gets the title's missions, in campaign order.</summary>
    IReadOnlyList<AutomationMission> Missions { get; }

    /// <summary>Gets the open mission, or <see langword="null"/> while none is.</summary>
    AutomationMission? OpenMission { get; }

    /// <summary>Gets whether a mission is loading (the document is not ready yet).</summary>
    bool IsLoading { get; }

    /// <summary>Gets why the open mission's objects could not be read, if they could not.</summary>
    string? LoadError { get; }

    /// <summary>Gets the open mission's object script, or <see langword="null"/>.</summary>
    MissionDocument? Document { get; }

    /// <summary>Gets the open mission's edit history; every automation change goes through it.</summary>
    EditHistory History { get; }

    /// <summary>Gets what the running level can say for the checks, or <see langword="null"/> without a level.</summary>
    IMissionFacts? Facts { get; }

    /// <summary>Gets the project edits are saved into, as a folder on disk, or <see langword="null"/>.</summary>
    string? ProjectDirectory { get; }

    /// <summary>Gets the open mission's logic: its rules (the action layer) and the graph layout they are kept in; null without one.</summary>
    Core.Graphs.GraphLayout? Logic => null;

    /// <summary>Gets the open mission as a graph of its tasks and expressions; null without one.</summary>
    Core.Graphs.MissionGraph? Graph => null;

    /// <summary>Gets what the game's script language offers: the natives, their arguments and what each does; null when unknown.</summary>
    Scripting.Vocabulary.ScriptVocabulary? Vocabulary => null;

    /// <summary>Gets a mission text (an objective's or message's words) by its key; null when unknown.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The text.</returns>
    string? MissionText(string key) => null;

    /// <summary>
    /// Reads a file of the game as the game would: the project's own copy, else the installation's or a mod's, else one shipped
    /// beside the program; null when there is none.
    /// </summary>
    /// <param name="gamePath">The path, relative to the installation (<c>multiplayer/igi1/1.json</c>).</param>
    /// <returns>Its bytes.</returns>
    byte[]? ReadGameFile(string gamePath) => null;

    /// <summary>Lists the folders inside one of the game's folders, as the game sees them (the project's and mods' with the installation's).</summary>
    /// <param name="gamePath">The folder, relative to the installation (<c>language</c>).</param>
    /// <returns>Each folder's name; empty when there are none or this host cannot say.</returns>
    IReadOnlyList<string> GameFolders(string gamePath) => [];

    /// <summary>Writes the project's own copy of a game file, or with null takes the project's copy away.</summary>
    /// <param name="gamePath">The path, relative to the installation.</param>
    /// <param name="bytes">Its bytes, or null.</param>
    /// <returns>Whether this host keeps a project to write to.</returns>
    bool WriteProjectFile(string gamePath, byte[]? bytes) => false;

    /// <summary>Gets or sets what is selected in the editor.</summary>
    IReadOnlyList<MissionTask> Selection { get; set; }

    /// <summary>Asks for a mission to be opened; <see cref="IsLoading"/> is true until it is.</summary>
    /// <param name="missionId">Its id.</param>
    /// <returns>Whether the title has such a mission.</returns>
    bool RequestOpen(int missionId);

    /// <summary>Saves the open mission into the project: objects, graphs, scripts and changed ground.</summary>
    /// <returns>Whether there was a mission to save.</returns>
    bool Save();

    /// <summary>
    /// Saves the open mission if it has changes and loads its level again, so the running world shows every change (a new
    /// object is in the document at once, but in the world only once the level is loaded again).
    /// </summary>
    /// <returns>Whether the mission saved and the reload was asked for.</returns>
    bool ReloadLevel();

    /// <summary>Makes a new mission from another, under a new id, and opens it.</summary>
    /// <param name="request">What to make.</param>
    /// <returns>The new mission's id, or an explanation of why it could not be made.</returns>
    (int? Id, string? Problem) CreateMission(MissionCreation request);

    /// <summary>Frames an object in the editor's view, so the person watching sees what automation is working on.</summary>
    /// <param name="task">The object.</param>
    void Reveal(MissionTask task);

    /// <summary>Shows a short note to the person at the editor.</summary>
    /// <param name="message">The note.</param>
    void Notify(string message);
}

/// <summary>
/// What only the running game can answer: the ground under a point, the models it has, pictures of the world. A host
/// without a level answers <see langword="null"/> and the tools that need it say so.
/// </summary>
public interface IAutomationWorld
{
    /// <summary>Gets the height of the ground under a point, in metres, or <see langword="null"/>.</summary>
    /// <param name="xMetres">East, in metres.</param>
    /// <param name="yMetres">North, in metres.</param>
    /// <returns>The height.</returns>
    double? GroundHeight(double xMetres, double yMetres);

    /// <summary>Gets the first surface below a point (ground, a roof, a floor), in metres, or <see langword="null"/>.</summary>
    /// <param name="pointMetres">The point.</param>
    /// <param name="reachMetres">How far down to look.</param>
    /// <returns>The height of the surface.</returns>
    double? SurfaceBelow(Vector3d pointMetres, double reachMetres);

    /// <summary>
    /// Gets whether anything solid the level has (a wall, a building, a crate) stands between two points; null when this host
    /// cannot say. Models added since the level was last loaded are not in it until it is reloaded.
    /// </summary>
    /// <param name="fromMetres">One point.</param>
    /// <param name="toMetres">The other.</param>
    /// <returns>Whether the line between them is blocked.</returns>
    bool? Blocked(Vector3d fromMetres, Vector3d toMetres) => null;

    /// <summary>Gets the names of the models the level can place, or empty when that cannot be told.</summary>
    IReadOnlyList<string> ModelNames { get; }

    /// <summary>Gets a model's size, in metres from its origin, or <see langword="null"/>.</summary>
    /// <param name="model">The model's name.</param>
    /// <returns>Its smallest and largest corner.</returns>
    (Vector3d Min, Vector3d Max)? ModelBounds(string model);

    /// <summary>Draws a picture of the world from a point of view, as a PNG, or <see langword="null"/> when this host cannot.</summary>
    /// <param name="eyeMetres">Where the eye is.</param>
    /// <param name="lookAtMetres">What it looks at.</param>
    /// <param name="width">The picture's width in pixels.</param>
    /// <param name="height">Its height.</param>
    /// <param name="lensTangent">
    /// The lens as a cutscene camera's FOV is written: the tangent of half the horizontal field of view on a 4:3 picture (1 is 90
    /// degrees, the game's own).
    /// </param>
    /// <returns>The picture.</returns>
    Task<byte[]?> RenderViewAsync(Vector3d eyeMetres, Vector3d lookAtMetres, int width, int height, double lensTangent);

    /// <summary>Draws the level from above, as a PNG, or <see langword="null"/> when this host cannot.</summary>
    /// <param name="maxPixels">The longest side, in pixels.</param>
    /// <returns>The picture and the world rectangle it covers, in metres (west, south, east, north).</returns>
    Task<(byte[] Png, double West, double South, double East, double North)?> RenderOverheadAsync(int maxPixels);
}
