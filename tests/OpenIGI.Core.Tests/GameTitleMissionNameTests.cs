using OpenIGI.Core.Titles;
using Xunit;

namespace OpenIGI.Core.Tests;

public sealed class GameTitleMissionNameTests
{
    [Fact]
    public void Igi2UsesCampaignIdsAndLeavesMultiplayerMapsOut()
    {
        var title = GameTitle.Igi2;
        Assert.Equal(19, title.MissionCount);
        Assert.Equal(title.MissionCount, title.MissionNames.Count);
        Assert.Equal([11, 12, 13, 14, 15, 16, 17, 21, 22, 23, 24, 25, 26, 31, 32, 33, 34, 35, 36],
            title.CampaignMissions.Select(static mission => mission.Id));
        Assert.Null(title.MissionName(1));
        Assert.Null(title.MissionName(18));
        Assert.Equal("Infiltration", title.MissionName(11));
        Assert.Equal("Prison Escape", title.MissionName(22));
        Assert.Equal("The Launch Pad", title.MissionName(36));
    }

    [Fact]
    public void Igi1NamesEveryMissionByItsId()
    {
        Assert.Equal(GameTitle.Igi1.MissionCount, GameTitle.Igi1.MissionNames.Count);
        Assert.Equal("Trainyard", GameTitle.Igi1.MissionName(1));
        Assert.Equal("Missile Trainyard", GameTitle.Igi1.MissionName(9));
        Assert.Null(GameTitle.Igi1.MissionName(0));
        Assert.Null(GameTitle.Igi1.MissionName(15));
    }
}
