using OpenIGI.Game.Hardcore;
using OpenIGI.Core.Configuration;
using OpenIGI.Core.Titles;
using Xunit;

namespace OpenIGI.Game.Tests.Hardcore;

/// <summary>
/// A hardcore run's kit travels as a code a replay records and the boards compare as text: the same kit always writes the same
/// code, the code reads back to the kit, a code written any other way is refused, and a full carry still fits a recorded value.
/// The run counts its missions, keeps what each ended carrying, and is lost when left mid-mission.
/// </summary>
public sealed class HardcoreRunTests
{
    private static readonly int[] Campaign = [.. Enumerable.Range(1, 14)];

    [Theory]
    [InlineData("igi1", true)]
    [InlineData("igi2", false)]
    [InlineData("unregistered", false)]
    public void The_campaign_and_its_recorded_kit_require_the_same_game_support(string titleId, bool supported)
    {
        Assert.Equal(supported, HardcoreCVars.IsOfferedIn(titleId));
        Assert.Equal(supported, HardcoreCVars.Run.IsReadIn([titleId]));
        Assert.Equal(supported, HardcoreCVars.Index.IsReadIn([titleId]));
        Assert.Equal(supported, HardcoreCVars.Kit.IsReadIn([titleId]));
        if (supported)
        {
            Assert.True(GameTitle.RunsOffered(titleId));
        }
    }

    [Fact]
    public void A_kit_reads_back_from_its_code()
    {
        CarriedKit kit = CarriedKit.Of([new(2, 30), new(7, 5), new(14, 0)], [new(3, 120), new(1, 8)], 7, 0.425f);
        Assert.True(CarriedKit.TryParse(kit.ToCode(), out CarriedKit read));
        Assert.Equal(kit.ToCode(), read.ToCode());
        Assert.Equal(kit.Guns, read.Guns);
        Assert.Equal(kit.Ammunition, read.Ammunition);
        Assert.Equal(7, read.InHand);
        Assert.Equal(425, read.Health);
    }

    [Fact]
    public void The_same_kit_always_writes_the_same_code()
    {
        CarriedKit a = CarriedKit.Of([new(2, 30)], [new(3, 100), new(1, 8), new(3, 20)], -1, 1f);
        CarriedKit b = CarriedKit.Of([new(2, 30)], [new(1, 8), new(3, 120), new(5, 0)], -1, 1f);
        Assert.Equal(a.ToCode(), b.ToCode());
        Assert.Equal([new CarriedAmmo(1, 8), new CarriedAmmo(3, 120)], a.Ammunition);
    }

    [Theory]
    [InlineData("")]
    [InlineData("2.rs...x")]
    [InlineData("1.rs.1-a..")]
    [InlineData("1.RS...x")]
    [InlineData("1.0rs...x")]
    [InlineData("1.rs.1-a_..x")]
    public void A_code_written_any_other_way_is_refused(string code) => Assert.False(CarriedKit.TryParse(code, out _));

    [Fact]
    public void A_full_carry_fits_a_recorded_setting()
    {
        // Every gun slot of I.G.I. held with a full clip, and every round type at its most.
        CarriedKit kit = CarriedKit.Of(
            Enumerable.Range(0, 10).Select(static i => new CarriedGun(i + 1, 100)),
            Enumerable.Range(0, 8).Select(static i => new CarriedAmmo(i + 1, 999)),
            5,
            0.5f);
        Assert.True(kit.ToCode().Length <= Game.Replays.ReplayHeader.MaxText, kit.ToCode());
    }

    [Fact]
    public void Health_is_never_carried_in_at_nothing()
    {
        Assert.Equal(1, CarriedKit.Of([], [], -1, 0f).Health);
        Assert.Equal(CarriedKit.FullHealth, CarriedKit.Of([], [], -1, 3f).Health);
    }

    [Fact]
    public void A_run_counts_its_missions_and_keeps_what_each_ended_with()
    {
        HardcoreRun run = HardcoreRun.Start("igi1", "modern", Campaign, 1);
        Assert.True(run.IsFresh);
        Assert.Null(run.Kit);
        Assert.Equal(1, run.Current);

        CarriedKit kit = CarriedKit.Of([new(2, 30)], [], 2, 0.6f);
        run = run.Entering().Advance(kit, 900);
        Assert.False(run.IsFresh);
        Assert.False(run.IsLost);
        Assert.Equal(1, run.Index);
        Assert.Equal(2, run.Current);
        Assert.Equal(kit, run.Kit);
        Assert.Equal(900, run.Ticks);

        for (int i = 1; i < Campaign.Length; i++)
        {
            run = run.Entering().Advance(kit, 100);
        }

        Assert.True(run.IsFinished);
        Assert.Null(run.Current);
    }

    [Fact]
    public void A_run_left_mid_mission_is_lost_and_kept_so()
    {
        HardcoreRun run = HardcoreRun.Start("igi1", "classic", Campaign, 2).Entering();
        Assert.True(run.IsLost);
        Assert.True(HardcoreRun.FromJson(run.ToJson()) is { IsLost: true } read && read.Id == run.Id);
    }

    [Fact]
    public void A_run_reads_back_from_its_file()
    {
        HardcoreRun run = HardcoreRun.Start("igi1", "modern", Campaign, 1).Entering().Advance(CarriedKit.Of([new(2, 30)], [new(3, 40)], 2, 0.8f), 1234);
        HardcoreRun? read = HardcoreRun.FromJson(run.ToJson());
        Assert.NotNull(read);
        Assert.Equal(run.Id, read.Id);
        Assert.Equal(run.Index, read.Index);
        Assert.Equal(run.Kit?.ToCode(), read.Kit?.ToCode());
        Assert.Equal(run.Ticks, read.Ticks);
        Assert.Equal(run.Missions, read.Missions);
    }

    [Fact]
    public void A_run_off_the_boards_stays_off_and_keeps_its_first_reason()
    {
        HardcoreRun run = HardcoreRun.Start("igi1", "modern", [1, 2, 3], 1);
        Assert.True(run.IsOnBoards);

        HardcoreRun off = run.OffTheBoards("played offline").OffTheBoards("refused");
        Assert.False(off.IsOnBoards);
        Assert.Equal("played offline", off.OffBoards);

        // Kept in its file, and through the missions after.
        HardcoreRun read = HardcoreRun.FromJson(off.Entering().ToJson())!;
        Assert.Equal("played offline", read.OffBoards);
        Assert.Equal("played offline", read.Advance(CarriedKit.Of([], [], 0, 1f), 30).OffBoards);
    }
}
