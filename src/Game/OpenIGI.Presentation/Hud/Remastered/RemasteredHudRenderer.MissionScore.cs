using System.Globalization;
using OpenIGI.Core.Graphics;
using OpenIGI.Game.Modifiers;
using OpenIGI.Game.Scoring;
using OpenIGI.Presentation.Hud.Remastered.Widgets;
using OpenIGI.Rendering;
using OpenIGI.UI;
using OpenIGI.UI.Layout;

namespace OpenIGI.Presentation.Hud.Remastered;

/// <content>A completed mission's rank screen.</content>
/// <remarks>
/// <para>
/// I.G.I. 2's mission score screen (<c>MissionScoreScreen_DrawHandler</c>) laid out as the session's own sheets are, on the
/// played title's glass: the title across its header strip; the original's three columns -- the category, what was achieved,
/// and what the next rank asks -- under their heads; a rule; and the rank earned under it, with the ranks to earn marked
/// beside it. An achieved figure that falls short of the rank it is weighed against is in the danger's ink, as retail draws it
/// red, and one that meets it is lit.
/// </para>
/// <para>
/// A co-op squad is scored as one: the figures above are what holds for all of it, and the rank its one rank. The table under it
/// lays each player's part as the scoreboard lays its lines -- their own figures, no rank of their own -- this player's washed in
/// the highlight, as many lines as the screen has room for. Its foot counts down to the squad
/// going on, beside the key that goes on sooner where this end may (the host's, as Space is in the original) or word that the
/// host decides.
/// </para>
/// <para>
/// Under the rank, where the card carries the remaster's flair (<see cref="MissionScoreFlair"/>): the points counted up, with
/// what multiplied them and the player's best under the same rules; the feats earned as badges; the playstyle; the rules; and
/// each figure against that best. The card comes in part by part (<see cref="MissionScoreReveal"/>): the figures one by one,
/// the rank stamped, the points counted, the feats popped in. Not retail, whose card is up whole.
/// </para>
/// </remarks>
public sealed partial class RemasteredHudRenderer
{
    // The sheet's measures, in layout pixels.
    private const float ScorePad = 30f;
    private const float ScoreColumnGap = 46f;
    private const float ScoreMinWidth = 700f;
    private const float ScoreFlairWidth = 860f;
    private const float ScoreSquadWidth = 900f;
    private const float ScoreRow = 40f;

    // The squad's lines: the tallest and shortest each is drawn.
    private const float SquadRow = 34f;
    private const float SquadRowCompact = 24f;

    /// <inheritdoc/>
    public void DrawMissionScore(SpriteBatch batch, MissionScoreCard card, MissionScorePrompt prompt, float opacity, int screenWidth, int screenHeight)
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentNullException.ThrowIfNull(card);
        if (Overlay(batch, screenWidth, screenHeight) is not { } o)
        {
            return;
        }

        float fade = Math.Clamp(opacity, 0f, 1f);
        float now = prompt.Reveal;
        Bgra32 Ink(Bgra32 colour) => HudOverlay.Fade(colour, fade);
        MissionScoreFlair? flair = card.Flair;

        // The level stands still behind it, darkened so the sheet is what is read.
        o.Painter.FillRect(new UiRect(0f, 0f, o.Context.Viewport.X, o.Context.Viewport.Y), Bgra32.FromRgba(0, 0, 0, (byte)(110 * fade)));

        float body = o.Px(HudOverlay.Body);
        float small = o.Px(HudOverlay.Small);
        float large = o.Px(HudOverlay.Large);
        float pad = o.Px(ScorePad);
        float gap = o.Px(ScoreColumnGap);
        float row = o.Px(ScoreRow);

