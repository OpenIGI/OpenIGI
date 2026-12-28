namespace OpenIGI.Game.World;

/// <summary>One sample of the mission's fixed-tick clock.</summary>
/// <param name="TimeHours">The current hour, wrapped at midnight.</param>
/// <param name="Nightfall">The darkness affecting the guards, from zero to one.</param>
/// <param name="ElapsedHours">The advance since the opening, modulo one day.</param>
public readonly record struct MissionDaylight(float TimeHours, float Nightfall, float ElapsedHours);

/// <summary>The day in one playthrough, independent of how often the sky is drawn.</summary>
public sealed class MissionDayClock
{
    private readonly MissionSun _sun;
    private readonly float _opening;
    private readonly double _secondsPerTick;
    private DayProgress _progress;

    /// <summary>Initializes a new instance of the <see cref="MissionDayClock"/> class.</summary>
    /// <param name="sun">The title's reference sun and opening.</param>
    /// <param name="requestedHour">The player's requested hour, or -1 for the mission's opening.</param>
    /// <param name="tickRate">How many fixed simulation steps make one second.</param>
    public MissionDayClock(MissionSun sun, float requestedHour, int tickRate)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tickRate);
        _sun = sun;
        _opening = requestedHour >= 0f ? requestedHour : sun.OpeningHour;
        _secondsPerTick = 1.0 / tickRate;
        Current = Sample();
    }

    /// <summary>Gets the last completed clock sample, initially the opening.</summary>
    public MissionDaylight Current { get; private set; }

    /// <summary>Advances one simulation tick.</summary>
    /// <param name="secondsPerDay">Seconds of play in a day. Zero stops the clock.</param>
    public void Advance(float secondsPerDay)
    {
        _progress = _progress.Advance(_secondsPerTick, secondsPerDay);
        if (_progress.Hours != Current.ElapsedHours)
        {
            Current = Sample();
        }
    }

    private MissionDaylight Sample()
    {
        float hour = MissionSun.Wrap(_opening + _progress.Hours);
        float height = MissionSun.DirectionAt(_sun.Reference, hour, default, out _).Z;
        return new MissionDaylight(hour, MissionSun.Nightfall(height), _progress.Hours);
    }
}

/// <summary>Advances the automatic cycle in fixed slices of the arc, also used by standalone sky previews.</summary>
public readonly record struct DayProgress
{
    /// <summary>The number of slices in a day, independent of the selected day length.</summary>
    public const float StepsPerDay = 3600f;

    private readonly double _hours;
    private readonly double _pendingSeconds;

    private DayProgress(double hours, double pendingSeconds) => (_hours, _pendingSeconds) = (hours, pendingSeconds);

    /// <summary>Gets the elapsed hours, modulo one day.</summary>
    public float Hours => (float)_hours % MissionSun.HoursPerDay;

    /// <summary>Banks short intervals until at least one slice has elapsed.</summary>
    /// <param name="seconds">Time elapsed on the owning clock.</param>
    /// <param name="secondsPerDay">Duration of a day. Zero clears any partial slice.</param>
    /// <returns>The new progress.</returns>
    public DayProgress Advance(double seconds, float secondsPerDay)
    {
        if (secondsPerDay <= 0f)
        {
            return new DayProgress(_hours, 0);
        }

        double pending = _pendingSeconds + seconds;
        // Compare both sides at the precision of the requested duration. At the default 40 minutes,
        // 20 ticks at 30 Hz sum to 2/3 in double, just below the nearest float representing that slice.
        return (float)pending < secondsPerDay / StepsPerDay
            ? new DayProgress(_hours, pending)
            : new DayProgress((_hours + (MissionSun.HoursPerDay * pending / secondsPerDay)) % MissionSun.HoursPerDay, 0);
    }
}
