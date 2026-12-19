using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Ai.Stealth;

/// <content>The guards' torches, as light on whoever stands in one. <b>Not retail.</b></content>
public sealed partial class StealthDirector
{
    /// <summary>Gets whether a point stands in the beam of a torch some guard has lit, with nothing of the level between.</summary>
    /// <param name="point">The point, in world units: the middle of a body.</param>
    /// <returns>Whether a torch lights it.</returns>
    public bool InATorchBeam(Vector3d point)
    {
        foreach (GuardMind mind in _minds)
        {
            if (!mind.TorchOn)
            {
                continue;
            }

            IStealthAgent agent = mind.Agent;
            Vector3d lens = agent.Feet + new Vector3d(0.0, 0.0, Tuning.TorchHeight);
            if (agent.Alive && TorchBeam.Lights(lens, agent.Facing, point, Tuning) && agent.CanSee(lens, point))
            {
                return true;
            }
        }

        return false;
    }
}
