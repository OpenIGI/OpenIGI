using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Titles;
using OpenIGI.Game.Ai;
using OpenIGI.Game.World;
using OpenIGI.Scripting.Runtime;

namespace OpenIGI.Game.Player;

/// <summary>Creates a title's player and declares its additional controls.</summary>
/// <remarks>
/// Each mission provides its own implementation. A replacement registered in the level services
/// gets the first chance to create the player and can defer to the game by returning null.
/// </remarks>
public interface ITitleGameplay
{
    /// <summary>Gets additional, rebindable controls in this title's own action vocabulary.</summary>
    IReadOnlyList<TitleInputBinding> InputBindings => [];

    /// <summary>Makes the player a loaded level places.</summary>
    /// <param name="request">The level, what it was built into, and the session it runs in.</param>
    /// <returns>The player, or <see langword="null"/> when the level places none.</returns>
    ITitlePlayer? CreatePlayer(in TitlePlayerRequest request);
}

/// <summary>What a title needs to make its player.</summary>
/// <param name="World">The request the level's scene was built from: the mission, the level tree and its resources.</param>
/// <param name="Built">What the scene walk produced: the placements and the ground.</param>
/// <param name="Services">The tables the title's content modules loaded.</param>
/// <param name="Difficulty">The active profile's difficulty.</param>
/// <param name="Audio">The host's mixer, or <see langword="null"/> where nothing is heard.</param>
/// <param name="Natives">
/// The namespace the level's scripts resolved against, holding its tasks' exported variables, or <see langword="null"/> when
/// the level runs no scripts of its own.
/// </param>
public readonly record struct TitlePlayerRequest(
    WorldBuildRequest World,
    WorldBuildResult Built,
    IServiceCatalog Services,
    AiDifficulty Difficulty,
    ITitleAudio? Audio = null,
    NativeRegistry? Natives = null);

/// <summary>One tick of the player's input, in the host's vocabulary.</summary>
/// <param name="MouseX">The relative mouse movement since the last tick, in device counts, right positive.</param>
/// <param name="MouseY">The relative mouse movement since the last tick, in device counts, down positive.</param>
/// <param name="Held">The actions held this tick.</param>
/// <param name="Pressed">The actions pressed since the last tick.</param>
/// <param name="MouseSensitivity">The profile's mouse sensitivity.</param>
/// <param name="InvertMouse">Whether the profile inverts the vertical look.</param>
/// <param name="BreakCutscene">Whether the cutscene break key is down: Escape, the key retail's level scripts read.</param>
/// <param name="UnfilteredMouse">Whether this command uses linear mouse counts. Replays carry the original choice.</param>
/// <param name="TitleHeld">Additional held actions in the title's vocabulary.</param>
/// <param name="TitlePressed">Additional actions pressed since the last tick.</param>
/// <param name="Raw">The fixed keys and buttons held, and the wheel's turns since the last tick, which a title's own screens read past the bindings.</param>
/// <param name="ViewBlend">
/// How far between the last two ticks the last picture before this tick was drawn, 0 to 1, with smooth motion; <see langword="null"/>
/// when the picture was the tick itself. What the player's rounds meet a moving body at, so they land where the body was seen.
/// </param>
/// <param name="WheelPick">The weapon the weapon wheel picked since the last tick, by the title's own number for it; <see langword="null"/> for none.</param>
/// <param name="Computer">The computer as it stood for this tick: whether it holds the player, and the mouse and keys it took.</param>
/// <param name="Aim">
/// The ray the crosshair sat on when the camera was over the shoulder, from the player's eye (<see cref="ITitlePlayer.EyePosition"/>
/// as the tick began); <see langword="null"/> with the camera at the eye, which leaves the shots on the eye's own forward.
/// </param>
public readonly record struct TitlePlayerInput(
    float MouseX,
    float MouseY,
    PlayerAction Held,
    PlayerAction Pressed,
    float MouseSensitivity,
    bool InvertMouse,
    bool BreakCutscene = false,
    bool UnfilteredMouse = false,
    ulong TitleHeld = 0,
    ulong TitlePressed = 0,
    TitleRawKeys Raw = TitleRawKeys.None,
    float? ViewBlend = null,
    TitleAim? Aim = null,
    int? WheelPick = null,
    TitleComputerInput Computer = default);

