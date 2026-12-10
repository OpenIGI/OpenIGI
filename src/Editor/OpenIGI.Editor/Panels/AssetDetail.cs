using System.Globalization;
using OpenIGI.Import.Equivalents;
using OpenIGI.UI;
using OpenIGI.UI.Drawing;
using OpenIGI.UI.Editor.Input;
using OpenIGI.UI.Editor.Theme;
using OpenIGI.UI.Editor.Widgets;
using OpenIGI.UI.Layout;

namespace OpenIGI.Editor.Panels;

/// <summary>
/// The Assets panel's selected texture: the map's own picture and its stand-in large, what it is, its eight candidates, how
/// the stand-in is laid, and what to do with the choice -- as tall as it needs, in a <see cref="ScrollPane"/>.
/// </summary>
internal sealed class AssetDetail : EditorElement, IScrollContent
{
    private static readonly int[] Turns = [0, 90, 180, 270];

    private readonly AssetsLinks _links;
    private readonly AssetPictures _pictures;
    private readonly Func<SurfacePlan?> _primary;
    private readonly Func<IReadOnlyList<string>> _selected;
    private readonly List<Button> _candidates = [];
    private readonly Button[] _turns;
    private readonly Slider _scale;
    private readonly Slider _tone;
    private readonly CheckBox _sourceSize;
    private readonly Button _keep;
    private readonly Button _reset;
    private readonly Button _alike;
    private readonly Dictionary<UiElement, UiRect> _laid = new(ReferenceEqualityComparer.Instance);
    private (UiRect Own, UiRect Stand, float FactsY, float CandidatesY, float FitY) _marks;

    /// <summary>Initializes a new instance of the <see cref="AssetDetail"/> class.</summary>
    /// <param name="theme">The theme.</param>
    /// <param name="links">What it asks of the editor.</param>
    /// <param name="pictures">The panel's pictures.</param>
    /// <param name="primary">The selected texture's plan, as it stands now.</param>
    /// <param name="selected">Every selected texture's name, which a choice applies to.</param>
    public AssetDetail(EditorTheme theme, AssetsLinks links, AssetPictures pictures, Func<SurfacePlan?> primary, Func<IReadOnlyList<string>> selected)
        : base(theme)
    {
        _links = links;
        _pictures = pictures;
        _primary = primary;
        _selected = selected;
        for (int i = 0; i < EquivalentMatcher.Offered; i++)
        {
            int at = i;
            Button candidate = new(theme) { Style = ButtonStyle.Flat, IsToggle = true };
            candidate.Clicked += () => Pick(at);
            _candidates.Add(candidate);
        }

        _turns = [.. Turns.Select(degrees =>
        {
            Button turn = new(theme, string.Create(CultureInfo.InvariantCulture, $"{degrees}°")) { IsToggle = true, Style = ButtonStyle.Flat };
            turn.Clicked += () => Fit(f => f with { RotationDegrees = degrees });
            return turn;
        })];
        _scale = new Slider(theme) { Minimum = 0.25, Maximum = 4, Logarithmic = true };
        _scale.ValueChanged += (value, done) => { if (done) { Fit(f => f with { Scale = value }); } };
        _tone = new Slider(theme) { Minimum = 0, Maximum = 1 };
        _tone.ValueChanged += (value, done) => { if (done) { Fit(f => f with { Tone = value }); } };
        _sourceSize = new CheckBox(theme, "Repeat as often as the map's own did");
        _sourceSize.Clicked += () => Fit(f => f with { MatchSourceSize = !f.MatchSourceSize });
        _keep = new Button(theme, "Keep Its Own") { Tooltip = "Draw this texture as the map's game drew it (C)" };
        _keep.Clicked += Keep;
        _reset = new Button(theme, "Back to Suggestion") { Style = ButtonStyle.Flat, Tooltip = "Forget your choice: the look decides again" };
        _reset.Clicked += () => Change("Back to the suggested surface", b => b.Suggest(_selected()));
        _alike = new Button(theme, "Use for All Alike") { Style = ButtonStyle.Flat, Tooltip = "The same choice for every texture made of the same stuff that looks close" };
        _alike.Clicked += UseForAlike;
        foreach (UiElement child in (UiElement[])[.. _candidates, .. _turns, _scale, _tone, _sourceSize, _keep, _reset, _alike])
        {
            AddChild(child);
        }
    }

    private SurfaceBoard? Board => _links.Board();

    /// <summary>Takes a candidate for the selected textures, as its button or its number key does.</summary>
    /// <param name="candidate">Which, from nought.</param>
    public void Pick(int candidate)
    {
        if (_primary() is { } plan && candidate < plan.Candidates.Count)
        {
            string chosen = plan.Candidates[candidate].Entry.Name;
            Change($"Use {chosen} for {plan.Name}", b => b.Choose(_selected(), chosen));
        }
    }

    /// <summary>Keeps the selected textures' own pictures, as the button or C does.</summary>
    public void Keep() => Change("Keep the map's own surface", b => b.Choose(_selected(), null));

    /// <inheritdoc/>
    public float HeightAt(float width) => Lay(0f, width, place: false);

