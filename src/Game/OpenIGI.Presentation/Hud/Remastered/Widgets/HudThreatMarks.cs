using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai;
using OpenIGI.UI;
using OpenIGI.UI.Layout;

namespace OpenIGI.Presentation.Hud.Remastered.Widgets;

/// <summary>
/// Who is onto the player and how far: a blade round the crosshair the way each of the few most onto the player is, filling in
/// steps as he grows sure and draining then fading once he lets the player go (<see cref="HudThreatBlade"/>,
/// <see cref="HudDetection"/>); over each one's head a question mark while he wonders or searches and a bang once he has the
/// player. Where they last knew the player to be is drawn in the level itself, as the player was then, by the ghost pass.
/// <b>Not retail.</b>
/// </summary>
/// <remarks>
/// Colours follow the alert: pale while a soldier only notices, yellow while suspicious, amber while searching, the
/// theme's danger once detected. Drawn while the remastered display shows threats (<c>r_hud_threat</c>), the marks over heads
/// only while those are asked for too (<c>r_hud_threat_marks</c>); gone while the display is quiet in a fight whose place they know.
/// </remarks>
public static class HudThreatMarks
{
    // The least a soldier must notice before his head is marked.
    private const float MarkFrom = 0.15f;

    private static readonly Bgra32 Pale = Bgra32.FromRgba(236, 240, 245, 255);
    private static readonly Bgra32 Yellow = Bgra32.FromRgba(246, 204, 120, 255);
    private static readonly Bgra32 Amber = Bgra32.FromRgba(250, 150, 72, 255);

    /// <summary>Draws the blades and the marks over heads.</summary>
    /// <param name="context">The frame's drawing.</param>
    /// <param name="model">The frame's model.</param>
    /// <param name="projector">The player's view, for what is marked in the level; <see langword="null"/> draws the blades alone.</param>
    public static void Draw(HudDrawContext context, HudModel model, HudProjector? projector)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(model);
        if ((model.Show & HudParts.Crosshair) == 0 && (model.Show & HudParts.Status) == 0)
        {
            return;
        }

        HudDetection detection = context.Reactive.Detection;
        float shown = context.Reactive.Appear * (1f - detection.Quietness);
        if (shown <= 0.01f)
        {
            return;
        }

        foreach (HudThreatTrack track in detection.Tracks)
        {
            Bgra32 colour = ColourOf(track.Tier, context.Palette.Danger);
            HudThreatBlade.Draw(context, detection, track, colour, shown * track.Opacity);
            if (projector is { } view && track.Live && track.Mark is { } over && track.Fill >= MarkFrom)
            {
                DrawHeadMark(context, view, over, track, colour, shown * track.Opacity);
            }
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

    private static void DrawHeadMark(HudDrawContext context, in HudProjector projector, Vector3d over, HudThreatTrack threat, Bgra32 colour, float appear)
    {
        if (!projector.TryProject(over, out UiVec2 at) || at.X < 0f || at.X > context.Width || at.Y < 0f || at.Y > context.Height)
        {
            return;
        }

        // Only noticing, the mark is faint and grows with him; once he wonders it stands whole.
        string mark = MarkOf(threat.Tier);
        float strength = threat.Tier == PlayerAlertStatus.None ? threat.Fill : 1f;
        float size = context.Px(18f) * (0.8f + (0.2f * strength));
        float width = UiPainter.MeasureLabel(context.Fonts.Name, mark, size, 0f);
        UiVec2 corner = new(at.X - (width * 0.5f), at.Y - size);
        context.Painter.DrawLabel(context.Fonts.Name, mark, new UiVec2(corner.X + context.Px(1f), corner.Y + context.Px(1f)), size, HudDrawContext.Fade(Bgra32.FromRgba(0, 0, 0, 255), 0.5f * strength * appear), 0f);
        context.Painter.DrawLabel(context.Fonts.Name, mark, corner, size, HudDrawContext.Fade(colour, strength * appear), 0f);
    }
}