/// <summary>
/// The computer's part of a tick's input: everything the player's computer reads while it is up, gathered by the host once a
/// tick, so a replay or a server playing the tick again gives it the same -- the window is not theirs to read.
/// </summary>
/// <param name="Open">Whether the computer holds the player this tick.</param>
/// <param name="Pointer">The mouse as it moved and was pressed since the last tick, and the map and page keys pressed, while it is up.</param>
/// <param name="Held">The actions held this tick, which the open computer keeps from the player and reads itself.</param>
/// <param name="DisplayWidth">The width its screens are laid out across, in its own pixels, which a click lands by.</param>
/// <param name="DisplayHeight">The height they are laid out across.</param>
public readonly record struct TitleComputerInput(
    bool Open,
    Computer.ComputerPointerInput Pointer,
    PlayerAction Held,
    int DisplayWidth,
    int DisplayHeight);

/// <summary>
/// Where the crosshair points when the camera is not at the eye: a ray the shots converge on, as the camera over the shoulder
/// drew it. Part of the tick's input, as a key is, because where the camera stood is the picture's, not the level's: a replay
/// or a server playing the tick again has no camera to ask.
/// </summary>
/// <param name="EyeOffset">Where the ray starts, from the player's eye, in world units.</param>
/// <param name="Direction">Which way it points, a unit vector.</param>
public readonly record struct TitleAim(Vector3d EyeOffset, Vector3f Direction);

/// <summary>
/// Keys and buttons a title's own screens read directly, as the originals read the keyboard and the mouse past their bindings: held at
/// the tick, the wheel's flags set when it turned since the last.
/// </summary>
[Flags]
public enum TitleRawKeys
{
    /// <summary>None.</summary>
    None = 0,

    /// <summary>The left mouse button.</summary>
    MouseLeft = 0x1,

    /// <summary>The right mouse button.</summary>
    MouseRight = 0x2,

    /// <summary>The wheel turned away from the user.</summary>
    WheelUp = 0x4,

    /// <summary>The wheel turned toward the user.</summary>
    WheelDown = 0x8,

    /// <summary>The up arrow.</summary>
    Up = 0x10,

    /// <summary>The down arrow.</summary>
    Down = 0x20,

    /// <summary>The left arrow.</summary>
    Left = 0x40,

    /// <summary>The right arrow.</summary>
    Right = 0x80,

    /// <summary>Enter.</summary>
    Enter = 0x100,

    /// <summary>Home.</summary>
    Home = 0x200,

    /// <summary>Either Ctrl.</summary>
    Control = 0x400,

    /// <summary>The 0 key on the number row.</summary>
    Digit0 = 0x800,

    /// <summary>The 1 key on the number row.</summary>
    Digit1 = 0x1000,

    /// <summary>The 2 key on the number row.</summary>
    Digit2 = 0x2000,

    /// <summary>The 3 key on the number row.</summary>
    Digit3 = 0x4000,

    /// <summary>The 4 key on the number row.</summary>
    Digit4 = 0x8000,

    /// <summary>The 5 key on the number row.</summary>
    Digit5 = 0x10000,

    /// <summary>The 6 key on the number row.</summary>
    Digit6 = 0x20000,

    /// <summary>The 7 key on the number row.</summary>
    Digit7 = 0x40000,

    /// <summary>The 8 key on the number row.</summary>
    Digit8 = 0x80000,

    /// <summary>The 9 key on the number row.</summary>
    Digit9 = 0x100000,
}

/// <summary>A title's own player, as the host steps it and looks through it.</summary>
public interface ITitlePlayer
{
    /// <summary>Gets where the player's feet are, in world units.</summary>
    Vector3d Position { get; }

    /// <summary>Gets where the player's eyes are, in world units.</summary>
    Vector3d EyePosition { get; }

    /// <summary>Gets which way the eyes look: rows are the view's right, up and forward axes, the camera's convention.</summary>
    Matrix3f ViewOrientation { get; }

