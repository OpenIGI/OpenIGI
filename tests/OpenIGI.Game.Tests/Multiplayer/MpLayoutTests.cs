using OpenIGI.Core.Numerics;
using OpenIGI.Core.Titles;
using OpenIGI.Game.Multiplayer;
using OpenIGI.Game.Multiplayer.Modes;
using Xunit;

namespace OpenIGI.Game.Tests.Multiplayer;

/// <summary>Multiplayer map layouts: read as a modder writes them, refused when they lay out nothing to play.</summary>
public sealed class MpLayoutTests
{
    private const string Arena = """
        {
          // The radar base's yard, two teams.
          "format": 1,
          "title": "igi1",
          "map": "1",
          "name": "Radar Yard",
          "modes": ["tdm", "ffa"],
          "bounds": [{ "min": [0, 0, -100], "max": [1000, 1000, 500] }],
          "spawns": [
            { "position": [10, 10, 0], "yaw": 90, "team": 0 },
            { "position": [990, 990, 0], "yaw": 270, "team": 1 },
            { "position": [500, 500, 0] },
          ],
          "points": [{ "id": "A", "kind": "capture", "position": [500, 500, 0], "radius": 64 }],
        }
        """;

    [Fact]
    public void A_layout_reads_as_written_and_answers_where_play_is()
    {
        MpLayout layout = Assert.IsType<MpLayout>(MpLayout.Parse(Arena, out string? problem), exactMatch: true);
        Assert.Null(problem);
        Assert.Equal("Radar Yard", layout.Name);
        Assert.True(layout.Plays("TDM"));
        Assert.False(layout.Plays("ctf"));
        Assert.True(layout.InBounds(new Vector3d(500, 500, 0)));
        Assert.False(layout.InBounds(new Vector3d(1500, 500, 0)));
        Assert.Equal(2, layout.SpawnsFor(0).Count());
        Assert.Equal(3, layout.SpawnsFor(-1).Count());
        Assert.Equal(MpPointKind.Capture, Assert.Single(layout.Points).Kind);
        Assert.False(layout.KeepsSoldiers);
    }

    [Fact]
    public void Deathmatch_spawns_play_ffa_and_tdm_alone_and_round_modes_keep_the_team_starts()
    {
        MpLayout layout = MpLayout.Parse("""
            {
              "spawns": [
                { "position": [0, 0, 0], "team": 0 },
                { "position": [1, 0, 0], "team": 1 },
                { "position": [2, 0, 0], "modes": ["ffa", "tdm"] },
                { "position": [3, 0, 0], "modes": ["ffa", "tdm"] },
              ],
            }
            """, out _)!;

        Assert.All(layout.ForMode(MatchModes.TeamDeathmatch).Spawns, s => Assert.True(s.Position[0] >= 2));
        Assert.Equal(2, layout.ForMode(MatchModes.FreeForAll).Spawns.Length);
        Assert.Equal(2, layout.ForMode(MatchModes.TeamDeathmatch).SpawnsFor(1).Count());
        Assert.All(layout.ForMode(MatchModes.SearchAndDestroy).Spawns, s => Assert.Null(s.Modes));
        Assert.Equal(2, layout.ForMode(MatchModes.Elimination).Spawns.Length);

        // A map that names no mode on its spawns plays every mode on all of them, as before.
        MpLayout plain = MpLayout.Parse(Arena, out _)!;
        Assert.Same(plain, plain.ForMode(MatchModes.TeamDeathmatch));
    }

    [Fact]
    public void A_layout_saved_reads_back_the_same()
    {
        MpLayout layout = MpLayout.Parse(Arena, out _)!;
        MpLayout again = MpLayout.Parse(layout.ToJson(), out string? problem)!;
        Assert.Null(problem);
        Assert.Equal(layout.Name, again.Name);
        Assert.Equal(layout.Spawns.Length, again.Spawns.Length);
        Assert.Equal(layout.Points[0].Radius, again.Points[0].Radius);
    }

