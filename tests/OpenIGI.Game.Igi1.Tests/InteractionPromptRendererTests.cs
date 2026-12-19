using OpenIGI.Core.Graphics;
using OpenIGI.Presentation;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Numerics;
using OpenIGI.Rendering;
using Xunit;
using OpenIGI.Presentation.Hud.Remastered;
using OpenIGI.Presentation.Igi1.World;
using OpenIGI.Rendering.Headless;

namespace OpenIGI.Game.Igi1.Tests;

/// <summary>Measures the actual prompt geometry emitted by the remastered renderer.</summary>
public sealed class InteractionPromptRendererTests
{
    private const int Width = 1920;
    private const int Height = 1080;

    /// <summary>An eye at head height looking along +Y, the way the tests place their anchors.</summary>
    private static Camera3D Eye => new(new Vector3d(0.0, 0.0, 1.7), Camera3D.LookRotation(0f, 0f));

    /// <summary>An anchor two and a half metres ahead, which projects to the middle of the frame.</summary>
    private static Vector3d Ahead => new(0.0, 2.5, 1.7);

    [Theory]
    [InlineData(0, 2.5, 1.7)]
    [InlineData(20, 1, 15)]
    [InlineData(-20, 1, -24)]
    [InlineData(0, -2.5, 1.7)]
    [InlineData(0, 0, 1.7)]
    public void AValidOfferKeepsItsEntireStripOnScreen(double x, double y, double z)
    {
        var offer = View(new Vector3d(x, y, z)) with
        {
            KeyLabel = "SPACE", Title = "Climb Ladder", Detail = "Locked \u00B7 Hold 3s", Progress = .6f,
        };
        foreach ((int w, int h) in new[] { (640, 480), (1280, 720), (2560, 1080), (720, 1280) })
        {
            (float left, float right, float top, float bottom) = Bounds(Draw(offer, w, h));
            Assert.InRange(left, 0f, w);
            Assert.InRange(right, left + 1, w);
            Assert.InRange(top, h * .5f, h);
            Assert.InRange(bottom, top + 1, h);
        }
    }

    [Fact]
    public void ObjectPromptsStayAtBottomCentreAsTargetsMove()
    {
        var centre = Bounds(Draw(View(Ahead)));
        Assert.InRange((centre.Left + centre.Right) * .5f, 958f, 962f);
        Assert.True(centre.Top > Height * .80f);
        Assert.Equal(centre, Bounds(Draw(View(new Vector3d(-1, 2.5, 1.7)))));
        Assert.Equal(centre, Bounds(Draw(View(new Vector3d(1, 2.5, 1.7)))));
    }

    [Fact]
    public void TheBadgeIsTheSameFigureAtEveryOpacity()
    {
        RecordingGraphicsDevice solid = Draw(Badge(Ahead));
        RecordingGraphicsDevice half = Draw(Badge(Ahead) with { Opacity = 0.5f });

        // Identical geometry, only dimmer. A badge assembled from filled shapes that cover each other
        // does not have this property: scale every layer's alpha by the fade and the face stops
        // covering the rim, which shows through as a lighter middle with a seam across it.
        Assert.Equal(
            solid.Draws.Sum(static draw => draw.QuadCount),
            half.Draws.Sum(static draw => draw.QuadCount));
        Assert.Equal(Bounds(solid), Bounds(half));

        float solidPeak = solid.Draws.SelectMany(static draw => draw.Vertices).Max(static v => (float)v.Color.A);
        float halfPeak = half.Draws.SelectMany(static draw => draw.Vertices).Max(static v => (float)v.Color.A);
        Assert.InRange(halfPeak, solidPeak * 0.45f, solidPeak * 0.55f);
    }

    [Fact]
    public void NothingIsDrawnWhileTheMarkerIsFadedOut()
    {
        RecordingGraphicsDevice device = Draw(View(Ahead) with { Opacity = 0f });

        Assert.Empty(device.Draws);
    }

    [Fact]
    public void TheHoldMeterGrowsWithTheProgressItReports()
    {
        int none = QuadCount(View(Ahead));
        int quarter = QuadCount(View(Ahead) with { Progress = 0.25f });
        int half = QuadCount(View(Ahead) with { Progress = 0.5f });
        int full = QuadCount(View(Ahead) with { Progress = 1f });

        Assert.True(quarter > none);
        Assert.True(half > quarter);
        Assert.True(full > half);
    }

