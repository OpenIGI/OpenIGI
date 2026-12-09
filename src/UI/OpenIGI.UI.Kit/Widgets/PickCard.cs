using OpenIGI.Core.Graphics;
using OpenIGI.UI.Animation;
using OpenIGI.UI.Drawing;
using OpenIGI.UI.Layout;
using OpenIGI.UI.Text;
using OpenIGI.UI.Widgets;

namespace OpenIGI.UI.Kit.Widgets;

/// <summary>
/// One choice of a few laid side by side, as a card: what kind of choice it is in a coloured tag at the top, its icon, its name
/// and what it does, and along its foot what it is worth (<see cref="Effect"/>) beside PICK, which brightens with focus. A
/// harmful choice (<see cref="Harmful"/>) is edged and tagged in the danger colour, a helpful one in the success colour.
/// </summary>
public class PickCard : Control
{
    // Dealt in: risen from below and grown into place, after its own delay, once the card is first updated.
    private readonly Tween _deal = new(0f, 0.5f, Ease.Emphasized);

    // The lift toward the eye while focused or under the pointer, eased rather than switched.
    private readonly Spring _lift = new(0f, 0.09f);

    // Picked: a flash that fades and a pulse that settles. Passed over: dimmed and sunk.
    private readonly Tween _chosen = new(0f, 0.55f, Ease.OutCubic);
    private readonly Tween _dim = new(0f, 0.3f, Ease.OutCubic);
    private bool _dealing;

    /// <summary>Initializes a new instance of the <see cref="PickCard"/> class.</summary>
    /// <param name="theme">The theme.</param>
    /// <param name="name">The choice's name.</param>
    /// <param name="icon">The name of the kit icon drawn on the card.</param>
    public PickCard(UiTheme theme, string name, string icon)
        : base(theme)
    {
        Name = name ?? string.Empty;
        Icon = icon ?? string.Empty;
    }

    /// <summary>Gets the choice's name.</summary>
    public string Name { get; }

    /// <summary>Gets the name of the kit icon drawn on the card.</summary>
    public string Icon { get; }

    /// <summary>Gets or sets the tag at the top, such as CURSE.</summary>
    public string Tag { get; set; } = string.Empty;

