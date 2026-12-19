using OpenIGI.Core.Graphics;
using OpenIGI.UI;
using OpenIGI.UI.Drawing;
using OpenIGI.UI.Layout;

namespace OpenIGI.Presentation.Hud.Remastered.Widgets;

/// <summary>
/// One soldier's threat meter round the crosshair: a fine crescent the way he is, tapering to hairlines at its ends and rising in
/// its middle into a low peak that points out at him. It fills from the peak outward in steps as he grows sure; the peak lights
/// as he nears seeing the player, and once he has them the crescent burns and breathes. Becoming detected swells it a moment;
/// becoming engaged throws a thin wave out from it towards him. Flat and fine, lit rather than outlined. <b>Not retail.</b>
/// </summary>
internal static class HudThreatBlade
{
    // Where the crescents stand round the crosshair, as a share of the screen's shorter side, and how far round each reaches.
    private const float RingShare = 0.27f;
    private const float HalfSpan = 0.34f;

    // How thick a crescent is at its middle, and how high and wide its peak stands off it (design pixels).
    private const float Thickness = 3.2f;
    private const float PeakHeight = 12f;
    private const float PeakHalfWidth = 17f;

    // How sure he must be before the peak starts to light, and how fast it breathes once he has the player (a second).
    private const float TipFrom = 0.45f;
    private const float BreathsPerSecond = 1.6f;

    // How much a pulse swells the crescent, and how far a flash's wave travels out (design pixels).
    private const float PulseSwell = 0.7f;
    private const float FlashReach = 40f;

    // How many points each side of the peak is curved through.
    private const int PeakSteps = 6;

    private static readonly Bgra32 Shade = Bgra32.FromRgba(0, 0, 0, 255);

    /// <summary>Draws one soldier's crescent.</summary>
    /// <param name="context">The frame's drawing.</param>
    /// <param name="detection">The threat display's reading, which times the crescent's pulse and flash.</param>
    /// <param name="track">The soldier's crescent.</param>
    /// <param name="colour">His tier's colour.</param>
    /// <param name="appear">How much of it shows.</param>
    public static void Draw(HudDrawContext context, HudDetection detection, HudThreatTrack track, Bgra32 colour, float appear)
    {
        if (appear <= 0.01f)
        {
            return;
        }

        UiPainter painter = context.Painter;
        UiVec2 centre = new(context.Width * 0.5f, context.Height * 0.5f);
        float ring = MathF.Min(context.Width, context.Height) * RingShare;
        float pulse = detection.Pulse(track);
        float thick = context.Px(Thickness) * (1f + (PulseSwell * pulse));
        float sure = track.Shown;
        bool hasThem = track.HasThem;
        float breath = hasThem ? 0.88f + (0.12f * MathF.Cos(context.Seconds * MathF.Tau * BreathsPerSecond)) : 1f;
        float lit = hasThem ? 1f : sure;
        float bright = MathF.Max(breath, pulse);
        float bearing = track.Bearing;

        // A soft dark bed just under it, so it reads over a bright sky, and the whole crescent faint as its track.
        painter.FillTaperedArc(centre, ring - context.Px(1f), thick + context.Px(2f), bearing, HalfSpan, HudDrawContext.Fade(Shade, 0.18f * appear));
        painter.FillTaperedArc(centre, ring, thick, bearing, HalfSpan, HudDrawContext.Fade(colour, 0.16f * appear));

        // As much as he is sure, from the peak out, its leading ends soft; a faint bloom once he has the player or as it swells.
        if (lit > 0f)
        {
            float glow = (hasThem ? 0.14f : 0f) + (0.3f * pulse);
            if (glow > 0f)
            {
                painter.FillTaperedArc(
                    centre, ring - context.Px(3f), thick + context.Px(6f), bearing, HalfSpan * 1.04f,
                    HudDrawContext.Fade(colour, glow * bright * appear), lit, 0.6f, UiBlend.Additive);
            }

            painter.FillTaperedArc(
                centre, ring, thick, bearing, HalfSpan, HudDrawContext.Fade(colour, (0.7f + (0.3f * lit)) * bright * appear), lit, lit < 1f ? 0.25f : 0f);
        }

        // Engaged: a hairline of its shape thrown out towards him, fading as it goes.
        float flash = detection.Flash(track);
        if (flash > 0f)
        {
            float wave = 1f - ((1f - flash) * (1f - flash));
            painter.FillTaperedArc(
                centre, ring + (context.Px(FlashReach) * wave), context.Px(2f), bearing, HalfSpan * (1f + (0.2f * wave)),
                HudDrawContext.Fade(colour, 0.8f * (1f - flash) * appear), 1f, 0f, UiBlend.Additive);
        }

        // The peak: faint until he is near sure, then lit; breathing once he has the player.
        float tip = hasThem ? 1f : Math.Clamp((sure - TipFrom) / (1f - TipFrom), 0f, 1f);
        float height = context.Px(PeakHeight) * (1f + (0.3f * pulse));
        DrawPeak(context, centre, ring, ring + thick, height, bearing, HudDrawContext.Fade(colour, (0.2f + (0.8f * tip)) * bright * appear));
    }

    // The peak: the crescent's outer edge rising to a point at its middle, its sides curving in as they climb, so it grows out of
    // the crescent rather than sitting on it. A fan from the middle of its foot, which every point of it can see.
    private static void DrawPeak(HudDrawContext context, UiVec2 centre, float foot, float edge, float height, float bearing, Bgra32 colour)
    {
        float half = context.Px(PeakHalfWidth) / edge;
        Span<UiVec2> peak = stackalloc UiVec2[(2 * PeakSteps) + 2];
        peak[0] = Around(centre, foot, bearing);
        for (int i = 0; i <= PeakSteps; i++)
        {
            float s = i / (float)PeakSteps;
            float radius = edge + (height * s * s);
            peak[1 + i] = Around(centre, radius, bearing - (half * (1f - s)));
            peak[(2 * PeakSteps) + 1 - i] = Around(centre, radius, bearing + (half * (1f - s)));
        }

        context.Painter.FillPolygon(peak, colour);
    }

    // A point at a distance from the centre, the way an angle clockwise from straight up points.
    private static UiVec2 Around(UiVec2 centre, float radius, float angle) =>
        new(centre.X + (MathF.Sin(angle) * radius), centre.Y - (MathF.Cos(angle) * radius));
}
