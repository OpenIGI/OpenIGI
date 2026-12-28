using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Resources;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Multiplayer.Modes;
using OpenIGI.Game.Player;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Hosting;

/// <summary>The inputs used to activate a loaded level. A preview supplies prepared data on the build itself.</summary>
/// <param name="Package">The selected game and its simulation factories.</param>
/// <param name="Loop">The task tree and script registrations that loaded the mission.</param>
/// <param name="Resources">The mission's own mounted resources.</param>
public sealed record MissionLaunch(SimulationPackage Package, GameLoop Loop, ResourceRegistry Resources)
{
    /// <summary>Gets the difficulty selected for this mission, including any replay or race override.</summary>
    public required AiDifficulty Difficulty { get; init; }

    /// <summary>Gets the optional sound output for the player.</summary>
    public ITitleAudio? Audio { get; init; }

    /// <summary>Gets the requested fallback position for maps with no scripted spawn.</summary>
    public Vector3d? Opening { get; init; }

    /// <summary>Gets the fallback yaw in radians.</summary>
    public float OpeningYaw { get; init; }

    /// <summary>Gets the vertical offset of the automatic opening.</summary>
    public float OpeningHeight { get; init; }

    /// <summary>Gets the session's local character choice.</summary>
    public string? PlayerLook { get; init; }

    /// <summary>Gets the optional provider of models from another mission.</summary>
    public Func<int, LoadedMission?>? BorrowLevel { get; init; }

    /// <summary>Gets the session's mode. A standalone mission leaves this unset.</summary>
    public string? Mode { get; init; }

    /// <summary>Gets the callback receiving the original guard posts before a versus match starts.</summary>
    public Action<IReadOnlyList<ArenaLevel.Post>>? ArenaPrepared { get; init; }

    /// <summary>Gets the actors already prepared for this level, if the client promoted a preview.</summary>
    public ISoldierRoster? PreparedSoldiers { get; init; }
}

/// <summary>The player selected by the title or a mod after the world is ready.</summary>
/// <param name="Gameplay">The provider that succeeded, also responsible for extra controls.</param>
/// <param name="Player">The live player.</param>
public sealed record MissionPlayer(ITitleGameplay Gameplay, ITitlePlayer Player);

/// <summary>Assets and placement produced by the mission-owned player rig during activation.</summary>
/// <param name="Weapons">The equipped weapon table for third-person models.</param>
/// <param name="UsesViewRig">Whether the rig has a first-person view.</param>
/// <param name="HasLoadout">Whether this mission equipped the player.</param>
/// <param name="Carried">Whether a weapon model should be drawn.</param>
/// <param name="Stood">Whether the player was placed in the world.</param>
/// <param name="HasBody">Whether the third-person model was resolved.</param>
public sealed record MissionRig(WeaponTypeRegistry Weapons, bool UsesViewRig, bool HasLoadout, bool Carried, bool Stood, bool HasBody);
