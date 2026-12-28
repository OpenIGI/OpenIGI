using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Titles;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Replays;
using OpenIGI.Simulation.Composition;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Simulation.Tests;

/// <summary>Each campaign map can be exercised separately in the same runtime used for replay verification.</summary>
[Collection(WorldStateSettings.Name)]
public sealed class CampaignSimulationTests
{
    public static TheoryData<int> FirstCampaign => Cases(GameTitle.Igi1);
    public static TheoryData<int> SecondCampaign => Cases(GameTitle.Igi2);

    [RequiresTitleDataTheory("igi1")]
    [MemberData(nameof(FirstCampaign))]
    public void Igi1_advances_without_a_client(int mission) => Run(SimulationCatalog.Igi1, mission);

    [RequiresTitleDataTheory("igi2")]
    [MemberData(nameof(SecondCampaign))]
    public void Igi2_advances_without_a_client(int mission) => Run(SimulationCatalog.Igi2, mission);

    private static TheoryData<int> Cases(GameTitle title)
    {
        TheoryData<int> cases = new();
        foreach (var mission in title.CampaignMissions)
        {
            cases.Add(mission.Id);
        }

        return cases;
    }

    private static void Run(SimulationPackage package, int mission)
    {
        string path = GameDataSource.For(package.Title.Id).RequireRoot();
        using SimulationSession game = SimulationInstallation.Open(package, path, NullLogger.Instance);
        game.StartMission(mission);
        Assert.Equal(mission, game.Mission!.Descriptor.Id);
        LevelTask level = Assert.IsType<LevelTask>(game.World.LevelRoot);
        Assert.NotNull(game.Player);
        Assert.NotNull(game.Prepared);
        Assert.NotEmpty(game.Loop.Variables.OrderedBoundNames.ToArray());

        // Omit the tick counter from this comparison. The script or actor state itself has to change.
        ulong initial = PlaythroughDigest.Of(0, game.Loop.Variables, game.Gameplay, game.Player);
        for (int tick = 0; tick < 600; tick++)
        {
            game.Step();
        }

        Assert.NotEqual(initial, PlaythroughDigest.Of(0, game.Loop.Variables, game.Gameplay, game.Player));
        Assert.Equal(600, game.Ticks);
        Assert.Equal(0, game.Loop.Clock.FrameCount);
        Assert.Same(level, game.World.LevelRoot);
        game.ReleaseMission();
        Assert.True(level.IsDeleted);
        Assert.Null(game.Player);
    }
}