        // The columns as wide as their widest word, as retail measures its tiles.
        string category = OverlayText.Capitals(card.CategoryHeading);
        string achieved = OverlayText.Capitals(card.AchievedHeading);
        string? target = card.TargetHeading is { } t ? OverlayText.Capitals(t) : null;
        float labelWidth = MathF.Max(o.Text.MeasureAt(category, small), o.Text.MeasureAt(OverlayText.Capitals(card.RankLabel), body));
        float achievedWidth = o.Text.MeasureAt(achieved, small);
        float targetWidth = target is null ? 0f : o.Text.MeasureAt(target, small);
        foreach (MissionScoreLine line in card.Lines)
        {
            labelWidth = MathF.Max(labelWidth, o.Text.MeasureAt(OverlayText.Capitals(line.Label), body));
            achievedWidth = MathF.Max(achievedWidth, o.Text.MeasureAt(line.Achieved, body) + o.Px(20f));
            if (line.Target is { } aim)
            {
                targetWidth = MathF.Max(targetWidth, o.Text.MeasureAt(aim, body));
            }
        }

        IReadOnlyList<MissionSquadLine> squad = card.SquadLines;
        float header = o.Text.LineHeightAt(body) + o.Px(22f);
        float heads = o.Text.LineHeightAt(small) + o.Px(16f);
        float rankBlock = o.Text.LineHeightAt(large) + o.Px(28f);
        float footer = o.KeyCapHeight + o.Px(24f);
        float columns = labelWidth + gap + achievedWidth + (target is null ? 0f : gap + targetWidth);
        UiRect safe = o.Safe;
        float least = squad.Count > 0 ? ScoreSquadWidth : flair is not null ? ScoreFlairWidth : ScoreMinWidth;
        float width = MathF.Min(MathF.Max(o.Px(least), columns + (pad * 2f)), safe.Width * 0.94f);
        // Where the figures' column starts across the sheet, which the flair's values line up under.
        float leftInset = squad.Count > 0 ? pad : MathF.Max(pad, (width - columns) * 0.5f);
        float valueRoom = width - pad - (leftInset + labelWidth + gap);
        float flairHeight = flair is null ? 0f : FlairHeight(o, flair, valueRoom);
        float fixedHeight = header + o.Px(14f) + heads + (card.Lines.Count * row) + o.Px(14f) + rankBlock + flairHeight + footer;

        // The squad's table takes what height is left, its lines as tall as there is room for, the rest told as a count.
        SquadFit fit = squad.Count > 0 ? FitSquad(o, squad, (safe.Height * 0.94f) - fixedHeight) : default;
        float height = fixedHeight + fit.Height;
        var sheet = new UiRect(safe.X + ((safe.Width - width) * 0.5f), safe.Y + MathF.Max(o.Px(20f), (safe.Height - height) * 0.42f), width, height);
        o.Sheet(sheet, fade);

        // The header: the original's title, and the rank earned at its right for the eye that reads no further.
        var strip = new UiRect(sheet.X, sheet.Y, sheet.Width, header);
        o.HeaderStrip(strip, fade);
        float headY = strip.Y + ((strip.Height - o.Text.LineHeightAt(body)) * 0.5f);
        float x = sheet.X + pad;
        o.Diamond(new UiVec2(x + o.Px(4f), headY + (o.Text.LineHeightAt(body) * 0.5f)), o.Px(5f), Ink(o.Ink.Accent));
        o.Text.DrawAt(OverlayText.Capitals(card.Title), x + o.Px(16f), headY, body, Ink(o.Ink.Highlight));
        DrawRankMarks(o, card, strip.Right - pad, headY + (o.Text.LineHeightAt(body) * 0.5f), fade * MissionScoreReveal.In(now, MissionScoreReveal.RankAt(card)));

        // The columns' heads, centred in the space the content leaves so a narrow card does not hug the left; over a squad's
        // table, on its left edge, so the sheet reads as one column of figures.
        float left = sheet.X + leftInset;
        float achievedX = left + labelWidth + gap;
        float targetX = achievedX + achievedWidth + gap;
        float y = strip.Bottom + o.Px(14f);
        o.Text.DrawAt(category, left, y, small, Ink(o.Quiet));
        o.Text.DrawAt(achieved, achievedX, y, small, Ink(o.Quiet));
        if (target is not null)
        {
            o.Text.DrawAt(target, targetX, y, small, Ink(o.Quiet));
        }

        y += heads;
        o.Rule(sheet.X + pad, y - o.Px(8f), sheet.Width - (pad * 2f), Ink(HudOverlay.Fade(o.Ink.Primary, 0.55f)));

