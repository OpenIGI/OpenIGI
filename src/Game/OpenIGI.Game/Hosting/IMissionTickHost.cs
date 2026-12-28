using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.Config;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Hosting;

/// <summary>The command supplied for this fixed step, including script keys while a cutscene holds the player.</summary>
public interface IMissionInput
{
    /// <summary>Gets the live or recorded command. A mission never needs to query the window.</summary>
    Player.TitlePlayerInput TickInput { get; }
}

/// <summary>Supplies a command when the level walk reaches its active player.</summary>
public interface IPlayerCommandSource
{
    /// <summary>Gets whether the player has control.</summary>
    bool PlayerMode { get; }

    /// <summary>Reads one command after the session's pending changes have been applied.</summary>
    /// <param name="player">The player consuming this command.</param>
    /// <returns>The command for this step.</returns>
    Player.TitlePlayerInput ReadCommand(Player.ITitlePlayer player);

    /// <summary>Allows a client to record the new pose and discard consumed input.</summary>
    void PlayerAdvanced()
    {
    }
}

/// <summary>Services used while the mission advances, including optional feedback to the player.</summary>
public interface IMissionTickHost : IMissionInput
{
    /// <summary>Gets a value indicating whether the player walks the level, rather than the free camera flying it.</summary>
    bool PlayerMode { get; }

    /// <summary>Stops every sound the cutscenes started, as a skipped intro closes.</summary>
    void StopCutsceneSounds()
    {
    }

    /// <summary>Gets where the free camera is, in metres, or <see langword="null"/> when there is none.</summary>
    Vector3d? FreeCameraPosition => null;

    /// <summary>Gets the level's built scene, whose placements the cutscenes move.</summary>
    WorldScene? Scene { get; }

    /// <summary>Steps the weather, which falls whatever the player is doing.</summary>
    void StepWeather()
    {
    }

    /// <summary>Plays the level's engines and vehicle guns as they sound this tick.</summary>
    /// <param name="engines">What hums, drives or turns: the vehicles and the rotating objects.</param>
    /// <param name="guns">The vehicle guns that fired.</param>
    void SoundVehicles(IEnumerable<VehicleSoundSource> engines, IEnumerable<VehicleGunSound> guns)
    {
    }

    /// <summary>Gets the log.</summary>
    IOpenIgiLogger Logger { get; }

    /// <summary>Gets a value indicating whether the failure menu holds the game.</summary>
    bool FailedMenu { get; }

    /// <summary>Gets a value indicating whether the map computer holds the player this tick, as the tick's input says.</summary>
    bool ComputerOpen { get; }

    /// <summary>Gets a value indicating whether the level lets the player read the computer's map now (<c>0x45DCF0</c>).</summary>
    bool MapComputerEnabled { get; }

    /// <summary>Gets the display the computer's screens are laid out across, in its own pixels, from the tick's input.</summary>
    (int Width, int Height) ComputerDisplay { get; }

    /// <summary>Gets the mouse as it moved and was pressed since the last tick, from the tick's input.</summary>
    /// <returns>The mouse.</returns>
    OpenIGI.Game.Computer.ComputerPointerInput TakeComputerInput();

    /// <summary>Tells the host the mission's computer has opened or closed.</summary>
    /// <param name="open">Whether it is now open.</param>
    void ComputerChanged(bool open)
    {
    }

    /// <summary>
    /// Gets what the mission's computer saves and loads with on its save screen, or <see langword="null"/> for a mission that
    /// keeps no save games.
    /// </summary>
    OpenIGI.Game.Computer.IComputerSaves? ComputerSaves => null;

    /// <summary>Advances the active player at its place in the level walk, at most once per step.</summary>
    /// <returns>Whether a player is registered, even if a cutscene currently holds it.</returns>
    bool TickTitlePlayer();

    /// <summary>
    /// Gets a value indicating whether the host's view leaves the player's third-person body to follow the player: walking,
    /// and nothing of the host's -- the failure menu, the computer, the entry shot, the menu's orbit -- holding the view.
    /// </summary>
    bool BodyFollowAllowed { get; }

    /// <summary>Gives the hand a presenter once the all-weapons cheat has put weapons in it.</summary>
    void CheatWeaponsGranted()
    {
    }

    /// <summary>Draws the smoke left along each missile's most recent path.</summary>
    void PresentMissileTrails()
    {
    }

    /// <summary>Advances the client's cosmetic effects one tick.</summary>
    void StepWorldEffects()
    {
    }

    /// <summary>Steps the screen's own effects: the damage wash, the flashbang's white-out and the HUD.</summary>
    void StepScreen()
    {
    }

    /// <summary>Applies the test-only writes that hold an outro's gates open.</summary>
    void ApplyTestWrites()
    {
    }

    /// <summary>Points the death camera at where the player's body has fallen.</summary>
    /// <param name="centre">The body's centre.</param>
    void FollowCorpse(Vector3d centre)
    {
    }

    /// <summary>Gives a downed co-op player a teammate's view: from its eye, looking where it looks.</summary>
    /// <param name="eye">The teammate's eye, in world units.</param>
    /// <param name="yaw">Its heading.</param>
    /// <param name="pitch">Its pitch, up positive.</param>
    void FollowTeammate(Vector3d eye, float yaw, float pitch)
    {
    }

    /// <summary>Gets the active profile, whose bindings the player's keys are read through.</summary>
    PlayerProfile? InputProfile { get; }

    /// <summary>Gets the ground the player's feet stand on.</summary>
    IGroundHeightField? Ground { get; }

    /// <summary>Gets a value indicating whether the orbit behind a climbing or interacting body has the view.</summary>
    bool IsInteractionViewActive => false;

    /// <summary>Hands the view to the orbit behind a climbing or interacting body.</summary>
    /// <param name="origin">The body's origin (<c>Human+32</c>, which a climb carries), in world units.</param>
    /// <param name="facing">The yaw the body faces.</param>
    /// <param name="walls">What pulls the orbit in, or <see langword="null"/>.</param>
    void BeginInteractionView(Vector3d origin, float facing, WorldRayCast? walls)
    {
    }

    /// <summary>Moves the orbit's pivot after the body.</summary>
    /// <param name="origin">The body's origin, in world units.</param>
    void FollowInteractionView(Vector3d origin)
    {
    }

    /// <summary>Eases the orbit once on the tick.</summary>
    void TickInteractionView()
    {
    }

    /// <summary>Takes the view back from the orbit.</summary>
    void ResetInteractionView()
    {
    }

    /// <summary>Runs what closes the tick: the body the camera follows and the mission's outcome.</summary>
    void CloseTick();
}
