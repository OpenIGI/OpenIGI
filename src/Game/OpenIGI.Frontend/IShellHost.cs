using OpenIGI.UI.Kit;
﻿using OpenIGI.Rendering;

namespace OpenIGI.Frontend;

/// <summary>
/// What the shell asks of the application it runs inside: starting a mission, quitting, previewing a
/// mission behind the menu, and persisting settings.
/// </summary>
/// <remarks>
/// The shell is backend-free and holds no window, device or game loop, so everything that needs those
/// goes through this seam, which the desktop composition root implements. It is the same shape as the
/// existing menu host's <c>StartGame</c>/quit hooks, widened for the cinematic shell's needs.
/// </remarks>
public interface IShellHost
{
    /// <summary>Leaves the shell and starts a mission at a difficulty.</summary>
    /// <param name="missionId">The mission to start.</param>
    /// <param name="difficulty">The difficulty index to start at.</param>
    void StartMission(int missionId, int difficulty);

    /// <summary>Sets the conditions the campaign is played under, from this mission onwards.</summary>
    /// <param name="conditions">The hour missions open at and the weather they are played in.</param>
    /// <remarks>
    /// Separate from <see cref="StartMission"/> because the choice outlives the mission it was made
    /// beside: it is the campaign's, and the app holds it until the player changes it again. Told as it
    /// is chosen rather than on the way into a level so that the mission previewed behind the menu can
    /// show the hour the player has just asked for.
    /// </remarks>
    void SetMissionConditions(MissionConditions conditions);

    /// <summary>Closes the pause menu and lets the mission underneath run on.</summary>
    /// <remarks>
    /// The pause menu is the shell drawn over a level that is still loaded and simply not being ticked, so
    /// resuming is the app dropping the menu — nothing is reloaded and nothing is placed again.
    /// </remarks>
    void ResumeMission();

    /// <summary>Restarts the mission the pause menu is open over, from its beginning.</summary>
    void RestartMission();

    /// <summary>Abandons the mission the pause menu is open over and returns the shell to the front end.</summary>
    void AbandonMission();

    /// <summary>Closes the game.</summary>
    void Quit();

    /// <summary>Asks the app to run a different game.</summary>
    /// <param name="titleId">The title's id, as <c>GameTitle.Id</c> gives it.</param>
    /// <returns><see langword="false"/> when nothing will happen — it is already running, or not installed.</returns>
    /// <remarks>
    /// The shell says which game the player picked and nothing more. Whether it can be run, when the
    /// swap actually happens and what has to be torn down first are all the app's, and the swap does not
    /// take effect on this call: the app takes it up at a frame boundary, because the shell asking for
    /// it is itself being drawn out of the things a switch replaces.
    /// </remarks>
    bool SwitchTitle(string titleId);

    /// <summary>Asks the app to show a mission's level behind the menu, or none.</summary>
    /// <param name="missionId">The mission to preview, or <see langword="null"/> to show the default showcase.</param>
    /// <remarks>
    /// The app streams the level on a worker thread and moves the showcase camera to it; the shell only
    /// says which mission the player is looking at. Called as the campaign selection changes.
    /// </remarks>
    void PreviewMission(int? missionId);

    /// <summary>Persists the current settings (the CVar archive), e.g. on leaving the settings screen.</summary>
    void SaveSettings();

    /// <summary>Persists player profiles and their profile-bound progress immediately.</summary>
    void SaveProfiles();

    /// <summary>Names a control for the current title, or returns null when that control belongs to another title.</summary>
    /// <param name="action">The stored profile action.</param>
    /// <returns>The visible label, or null.</returns>
    string? InputBindingLabel(string action) => action;

    /// <summary>Restores the active title's control defaults.</summary>
    /// <param name="profile">The profile being edited.</param>
    void ResetInputBindings(OpenIGI.Game.Config.PlayerProfile profile) => profile.ResetBindingsToDefaults();

    /// <summary>Gets the keys that run a command rather than a profile's action -- the third-person view -- for the Controls page to list.</summary>
    IReadOnlyList<CommandKey> CommandKeys => [];

    /// <summary>Moves one of <see cref="CommandKeys"/> onto another key.</summary>
    /// <param name="statement">The command, as its <see cref="CommandKey.Statement"/> gives it.</param>
    /// <param name="key">The key that runs it from now on.</param>
    void BindCommandKey(string statement, OpenIGI.Input.KeyCode key)
    {
    }

    /// <summary>Gets the running mission's own save games, for a title that keeps them, or <see langword="null"/>.</summary>
    OpenIGI.Game.Player.ITitleSaveGames? MissionSaves => null;

    /// <summary>Gets the mods that change play the running title is played with, which a save slot records.</summary>
    IReadOnlyList<OpenIGI.Core.Content.ModReference> PlayedMods => [];

    /// <summary>Captures the current frame for a save-slot thumbnail.</summary>
    /// <param name="width">Receives the capture width.</param>
    /// <param name="height">Receives the capture height.</param>
    /// <returns>The captured pixels, or an empty array when no capture is available.</returns>
    OpenIGI.Core.Graphics.Bgra32[] CaptureThumbnail(out int width, out int height);

