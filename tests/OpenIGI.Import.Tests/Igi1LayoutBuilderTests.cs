using OpenIGI.Core.Numerics;
using OpenIGI.Core.Titles;
using OpenIGI.Game.Multiplayer;
using OpenIGI.Game.Multiplayer.Modes;
using OpenIGI.Import.Igi1;
using OpenIGI.Import.Scene;
using Xunit;

namespace OpenIGI.Import.Tests;

public sealed class Igi1LayoutBuilderTests
{
    private static readonly Igi1WorldFrame Frame = new(new Vector3d(4096, 8192, 1_000_000));

    [Fact]
    public void The_planting_side_starts_as_the_attackers_and_the_defenders_as_the_other_team()
    {
        MpLayout layout = Build();

        Assert.Equal(TeamRoster.Good, layout.Spawns[0].Team);
        Assert.Equal(TeamRoster.Bad, layout.Spawns[1].Team);
        Assert.Equal(TeamRoster.Good, SearchAndDestroyMode.Attackers);
    }

    [Fact]
    public void A_free_for_all_start_plays_free_for_all_alone()
    {
        MpLayout layout = Build();

        Assert.Equal([new Vector3d(10, 2, 0)], Starts(layout.ForMode(MatchModes.FreeForAll)));
        Assert.Equal(2, layout.ForMode(MatchModes.TeamDeathmatch).Spawns.Length);
        Assert.Equal(2, layout.ForMode(MatchModes.SearchAndDestroy).Spawns.Length);
    }

    [Fact]
    public void A_start_faces_the_way_the_map_faced_it()
    {
        MpLayout layout = Build();

        // The attackers faced yaw 180 (along -X); a Gamma of 90 walks along (-sin 90, cos 90) = (-1, 0).
        Assert.Equal(90f, layout.Spawns[0].Yaw);
        Assert.Equal(180f, layout.Spawns[1].Yaw);
        Assert.Equal(0.0, Igi1WorldFrame.GammaDegrees(90));
    }

    [Fact]
    public void Sites_keep_their_letters_and_their_whole_rooms()
    {
        MpLayout layout = Build();

        MpPoint[] sites = [.. layout.Points.Where(static p => p.Kind == MpPointKind.BombSite)];
        Assert.Equal(["B", "A"], sites.Select(static s => s.Id));
        Assert.All(sites, static s => Assert.Equal(TeamRoster.Bad, s.Team));

        // Site A spans x 12..16; a player on its floor at its far corner is in it, one a metre past is not.
        MpPoint a = sites[1];
        Assert.True(a.Contains(Frame.ToUnits(new Vector3d(15.9, 3.9, 0))));
        Assert.False(a.Contains(Frame.ToUnits(new Vector3d(17, 2, 0))));
        Assert.Contains(MatchModes.SearchAndDestroy, layout.Modes);
    }

    [Fact]
    public void A_buy_zone_is_its_sides_and_the_bounds_hold_the_map()
    {
        MpLayout layout = Build();

        MpPoint buy = Assert.Single(layout.Points, static p => p.Kind == MpPointKind.BuyZone);
        Assert.Equal(TeamRoster.Good, buy.Team);
        Assert.True(layout.InBounds(Frame.ToUnits(new Vector3d(19, 9, 1))));
        Assert.False(layout.InBounds(Frame.ToUnits(new Vector3d(10, 5, -20))));
    }

    [Fact]
    public void A_map_without_sites_is_not_offered_for_search_and_destroy()
    {
        ImportedScene scene = SceneFixtures.LYard();
        scene.Zones.RemoveAll(static z => z.Kind == ZoneKind.BombSite);

        MpLayout layout = Igi1LayoutBuilder.Build(scene, Frame, "101", new Igi1ImportOptions());

        Assert.DoesNotContain(MatchModes.SearchAndDestroy, layout.Modes);
        Assert.Contains(MatchModes.TeamDeathmatch, layout.Modes);
    }

    [Fact]
    public void The_layout_reads_back_as_the_game_reads_it()
    {
        MpLayout layout = Build();

        MpLayout? read = MpLayout.Parse(layout.ToJson(), out string? problem);

        Assert.Null(problem);
        Assert.Equal(layout.Points.Length, read!.Points.Length);
        Assert.All(read.Points.Where(static p => p.Kind != MpPointKind.Hostage), static p => Assert.NotNull(p.Box));
    }

    private static MpLayout Build() => Igi1LayoutBuilder.Build(SceneFixtures.LYard(), Frame, "101", new Igi1ImportOptions());

    private static Vector3d[] Starts(MpLayout layout) =>
        [.. layout.Spawns.Select(s => (new Vector3d(s.Position[0], s.Position[1], s.Position[2]) - Frame.OriginUnits) / Igi1WorldFrame.UnitsPerMetre)];
}
