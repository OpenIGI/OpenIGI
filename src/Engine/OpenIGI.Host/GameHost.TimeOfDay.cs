using OpenIGI.Core.Numerics;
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

        public float WeatherIntensity => host._snowFalls
            ? WeatherCVars.BlizzardIntensity.Value
            : WeatherCVars.StormIntensity.Value;

        public float BlizzardOvercast => host.ActiveBlizzard is { } blizzard
            ? BlizzardSettings.Curve(blizzard.Settings.Intensity).Haze * Math.Clamp(blizzard.Settings.FogScale, 0f, 1f)
            : 0f;

        public float DryCloudCover => host._missionLook.CloudCover ?? 0.18f;

        public Vector3f CloudWind
        {
            get
            {
                if (host.ActiveBlizzard is { } blizzard)
                {
                    return blizzard.Settings.MeanWind();
                }

                WindRange wind = host._storm?.Settings.Wind ?? PrecipitationSettings.Default.Wind;
                (float x, float y, _) = wind.Velocity(wind.MeanMetresPerSecond, wind.DirectionDegrees);
                return new Vector3f(x, y, 0f);
            }
        }

        public int Milliseconds => host._loop.TimeSource.Milliseconds;
    }
}