    /// <summary>Says why a setting cannot take effect on this machine, or nothing when it can.</summary>
    /// <param name="variable">The console variable the setting's row drives.</param>
    /// <returns>The reason, for the row's tooltip; empty when the setting works here.</returns>
    /// <remarks>
    /// For the settings that depend on hardware or an optional download -- NVIDIA's features -- and for the
    /// ones another setting takes over, such as the render scale while DLSS chooses the render size. The
    /// row stays visible and is greyed out, so the player learns the option exists and what it needs.
    /// </remarks>
    string SettingUnavailable(string variable) => string.Empty;

    /// <summary>Lists the resolutions the display the game is on offers, largest first.</summary>
    /// <returns>The sizes; empty where the host cannot say, and the settings page then offers only the desktop's.</returns>
    IReadOnlyList<(int Width, int Height)> DisplayResolutions() => [];

    /// <summary>Gets co-op through rooms, where this build can play it; <see langword="null"/> where it can't.</summary>
    ICoopRooms? Coop => null;

    /// <summary>Gets parties (friends who follow their leader from game to game), where this build can play them; <see langword="null"/> where it can't.</summary>
    IPartyPanel? Party => null;

    /// <summary>Gets the player's online account, where this build can reach the OpenIGI servers; <see langword="null"/> where it can't.</summary>
    IAccountPanel? Account => null;

    /// <summary>Gets the official servers' leaderboards, where this build can reach the OpenIGI servers; <see langword="null"/> where it can't.</summary>
    OpenIGI.UI.Kit.Leaderboards.ILeaderboardSource? Leaderboard => null;

    /// <summary>Gets community maps, where this build can fetch and play them; <see langword="null"/> where it can't.</summary>
    IShellMaps? Maps => null;

    /// <summary>Gets the player's own replays, where this build keeps them; <see langword="null"/> where it doesn't.</summary>
    IShellReplays? Replays => null;

    /// <summary>Gets where a roguelite run is kept, where this build keeps the player's files; <see langword="null"/> where it doesn't.</summary>
    OpenIGI.Game.Modifiers.RoguelikeRunStore? RoguelikeRuns => null;

    /// <summary>Gets where a hardcore run is kept, where the build keeps the player's files.</summary>
    OpenIGI.Game.Hardcore.HardcoreRunStore? HardcoreRuns => null;

    /// <summary>Gets the preset a hardcore run started now is played under, by its ruleset id: the rules the player's settings make.</summary>
    string HardcorePreset => OpenIGI.Game.Replays.Ruleset.Modern.Id;

    /// <summary>Gets the running game's weapons and ammunition, for a carried kit's panel; null where the game has none loaded.</summary>
    IKitCatalogue? Kit => null;

    /// <summary>Why a hardcore run went off the boards since it was last read -- a mission's start the servers never recorded --
    /// or null while nothing has; the run's own file says why for anything before.</summary>
    /// <param name="runId">The run, by id.</param>
    /// <returns>Why, or null.</returns>
    string? HardcoreOffBoards(string runId) => null;

    /// <summary>Starts a hardcore run's next mission: kept as entered, every modifier off, and the run's kit in force.</summary>
    /// <param name="run">The run.</param>
    void StartHardcore(OpenIGI.Game.Hardcore.HardcoreRun run)
    {
    }

    /// <summary>A mission's picture, taken beforehand: what a page shows of a map whose level is not behind the menu.</summary>
    /// <param name="missionId">The mission.</param>
    /// <returns>The picture, or <see langword="null"/> where the host has none of it.</returns>
    UiPicture? MissionPicture(int missionId) => null;

    /// <summary>
    /// The best the active profile has done in a mission of the running game, as its score card: what retail's Select Mission
    /// screen shows beside the list (<c>MenuStatsScreen</c>).
    /// </summary>
    /// <param name="missionId">The mission.</param>
    /// <returns>The card, or <see langword="null"/> where the mission has never been played or is not ranked.</returns>
    OpenIGI.Game.Scoring.MissionScoreCard? BestScore(int missionId) => null;

    /// <summary>Gets whether the game is being played on a touch screen: whether its own settings are worth showing.</summary>
    bool TouchScreen => false;

    /// <summary>Leaves the pause menu for the touch layout editor, over the mission the menu is up over.</summary>
    /// <remarks>Where the player moves, resizes, fades, hides and brings back the touch controls and the display's readouts.</remarks>
    void EditTouchLayout()
    {
    }

    /// <summary>Gets whether this build has the editor, so the menu offers it.</summary>
    bool CanOpenEditor => false;

    /// <summary>Opens the editor, putting the menu away.</summary>
    void OpenEditor()
    {
    }
}

/// <summary>A key that runs a command, as the Controls page shows it.</summary>
/// <param name="Label">The row's name.</param>
/// <param name="Statement">The command the key runs.</param>
/// <param name="Key">The key, or <see cref="OpenIGI.Input.KeyCode.None"/> when no key runs it.</param>
public readonly record struct CommandKey(string Label, string Statement, OpenIGI.Input.KeyCode Key);