    [Theory]
    [InlineData("""{ "format": 1, "spawns": [] }""", "no spawns")]
    [InlineData("""{ "format": 9, "spawns": [{ "position": [0, 0, 0] }] }""", "newer")]
    [InlineData("""{ "spawns": [{ "position": [0, 0] }] }""", "x, y, z")]
    [InlineData("""not json""", "not a layout")]
    public void A_layout_that_lays_out_nothing_playable_is_refused_with_a_reason(string json, string reason)
    {
        Assert.Null(MpLayout.Parse(json, out string? problem));
        Assert.Contains(reason, problem, StringComparison.Ordinal);
    }
    [Fact]
    public void A_level_nobody_laid_out_is_laid_out_inside_its_base_and_split_between_two_teams()
    {
        const double M = OpenIGI.Core.Numerics.WorldUnits.PerMetre;
        static ArenaLevel.Post At(double x, double y, double z, int graph) => new(new(x * M, y * M, z * M), graph);
        ArenaLevel.Post[] stood =
        [
            // The base, on graph 7: six soldiers over 100 m, one a metre from another.
            At(0, 0, 0, 7), At(1, 0, 0, 7), At(20, 5, 0, 7), At(50, -10, 2, 7), At(80, 10, 0, 7), At(100, 0, 5, 7),

            // Posts just outside its fence, walking graph 3: near, but no way in.
            At(30, 60, 0, 3), At(60, 70, 0, 3),

            // A sniper on a ridge a kilometre off, and one far below the level.
            At(1000, 0, 60, 7), At(40, 0, -800, 7),
        ];
        MpLayout layout = ArenaLevel.Generated("igi1", "3", stood)!;

        Assert.Equal(5, layout.Spawns.Length);
        Assert.DoesNotContain(layout.Spawns, s => s.Position[1] > 50 * M);
        Assert.Equal(2, layout.Spawns.Count(s => s.Team == TeamRoster.Good));
        Assert.Equal(3, layout.Spawns.Count(s => s.Team == TeamRoster.Bad));
        Assert.True(layout.InBounds(new(50 * M, 0, 0)));
        Assert.False(layout.InBounds(new(1000 * M, 0, 60 * M)));
        Assert.False(layout.InBounds(new(40 * M, 0, -800 * M)));
        Assert.Null(ArenaLevel.Generated("igi1", "3", [At(0, 0, 0, 1), At(500, 0, 0, 1)]));
    }

    [Fact]
    public void A_point_with_a_box_counts_the_whole_room_and_reads_back_with_it()
    {
        // A site drawn as a long room: 20 m by 4 m, 3 m tall, its circle far smaller than its length.
        const double M = OpenIGI.Core.Numerics.WorldUnits.PerMetre;
        MpPoint site = new("A", MpPointKind.BombSite, [10 * M, 2 * M, 0], 2 * M, TeamRoster.Bad,
            new MpBox([0, 0, -0.5 * M], [20 * M, 4 * M, 3 * M]));
        MpLayout layout = new() { Title = "igi1", Map = "101", Spawns = [new MpSpawn([0, 0, 0])], Points = [site] };

        MpLayout read = MpLayout.Parse(layout.ToJson(), out string? problem)!;

        Assert.Null(problem);
        MpPoint back = Assert.Single(read.Points);
        Assert.NotNull(back.Box);
        Assert.True(back.Contains(new(19 * M, 1 * M, 0)));
        Assert.False(back.Contains(new(10 * M, 6 * M, 0)));
        Assert.False(back.Contains(new(10 * M, 2 * M, 4 * M)));
    }

    [Fact]
    public void A_point_without_a_box_is_its_circle_and_writes_no_box()
    {
        const double M = OpenIGI.Core.Numerics.WorldUnits.PerMetre;
        MpPoint zone = new("T", MpPointKind.BuyZone, [0, 0, 0], 5 * M, TeamRoster.Good);
        MpLayout layout = new() { Title = "igi1", Map = "1", Spawns = [new MpSpawn([0, 0, 0])], Points = [zone] };

        string json = layout.ToJson();

        Assert.DoesNotContain("\"box\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"at\"", json, StringComparison.Ordinal);
        Assert.True(zone.Contains(new(3 * M, 3 * M, 0)));
        Assert.False(zone.Contains(new(4 * M, 4 * M, 0)));
    }

    /// <summary>The editor reads a layout still being laid out, before its spawns, which the game would refuse to play.</summary>
    [Fact]
    public void A_draft_without_spawns_reads_for_the_editor_and_not_for_play()
    {
        const string Draft = """{ "format": 1, "name": "Valley", "spawns": [], "points": [{ "id": "A", "kind": "bombsite", "position": [1, 2, 3] }] }""";

        Assert.Null(MpLayout.Parse(Draft, out string? refused));
        Assert.Equal("no spawns", refused);
        MpLayout draft = Assert.IsType<MpLayout>(MpLayout.Parse(Draft, out string? problem, draft: true), exactMatch: true);
        Assert.Null(problem);
        Assert.Equal("A", Assert.Single(draft.Points).Id);
    }
}
