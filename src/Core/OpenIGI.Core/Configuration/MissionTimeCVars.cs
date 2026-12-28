using OpenIGI.Core.Titles;

namespace OpenIGI.Core.Configuration;

/// <summary>Time settings used by the mission clock and the client's controls.</summary>
/// <remarks>
/// The console names predate the simulation clock. Both games display the cycle. Project I.G.I. also uses it
/// to decide what guards can see, so these values affect its rules and are recorded for playback.
/// </remarks>
public static class MissionTimeCVars
{
    /// <summary>Whether the hour advances on mission ticks.</summary>
    public static readonly BoolCVar DayNightCycle = CVar.Bool(
        "r_day_night_cycle",
        false,
        CVarOptions.Archive | CVarOptions.Simulation,
        "Advance the time of day while the mission runs. r_day_length sets the length of a day.").ReadIn(GameTitle.Igi1.Id);

    /// <summary>Minutes of play per automatic day.</summary>
    public static readonly NumericCVar<float> DayLength = CVar.Float(
        "r_day_length",
        40f,
        0.5f,
        720f,
        CVarOptions.Archive | CVarOptions.Simulation,
        "How many minutes of play a full day takes.").ReadIn(GameTitle.Igi1.Id);

    /// <summary>Requested starting hour, or -1 to use the level's opening.</summary>
    public static readonly NumericCVar<float> TimeOfDay = CVar.Float(
        "r_time_of_day",
        -1f,
        -1f,
        24f,
        CVarOptions.Simulation,
        "Hour of day the mission starts at, 0 to 24. Use -1 for the mission's own hour.").ReadIn(GameTitle.Igi1.Id);
}
