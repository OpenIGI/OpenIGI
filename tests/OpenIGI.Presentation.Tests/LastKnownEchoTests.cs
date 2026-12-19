using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.Multiplayer;
using OpenIGI.Presentation.Rendering;
using Xunit;

namespace OpenIGI.Presentation.Tests;

public sealed class LastKnownEchoTests
{
    private const int Metre = 4096;

    [Fact]
    public void The_copy_follows_the_player_as_long_behind_as_it_takes_to_lose_them()
    {
        LastKnownEcho echo = new();
        LastKnownState seen = new(Hunting: true, Known: true, default, AgeTicks: 0);
        ReplicatedHuman? posed = null;
        for (int tick = 0; tick < 40; tick++)
        {
            posed = echo.Tick(seen, Player(tick), null);
        }

        Assert.Equal(40 - LastKnownEcho.LostAfterTicks - 1, posed!.Value.Id);
        Assert.Null(echo.Look(0.0));
    }

    [Fact]
    public void Lost_near_where_the_copy_stands_it_holds_still_and_burns_in_in_its_own_colours()
    {
        LastKnownEcho echo = new();
        Vector3d copy = new(5 * Metre, 0, 0);
        Assert.NotNull(echo.Tick(new LastKnownState(true, true, copy, LastKnownEcho.LostAfterTicks - 1), Player(1), copy));

        Assert.Null(echo.Tick(new LastKnownState(true, true, copy, LastKnownEcho.LostAfterTicks), Player(2), copy));

        Assert.True(echo.Held);
        GhostLook first = echo.Look(10.0)!.Value;
        GhostLook later = echo.Look(10.2)!.Value;
        Assert.Equal(GhostPalette.LastKnown, first.Palette);
        Assert.True(later.Presence > first.Presence && later.Presence < 1f, "it did not burn in");
        echo.Look(10.4);
        Assert.Equal(1f, echo.Look(10.6)!.Value.Presence);
        Assert.Equal(0f, later.Glitch);
    }

    [Fact]
    public void A_place_far_from_where_the_copy_stands_is_not_shown()
    {
        LastKnownEcho echo = new();
        Vector3d copy = new(5 * Metre, 0, 0);
        Vector3d elsewhere = new(5 * Metre, (LastKnownEcho.HoldWithinMetres + 1.0) * Metre, 0);

        Assert.NotNull(echo.Tick(new LastKnownState(true, true, elsewhere, 40), Player(1), copy));

        Assert.False(echo.Held);
        Assert.Null(echo.Look(1.0));
    }

    [Fact]
    public void Calm_again_it_burns_out_unfollowed_then_follows_once_gone()
    {
        LastKnownEcho echo = new();
        Vector3d copy = default;
        echo.Tick(new LastKnownState(true, true, copy, 30), Player(1), copy);
        echo.Look(0.0);
        echo.Look(1.0);

        Assert.Null(echo.Tick(new LastKnownState(false, true, copy, 31), Player(2), copy));
        Assert.False(echo.Held);
        Assert.NotNull(echo.Look(1.05));
        Assert.Null(echo.Tick(new LastKnownState(false, true, copy, 32), Player(3), copy));

        Assert.Null(echo.Look(2.0));
        Assert.NotNull(echo.Tick(new LastKnownState(false, true, copy, 33), Player(4), copy));
    }

    private static ReplicatedHuman Player(int tick) =>
        new(tick, new Int3(tick, 0, 0), default, 0, 0, 0, 0, 0, 100, 0, default);
}
