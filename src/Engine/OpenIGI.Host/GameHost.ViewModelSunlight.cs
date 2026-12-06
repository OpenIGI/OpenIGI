using OpenIGI.Game.World;
using OpenIGI.Host.Lighting;

namespace OpenIGI.Host;

public sealed partial class GameHost
{
    private readonly ViewModelSunlight _viewModelSunlight = new();
    private int _lastViewModelSunlightMilliseconds;

    /// <summary>Tells the device how much of this frame's sun and sky reach the first-person rig (issue #73).</summary>
    /// <param name="view">The frame, its eye and its sun settled.</param>
    /// <remarks>
    /// Asked only while the rig is shown, after the frame's HUD has said whether it is: in the open it is the whole sun, in shade
    /// none of it, eased between. The line meets the title's own eye collision where it has one -- every wall, object and body
    /// but the player's own -- and otherwise the level's walls and ground, passing the fences and windows daylight passes.
    /// </remarks>
    private void ShadeViewModelSunlight(in FrameView view)
    {
        int now = _loop.TimeSource.Milliseconds;
        float elapsed = Math.Clamp((now - _lastViewModelSunlightMilliseconds) / 1000f, 0f, 0.1f);
        _lastViewModelSunlightMilliseconds = now;

        if (!view.ShowViewModel)
        {
            _viewModelSunlight.Reset();
            return;
        }

        WorldRayCast? walls = TitlePlayer?.Collision is { } title ? title.Cast : _mission.Collision.SeeThroughWalls;
        _viewModelSunlight.Update(
            ViewModelSunlight.SunReaches(view.Eye.Position, view.Light.Direction, walls),
            ViewModelSunlight.SkySeen(view.Eye.Position, walls),
            elapsed);
        _device.SetViewModelSunlight(_viewModelSunlight.Share, _viewModelSunlight.Sky);
    }
}