    /// <summary>Gets or sets what the choice does, wrapped to the card.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Gets or sets what the choice is worth, along the card's foot, such as +15% POINTS.</summary>
    public string Effect { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the effect is a gain, drawn in the accent rather than muted.</summary>
    public bool EffectIsGain { get; set; }

    /// <summary>Gets or sets a value indicating whether the choice makes things harder.</summary>
    public bool Harmful { get; set; }

    /// <summary>Gets or sets a value indicating whether the card is laid out low and wide, its icon beside its words, for a narrow screen.</summary>
    public bool Low { get; set; }

    /// <summary>Gets or sets how long after the card first shows it is dealt in, in seconds: a row of them each a little after the last.</summary>
    public float DealDelay { get; set; }

    /// <summary>Marks the card picked: it flashes and pulses, and holds the accent.</summary>
    public void MarkChosen()
    {
        _chosen.SnapTo(0f);
        _chosen.Retarget(1f);
    }

    /// <summary>Marks the card passed over while another is picked: it dims and sinks back.</summary>
    public void MarkPassedOver() => _dim.Retarget(1f);

    /// <inheritdoc/>
    protected override void OnUpdate(float elapsedSeconds)
    {
        base.OnUpdate(elapsedSeconds);
        if (!_dealing)
        {
            _dealing = true;
            _deal.Retarget(1f, delay: DealDelay);
        }

        _deal.Update(elapsedSeconds);
        _chosen.Update(elapsedSeconds);
        _dim.Update(elapsedSeconds);
        _lift.Target = _dim.To > 0f ? 0f : MathF.Max(Visual.Focus, IsPointerOver ? 1f : 0f);
        _lift.Update(elapsedSeconds);
    }

    /// <inheritdoc/>
    /// <remarks>As tall as its words need, never less than the card's own height: a long description wraps onto more lines
    /// rather than being cut. Cards side by side in one row of a grid all take the tallest's height.</remarks>
    protected override UiVec2 MeasureContent(LayoutContext context, UiVec2 available)
    {
        float width = float.IsFinite(available.X) ? available.X : context.Px(300f);
        float least = context.Px(Low ? 148f : 272f);
        if (Description.Length == 0)
        {
            return new UiVec2(width, least);
        }

        // The same room DrawCard gives the words: the padding, the foot under them, and above them the tag, the icon and the
        // name -- or, where the card is low, the icon beside them and the name over them.
        float pad = context.Px(Low ? 16f : 24f);
        float below = context.Px(22f) + context.Px(18f) + pad;
        float bodySize = context.Px(Low ? 14f : 15f);
        float wordsWidth = width - (pad * 2f) - (Low ? context.Px(48f) + context.Px(14f) : 0f);
        float above = pad + context.Px(3f) + (Low
            ? MathF.Max(context.Px(18f) * 0.74f, context.Px(20f)) + context.Px(12f)
            : context.Px(20f) + context.Px(20f) + context.Px(64f) + context.Px(20f) + (context.Px(24f) * 0.74f) + context.Px(12f));
        int lines = Theme.Body.WrapText(Description, bodySize, MathF.Max(1f, wordsWidth)).Count(static c => c == '\n') + 1;
        float words = lines * Theme.Body.LineHeight(bodySize);
        return new UiVec2(width, MathF.Max(least, MathF.Ceiling(above + words + below)));
    }

    /// <inheritdoc/>
    protected override void OnDraw(UiPainter painter)
    {
        LayoutContext context = painter.Context;
        float deal = Math.Clamp(_deal.Value, 0f, 1.1f);
        float hot = Math.Clamp(_lift.Value, 0f, 1f);
        float chosen = _chosen.Value;
        float dim = _dim.Value;

        // Risen from 48 units below and grown from 92% as it is dealt; lifted 6 toward the eye with focus; a pulse when
        // picked; sunk back a little and faded when another is.
        float pulse = chosen > 0f ? MathF.Sin(MathF.Min(chosen, 1f) * MathF.PI) * 0.035f : 0f;
        float scale = (0.92f + (0.08f * deal)) + pulse - (0.03f * dim);
        float rise = (context.Px(48f) * (1f - deal)) - (context.Px(6f) * hot) + (context.Px(8f) * dim);
        painter.PushOpacity(Math.Clamp(deal * 1.4f, 0f, 1f) * (1f - (0.62f * dim)));
        painter.PushTransform(UiTransform.Translate(0f, rise).Then(UiTransform.ScaleAbout(scale, Bounds.Center)));
        DrawCard(painter, hot, Visual.Appear, chosen);
        painter.PopTransform();
        painter.PopOpacity();
    }

    private void DrawCard(UiPainter painter, float hot, float appear, float chosen)
    {
        LayoutContext context = painter.Context;
        UiRect box = Bounds;
        Bgra32 kind = Harmful ? Theme.Danger : Theme.Success;

        // A soft glow around it while it is lit: two widening rings fading out.
        if (hot > 0.01f || chosen > 0f)
        {
            float glow = MathF.Max(hot, chosen > 0f ? 1f : 0f);
            for (int ring = 1; ring <= 3; ring++)
            {
                float spread = context.Px(2f + (ring * 3f));
                painter.StrokeRect(box.Inflate(new Thickness(spread)), context.Px(3f), UiPalette.Fade(UiPalette.AccentAt(0.16f / ring), glow * appear));
            }
        }

        // The plate, warmed and ringed in the accent with focus; the kind's colour along the top, thicker when lit.
        painter.FillRect(box, UiPalette.Fade(Interpolate.Lerp(UiPalette.InkAt(0.62f), UiPalette.AccentAt(0.1f), hot), appear));
        painter.StrokeRect(box, context.Px(1f + hot), UiPalette.Fade(Interpolate.Lerp(UiPalette.White(0.12f), Theme.Accent, hot), appear));
        painter.FillRect(new UiRect(box.X, box.Y, box.Width, context.Px(3f + (2f * hot))), UiPalette.Fade(kind, appear));

        // Picked: a flash of the accent over the plate that fades as the pulse settles.
        if (chosen > 0f && chosen < 1f)
        {
            painter.FillRect(box, UiPalette.AccentAt(0.32f * (1f - chosen) * appear));
        }

        float pad = context.Px(Low ? 16f : 24f);
        UiRect inner = box.Deflate(new Thickness(pad, pad + context.Px(3f), pad, pad));

        // The foot: the effect at the left, PICK and a chevron at the right, over a hairline.
        float footSize = context.Px(13f);
        float footHeight = context.Px(18f);
        var foot = new UiRect(inner.X, inner.Bottom - footHeight, inner.Width, footHeight);
        Bgra32 effectInk = EffectIsGain ? Theme.Accent : Theme.TextMuted;
        painter.DrawLabel(Theme.Heading, Effect.ToUpperInvariant(), new UiVec2(foot.X, UiRowStyle.CapsCenterY(Theme.Heading, footSize, foot)), footSize, UiPalette.Fade(effectInk, appear), 0.14f);
        float chevron = context.Px(11f);
        float chevronX = foot.Right - chevron + (context.Px(3f) * hot);
        Bgra32 pickInk = UiPalette.Fade(Interpolate.Lerp(Theme.TextMuted, Theme.Accent, hot), appear);
        KitIcons.Draw(painter, KitIcon.ChevronRight, new UiVec2(chevronX + (chevron * 0.5f), foot.Center.Y), chevron, pickInk);
        float pickWidth = UiPainter.MeasureLabel(Theme.Heading, "PICK", footSize, 0.16f);
        painter.DrawLabel(Theme.Heading, "PICK", new UiVec2(chevronX - context.Px(8f) - pickWidth, UiRowStyle.CapsCenterY(Theme.Heading, footSize, foot)), footSize, pickInk, 0.16f);
        painter.FillRect(new UiRect(inner.X, foot.Y - context.Px(14f), inner.Width, context.Px(1f)), UiPalette.Fade(UiPalette.White(0.08f), appear));
        float bodyBottom = foot.Y - context.Px(22f);

        // The tag, a chip in the kind's colour.
        float tagSize = context.Px(11f);
        string tag = Tag.ToUpperInvariant();
        float tagWidth = UiPainter.MeasureLabel(Theme.Heading, tag, tagSize, 0.16f) + context.Px(14f);
        float tagHeight = context.Px(20f);

        if (Low)
        {
            // Icon at the left, the tag, name and words beside it.
            float well = context.Px(48f);
            var wellBox = new UiRect(inner.X, inner.Y, well, well);
            DrawWell(painter, wellBox, kind, hot, appear);
            float left = wellBox.Right + context.Px(14f);
            DrawWords(painter, new UiRect(left, inner.Y, inner.Right - left, bodyBottom - inner.Y), tag, tagWidth, tagHeight, tagSize, kind, hot, appear, 18f, 14f);
            return;
        }

        var tagBox = new UiRect(inner.X, inner.Y, tagWidth, tagHeight);
        DrawTag(painter, tagBox, tag, tagSize, kind, appear);
        float wellSide = context.Px(64f);
        var iconWell = new UiRect(inner.X, tagBox.Bottom + context.Px(20f), wellSide, wellSide);
        DrawWell(painter, iconWell, kind, hot, appear);
        DrawWords(painter, new UiRect(inner.X, iconWell.Bottom + context.Px(20f), inner.Width, bodyBottom - iconWell.Bottom - context.Px(20f)), null, 0f, 0f, 0f, kind, hot, appear, 24f, 15f);
    }

    private void DrawTag(UiPainter painter, UiRect tagBox, string tag, float size, Bgra32 kind, float appear)
    {
        LayoutContext context = painter.Context;
        painter.FillRect(tagBox, UiPalette.Fade(kind.WithAlpha(40), appear));
        painter.StrokeRect(tagBox, context.Px(1f), UiPalette.Fade(kind.WithAlpha(140), appear));
        painter.DrawLabel(Theme.Heading, tag, new UiVec2(tagBox.X + context.Px(7f), UiRowStyle.CapsCenterY(Theme.Heading, size, tagBox)), size, UiPalette.Fade(kind, appear), 0.16f);
    }

    private void DrawWell(UiPainter painter, UiRect well, Bgra32 kind, float hot, float appear)
    {
        painter.FillRect(well, UiPalette.Fade(kind.WithAlpha(22), appear));
        painter.StrokeRect(well, painter.Context.Px(1f), UiPalette.Fade(kind.WithAlpha(70), appear));
        Bgra32 ink = Interpolate.Lerp(Theme.TextBright, Theme.Accent, hot);
        Theme.Icons?.TryDraw(painter, Icon, well.Center, well.Width * (0.56f + (0.08f * hot)), UiPalette.Fade(ink, appear));
    }

    // The name and the words under it, with the tag before the name where the card is low.
    private void DrawWords(UiPainter painter, UiRect area, string? tag, float tagWidth, float tagHeight, float tagSize, Bgra32 kind, float hot, float appear, float nameDesign, float bodyDesign)
    {
        LayoutContext context = painter.Context;
        float y = area.Y;

        // Where the card is low the tag follows the name on its line, so the words keep their room.
        float nameSize = context.Px(nameDesign);
        float tagRoom = tag is null ? 0f : tagWidth + context.Px(10f);
        string name = TextFit.ToWidth(Theme.Heading, Name.ToUpperInvariant(), nameSize, area.Width - tagRoom, 0.08f);
        float nameLine = MathF.Max(nameSize * 0.74f, tag is null ? 0f : tagHeight);
        var nameBox = new UiRect(area.X, y, area.Width, nameLine);
        float nameEnd = painter.DrawLabel(Theme.Heading, name, new UiVec2(area.X, UiRowStyle.CapsCenterY(Theme.Heading, nameSize, nameBox)), nameSize, UiPalette.Fade(Interpolate.Lerp(Theme.TextBright, Theme.Accent, hot * 0.6f), appear), 0.08f).X;
        if (tag is not null)
        {
            DrawTag(painter, new UiRect(nameEnd + context.Px(10f), nameBox.Center.Y - (tagHeight * 0.5f), tagWidth, tagHeight), tag, tagSize, kind, appear);
        }
        y = nameBox.Bottom + context.Px(12f);

        float bodySize = context.Px(bodyDesign);
        if (Description.Length == 0 || y >= area.Bottom)
        {
            return;
        }

        painter.PushClip(new UiRect(area.X, y, area.Width, area.Bottom - y));
        painter.DrawText(Theme.Body, Theme.Body.WrapText(Description, bodySize, area.Width), new UiVec2(area.X, y), bodySize, UiPalette.Fade(Theme.TextSecondary, appear));
        painter.PopClip();
    }
}