    /// <inheritdoc/>
    protected override UiVec2 MeasureContent(LayoutContext context, UiVec2 available) => available;

    /// <inheritdoc/>
    protected override void ArrangeContent(LayoutContext context, UiRect contentRect)
    {
        _ = Lay(contentRect.Y, contentRect.Width, place: true);
        foreach ((UiElement element, UiRect rect) in _laid)
        {
            element.Place(context, new UiRect(contentRect.X + rect.X, rect.Y, rect.Width, rect.Height));
        }

        _marks = _marks with
        {
            Own = _marks.Own with { X = contentRect.X + _marks.Own.X },
            Stand = _marks.Stand with { X = contentRect.X + _marks.Stand.X },
        };
    }

    /// <inheritdoc/>
    protected override void OnDraw(UiPainter painter)
    {
        if (_primary() is not { } plan)
        {
            EditorDraw.Label(painter, Theme, "Select a texture to see its candidates and how it is laid.", new UiRect(Bounds.X, Bounds.Y + Theme.Px(6f), Bounds.Width, Theme.RowHeight), Theme.TextDisabled);
            return;
        }

        DrawLarge(painter, _pictures.Get("cs:" + plan.Name, () => _links.SourcePicture(plan.Name)), _marks.Own, "The map's own");
        string? stand = plan.Choice.Igi ?? (plan.Candidates.Count > 0 ? plan.Candidates[0].Entry.Name : null);
        DrawLarge(painter, stand is null ? null : _pictures.Get("igi:" + stand, () => _links.GamePicture(stand)), _marks.Stand, stand ?? "No match");
        EditorDraw.Label(painter, Theme, plan.Name, new UiRect(Bounds.X, _marks.FactsY, Bounds.Width, Theme.RowHeight), Theme.Text, strong: true);
        string facts = string.Create(CultureInfo.InvariantCulture,
            $"{plan.Surface.ToString().ToLowerInvariant()} · covers {plan.Share:P0} of the map · {(plan.Choice.Origin == ChoiceOrigin.Person ? "chosen by you" : plan.Choice.Origin == ChoiceOrigin.Library ? "from your library" : "suggested")}");
        EditorDraw.Label(painter, Theme, facts, new UiRect(Bounds.X, _marks.FactsY + Theme.RowHeight, Bounds.Width, Theme.RowHeight), Theme.TextMuted);
        if (plan.Candidates.Count > 0)
        {
            EditorDraw.Label(painter, Theme, "CANDIDATES", new UiRect(Bounds.X, _marks.CandidatesY, Bounds.Width, Theme.RowHeight), Theme.TextDisabled, strong: true);
        }

        if (_scale.Visibility == Visibility.Visible)
        {
            EditorDraw.Label(painter, Theme, "FIT", new UiRect(Bounds.X, _marks.FitY, Bounds.Width, Theme.RowHeight), Theme.TextDisabled, strong: true);
            EditorDraw.Label(painter, Theme, "Scale", new UiRect(Bounds.X, _scale.Bounds.Y, Theme.Px(70f), Theme.ControlHeight), Theme.TextMuted);
            EditorDraw.Label(painter, Theme, "Tone", new UiRect(Bounds.X, _tone.Bounds.Y, Theme.Px(70f), Theme.ControlHeight), Theme.TextMuted);
            EditorDraw.Label(painter, Theme, "Turn", new UiRect(Bounds.X, _turns[0].Bounds.Y, Theme.Px(70f), Theme.ControlHeight), Theme.TextMuted);
        }
    }