        // The figures: each label quiet, what was achieved lit where it meets the rank and in the danger's ink where it falls
        // short, with the title's diamond before it in the same ink, and the next rank's figure after it.
        // Each comes in on its beat, what was achieved sliding in from the right.
        for (int i = 0; i < card.Lines.Count; i++)
        {
            MissionScoreLine line = card.Lines[i];
            float shown = MissionScoreReveal.In(now, MissionScoreReveal.LineAt(i));
            Bgra32 LineInk(Bgra32 colour) => HudOverlay.Fade(colour, fade * shown);
            float textY = y + ((row - o.Text.LineHeightAt(body)) * 0.5f);
            float slide = o.Px(18f) * (1f - shown);
            Bgra32 ink = line.Met ? o.Ink.Highlight : o.Ink.Danger;
            o.Text.DrawAt(OverlayText.Capitals(line.Label), left, textY, body, LineInk(o.Ink.Plain));
            o.Diamond(new UiVec2(achievedX + o.Px(4f) + slide, textY + (o.Text.LineHeightAt(body) * 0.5f)), o.Px(4f), LineInk(line.Met ? o.Ink.Ally : o.Ink.Danger));
            o.Text.DrawAt(line.Achieved, achievedX + o.Px(20f) + slide, textY, body, LineInk(ink));
            if (line.Target is { } aim)
            {
                o.Text.DrawAt(aim, targetX, textY, body, LineInk(o.Quiet));
            }

            y += row;
        }

        // The rank earned, large, under a rule.
        y += o.Px(14f);
        o.Rule(sheet.X + pad, y - o.Px(6f), sheet.Width - (pad * 2f), Ink(HudOverlay.Fade(o.Ink.Primary, 0.55f)));
        // The rank stamped: it comes in large and settles to its size.
        float stamped = MissionScoreReveal.In(now, MissionScoreReveal.RankAt(card));
        float rankY = y + ((rankBlock - o.Text.LineHeightAt(large)) * 0.5f);
        o.Text.DrawAt(OverlayText.Capitals(card.RankLabel), left, rankY + ((o.Text.LineHeightAt(large) - o.Text.LineHeightAt(body)) * 0.5f), body, Ink(o.Ink.Plain));
        if (stamped > 0f)
        {
            float size = large * (1f + (0.6f * (1f - stamped)));
            float lift = (o.Text.LineHeightAt(size) - o.Text.LineHeightAt(large)) * 0.5f;
            o.Text.DrawAt(OverlayText.Capitals(card.RankName), achievedX, rankY - lift, size, HudOverlay.Fade(card.Rank >= 0 ? o.Ink.Accent : o.Quiet, fade * stamped), shadow: true);
        }

        y += rankBlock;
        if (flair is not null)
        {
            DrawFlair(o, card, flair, new UiRect(sheet.X + pad, y, sheet.Width - (pad * 2f), flairHeight), achievedX, now, fade);
            y += flairHeight;
        }

        if (squad.Count > 0)
        {
            DrawSquad(o, squad, fit, new UiRect(sheet.X + pad, y, sheet.Width - (pad * 2f), fit.Height), fade);
        }

