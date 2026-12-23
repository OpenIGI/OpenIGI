using OpenIGI.Host;
using OpenIGI.Rendering;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Desktop.Tests;

[Collection(AiScenarioSupport.CollectionName)]
public sealed class MissionClockTests
{
    [RequiresGameDataFact]
    public void LeavingADirectDaytimeLaunchRestoresTheCampaignClock()
    {
        using AiScenarioSupport support = new();
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        float previous = ExposureCVars.TimeOfDay.Value;
        GameHost host = support.Host(device, "-mission", "12", "-lockstep", "-skipcutscene",
            "-missioncycle", "10", "-frames", "27", "+r_time_of_day", "11");
        try
        {
            host.Start();
            Assert.Equal(11f, ExposureCVars.TimeOfDay.Value);
            while (host.Step())
            {
                // The first transition abandons the level, the second plays it again.
            }

            Assert.Equal(MissionConditions.Default.StartHour, ExposureCVars.TimeOfDay.Value);
        }
        finally
        {
            host.Stop();
            ExposureCVars.TimeOfDay.Value = previous;
        }
    }
}
