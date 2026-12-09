using OpenIGI.UI.Animation;
using OpenIGI.UI.Drawing;
using OpenIGI.UI.Layout;

namespace OpenIGI.UI.Kit.Widgets;

/// <summary>
/// What a popup's card is laid in: on its first frame it fades in and rises into place from a little below and a little small,
/// settling with an emphasized ease, and everything inside moves with it. After that it draws as a plain panel.
/// </summary>
/// <remarks>
/// The motion is in the drawing alone; the layout and the pointer's hit test see the card where it settles, which it reaches
/// within the first half second.
/// </remarks>
public class PopupFrame : Panel
{
    private readonly Tween _show = new(0f, 0.42f, Ease.Emphasized);
    private bool _started;
    private int _pushed;

    /// <summary>Gets or sets how long after the popup opens the card starts in, in seconds.</summary>
    public float Delay { get; set; } = 0.06f;

    /// <summary>Gets how far into place the card is, 0 not yet shown to 1 settled.</summary>
    public float Shown => _show.Value;

    /// <inheritdoc/>
    protected override void OnUpdate(float elapsedSeconds)
    {
        base.OnUpdate(elapsedSeconds);
        if (!_started)
        {
            _started = true;
            _show.Retarget(1f, delay: Delay);
        }

        _show.Update(elapsedSeconds);
    }

    /// <inheritdoc/>
    protected override void OnDraw(UiPainter painter)
    {
        _pushed = 0;
        float shown = Math.Clamp(_show.Value, 0f, 1.2f);
        if (shown >= 0.999f && _show.IsComplete)
        {
            base.OnDraw(painter);
            return;
        }

        // Faded in over the first part of the move, risen 28 units and grown from 96%, about the screen's middle.
        float rise = painter.Context.Px(28f) * (1f - shown);
        float scale = 0.96f + (0.04f * shown);
        UiVec2 middle = Bounds.Center;
        painter.PushOpacity(Math.Clamp(shown * 1.6f, 0f, 1f));
        painter.PushTransform(UiTransform.Translate(0f, rise).Then(UiTransform.ScaleAbout(scale, middle)));
        _pushed = 2;
        base.OnDraw(painter);
    }

    /// <inheritdoc/>
    protected override void OnDrawOverlay(UiPainter painter)
    {
        base.OnDrawOverlay(painter);
        if (_pushed == 2)
        {
            painter.PopTransform();
            painter.PopOpacity();
            _pushed = 0;
        }
    }
}