    // One layout for both asking: where every part goes, top to bottom, from y; its height. Placing also sets each control's state.
    private float Lay(float top, float width, bool place)
    {
        SurfacePlan? plan = _primary();
        _laid.Clear();
        float y = top;
        if (plan is null)
        {
            foreach (UiElement child in (UiElement[])[.. _candidates, .. _turns, _scale, _tone, _sourceSize, _keep, _reset, _alike])
            {
                child.Visibility = Visibility.Collapsed;
            }

            return Theme.RowHeight * 2f;
        }

        float gap = Theme.Px(6f);
        float picture = MathF.Min(Theme.Px(112f), (width - Theme.Px(24f)) * 0.5f);
        _marks.Own = new UiRect(0f, y, picture, picture);
        _marks.Stand = new UiRect(picture + Theme.Px(24f), y, picture, picture);
        y += picture + Theme.Px(18f);
        _marks.FactsY = y;
        y += (Theme.RowHeight * 2f) + Theme.Px(10f);

        // Candidates: each a game texture's name, in rows that wrap.
        _marks.CandidatesY = y;
        y += Theme.RowHeight;
        float x = 0f;
        for (int i = 0; i < _candidates.Count; i++)
        {
            Button button = _candidates[i];
            EquivalentCandidate? offered = i < plan.Candidates.Count ? plan.Candidates[i] : null;
            button.Visibility = offered is null ? Visibility.Collapsed : Visibility.Visible;
            if (offered is null)
            {
                continue;
            }

            button.Text = string.Create(CultureInfo.InvariantCulture, $"{i + 1}  {offered.Entry.Name}");
            float w = Theme.Font.MeasureWidth(button.Text, Theme.TextSize) + Theme.Px(18f);
            if (x > 0f && x + w > width)
            {
                x = 0f;
                y += Theme.ControlHeight + Theme.Px(4f);
            }

            _laid[button] = new UiRect(x, y, w, Theme.ControlHeight);
            x += w + Theme.Px(4f);
            if (place)
            {
                button.Tooltip = string.Create(CultureInfo.InvariantCulture, $"{offered.Why} · sure {offered.Confidence:P0}");
                button.IsChecked = plan.Choice.Igi == offered.Entry.Name;
            }
        }

        y += Theme.ControlHeight + Theme.Px(14f);

        // The fit, for a stand-in only.
        bool stood = !plan.Choice.KeepsSource;
        foreach (UiElement fit in (UiElement[])[_scale, _tone, _sourceSize, .. _turns])
        {
            fit.Visibility = stood ? Visibility.Visible : Visibility.Collapsed;
        }

        if (stood)
        {
            float label = Theme.Px(70f);
            _marks.FitY = y;
            y += Theme.RowHeight;
            _laid[_scale] = new UiRect(label, y, width - label, Theme.ControlHeight);
            y += Theme.ControlHeight + gap;
            _laid[_tone] = new UiRect(label, y, width - label, Theme.ControlHeight);
            y += Theme.ControlHeight + gap;
            float tx = label;
            foreach (Button turn in _turns)
            {
                _laid[turn] = new UiRect(tx, y, Theme.Px(44f), Theme.ControlHeight);
                tx += Theme.Px(46f);
            }

            y += Theme.ControlHeight + gap;
            _laid[_sourceSize] = new UiRect(0f, y, width, Theme.ControlHeight);
            y += Theme.ControlHeight + Theme.Px(12f);
            if (place)
            {
                for (int i = 0; i < _turns.Length; i++)
                {
                    _turns[i].IsChecked = Math.Abs(plan.Choice.Fit.RotationDegrees - Turns[i]) < 0.5;
                }

                if (!_scale.IsDragging)
                {
                    _scale.Value = plan.Choice.Fit.Scale;
                }

                if (!_tone.IsDragging)
                {
                    _tone.Value = plan.Choice.Fit.Tone;
                }

                _sourceSize.IsChecked = plan.Choice.Fit.MatchSourceSize;
            }
        }

        // What to do with the choice, wrapping as the candidates do.
        int alike = Board?.Alike(plan.Name).Count ?? 1;
        if (place)
        {
            _alike.Text = alike > 1 ? string.Create(CultureInfo.InvariantCulture, $"Use for All {alike} Alike") : "Use for All Alike";
            _alike.IsEnabled = alike > 1;
            _reset.IsEnabled = plan.Choice.Origin != ChoiceOrigin.Suggested;
            _keep.IsEnabled = !plan.Choice.KeepsSource;
        }

        x = 0f;
        foreach (Button button in (Button[])[_keep, _reset, _alike])
        {
            button.Visibility = Visibility.Visible;
            float w = Theme.Font.MeasureWidth(button.Text, Theme.TextSize) + Theme.Px(24f);
            if (x > 0f && x + w > width)
            {
                x = 0f;
                y += Theme.ControlHeight + Theme.Px(4f);
            }

            _laid[button] = new UiRect(x, y, w, Theme.ControlHeight);
            x += w + Theme.Px(4f);
        }

        return y + Theme.ControlHeight + Theme.Px(8f) - top;
    }

    private void DrawLarge(UiPainter painter, (UiImage Image, int Width, int Height)? picture, UiRect box, string caption)
    {
        EditorDraw.Frame(painter, Theme, box, Theme.Background, Theme.Border);
        if (picture is { } shown)
        {
            painter.DrawSprite(shown.Image, box, new UiRect(0f, 0f, 1f, 1f), OpenIGI.Core.Graphics.Bgra32.White);
        }

        string fitted = Theme.SmallFont.Fit(caption, Theme.SmallTextSize, box.Width);
        painter.DrawText(Theme.SmallFont, fitted, new UiVec2(box.X, box.Bottom + Theme.Px(2f)), Theme.SmallTextSize, Theme.TextMuted);
    }

    private void Change(string name, Action<SurfaceBoard> change)
    {
        if (Board is not null)
        {
            _links.Change(name, change);
        }
    }

    // The selected texture's stand-in laid another way.
    private void Fit(Func<TextureFit, TextureFit> fit)
    {
        if (_primary() is { Choice.KeepsSource: false } plan)
        {
            Change("Lay the surface another way", b => b.SetFit(plan.Name, fit(plan.Choice.Fit)));
        }
    }

    private void UseForAlike()
    {
        if (_primary() is { } plan && Board is { } board)
        {
            IReadOnlyList<string> alike = board.Alike(plan.Name);
            Change(string.Create(CultureInfo.InvariantCulture, $"The same surface for {alike.Count} alike"), b =>
            {
                b.Choose(alike, plan.Choice.Igi);
                foreach (string texture in alike.Skip(1))
                {
                    b.SetFit(texture, plan.Choice.Fit);
                }
            });
        }
    }
}
