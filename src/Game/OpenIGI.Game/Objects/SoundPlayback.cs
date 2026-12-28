namespace OpenIGI.Game.Objects;

/// <summary>Simulation time of a sound that another task waits for.</summary>
/// <param name="Duration">Sample duration in seconds, or positive infinity for a loop.</param>
/// <param name="Elapsed">Seconds since the sound was made.</param>
public readonly record struct SoundPlayback(double Duration, float Elapsed = 0f)
{
    /// <summary>Gets whether the sample has time left.</summary>
    public bool Active => Duration > Elapsed;

    /// <summary>Steps the 30 Hz clock. Both games' SoundDefSound handlers store elapsed time as a float.</summary>
    public SoundPlayback Advance() => this with { Elapsed = (float)(Elapsed + (1.0 / 30.0)) };
}
