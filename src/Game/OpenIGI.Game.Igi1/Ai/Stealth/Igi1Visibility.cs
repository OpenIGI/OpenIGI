using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.Ai.Stealth;

/// <summary>
/// How easily the guards make out the player standing where it does, as the display's light gauge shows it: the level's light
/// there, the player's stance, and its gait read from how far it moved since it was last asked. Any machine works it out for
/// its own player, a co-op client as well as the host. <b>Not retail.</b>
/// </summary>
/// <param name="light">The level's light, or <see langword="null"/> for <see cref="TargetVisibility.NeutralLight"/> everywhere.</param>
public sealed class Igi1Visibility(IBakedLight? light)
{
    private Vector3d _feet;
    private int _tick = int.MinValue;
    private StealthGait _gait;

    /// <summary>Gets how easily the player is made out.</summary>
    /// <param name="feet">Where its feet are, in world units.</param>
    /// <param name="crouched">Whether it crouches.</param>
    /// <param name="tick">The simulation's tick, by which its gait is read.</param>
    /// <returns>The visibility, nought to one (<see cref="TargetVisibility.Of"/>).</returns>
    public float Of(Vector3d feet, bool crouched, int tick)
    {
        if (_tick == int.MinValue || tick < _tick)
        {
            (_feet, _tick, _gait) = (feet, tick, StealthGait.Still);
        }
        else if (tick > _tick)
        {
            _gait = Igi1Stealth.GaitFor(feet, _feet, tick - _tick);
            (_feet, _tick) = (feet, tick);
        }

        return TargetVisibility.Of(light?.LightAt(feet) ?? TargetVisibility.NeutralLight, crouched, _gait, flash: false);
    }
}
