namespace OpenIGI.Game.Player;

/// <summary>Where the host finds how fast the player's own action wants the world's clock to run: a fight slowed through its window.</summary>
/// <remarks>Only how fast the ticks come, never what they do; the host holds it at speed wherever the clock is shared.</remarks>
public interface IPlayerTimeScale
{
    /// <summary>Gets the clock the player's action wants: one at speed, less to slow the world.</summary>
    float TimeScale { get; }
}
