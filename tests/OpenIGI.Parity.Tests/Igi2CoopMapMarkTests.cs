using OpenIGI.Game.Igi2.Computer;
using OpenIGI.Game.Igi2.Player;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Parity.Tests;

/// <summary>
/// The map computer's objective marks in a co-op session: mission one's three highlights each point at a building, and the host's
/// and the joiner's maps both draw their numbered sprites.
/// </summary>
/// <remarks>
/// Neither drew them before 2026-12-06: a highlight on a building was drawn by no case (retail's building is a sector object, a
/// sector, a rigid object, drawn by <c>RigidDynCubeObj_DrawComputerObjectHandler</c>), and the level's sprite name,
/// <c>COMPUTER:h_1.spr</c>, was matched against bare names (<c>ComputerHilight_UpdateInternalDataHandler</c>).
/// </remarks>
[Collection(ParityGroup.Name)]
public sealed class Igi2CoopMapMarkTests
{
    [RequiresTitleDataFact("igi2")]
    public void Both_players_maps_mark_the_objectives()
    {
        using Igi2CoopPair pair = Igi2CoopPairTests.Joined();
        pair.RunUntil(() => false, 60);
        Igi2TitlePlayer[] players = [pair.Host!, pair.Joiner!];
        foreach (Igi2TitlePlayer player in players)
        {
            player.Computer!.StartupMode = Igi2ComputerMenu.Map;
            player.Computer.Open();
        }

        pair.RunUntil(() => false, 10);
        foreach (Igi2TitlePlayer player in players)
        {
            Assert.True(player.IsMapShown);
            string[] sprites = [.. player.ComputerMapMarks().Where(m => m.Kind == Igi2ComputerMarkKind.Sprite).Select(m => m.Name)];
            Assert.Equal(["h_1", "h_2", "h_3"], sprites);
        }
    }
}
