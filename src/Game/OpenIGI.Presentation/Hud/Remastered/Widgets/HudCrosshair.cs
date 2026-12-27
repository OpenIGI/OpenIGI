using OpenIGI.Core.Graphics;
using OpenIGI.Game.Player;
using OpenIGI.Rendering;
using OpenIGI.UI;
using OpenIGI.UI.Layout;

namespace OpenIGI.Presentation.Hud.Remastered.Widgets;

/// <summary>
/// The remastered crosshair: a few short white ticks that sit where the weapon's rounds may land and close in as its aim
/// steadies -- three for most guns, left, right and below, with no centre point while aiming; a circle for a shotgun; three with
/// four small diagonals near the centre for a scoped rifle fired from the hip; a faint point for a knife. A hit shows a small cross
/// that blinks off; a kill a larger red one that holds, punching out again if another kill lands while it shows. <b>Not
/// retail.</b>
/// </summary>
/// <remarks>
/// Each weapon rests at its own gap, a small share of its settled cone as the view sees it, so a steady rifle sits tighter than
/// a submachine gun yet every one still frames the point it aims at closely enough to pick a head. The ticks open beyond that
/// only by the spread's bloom above the weapon's rest (a burst, movement, the rounds' kick), a share of it and no more than a
/// little, and close again as it settles. The shotgun's ring is the exception: it shows the pellets' whole cone. The drawing is
/// this port's own.
/// </remarks>
public static class HudCrosshair
{
    /// <summary>A tick's length, in design pixels.</summary>
    public const float TickLength = 4f;

    /// <summary>The least a tick stands from the centre, in design pixels, so a perfectly steady aim still reads as three ticks.</summary>
    public const float LeastOffset = 2f;

    /// <summary>How far the ticks stand out for the weapon's settled cone: a small share of it as the view sees it.</summary>
    public const float RestShare = 0.2f;

    /// <summary>The most a weapon's settled cone puts the ticks out, in design pixels, so the widest still frames a head.</summary>
    public const float MostRest = 8f;

    /// <summary>How far the ticks open for the spread's bloom above the weapon's rest: a share of the projected bloom.</summary>
    public const float BloomShare = 0.35f;

    /// <summary>The most the ticks open beyond their rest, in design pixels, so a weapon at its wildest still frames the aim.</summary>
    public const float MostBloom = 10f;

    /// <summary>How wide the shotgun's ring is drawn: half its pellets' projected cone.</summary>
    public const float SpreadShare = 0.5f;

    /// <summary>The widest the shotgun's ring is drawn, in design pixels.</summary>
    public const float MostRing = 24f;

    /// <summary>A hit or kill cross at full scale: from this far out of the centre, in design pixels.</summary>
    public const float MarkInner = 5f;

    /// <summary>A hit or kill cross at full scale: to this far out, in design pixels.</summary>
    public const float MarkOuter = 12f;

    private static readonly Bgra32 White = Bgra32.FromRgba(255, 255, 255, 235);
    private static readonly Bgra32 KillInk = Bgra32.FromRgba(232, 48, 40, 255);
    private static readonly Bgra32 Edge = Bgra32.FromRgba(0, 0, 0, 90);

    // The colours a player may pick (r_crosshair_color), in its order.
    private static readonly Bgra32[] Colours =
    [
        Bgra32.FromRgb(255, 255, 255),
        Bgra32.FromRgb(80, 255, 120),
        Bgra32.FromRgb(255, 235, 60),
        Bgra32.FromRgb(70, 230, 255),
        Bgra32.FromRgb(255, 90, 230),
        Bgra32.FromRgb(255, 70, 60),
        Bgra32.FromRgb(232, 163, 61),
    ];

    // The three ticks' directions: left, right and below (the screen's y runs down).
    private static readonly (float X, float Y)[] Ticks = [(-1f, 0f), (1f, 0f), (0f, 1f)];

    // The hip-fired scoped rifle's diagonals, a share of the ticks' offset in each axis.
    private static readonly (float X, float Y)[] Diagonals = [(-0.3f, 0.3f), (0.3f, 0.3f), (0.3f, -0.3f), (-0.3f, -0.3f)];

    /// <summary>How far from the centre a cone of rounds lands on the screen, in pixels.</summary>
    /// <param name="spreadRadians">The cone's half-angle.</param>
    /// <param name="frame">The frame, whose projector gives the view's width; without one, a quarter-turn view.</param>
    /// <returns>The radius.</returns>
    public static float SpreadPixels(float spreadRadians, in HudFrame frame)
    {
        float tanHalf = frame.Projector is { TanX: > 0f } view ? view.TanX : 1f;
        return MathF.Tan(Math.Clamp(spreadRadians, 0f, 1.2f)) / tanHalf * frame.Width * 0.5f;
    }

