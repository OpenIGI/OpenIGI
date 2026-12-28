using OpenIGI.Core.Configuration;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Game.Level;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Hosting;

/// <summary>Gameplay supplied by one title for the shared mission lifecycle.</summary>
public interface IHostedMission : IMissionGameplay, ITitleGameplay
{
    /// <summary>Gets the state populated by the mission's ordered setup steps.</summary>
    MissionState World { get; }

    /// <summary>Advances the title's systems in their authored order.</summary>
    void Advance();

    /// <summary>Drops the title's level references, including partially prepared state after a failed launch.</summary>
    void ReleaseRuntimes();

    /// <summary>Gets the save games of the mission that is up, or <see langword="null"/> when it keeps none.</summary>
    ITitleSaveGames? SaveGames => null;

    /// <summary>What the player carries now, and the health it has left, for a hardcore run to carry into its next mission;
    /// <see langword="null"/> for a game that keeps no such run, or with no player.</summary>
    /// <returns>The kit.</returns>
    Hardcore.CarriedKit? CaptureKit() => null;

    /// <summary>The game's weapons and ammunition, mission or none: the loaded mission's tables, else read from the game's
    /// files -- for the menu to show a carried kit before a mission is loaded; <see langword="null"/> where they cannot be.</summary>
    /// <returns>The tables.</returns>
    (Weapons.WeaponTypeRegistry Weapons, Weapons.AmmoTypeRegistry Ammunition)? Arsenal() => null;

    /// <summary>Gets what an editor previews the mission's cutscenes with on the level itself, or <see langword="null"/> where it has none.</summary>
    IMissionCutscenePreview? CutscenePreview => null;

    /// <summary>Sets the game's own steps in bringing a mission up among the host's, by the names in <see cref="MissionSystemNames"/>.</summary>
    /// <param name="systems">The host's systems, a fresh list for the mission being brought up.</param>
    void AddMissionSystems(LevelSystems<MissionLevelBuild> systems);
}

/// <summary>Additional services of a game that builds the player from a mission-owned camera and weapon rig.</summary>
public interface IRiggedMission : IHostedMission
{
    /// <summary>Breaks the current scene and evaluates the level's scripted outro for a capture.</summary>
    void BreakIntoOutro();

    /// <summary>Gets the mission heard: every voice its things hold.</summary>
    IMissionAudio Audio { get; }

    /// <summary>Registers the mission's diagnostics that use the current camera.</summary>
    /// <param name="console">The console to register with.</param>
    /// <param name="eye">The camera the commands aim with.</param>
    /// <param name="logger">Where the commands report.</param>
    void RegisterCommands(ConsoleSystem console, Func<Camera3D> eye, IOpenIgiLogger logger);

    /// <summary>
    /// Starts reading, on a worker, what every mission of the game stands its player with -- the animation sets under its
    /// installation's common data -- so the first mission does not wait on it.
    /// </summary>
    void Prefetch();

    /// <summary>Equips the level and places its player before the player provider is selected.</summary>
    /// <param name="build">The prepared world and the title's setup results.</param>
    /// <param name="launch">The requested spawn and multiplayer settings.</param>
    /// <returns>What the view can attach to the player.</returns>
    MissionRig PrepareRig(MissionLevelBuild build, MissionLaunch launch);
}

/// <summary>The mission heard: the voices its things hold, kept across the frame.</summary>
public interface IMissionAudio
{
    /// <summary>Makes the player's weapon voice afresh on the device just opened.</summary>
    void OnDeviceOpened();

    /// <summary>Stops the player's held voices and the weapons' loops, as the bank is emptied for a mission.</summary>
    void ResetForMission();

    /// <summary>Forgets the security cameras' voices.</summary>
    void ForgetCameras();

    /// <summary>Forgets the sirens' voices and the failures already reported.</summary>
    void ForgetSirens();
}
