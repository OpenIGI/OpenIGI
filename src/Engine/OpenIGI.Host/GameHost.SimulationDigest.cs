using OpenIGI.Game.Replays;

namespace OpenIGI.Host;

/// <content>
/// The level's fingerprint (<see cref="SimulationHash"/>): the ticks it has run, its scripts' variables, and every part of the
/// mission that folds its own state (<see cref="ISimulationDigest"/>) -- the hosted mission, the title's player. Two runs of the
/// same level from the same inputs fold to the same number tick for tick; the first tick they do not is the first the
/// simulation read something the inputs did not carry.
/// </content>
public sealed partial class GameHost
{
    /// <summary>
    /// Gets or sets what hears the level's fingerprint after each tick it runs: the tick (counted from the level's load) and the
    /// fingerprint; <see langword="null"/> while nothing listens, when none is folded.
    /// </summary>
    public Action<int, ulong>? TickDigested { get; set; }

    /// <summary>The level's fingerprint as it stands now.</summary>
    /// <returns>The fingerprint; that of nothing while no level is up.</returns>
    public ulong SimulationDigest() => _session.LevelRoot is null
        ? default(SimulationHash).Value
        : PlaythroughDigest.Of(TickOfLevel, _loop.Variables, _hosted, TitlePlayer);

    // After a tick of the level: its fingerprint to whoever listens.
    private void DigestTick()
    {
        if (TickDigested is { } listener)
        {
            listener(TickOfLevel, SimulationDigest());
        }
    }
}