    /// <summary>Gets how wide the eyes see, as the tangent of half the view's horizontal angle: one, ninety degrees, unless a zoom narrows it.</summary>
    float FieldOfViewScale => 1f;

    /// <summary>
    /// Gets where the player faces, as the remaster's compass reads it: forward is the sine and cosine of it across and along the
    /// world; <see langword="null"/> where the title does not say.
    /// </summary>
    float? Heading => null;

    /// <summary>Gets a value indicating whether the title's level played a cutscene on the last tick, which Escape breaks rather than pausing.</summary>
    bool IsCutscenePlaying => false;

    /// <summary>
    /// Gets a value indicating whether the view jumped on the last tick -- a cutscene cut to another of its cameras -- so the
    /// picture draws it where it now is rather than sweeping there from where it was.
    /// </summary>
    bool IsViewCut => false;

    /// <summary>Gets a value indicating whether the title's level lets the in-game menu open.</summary>
    bool IsMenuEnabled => true;

    /// <summary>
    /// Gets a value indicating whether the computer the level keeps is up: the title's own, which the level opens and closes;
    /// never where the computer is the host's.
    /// </summary>
    bool IsComputerOpen => false;

    /// <summary>Gets a value indicating whether the title hides the weather, as a screen of its own over the view does.</summary>
    bool IsWeatherHidden => false;

    /// <summary>
    /// Gets a value indicating whether the weapon in hand's second trigger steps it through its fire modes -- single, burst,
    /// automatic -- rather than aiming or firing something else; a touch screen's sight button shows as much.
    /// </summary>
    bool AlternateFireSwitchesMode => false;

    /// <summary>Gets where the title's own objects move what they placed, or <see langword="null"/> when nothing it placed moves.</summary>
    IPlacementMotion? Motions => null;

    /// <summary>Gets which of the title's own placements are destroyed, or <see langword="null"/> when nothing it placed can be.</summary>
    IPlacementDestruction? Destruction => null;

    /// <summary>Gets which of the title's own placements are in the world, or <see langword="null"/> when all of them always are.</summary>
    IPlacementPresence? Presence => null;

    /// <summary>
    /// Gets the title's own view culling -- what the eye's place in the level leaves out of the frame -- or <see langword="null"/>
    /// when the renderer's frustum and occlusion are all there is.
    /// </summary>
    IPlacementVisibility? Visibility => null;

    /// <summary>Gets which of their models the title's own placements wear, or <see langword="null"/> when none changes model.</summary>
    IPlacementVariant? Variants => null;

    /// <summary>
    /// Gets the level's walls and ground as the title itself keeps them, or <see langword="null"/> when the host's mission collision
    /// already holds all of it.
    /// </summary>
    ICollisionWorld? Collision => null;

    /// <summary>Gets the title's own save games for the running mission, or <see langword="null"/> when it keeps none.</summary>
    ITitleSaveGames? SaveGames => null;

    /// <summary>
    /// Gets how the title's own level has ended the mission, for a title whose level decides it rather than the host's objectives.
    /// </summary>
    TitleMissionOutcome Outcome => TitleMissionOutcome.Running;

    /// <summary>Tells the title its mission is complete and which mission follows, before that one is loaded.</summary>
    /// <param name="nextMissionId">The mission that follows.</param>
    void MissionCompleted(int nextMissionId)
    {
    }

    /// <summary>
    /// Gets how the player is playing a mission and what its ranks ask, which its rank is reckoned from at its end
    /// (<see cref="Scoring.MissionScoring"/>).
    /// </summary>
    /// <param name="missionId">The mission being played.</param>
    /// <returns>The sheet, or <see langword="null"/> for a title or a mission that is not ranked.</returns>
    Scoring.MissionScoreSheet? ScoreSheet(int missionId) => null;

    /// <summary>Runs one game tick.</summary>
    /// <param name="input">The tick's input.</param>
    void Tick(in TitlePlayerInput input);
}

/// <summary>How a title's level has ended its mission.</summary>
public enum TitleMissionOutcome
{
    /// <summary>The mission goes on.</summary>
    Running,

    /// <summary>The level has completed it.</summary>
    Completed,

    /// <summary>The level has failed it.</summary>
    Failed,
}
