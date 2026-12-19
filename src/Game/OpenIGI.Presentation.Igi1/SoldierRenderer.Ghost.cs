using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.Multiplayer;
using OpenIGI.Game.Weapons;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Igi1;

/// <summary>
/// The bodies the picture's ghost pass draws (<see cref="GhostFigure"/>): a race's ghost, posed each tick from its runner's track
/// and laid over the lit scene as a runner under a cloak; and the guards' last known place, the player held still as they were
/// when the guards lost them (<see cref="LastKnownEcho"/>).
/// </summary>
public sealed partial class SoldierRenderer
{
    // The weapon types the ghosts' guns are named by: the player's.
    private WeaponTypeRegistry? _ghostWeapons;
    private GhostFigure? _raceGhost;
    private GhostFigure? _echoFigure;
    private readonly LastKnownEcho _echo = new();

    private GhostFigure RaceGhost => _raceGhost ??= new GhostFigure(this);

    private GhostFigure EchoFigure => _echoFigure ??= new GhostFigure(this);

    /// <inheritdoc/>
    public void UseGhostWeapons(WeaponTypeRegistry? weapons) => _ghostWeapons = weapons;

    /// <inheritdoc/>
    public void FollowGhost(ReplicatedHuman? frame) => RaceGhost.Follow(frame, _ghostWeapons);

    /// <inheritdoc/>
    public void DrawGhost(in Camera3D camera, in GhostLook look)
    {
        if (!_partnersHidden)
        {
            _raceGhost?.Draw(camera, look);
        }
    }

    /// <inheritdoc/>
    public void FollowLastKnown(ReplicatedHuman? player)
    {
        LastKnownState state = _sim.StealthReadout is { } readout
            ? new LastKnownState(readout.Alert != Game.Ai.Stealth.BaseAlert.Calm, readout.HasLastKnown, readout.LastKnown, readout.LastKnownAge)
            : default;
        GhostFigure figure = EchoFigure;
        ReplicatedHuman? pose = _echo.Tick(state, player, figure.FeetUnits);
        figure.HoldStill(_echo.Held);
        if (player is null)
        {
            figure.Follow(null, _ghostWeapons);
        }
        else if (pose is { } behind)
        {
            figure.Follow(behind, _ghostWeapons);
        }
    }

    /// <inheritdoc/>
    public void DrawLastKnown(in Camera3D camera, double seconds)
    {
        if (_echo.Look(seconds) is { } look && !_partnersHidden)
        {
            _echoFigure?.Draw(camera, look);
        }
    }

    // The ghosts posed for the frame as a partner is, though only their silhouettes are drawn: no shadow, no trace.
    private void ResolveGhostFrameStates()
    {
        _raceGhost?.ResolveFrameState();
        if (_echo.Visible)
        {
            _echoFigure?.ResolveFrameState();
        }
    }

    // The race ghost's flame on the tick its runner fired, in the forward pass with the soldiers' and the partners'.
    private void DrawGhostMuzzleFlash(in Camera3D camera, in Matrix4f projection)
    {
        if (!_partnersHidden)
        {
            _raceGhost?.DrawFlame(camera, projection);
        }
    }

    // The ghosts let go of with the level.
    private void ReleaseGhost()
    {
        _raceGhost?.Release();
        _echoFigure?.Release();
        _echo.Reset();
    }
}
