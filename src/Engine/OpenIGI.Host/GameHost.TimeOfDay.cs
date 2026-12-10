using OpenIGI.Host.Services;
using OpenIGI.Rendering;

namespace OpenIGI.Host;

public sealed partial class GameHost
{
    // What the time of day reads of the host.
    private sealed class TimeOfDayHost(GameHost host) : ITimeOfDayHost
    {
        public bool TitleAuthorsAmbient => host._deferredLighting is not null;

        public bool WeatherFalls => host._rainFalls || host._snowFalls;

        public float WeatherIntensity => host._blizzard is { Enabled: true }
            ? WeatherCVars.BlizzardIntensity.Value
            : WeatherCVars.StormIntensity.Value;

        public float BlizzardOvercast => host.ActiveBlizzard is { } blizzard
            ? BlizzardSettings.Curve(blizzard.Settings.Intensity).Haze * Math.Clamp(blizzard.Settings.FogScale, 0f, 1f)
            : 0f;

        public int Milliseconds => host._loop.TimeSource.Milliseconds;
    }
}
