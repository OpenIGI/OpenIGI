using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.MapLogic;
using Xunit;

namespace OpenIGI.Game.Tests.MapLogic;

/// <summary>A break's pieces as Half-Life throws and moves them: how many, how they fall and settle, and how they go.</summary>
public sealed class MapShardsTests
{
    // A hundred units a metre, as the map-logic tests' levels have it: an inch is 2.54 units.
    private const double UnitsPerMetre = 100;
    private const double Inch = UnitsPerMetre * 0.0254;

    [Fact]
    public void A_vent_cover_throws_its_faces_area_over_432_square_inches_of_pieces_and_never_more_than_a_hundred()
    {
        MapShards shards = new();

        // 80 x 4 x 80 inches: (320 + 320 + 6400) / 432 = 16.
        Assert.Equal(16, shards.Burst(["piece"], default, new Vector3d(80, 4, 80) * Inch, default, MapShardKind.Metal, [], UnitsPerMetre));
        Assert.Equal(100, shards.Burst(["piece"], default, new Vector3d(1000, 1000, 1000) * Inch, default, MapShardKind.Metal, [], UnitsPerMetre));
        Assert.All(shards.Shards.Take(16), static s => Assert.True(Math.Abs(s.Position.X) <= 40 * Inch && Math.Abs(s.Position.Z) <= 40 * Inch));
    }

    [Fact]
    public void Pieces_fall_under_half_gravity_land_on_the_floor_lie_flat_and_still_then_fade_away_two_seconds_after_their_life()
    {
        Floor floor = new();
        MapShards shards = new();
        shards.Burst(["piece"], new Vector3d(0, 0, 40 * Inch), new Vector3d(40, 40, 4) * Inch, default, MapShardKind.Metal, ["cs_metal1"], UnitsPerMetre);
        List<string> heard = [];

        for (int tick = 0; tick < 30 * 3; tick++)
        {
            shards.Step(1.0 / 30, floor, (_, sound, volume, _) => heard.Add(sound));
        }

        // Three seconds on: every piece has come down onto the floor and lies there flat, unmoving.
        Assert.NotEmpty(shards.Shards);
        Assert.All(shards.Shards, static s =>
        {
            Assert.InRange(s.Position.Z, 0, 1);
            Assert.Equal(0, s.Angles.X, 6);
            Assert.Equal(0, s.Angles.Z, 6);
            Assert.Equal(s.PreviousPosition, s.Position);
        });

        // Life 2.5 to 3.5 seconds, then two seconds' fade: all gone by 5.5.
        for (int tick = 0; tick < 30 * 3; tick++)
        {
            shards.Step(1.0 / 30, floor);
        }

        Assert.Empty(shards.Shards);
        Assert.All(heard, static s => Assert.Equal("cs_metal1", s));
    }

    [Fact]
    public void Glass_pieces_show_at_half_and_the_level_starting_again_takes_every_piece_away()
    {
        MapShards shards = new();
        shards.Burst(["shard"], default, new Vector3d(48, 2, 48) * Inch, default, MapShardKind.Glass, [], UnitsPerMetre);

        Assert.All(shards.Shards, static s => Assert.Equal(128f / 255f, s.Opacity, 5));
        shards.Clear();
        Assert.Empty(shards.Shards);
    }

    // A level that is nothing but a floor at height nought.
    private sealed class Floor : IMapWorld
    {
        public double UnitsPerMetre => MapShardsTests.UnitsPerMetre;

        public IReadOnlyList<MapBody> Bodies => [];

        public void BeginTick()
        {
        }

        public void Damage(int body, float amount, MapDamageKind kind)
        {
        }

        public void Push(int body, Vector3d velocity)
        {
        }

        public bool Touches(GameTask owner, MapBody body) => false;

        public void Move(GameTask owner, Vector3d position, Matrix3f orientation)
        {
        }

        public void Remove(GameTask owner, bool shatters)
        {
        }

        public void Restore(GameTask owner)
        {
        }

        public bool Trace(Vector3d start, Vector3d finish, out Vector3d point, out Vector3d normal)
        {
            normal = new Vector3d(0, 0, 1);
            if (start.Z >= 0 && finish.Z < 0)
            {
                double t = start.Z / (start.Z - finish.Z);
                point = start + ((finish - start) * t);
                return true;
            }

            point = finish;
            return false;
        }
    }
}