        DrawScoreFoot(o, prompt, sheet, footer, pad, fade);
    }

    // The flair's rows: the points and what multiplied them, the feats, the playstyle and rules, and the figures against the best.
    // The space between the lines under the points.
    private const float FlairGap = 12f;

    private static float FlairHeight(HudOverlay o, MissionScoreFlair flair, float valueRoom)
    {
        float small = o.Text.LineHeightAt(o.Px(HudOverlay.Small));
        float large = o.Text.LineHeightAt(o.Px(HudOverlay.Large));
        float badge = small + o.Px(14f);
        // The lines under the points, each FlairGap apart: feats, playstyle, rules, the modifiers' badges and the best's differences.
        float height = o.Px(14f) + large + o.Px(4f) + small + o.Px(14f) + badge + o.Px(FlairGap) + small + o.Px(FlairGap) + small;
        int modifierRows = ModifierBadgeRows(o, flair.Modifiers, valueRoom, badge).Rows;
        float modifiers = modifierRows > 0 ? o.Px(FlairGap) + (modifierRows * badge) + ((modifierRows - 1) * o.Px(ModifierRowGap)) : 0f;
        return height + modifiers + (flair.Deltas.Count > 0 ? o.Px(FlairGap) + small : 0f) + o.Px(12f);
    }

    // A label of the card's left column with its icon before it, in the label's ink; the label alone where there are no icons.
    private static void Caption(HudOverlay o, string icon, string text, float x, float y, float size, Bgra32 ink)
    {
        float line = o.Text.LineHeightAt(size);
        float side = line * 1.15f;
        float room = Icon(o, icon, x + (side * 0.5f), y + (line * 0.5f), side, ink) ? side + o.Px(8f) : 0f;
        o.Text.DrawAt(text, x + room, y, size, ink);
    }

    // A kit icon centred on a point: false where there are no icons or none by that name.
    private static bool Icon(HudOverlay o, string name, float x, float y, float side, Bgra32 ink) =>
        o.Icons?.TryDraw(o.Painter, name, new UiVec2(x, y), side, ink) == true;

    // How wide a feat badge's mark is: its icon, or the diamond where there are no icons.
    private static float FeatMark(HudOverlay o, float badgeHeight) => o.Icons is null ? o.Px(16f) : badgeHeight - o.Px(4f);

    // The rules' icon, read from their name: a day's challenge, a custom set, or a preset's.
    private static string RulesIcon(string rules) =>
        rules.StartsWith("Daily", StringComparison.Ordinal) ? "daily"
        : rules.Contains('+', StringComparison.Ordinal) ? "rules-custom"
        : rules.StartsWith("Classic", StringComparison.Ordinal) ? "rules-classic"
        : "rules-modern";

    // The space between rows of the modifiers' badges.
    private const float ModifierRowGap = 6f;

    // The modifiers' badges laid out in the room the values have, left to right and onto a new row where one would run over;
    // each box relative to the first badge's corner. A badge wider than the room alone takes the whole row, its text clipped.
    private static (int Rows, List<(UiRect Box, string Text)> Badges) ModifierBadgeRows(
        HudOverlay o, IReadOnlyList<ModifierInForce> modifiers, float room, float badgeHeight)
    {
        List<(UiRect, string)> badges = new(modifiers.Count);
        if (modifiers.Count == 0)
        {
            return (0, badges);
        }

        float small = o.Px(HudOverlay.Small);
        float iconRoom = o.Icons is null ? 0f : badgeHeight - o.Px(8f) + o.Px(6f);
        float spacing = o.Px(8f);
        float x = 0f;
        int row = 0;
        foreach (ModifierInForce modifier in modifiers)
        {
            string text = OverlayText.Capitals(modifier.Label);
            float width = MathF.Min(room, o.Px(20f) + iconRoom + o.Text.MeasureAt(text, small));
            if (x > 0f && x + width > room)
            {
                row++;
                x = 0f;
            }

            badges.Add((new UiRect(x, row * (badgeHeight + o.Px(ModifierRowGap)), width, badgeHeight), text));
            x += width + spacing;
        }

        return (row + 1, badges);
    }

    private static void DrawFlair(HudOverlay o, MissionScoreCard card, MissionScoreFlair flair, UiRect area, float valueX, float now, float fade)
    {
        float small = o.Px(HudOverlay.Small);
        float body = o.Px(HudOverlay.Body);
        float large = o.Px(HudOverlay.Large);
        float pointsIn = MissionScoreReveal.In(now, MissionScoreReveal.PointsAt(card));
        float countedAt = MissionScoreReveal.PointsAt(card) + MissionScoreReveal.CountSeconds;
        float afterCount = MissionScoreReveal.In(now, countedAt);
        Bgra32 Ink(Bgra32 colour, float shown) => HudOverlay.Fade(colour, fade * shown);

        float y = area.Y;
        o.Rule(area.X, y, area.Width, Ink(HudOverlay.Fade(o.Ink.Primary, 0.55f), 1f));
        y += o.Px(14f);

        // The points, counted up, and at the right how they stand against the best under the same rules.
        float pointsY = y;
        int counted = float.IsPositiveInfinity(now) ? flair.Points.Total : MissionScoreReveal.Counted(now, card, flair.Points.Total);
        Caption(o, "points", "POINTS", area.X, pointsY + ((o.Text.LineHeightAt(large) - o.Text.LineHeightAt(body)) * 0.5f), body, Ink(o.Ink.Plain, pointsIn));
        o.Text.DrawAt(counted.ToString("N0", CultureInfo.InvariantCulture), valueX, pointsY, large, Ink(o.Ink.Accent, pointsIn), shadow: true);
        float bestY = pointsY + ((o.Text.LineHeightAt(large) - o.Text.LineHeightAt(body)) * 0.5f);
        if (flair.IsNewBest)
        {
            string best = flair.BestPoints is null ? "FIRST RUN ON THESE RULES" : "NEW PERSONAL BEST";
            float bestWidth = o.Text.MeasureAt(best, body);
            o.Text.DrawRightAt(best, area.Right, bestY, body, Ink(o.Ink.Ally, afterCount));
            Icon(o, "trophy", area.Right - bestWidth - o.Px(8f) - (o.Text.LineHeightAt(body) * 0.5f), bestY + (o.Text.LineHeightAt(body) * 0.5f), o.Text.LineHeightAt(body), Ink(o.Ink.Ally, afterCount));
        }
        else if (flair.BestPoints is { } best)
        {
            o.Text.DrawRightAt(string.Create(CultureInfo.InvariantCulture, $"BEST  {best:N0}"), area.Right, bestY, body, Ink(o.Quiet, afterCount));
        }

        y += o.Text.LineHeightAt(large) + o.Px(4f);
        string multipliers = string.Create(CultureInfo.InvariantCulture, $"BASE {flair.Points.Base:N0}   ×{flair.Points.DifficultyMultiplier:0.00} DIFFICULTY");
        if (flair.Points.ModifierMultiplier != 1f)
        {
            multipliers += string.Create(CultureInfo.InvariantCulture, $"   ×{flair.Points.ModifierMultiplier:0.00} MODIFIERS");
        }

        o.Text.DrawAt(multipliers, valueX, y, small, Ink(o.Quiet, pointsIn));
        y += o.Text.LineHeightAt(small) + o.Px(14f);

        // The feats, a badge each, popping in one by one; a word where there are none.
        float badgeHeight = o.Text.LineHeightAt(small) + o.Px(14f);
        Caption(o, "trophy", "FEATS", area.X, y + ((badgeHeight - o.Text.LineHeightAt(small)) * 0.5f), small, Ink(o.Quiet, afterCount));
        float x = valueX;
        if (flair.Feats.Count == 0)
        {
            o.Text.DrawAt("NONE THIS RUN", x, y + ((badgeHeight - o.Text.LineHeightAt(small)) * 0.5f), small, Ink(o.Quiet, MissionScoreReveal.In(now, MissionScoreReveal.FeatAt(card, 0))));
        }

        for (int i = 0; i < flair.Feats.Count; i++)
        {
            float popped = MissionScoreReveal.In(now, MissionScoreReveal.FeatAt(card, i));
            string name = OverlayText.Capitals(flair.Feats[i].Name);
            float badgeWidth = o.Text.MeasureAt(name, small) + o.Px(14f) + FeatMark(o, badgeHeight);
            if (x + badgeWidth > area.Right)
            {
                break;
            }

            if (popped > 0f)
            {
                float grow = o.Px(6f) * (1f - popped);
                var rect = new UiRect(x - grow, y - grow, badgeWidth + (grow * 2f), badgeHeight + (grow * 2f));
                o.Row(rect, own: true);
                float mark = FeatMark(o, badgeHeight);
                if (o.Icons is null || !Icon(o, flair.Feats[i].Icon, x + (mark * 0.5f) + o.Px(4f), y + (badgeHeight * 0.5f), badgeHeight - o.Px(8f), Ink(o.Ink.Accent, popped)))
                {
                    o.Diamond(new UiVec2(x + o.Px(10f), y + (badgeHeight * 0.5f)), o.Px(4f), Ink(o.Ink.Accent, popped));
                }

                o.Text.DrawAt(name, x + mark + o.Px(4f), y + ((badgeHeight - o.Text.LineHeightAt(small)) * 0.5f), small, Ink(o.Ink.Highlight, popped));
            }

            x += badgeWidth + o.Px(8f);
        }

        y += badgeHeight + o.Px(FlairGap);

        // The playstyle, and the rules the run is ranked by.
        Caption(o, "style-operative", "PLAYSTYLE", area.X, y, small, Ink(o.Quiet, pointsIn));
        float styleIcon = Icon(o, flair.Style.Icon, valueX + (o.Text.LineHeightAt(small) * 0.6f), y + (o.Text.LineHeightAt(small) * 0.5f), o.Text.LineHeightAt(small) * 1.2f, Ink(o.Ink.Highlight, pointsIn))
            ? (o.Text.LineHeightAt(small) * 1.2f) + o.Px(6f)
            : 0f;
        float styleWidth = styleIcon + o.Text.DrawAt(OverlayText.Capitals(flair.Style.Name), valueX + styleIcon, y, small, Ink(o.Ink.Highlight, pointsIn));
        o.Text.DrawAt(
            o.Text.ClipAt("  ·  " + flair.Style.Line, small, MathF.Max(0f, area.Right - valueX - styleWidth)),
            valueX + styleWidth,
            y,
            small,
            Ink(o.Ink.Plain, pointsIn));
        y += o.Text.LineHeightAt(small) + o.Px(FlairGap);
        Caption(o, RulesIcon(flair.Rules), "RULES", area.X, y, small, Ink(o.Quiet, pointsIn));
        o.Text.DrawAt(o.Text.ClipAt(OverlayText.Capitals(flair.Rules), small, area.Right - valueX), valueX, y, small, Ink(o.Ink.Plain, pointsIn));
        y += o.Text.LineHeightAt(small);

        // The modifiers played under, a badge each -- its icon, its name and setting -- wrapping onto more rows rather than
        // cutting any off, so every one the run was played under is told.
        if (flair.Modifiers.Count > 0)
        {
            y += o.Px(FlairGap);
            Caption(o, "modifiers", "MODIFIERS", area.X, y + ((badgeHeight - o.Text.LineHeightAt(small)) * 0.5f), small, Ink(o.Quiet, pointsIn));
            (int rows, List<(UiRect Box, string Text)> badges) = ModifierBadgeRows(o, flair.Modifiers, area.Right - valueX, badgeHeight);
            float side = badgeHeight - o.Px(8f);
            for (int i = 0; i < badges.Count; i++)
            {
                (UiRect box, string text) = badges[i];
                var rect = new UiRect(valueX + box.X, y + box.Y, box.Width, box.Height);
                // Rimmed and marked in its kind's ink, as the in-game strip shows it: harder red, easier green, a shuffle quiet.
                Bgra32 kind = EffectInk(o, flair.Modifiers[i].Effect);
                o.Painter.StrokeRect(rect, o.Px(1f), Ink(HudOverlay.Fade(kind, 0.6f), pointsIn));
                float textX = rect.X + o.Px(10f);
                if (o.Icons is not null && Icon(o, flair.Modifiers[i].Icon, textX + (side * 0.5f), rect.Y + (badgeHeight * 0.5f), side, Ink(kind, pointsIn)))
                {
                    textX += side + o.Px(6f);
                }

                o.Text.DrawAt(o.Text.ClipAt(text, small, rect.Right - o.Px(10f) - textX), textX, rect.Y + ((badgeHeight - o.Text.LineHeightAt(small)) * 0.5f), small, Ink(o.Ink.Plain, pointsIn));
            }

            y += (rows * badgeHeight) + ((rows - 1) * o.Px(ModifierRowGap));
        }

        // Each figure against the best: the better in the ally's ink, the worse in the danger's.
        if (flair.Deltas.Count > 0)
        {
            y += o.Px(FlairGap);
            Caption(o, "vs-best", "VS BEST", area.X, y, small, Ink(o.Quiet, afterCount));
            x = valueX;
            foreach (MissionScoreDelta delta in flair.Deltas)
            {
                string label = OverlayText.Capitals(delta.Label) + " ";
                Bgra32 ink = delta.Better switch { true => o.Ink.Ally, false => o.Ink.Danger, _ => o.Quiet };
                float need = o.Text.MeasureAt(label, small) + o.Text.MeasureAt(delta.Text, small) + o.Px(18f);
                if (x + need > area.Right)
                {
                    break;
                }

                x += o.Text.DrawAt(label, x, y, small, Ink(o.Quiet, afterCount));
                x += o.Text.DrawAt(delta.Text, x, y, small, Ink(ink, afterCount)) + o.Px(18f);
            }
        }
    }

    // How the squad's table fits: its lines' height, how many are shown, and its whole height.
    private readonly record struct SquadFit(float RowHeight, int Shown, float Height);

    private static SquadFit FitSquad(HudOverlay o, IReadOnlyList<MissionSquadLine> squad, float room)
    {
        float top = o.Text.LineHeightAt(o.Px(HudOverlay.Small)) + o.Px(18f);
        float more = o.Text.LineHeightAt(o.Px(HudOverlay.Small)) + o.Px(6f);
        float lines = MathF.Max(0f, room - top);
        float rowHeight = Math.Clamp(lines / squad.Count, o.Px(SquadRowCompact), o.Px(SquadRow));
        int shown = squad.Count;
        if (shown * rowHeight > lines)
        {
            shown = Math.Max(1, (int)((lines - more) / rowHeight));
        }

        return new SquadFit(rowHeight, shown, top + (shown * rowHeight) + (shown < squad.Count ? more : 0f) + o.Px(8f));
    }

    // The squad's table: every player's part in its score in the scoreboard's manner, this player's washed in the highlight. Where
    // the screen holds fewer lines than players, the first are shown -- this player's always among them -- and the rest counted.
    private static void DrawSquad(HudOverlay o, IReadOnlyList<MissionSquadLine> squad, SquadFit fit, UiRect area, float fade)
    {
        Bgra32 Ink(Bgra32 colour) => HudOverlay.Fade(colour, fade);
        float small = o.Px(HudOverlay.Small);
        float body = o.Px(HudOverlay.Body);

        // The figures' columns, from the right edge inward, each as wide as its head or its widest figure.
        string[] heads = ["KILLS", "ACCURACY", "HEALTH", "SPOTTED"];
        float[] rights = new float[heads.Length];
        float edge = area.Right;
        for (int c = 0; c < heads.Length; c++)
        {
            rights[c] = edge;
            float widest = MathF.Max(o.Text.MeasureAt(heads[c], small), squad.Max(line => o.Text.MeasureAt(SquadFigure(line, c), body)));
            edge -= widest + o.Px(ScoreColumnGap * 0.6f);
        }

        float y = area.Y;
        o.Rule(area.X, y, area.Width, Ink(HudOverlay.Fade(o.Ink.Primary, 0.55f)));
        y += o.Px(8f);
        o.Text.DrawAt("SQUAD", area.X, y, small, Ink(o.Quiet));
        for (int c = 0; c < heads.Length; c++)
        {
            o.Text.DrawRightAt(heads[c], rights[c], y, small, Ink(o.Quiet));
        }

        y += o.Text.LineHeightAt(small) + o.Px(10f);
        List<MissionSquadLine> shown = [.. squad.Take(fit.Shown)];
        if (fit.Shown < squad.Count && !shown.Any(static line => line.IsOwn) && squad.FirstOrDefault(static line => line.IsOwn) is { IsOwn: true } own)
        {
            shown[^1] = own;
        }

        foreach (MissionSquadLine line in shown)
        {
            var rowRect = new UiRect(area.X - o.Px(8f), y, area.Width + o.Px(16f), fit.RowHeight - o.Px(2f));
            o.Row(rowRect, line.IsOwn);
            float textY = y + ((fit.RowHeight - o.Text.LineHeightAt(body)) * 0.5f);
            Bgra32 name = line.IsOwn ? o.Ink.Highlight : o.Ink.Plain;
            o.Text.DrawAt(o.Text.ClipAt(OverlayText.Prose(line.Name), body, edge - area.X - o.Px(16f)), area.X, textY, body, Ink(name));
            for (int c = 0; c < heads.Length; c++)
            {
                o.Text.DrawRightAt(SquadFigure(line, c), rights[c], textY, body, Ink(o.Ink.Plain));
            }

            y += fit.RowHeight;
        }

        if (fit.Shown < squad.Count)
        {
            string more = string.Create(CultureInfo.InvariantCulture, $"+{squad.Count - fit.Shown} MORE");
            o.Text.DrawAt(more, area.X, y + o.Px(2f), small, Ink(o.Quiet));
        }
    }

    // A squad line's figure, by its column from the right: kills, accuracy, health, times spotted.
    private static string SquadFigure(MissionSquadLine line, int column) => column switch
    {
        0 => line.Kills.ToString(CultureInfo.InvariantCulture),
        1 => line.Accuracy,
        2 => line.Health,
        _ => line.Spotted.ToString(CultureInfo.InvariantCulture),
    };

    // The sheet's foot: a co-op squad's countdown at its left, and the key that goes on at its right where this end may.
    private static void DrawScoreFoot(HudOverlay o, MissionScorePrompt prompt, UiRect sheet, float footer, float pad, float fade)
    {
        float small = o.Px(HudOverlay.Small);
        float capY = sheet.Bottom - footer + o.Px(10f);
        float textY = capY + ((o.KeyCapHeight - o.Text.LineHeightAt(small)) * 0.5f);
        if (prompt.SecondsLeft is { } seconds)
        {
            string countdown = seconds > 0
                ? string.Create(CultureInfo.InvariantCulture, $"NEXT MISSION IN {seconds}")
                : "NEXT MISSION";
            float x = o.Text.DrawAt(countdown, sheet.X + pad, textY, small, HudOverlay.Fade(o.Ink.Highlight, fade));
            if (prompt.WaitsForHost)
            {
                o.Text.DrawAt("  ·  THE HOST CAN GO ON SOONER", sheet.X + pad + x, textY, small, HudOverlay.Fade(o.Quiet, fade));
            }
        }

        float right = sheet.Right - pad;
        if (prompt.ContinueKey is { } key)
        {
            float capX = sheet.Right - pad - o.KeyCapWidth(key);
            o.KeyCap(key, capX, capY);
            right = capX - o.Px(10f) - o.Text.DrawRightAt("CONTINUE", capX - o.Px(10f), textY, small, HudOverlay.Fade(o.Quiet, fade)) - o.Px(18f);
        }

        // A single player's run sent to the boards, at the left: in the ally's ink placed, the danger's not ranked.
        if (prompt.SecondsLeft is null && prompt.Board is { Length: > 0 } board)
        {
            Bgra32 ink = prompt.BoardGood switch { true => o.Ink.Ally, false => o.Ink.Danger, _ => o.Quiet };
            float left = sheet.X + pad;
            float line = o.Text.LineHeightAt(small);
            float side = line * 1.15f;
            if (Icon(o, prompt.BoardGood == false ? "clear" : "trophy", left + (side * 0.5f), textY + (line * 0.5f), side, HudOverlay.Fade(ink, fade)))
            {
                left += side + o.Px(8f);
            }

            o.Text.DrawAt(o.Text.ClipAt(OverlayText.Capitals(board), small, MathF.Max(0f, right - left)), left, textY, small, HudOverlay.Fade(ink, fade));
        }
    }

    // The ranks to earn as a row of the title's diamonds ending at a point, as many lit as the rank earned is high.
    private static void DrawRankMarks(HudOverlay o, MissionScoreCard card, float right, float middle, float fade)
    {
        float radius = o.Px(6f);
        float step = o.Px(18f);
        for (int i = card.RankCount - 1; i >= 0; i--)
        {
            bool lit = i <= card.Rank;
            float cx = right - radius - ((card.RankCount - 1 - i) * step);
            o.Diamond(new UiVec2(cx, middle), radius, HudOverlay.Fade(lit ? o.Ink.Accent : HudOverlay.Fade(o.Ink.Dim, 0.8f), fade));
        }
    }
}