    /// <summary>Draws the crosshair, when the frame shows one and the weapon in hand has one.</summary>
    /// <param name="context">The frame's drawing.</param>
    /// <param name="model">The frame's model.</param>
    /// <param name="frame">The frame.</param>
    public static void Draw(HudDrawContext context, HudModel model, in HudFrame frame)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(model);
        HudCrosshairState state = context.Reactive.Crosshair;
        CrosshairShape shape = model.Aim.Shape;
        if ((model.Show & HudParts.Crosshair) == 0 || shape == CrosshairShape.None || !HudCVars.Crosshair.Value)
        {
            return;
        }

        UiPainter painter = context.Painter;
        UiVec2 c = new(context.Width * 0.5f, context.Height * 0.5f);
        float u = MathF.Max(0.75f, context.Px(1f));

        // The hip ticks give way to a fine aiming point. The scope has its own reticle.
        float hip = 1f - Math.Clamp(model.Aim.Sights, 0f, 1f);
        CrosshairStyle style = CrosshairStyle.Current;
        if (hip > 0.01f)
        {
            Paint(painter, c, u, shape, Opening(shape, state, frame, u), style with { Ink = HudDrawContext.Fade(style.Ink, hip) });
        }

        if (hip < 0.99f && shape != CrosshairShape.Sniper)
        {
            float radius = MathF.Max(1f, u);
            painter.FillRect(new UiRect(c.X - radius - 1f, c.Y - radius - 1f, (radius * 2f) + 2f, (radius * 2f) + 2f), HudDrawContext.Fade(Edge, 1f - hip));
            painter.FillRect(new UiRect(c.X - radius, c.Y - radius, radius * 2f, radius * 2f), HudDrawContext.Fade(style.Ink, 1f - hip));
        }