    [Fact]
    public void DoorLabelsStayTheSameSizeAsTheCameraApproaches()
    {
        Assert.Equal(Bounds(Draw(View(Ahead))), Bounds(Draw(View(new Vector3d(0, 0.02, 1.7)))));
        Assert.Equal(Bounds(Draw(View(Ahead))), Bounds(Draw(View(new Vector3d(0, 12, 1.7)))));
    }

    [Fact]
    public void FightWindowsStayFixedEvenBehindTheCameraAndDrainWithoutMovingTheKey()
    {
        RecordingGraphicsDevice full = DrawFight(1f, Ahead);
        RecordingGraphicsDevice half = DrawFight(.5f, new Vector3d(0, -3, 10));
        RecordingGraphicsDevice empty = DrawFight(0f, new Vector3d(100, 1, -100));
        Assert.Equal(Bounds(full), Bounds(half));
        Assert.Equal(Bounds(full), Bounds(empty));
        Assert.True(full.Draws.Sum(d => d.QuadCount) > half.Draws.Sum(d => d.QuadCount));
        Assert.True(half.Draws.Sum(d => d.QuadCount) > empty.Draws.Sum(d => d.QuadCount));
        Assert.True(Bounds(full).Top > Height * .80f);
    }

    [Fact]
    public void AZeroSizedFramebufferDrawsNothingAndThrowsNothing()
    {
        Assert.Empty(Draw(View(Ahead), width: 0, height: 0).Draws);
    }

    private static InteractionPromptView View(Vector3d anchorMetres) => new(
        anchorMetres,
        Opacity: 1f,
        Pop: 1f,
        KeyLabel: "E",
        Title: "Open Door",
        Detail: string.Empty,
        Progress: null);

    /// <summary>The same marker with no name beside it, so every quad drawn belongs to the badge.</summary>
    private static InteractionPromptView Badge(Vector3d anchorMetres) =>
        View(anchorMetres) with { Title = string.Empty };

    private static RecordingGraphicsDevice Draw(
        in InteractionPromptView view,
        int width = Width,
        int height = Height)
    {
        RecordingGraphicsDevice device = new();
        using RemasteredHudRenderer renderer = new(device, NullLogger.Instance, OpenIGI.Presentation.Igi1.Hud.Igi1HudTheme.Theme);
        Assert.True(renderer.Load());
        SpriteBatch batch = new(device);

        device.Set2DProjection(Math.Max(1, width), Math.Max(1, height));
        batch.Begin();
        renderer.DrawInteractionPrompt(batch, view, Eye, 1f, 16f / 9f, width, height);
        batch.End();
        return device;
    }

    // A fight's window, with no name beside it, the given share of its time left.
    private static RecordingGraphicsDevice DrawFight(float timeLeft, Vector3d anchor)
    {
        RecordingGraphicsDevice device = new();
        using RemasteredHudRenderer renderer = new(device, NullLogger.Instance, OpenIGI.Presentation.Igi1.Hud.Igi1HudTheme.Theme);
        Assert.True(renderer.Load());
        SpriteBatch batch = new(device);
        device.Set2DProjection(Width, Height);
        batch.Begin();
        renderer.DrawCloseCombatPrompt(
            batch,
            new CloseCombatPromptView(anchor, 1f, 1f, [new CloseCombatPromptRowView("W", "Strike", Game.CloseCombat.CloseCombatPress.Timed, timeLeft)], Seconds: 0f),
            Eye,
            1f,
            16f / 9f,
            Width,
            Height);
        batch.End();
        return device;
    }

    private static int QuadCount(in InteractionPromptView view) =>
        Draw(view).Draws.Sum(static draw => draw.QuadCount);

    private static (float Left, float Right, float Top, float Bottom) Bounds(RecordingGraphicsDevice device)
    {
        float left = float.PositiveInfinity;
        float right = float.NegativeInfinity;
        float top = float.PositiveInfinity;
        float bottom = float.NegativeInfinity;
        foreach (RecordingGraphicsDevice.DrawCall draw in device.Draws)
        {
            foreach (Vertex2D vertex in draw.Vertices)
            {
                left = MathF.Min(left, vertex.X);
                right = MathF.Max(right, vertex.X);
                top = MathF.Min(top, vertex.Y);
                bottom = MathF.Max(bottom, vertex.Y);
            }
        }

        Assert.True(float.IsFinite(left), "nothing was drawn");
        return (left, right, top, bottom);
    }

}
