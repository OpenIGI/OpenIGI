using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai;
using OpenIGI.UI;
using OpenIGI.UI.Layout;

namespace OpenIGI.Presentation.Hud.Remastered.Widgets;

/// <summary>
/// Who is onto the player and how far: an arc round the crosshair the way each one is, filling as he grows sure; over each one's
/// head a question mark while he wonders or searches and a bang once he has the player; and where they last knew the player to
/// be, a ghost that fades. <b>Not retail.</b>
/// </summary>
/// <remarks>
/// Colours follow the alert banner's: pale while a soldier only notices, yellow while suspicious, amber while searching, the
/// theme's danger once detected. Drawn while the remastered display shows threats (<c>r_hud_threat</c>).
/// </remarks>
public static class HudThreatMarks
{
    // The arcs: how far round the crosshair they stand, as a share of the screen's shorter side, and how wide each is.
    private const float RingShare = 0.2f;
    private const float ArcHalfWidth = 0.2f;

    // How long the last known place shows, in seconds, and the least a soldier must notice before his head is marked.
    private const float GhostSeconds = 10f;
    private const float MarkFrom = 0.15f;

    private static readonly Bgra32 Pale = Bgra32.FromRgba(236, 240, 245, 255);
    private static readonly Bgra32 Yellow = Bgra32.FromRgba(255, 220, 80, 255);
    private static readonly Bgra32 Amber = Bgra32.FromRgba(255, 170, 60, 255);

    /// <summary>Draws the arcs, the marks over heads and the last known place.</summary>
    /// <param name="context">The frame's drawing.</param>
    /// <param name="model">The frame's model.</param>
    /// <param name="projector">The player's view, for what is marked in the level; <see langword="null"/> draws the arcs alone.</param>
    public static void Draw(HudDrawContext context, HudModel model, HudProjector? projector)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(model);
        if ((model.Show & HudParts.Crosshair) == 0 && (model.Show & HudParts.Status) == 0)
        {
            return;
        }

        float appear = context.Reactive.Appear;
        UiVec2 centre = new(context.Width * 0.5f, context.Height * 0.5f);
        float ring = MathF.Min(context.Width, context.Height) * RingShare;
        float thick = context.Px(5f);
        foreach (HudThreat threat in model.Threats)
        {
            if (threat.Awareness <= 0f)
            {
                continue;
            }

            // A dim track the full width, and over it as much as he is sure, from its middle out.
            Bgra32 colour = ColourOf(threat.Tier, context.Palette.Danger);
            float from = threat.Bearing - ArcHalfWidth, to = threat.Bearing + ArcHalfWidth;
            context.Painter.FillArc(centre, ring, ring + thick, from, to, HudDrawContext.Fade(colour, 0.22f * appear));
            float half = ArcHalfWidth * Math.Clamp(threat.Awareness, 0f, 1f);
            context.Painter.FillArc(
                centre,
                ring - context.Px(1f),
                ring + thick + context.Px(1f),
                threat.Bearing - half,
                threat.Bearing + half,
                HudDrawContext.Fade(colour, (0.45f + (0.55f * threat.Awareness)) * appear));

            if (projector is { } view && threat.Mark is { } over && threat.Awareness >= MarkFrom)
            {
                DrawHeadMark(context, view, over, threat, colour, appear);
            }
        }

        if (projector is { } seen && model.LastKnown is { } known && model.LastKnownSeconds < GhostSeconds
            && model.AlertStatus is PlayerAlertStatus.Searching or PlayerAlertStatus.Alarm)
        {
            DrawGhost(context, seen, known, 1f - (model.LastKnownSeconds / GhostSeconds), appear);
        }
    }

    /// <summary>Gets the colour a soldier's tier is shown in.</summary>
    /// <param name="tier">His tier, in the alert's words.</param>
    /// <param name="danger">The theme's danger colour.</param>
    /// <returns>The colour.</returns>
    public static Bgra32 ColourOf(PlayerAlertStatus tier, Bgra32 danger) => tier switch
    {
        PlayerAlertStatus.Suspicious => Yellow,
        PlayerAlertStatus.Searching => Amber,
        PlayerAlertStatus.Detected or PlayerAlertStatus.Alarm => danger,
        _ => Pale,
    };

    /// <summary>Gets the mark drawn over a soldier's head: a question while he wonders or searches, a bang once he has the player.</summary>
    /// <param name="tier">His tier, in the alert's words.</param>
    /// <returns>The mark.</returns>
    public static string MarkOf(PlayerAlertStatus tier) => tier is PlayerAlertStatus.Detected or PlayerAlertStatus.Alarm ? "!" : "?";

    private static void DrawHeadMark(HudDrawContext context, in HudProjector projector, Vector3d over, in HudThreat threat, Bgra32 colour, float appear)
    {
        if (!projector.TryProject(over, out UiVec2 at) || at.X < 0f || at.X > context.Width || at.Y < 0f || at.Y > context.Height)
        {
            return;
        }

        // Only noticing, the mark is faint and grows with him; once he wonders it stands whole.
        string mark = MarkOf(threat.Tier);
        float strength = threat.Tier == PlayerAlertStatus.None ? threat.Awareness : 1f;
        float size = context.Px(18f) * (0.8f + (0.2f * strength));
        float width = UiPainter.MeasureLabel(context.Fonts.Name, mark, size, 0f);
        UiVec2 corner = new(at.X - (width * 0.5f), at.Y - size);
        context.Painter.DrawLabel(context.Fonts.Name, mark, new UiVec2(corner.X + context.Px(1f), corner.Y + context.Px(1f)), size, HudDrawContext.Fade(Bgra32.FromRgba(0, 0, 0, 255), 0.5f * strength * appear), 0f);
        context.Painter.DrawLabel(context.Fonts.Name, mark, corner, size, HudDrawContext.Fade(colour, strength * appear), 0f);
    }

    private static void DrawGhost(HudDrawContext context, in HudProjector projector, Vector3d known, float fade, float appear)
    {
        // A hollow diamond where they think the player is, a short stem down to the ground, and its words.
        Vector3d raised = new(known.X, known.Y, known.Z + (1.0 * 4096.0));
        if (!projector.TryProject(raised, out UiVec2 at) || !projector.TryProject(known, out UiVec2 ground))
        {
            return;
        }

        float opacity = fade * 0.8f * appear;
        Bgra32 colour = HudDrawContext.Fade(Amber, opacity);
        float size = context.Px(10f);
        Span<UiVec2> diamond = [new(at.X, at.Y - size), new(at.X + size, at.Y), new(at.X, at.Y + size), new(at.X - size, at.Y)];
        context.Painter.StrokePolygon(diamond, MathF.Max(1f, context.Px(1.5f)), colour);
        context.Painter.StrokeLine(new UiVec2(at.X, at.Y + size), ground, MathF.Max(1f, context.Px(1f)), HudDrawContext.Fade(Amber, 0.5f * opacity));
        const string Words = "LAST KNOWN";
        float textSize = context.Px(11f);
        float width = UiPainter.MeasureLabel(context.Fonts.Name, Words, textSize, 0.12f);
        context.Painter.DrawLabel(context.Fonts.Name, Words, new UiVec2(at.X - (width * 0.5f), at.Y - size - textSize - context.Px(4f)), textSize, colour, 0.12f);
    }
}
