using OpenIGI.Core.Numerics;
using OpenIGI.Game.Player;

namespace OpenIGI.Game.Igi1.Player;

/// <summary>What a map's working parts need of the player: whether it pressed the use key, and a push.</summary>
public sealed partial class PlayerCamera
{
    /// <summary>Gets a value indicating whether the use key went down this tick.</summary>
    public bool IsActivating => _input.IsRisingEdge(PlayerInputSlot.Activate);

    /// <summary>Carries the player this tick as a map's push volume does.</summary>
    /// <param name="perTick">The velocity, in world units a tick.</param>
    public void Push(Vector3f perTick) => _body.Push(perTick);
}
