using OpenIGI.Core.Graphics;
using OpenIGI.UI.Animation;
using OpenIGI.UI.Layout;
using OpenIGI.UI.Widgets;

namespace OpenIGI.UI.Kit.Widgets;

/// <summary>
/// How far along a run of steps is, a segment a step: the steps done in the accent, the next one bright, the rest dim. With
/// <see cref="FillLatest"/> the step just done fills in from the left a moment after it shows, and the next then breathes.
/// </summary>
public class RunTrack : UiElement
{
    private readonly Tween _fill = new(0f, 0.6f, Ease.Emphasized);
    private bool _started;
    private float _clock;

    /// <summary>Initializes a new instance of the <see cref="RunTrack"/> class.</summary>
    /// <param name="theme">The theme.</param>
    public RunTrack(UiTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        Theme = theme;
    }

    /// <summary>Gets the theme.</summary>
    public UiTheme Theme { get; }

    /// <summary>Gets or sets how many steps there are.</summary>
    public int Total { get; set; }

    /// <summary>Gets or sets how many are done.</summary>
    public int Done { get; set; }

    /// <summary>Gets or sets a value indicating whether the latest step done fills in as the track shows, rather than drawn done.</summary>
    public bool FillLatest { get; set; }

    /// <summary>Gets or sets how long after the track shows the latest step starts to fill, in seconds.</summary>
    public float FillDelay { get; set; } = 0.45f;

    /// <inheritdoc/>
    protected override void OnUpdate(float elapsedSeconds)
    {
        if (!_started)
        {
            _started = true;
            if (FillLatest)
            {
                _fill.Retarget(1f, delay: FillDelay);
            }
            else
            {
                _fill.SnapTo(1f);
            }
        }

        _fill.Update(elapsedSeconds);
        _clock += elapsedSeconds;
    }

    /// <inheritdoc/>
    protected override UiVec2 MeasureContent(LayoutContext context, UiVec2 available) =>
        new(float.IsFinite(available.X) ? available.X : context.Px(240f), context.Px(6f));

    /// <inheritdoc/>
    protected override void OnDraw(UiPainter painter)
    {
        int total = Math.Max(1, Total);
        float gap = painter.Context.Px(4f);
        float segment = (Bounds.Width - ((total - 1) * gap)) / total;
        float fill = Math.Clamp(_fill.Value, 0f, 1f);
        bool settled = !FillLatest || _fill.IsComplete;

        // The next step breathes once the latest has filled: its brightness swells and eases on a slow beat.
        float breath = settled ? 0.65f + (0.35f * (0.5f + (0.5f * MathF.Sin(_clock * 3.2f)))) : 0.65f;
        for (int i = 0; i < total; i++)
        {
            var slot = new UiRect(Bounds.X + (i * (segment + gap)), Bounds.Y, segment, Bounds.Height);
            if (i == Done - 1 && FillLatest && fill < 1f)
            {
                painter.FillRect(slot, UiPalette.White(0.14f));
                painter.FillRect(new UiRect(slot.X, slot.Y, slot.Width * fill, slot.Height), Theme.Accent);
                continue;
            }

            Bgra32 ink = i < Done ? Theme.Accent : i == Done ? Theme.TextBright.WithAlpha((byte)(255f * breath)) : UiPalette.White(0.14f);
            painter.FillRect(slot, ink);
        }
    }
}
