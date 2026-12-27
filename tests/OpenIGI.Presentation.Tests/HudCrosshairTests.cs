using OpenIGI.Game.Player;
using OpenIGI.Presentation.Hud.Remastered;
using OpenIGI.Presentation.Hud.Remastered.Widgets;
using OpenIGI.Presentation.Igi1.Hud;
using OpenIGI.UI;
using OpenIGI.UI.Layout;
using OpenIGI.UI.Skia;
using SkiaSharp;
using Xunit;

namespace OpenIGI.Presentation.Tests;

/// <summary>The remastered crosshair's motion and its size on the screen.</summary>
public sealed class HudCrosshairTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void AimedMarksDrawFourArmsAndOnlyThePlainCrosshairKeepsItsDot(bool kill, bool plain)
    {
        HudReactiveState reactive = new();
        HudModel model = new() { Show = HudParts.Crosshair, Aim = Aim(hits: 1, kills: kill ? 1 : 0) with { Sights = 1f } };
        reactive.Crosshair.Update(Aim() with { Sights = 1f }, 0f, 0f);
        reactive.Crosshair.Update(model.Aim, 0.1f, 0.1f);
        using SKSurface surface = SKSurface.Create(new SKImageInfo(96, 96, SKColorType.Rgba8888, SKAlphaType.Premul));
        surface.Canvas.Clear(SKColors.Transparent);
        using SkiaImageStore images = new();
        using SkiaFontCache fonts = new();
        using (SkiaUiRenderer renderer = new(surface.Canvas, images, fonts))
        {
            UiPainter painter = new(renderer, new LayoutContext(96, 96));
            HudTheme theme = Igi1HudTheme.Theme;
            float scale = 2f * HudTheme.DesignHeight / theme.AuthoredHeight;
            HudDrawContext context = new(null!, painter, theme, null!, null!, reactive, 96, 96, scale);
            if (plain)
            {
                HudReadouts.DrawCrosshair(context, model, 8f);
                HudCrosshair.DrawMarks(painter, 96, 96, 2f, reactive.Crosshair);
            }
            else
            {
                HudCrosshair.Draw(context, model, Frame(96));
            }

            renderer.Flush();
        }

        using SKImage image = surface.Snapshot();
        using SKBitmap bitmap = SKBitmap.FromImage(image);
        Assert.Equal(plain, bitmap.GetPixel(48, 48).Alpha > 0);
        foreach (int x in new[] { -1, 1 })
        {
            foreach (int y in new[] { -1, 1 })
            {
                Assert.Equal(0, bitmap.GetPixel(48 + (8 * x), 48 + (8 * y)).Alpha);
                SKColor stroke = bitmap.GetPixel(48 + (17 * x), 48 + (17 * y));
                Assert.True(stroke.Alpha > 100 && stroke.Red > 150);
                Assert.Equal(kill, stroke.Green < 100);
            }
        }
    }

    [Fact]
    public void AimingLeavesThePostClearAndANewHitReplacesThePreviousKill()
    {
        HudCrosshairState state = new();
        state.Update(Aim() with { Sights = 1f }, 0f, 0f);
        state.Update(Aim(hits: 1, kills: 1) with { Sights = 1f }, 0.1f, 0.1f);
        var kill = state.Marker(HudCrosshair.MarkInner, HudCrosshair.MarkOuter);
        Assert.True(kill.Inner >= 10f);
        Assert.Equal(1f, kill.Opacity);
        state.Update(Aim(hits: 2, kills: 1) with { Sights = 1f }, 0.2f, 0.1f);
        Assert.True(state.HitShowing);
        var hit = state.Marker(HudCrosshair.MarkInner, HudCrosshair.MarkOuter);
        Assert.Equal(kill.Inner, hit.Inner);
        Assert.True(kill.Outer > hit.Outer);
        state.Update(Aim(hits: 2, kills: 1) with { Sights = 1f }, 0.4f, 0.2f);
        Assert.InRange(state.Marker(HudCrosshair.MarkInner, HudCrosshair.MarkOuter).Opacity, 0.1f, 0.9f);
        state.Update(Aim(hits: 2, kills: 1), 0.5f, 0.1f);
        Assert.Equal(0f, state.Marker(HudCrosshair.MarkInner, HudCrosshair.MarkOuter).Opacity);
    }

    private static PlayerAimFeedback Aim(long shots = 0, int hits = 0, int kills = 0, bool enemy = false, float spread = 0.02f, bool head = false) =>
        new(CrosshairShape.Rifle, spread, enemy, shots, hits, kills, head, head);

    [Fact]
    public void Taking_a_weapon_in_hand_marks_nothing_and_starts_at_its_spread()
    {
        HudCrosshairState state = new();
        state.Update(Aim(shots: 40, hits: 9, kills: 3, spread: 0.03f), 1f, 0f);
        Assert.Equal(0f, state.Hit);
        Assert.Equal(0f, state.Kill);
        Assert.Equal(0.03f, state.Spread, 4);
    }

    /// <summary>
    /// A timed action hides the sight but not the tally: the frames between carry the real counts, and the sight coming back marks
    /// no kill of before. I.G.I. 2's display left those frames' aim empty, counts at nought, and the last kill flashed again.
    /// </summary>
    [Fact]
    public void Hiding_the_sight_for_an_action_marks_no_old_kill_when_it_returns()
    {
        HudCrosshairState state = new();
        state.Update(Aim(shots: 12, hits: 3, kills: 1), 0f, 0f);
        state.Update(Aim(shots: 12, hits: 3, kills: 1), 5f, 5f);
        state.Update(new PlayerAimFeedback(CrosshairShape.None, 0f, false, 12, 3, 1, false, false), 6f, 1f);
        state.Update(Aim(shots: 12, hits: 3, kills: 1), 9f, 3f);

        Assert.False(state.KillShowing);
        Assert.False(state.HitShowing);
    }

    [Fact]
    public void A_round_opens_it_and_it_settles_back()
    {
        HudCrosshairState state = new();
        state.Update(Aim(), 0f, 0f);
        state.Update(Aim(shots: 1), 1f / 30f, 1f / 30f);
        float open = state.Spread;
        Assert.True(open > 0.02f + (HudCrosshairState.KickPerShot * 0.5f));
        for (int frame = 2; frame < 60; frame++)
        {
            state.Update(Aim(shots: 1), frame / 30f, 1f / 30f);
        }

        Assert.InRange(state.Spread, 0.02f - 1e-3f, 0.02f + 1e-3f);
    }

    [Fact]
    public void A_hit_marks_briefly_and_a_kill_holds_longer_with_the_head_noted()
    {
        HudCrosshairState state = new();
        state.Update(Aim(), 0f, 0f);
        state.Update(Aim(hits: 1, head: true), 0.1f, 0.1f);
        Assert.Equal(1f, state.Hit);
        Assert.True(state.HitHead);
        state.Update(Aim(hits: 1), 0.1f + HudCrosshairState.HitSeconds, HudCrosshairState.HitSeconds);
        Assert.Equal(0f, state.Hit);

        state.Update(Aim(hits: 2, kills: 1), 1f, 0.1f);
        Assert.Equal(1f, state.Kill);
        state.Update(Aim(hits: 2, kills: 1), 1f + (HudCrosshairState.KillSeconds * 0.5f), 0.1f);
        Assert.InRange(state.Kill, 0.4f, 0.6f);
    }

    [Fact]
    public void A_kill_hides_the_hit_and_a_second_kill_punches_it_out_again()
    {
        HudCrosshairState state = new();
        state.Update(Aim(), 0f, 0f);
        state.Update(Aim(hits: 1), 0.1f, 0.1f);
        Assert.True(state.HitShowing);
        state.Update(Aim(hits: 2, kills: 1), 0.2f, 0.1f);
        Assert.False(state.HitShowing);
        Assert.True(state.KillShowing);
        Assert.Equal(HudCrosshairState.KillHeldScale, state.KillScale);

        state.Update(Aim(hits: 3, kills: 2), 0.4f, 0.2f);
        Assert.Equal(HudCrosshairState.KillPunchScale, state.KillScale, 3);
        state.Update(Aim(hits: 3, kills: 2), 0.4f + (HudCrosshairState.KillSeconds * 0.5f), 0.1f);
        Assert.InRange(state.KillScale, HudCrosshairState.KillHeldScale, HudCrosshairState.KillPunchScale);
        state.Update(Aim(hits: 3, kills: 2), 0.4f + HudCrosshairState.KillSeconds, 0.1f);
        Assert.False(state.KillShowing);
    }

    [Fact]
    public void Over_an_enemy_it_turns_and_turns_back()
    {
        HudCrosshairState state = new();
        state.Update(Aim(), 0f, 0f);
        for (int frame = 1; frame <= 30; frame++)
        {
            state.Update(Aim(enemy: true), frame / 30f, 1f / 30f);
        }

        Assert.True(state.Enemy > 0.95f);
        for (int frame = 31; frame <= 60; frame++)
        {
            state.Update(Aim(), frame / 30f, 1f / 30f);
        }

        Assert.True(state.Enemy < 0.05f);
    }

    private static HudFrame Frame(int width = 1920) => new(width, width * 9 / 16, 1, 0f, false, 0f, 0f)
    {
        Projector = new HudProjector(default, default, default, default, 1f, width, width * 9 / 16),
    };

    private static HudCrosshairState Settled(float spread, float rest, CrosshairShape shape = CrosshairShape.Rifle)
    {
        HudCrosshairState state = new();
        state.Update(new PlayerAimFeedback(shape, spread, false, 0, 0, 0, false, false) { RestSpreadRadians = rest }, 0f, 0f);
        return state;
    }

    /// <summary>
    /// Each gun rests at its own gap, a small share of its cone and never more than a head's width: the gap was half its whole
    /// cone, too wide to pick a head.
    /// </summary>
    [Fact]
    public void Each_gun_rests_at_its_own_tight_gap()
    {
        HudFrame frame = Frame();
        float steady = HudCrosshair.Opening(CrosshairShape.Rifle, Settled(0.005f, 0.005f), frame, 1f);
        float loose = HudCrosshair.Opening(CrosshairShape.Smg, Settled(0.01f, 0.01f, CrosshairShape.Smg), frame, 1f);
        Assert.Equal(HudCrosshair.SpreadPixels(0.005f, frame) * HudCrosshair.RestShare, steady, 3);
        Assert.True(loose > steady);
        Assert.Equal(HudCrosshair.MostRest, HudCrosshair.Opening(CrosshairShape.Smg, Settled(0.2f, 0.2f, CrosshairShape.Smg), frame, 1f), 3);
    }

    [Fact]
    public void A_bloom_opens_it_a_little_and_no_further_than_its_most()
    {
        HudFrame frame = Frame();
        float rest = HudCrosshair.Opening(CrosshairShape.Rifle, Settled(0.01f, 0.01f), frame, 1f);
        float small = HudCrosshair.Opening(CrosshairShape.Rifle, Settled(0.012f, 0.01f), frame, 1f) - rest;
        Assert.InRange(small, 0.1f, HudCrosshair.MostBloom);
        float wild = HudCrosshair.Opening(CrosshairShape.Rifle, Settled(0.5f, 0.01f), frame, 2f) - HudCrosshair.Opening(CrosshairShape.Rifle, Settled(0.01f, 0.01f), frame, 2f);
        Assert.Equal(HudCrosshair.MostBloom * 2f, wild, 3);
    }

    [Fact]
    public void A_shotgun_ring_shows_its_whole_cone_up_to_its_widest()
    {
        HudFrame frame = Frame();
        float ring = HudCrosshair.Opening(CrosshairShape.Shotgun, Settled(0.02f, 0.02f, CrosshairShape.Shotgun), frame, 1f);
        Assert.Equal(HudCrosshair.SpreadPixels(0.02f, frame) * HudCrosshair.SpreadShare, ring, 3);
        Assert.Equal(HudCrosshair.MostRing, HudCrosshair.Opening(CrosshairShape.Shotgun, Settled(0.4f, 0.4f, CrosshairShape.Shotgun), frame, 1f), 3);
    }

    [Theory]
    [InlineData(0.0, 1920, 1.0, 0.0)]
    [InlineData(0.02, 1920, 1.0, 19.2)]
    [InlineData(0.02, 3840, 1.0, 38.4)]
    [InlineData(0.02, 1920, 0.5, 38.4)]
    public void A_spread_lands_as_far_out_as_the_view_sees_it(double spread, int width, double tanX, double pixels)
    {
        HudFrame frame = new(width, width * 9 / 16, 1, 0f, false, 0f, 0f)
        {
            Projector = new HudProjector(default, default, default, default, (float)tanX, width, width * 9 / 16),
        };
        Assert.Equal(pixels, HudCrosshair.SpreadPixels((float)spread, frame), 0.2);
    }
}