        if (HudCVars.ShowsHitMarkers)
        {
            Marks(painter, c, u, MathF.Max(1.1f, 1.25f * u), state);
        }
    }

    /// <summary>How far the crosshair opens beyond its least, in pixels: the shotgun's ring by its whole cone, else the weapon's own rest and its bloom.</summary>
    /// <param name="shape">The weapon's kind of crosshair.</param>
    /// <param name="state">The crosshair's state.</param>
    /// <param name="frame">The frame, whose projector gives the view's width.</param>
    /// <param name="u">One design pixel, in screen pixels.</param>
    /// <returns>The opening, for <see cref="Paint"/>.</returns>
    public static float Opening(CrosshairShape shape, HudCrosshairState state, in HudFrame frame, float u)
    {
        ArgumentNullException.ThrowIfNull(state);
        return shape == CrosshairShape.Shotgun
            ? MathF.Min(MostRing * u, SpreadPixels(state.Spread, frame) * SpreadShare)
            : MathF.Min(MostRest * u, SpreadPixels(state.RestSpread, frame) * RestShare)
                + MathF.Min(MostBloom * u, SpreadPixels(state.Bloom, frame) * BloomShare);
    }

    /// <summary>Draws the crosshair for a weapon's shape in a style, about a point: what <see cref="Draw"/> draws.</summary>
    /// <param name="painter">The painter.</param>
    /// <param name="c">The centre.</param>
    /// <param name="u">One design pixel, in screen pixels.</param>
    /// <param name="shape">The weapon's kind of crosshair.</param>
    /// <param name="spread">How far the ticks stand beyond their least, in pixels (<see cref="Opening"/>); a shotgun's ring's radius.</param>
    /// <param name="style">How the player has it look.</param>
    public static void Paint(UiPainter painter, UiVec2 c, float u, CrosshairShape shape, float spread, CrosshairStyle style)
    {
        ArgumentNullException.ThrowIfNull(painter);
        ArgumentNullException.ThrowIfNull(style);
        Bgra32 ink = style.Ink;
        Bgra32 edge = style.Outline ? HudDrawContext.Fade(Edge, ink.A / 255f) : default;
        float width = MathF.Max(1.1f, 1.25f * u) * style.Thickness;
        float tick = TickLength * u * style.Size;
        float opening = shape == CrosshairShape.Shotgun ? MathF.Max(spread, LeastOffset * u) : (LeastOffset * u) + spread;
        float offset = (style.Dynamic ? opening : LeastOffset * u * 1.6f) + (style.Gap * u);
        switch (shape)
        {
            case CrosshairShape.Shotgun:
                Ring(painter, c, offset, MathF.Max(1f, width * 0.8f), ink, edge);
                break;
            case CrosshairShape.Melee:
                Point(painter, c, width * 0.75f, HudDrawContext.Fade(ink, 0.5f), edge);
                return;
            case CrosshairShape.Sniper:
                ThreeTicks(painter, c, offset, tick, width, ink, edge);
                foreach ((float x, float y) in Diagonals)
                {
                    // A short tick on the diagonal, running outward from its place.
                    UiVec2 at = new(c.X + (x * offset), c.Y + (y * offset));
                    float reach = tick * 0.5f * 0.70710678f;
                    Stroke(painter, at, new UiVec2(at.X + (MathF.Sign(x) * reach), at.Y + (MathF.Sign(y) * reach)), width, ink, edge);
                }

                break;
            default:
                ThreeTicks(painter, c, offset, tick, width, ink, edge);
                break;
        }

        if (style.Dot)
        {
            Point(painter, c, MathF.Max(1f, width * 0.7f), ink, edge);
        }
    }

    /// <summary>Draws the hit and kill marks alone, at the screen's centre, for a display whose crosshair is another's.</summary>
    /// <param name="painter">The painter.</param>
    /// <param name="width">The screen's width, in pixels.</param>
    /// <param name="height">The screen's height, in pixels.</param>
    /// <param name="designPixel">One design pixel, in screen pixels.</param>
    /// <param name="state">The crosshair's state, which times the marks.</param>
    /// <remarks>
    /// The same marks the remastered crosshair draws (<see cref="HudCVars.ShowsHitMarkers"/>): the original's crosshair, and the
    /// remastered display's plain one, mark a hit and a kill as it does.
    /// </remarks>
    public static void DrawMarks(UiPainter painter, float width, float height, float designPixel, HudCrosshairState state)
    {
        ArgumentNullException.ThrowIfNull(painter);
        ArgumentNullException.ThrowIfNull(state);
        if (!HudCVars.ShowsHitMarkers)
        {
            return;
        }

        UiVec2 c = new(width * 0.5f, height * 0.5f);
        float u = MathF.Max(0.75f, designPixel);
        Marks(painter, c, u, MathF.Max(1.1f, 1.25f * u), state);
    }

    // A kill's red cross, held and punched on a repeat; else a hit's small white one, blinking off.
    private static void Marks(UiPainter painter, UiVec2 c, float u, float width, HudCrosshairState state)
    {
        if (state.KillShowing || state.HitShowing)
        {
            (float inner, float outer, float opacity) = state.Marker(MarkInner, MarkOuter);
            Bgra32 ink = HudDrawContext.Fade(state.KillShowing ? KillInk : White, opacity);
            XMark(painter, c, inner * u, outer * u, state.KillShowing ? width * 1.3f : width, ink);
        }
    }

    // Left, right and below, each running out from the offset.
    private static void ThreeTicks(UiPainter painter, UiVec2 c, float offset, float length, float width, Bgra32 ink, Bgra32 edge)
    {
        foreach ((float x, float y) in Ticks)
        {
            Stroke(painter, new UiVec2(c.X + (x * offset), c.Y + (y * offset)), new UiVec2(c.X + (x * (offset + length)), c.Y + (y * (offset + length))), width, ink, edge);
        }
    }

    // Four strokes on the diagonals, from one radius to another.
    private static void XMark(UiPainter painter, UiVec2 c, float inner, float outer, float width, Bgra32 ink)
    {
        const float Diagonal = 0.70710678f;
        for (int corner = 0; corner < 4; corner++)
        {
            float x = (corner & 1) == 0 ? Diagonal : -Diagonal;
            float y = corner < 2 ? Diagonal : -Diagonal;
            Stroke(painter, new UiVec2(c.X + (x * inner), c.Y + (y * inner)), new UiVec2(c.X + (x * outer), c.Y + (y * outer)), width, ink, HudDrawContext.Fade(Edge, ink.A / 255f));
        }
    }

    // A stroke over its faint dark edge, where it has one.
    private static void Stroke(UiPainter painter, UiVec2 from, UiVec2 to, float width, Bgra32 ink, Bgra32 edge)
    {
        if (edge.A > 0)
        {
            painter.StrokeSoft(from, to, width + 1.5f, edge);
        }

        painter.StrokeSoft(from, to, width, ink);
    }

    // A circle over its faint dark edge, where it has one.
    private static void Ring(UiPainter painter, UiVec2 c, float radius, float width, Bgra32 ink, Bgra32 edge)
    {
        float half = width * 0.5f;
        if (edge.A > 0)
        {
            painter.FillArc(c, MathF.Max(0f, radius - half - 0.75f), radius + half + 0.75f, 0f, MathF.Tau, edge);
        }

        painter.FillArc(c, MathF.Max(0f, radius - half), radius + half, 0f, MathF.Tau, ink);
    }

    // A small soft square: the knife's point, or the crosshair's centre dot.
    private static void Point(UiPainter painter, UiVec2 c, float half, Bgra32 ink, Bgra32 edge)
    {
        if (edge.A > 0)
        {
            painter.StrokeSoft(new UiVec2(c.X - half - 0.75f, c.Y), new UiVec2(c.X + half + 0.75f, c.Y), (half * 2f) + 1.5f, edge);
        }

        painter.StrokeSoft(new UiVec2(c.X - half, c.Y), new UiVec2(c.X + half, c.Y), half * 2f, ink);
    }

    /// <summary>A colour of the crosshair's, by its place (<see cref="HudCVars.CrosshairColour"/>).</summary>
    /// <param name="index">The place.</param>
    /// <returns>The colour.</returns>
    public static Bgra32 ColourAt(int index) => Colours[Math.Clamp(index, 0, Colours.Length - 1)];
}
