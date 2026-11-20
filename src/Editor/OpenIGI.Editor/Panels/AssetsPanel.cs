using System.Globalization;
using OpenIGI.Core.Collections;
using OpenIGI.Formats.Textures;
using OpenIGI.Import.Equivalents;
using OpenIGI.Input;
using OpenIGI.UI;
using OpenIGI.UI.Drawing;
using OpenIGI.UI.Editor.Input;
using OpenIGI.UI.Editor.Theme;
using OpenIGI.UI.Editor.Widgets;
using OpenIGI.UI.Kit;
using OpenIGI.UI.Layout;

namespace OpenIGI.Editor.Panels;

/// <summary>What the Assets panel asks of the editor: the board, pictures, steps, and the rebuild.</summary>
/// <param name="Board">The open imported map's surfaces, or <see langword="null"/> when the open mission is no import (or it is still loading).</param>
/// <param name="SourcePicture">A source texture's picture, by name.</param>
/// <param name="GamePicture">One of the game's textures, by name.</param>
/// <param name="Change">Makes a change to the board as one step that can be taken back, named.</param>
/// <param name="Apply">Rebuilds the mission with the choices made, and reloads it.</param>
/// <param name="IsApplying">Whether a rebuild is running.</param>
/// <param name="Hover">Says which texture the pointer is over, or none, for the viewport to show where it is drawn.</param>
internal sealed record AssetsLinks(
    Func<SurfaceBoard?> Board,
    Func<string, TextureImage?> SourcePicture,
    Func<string, TextureImage?> GamePicture,
    Action<string, Action<SurfaceBoard>> Change,
    Action Apply,
    Func<bool> IsApplying,
    Action<SurfacePlan?> Hover);

/// <summary>
/// An imported map's surfaces: each of its textures beside what it is drawn as, most of the map first, with the look for the
/// whole map, the matches to review, and for the selected one its candidates and how it is laid.
/// </summary>
/// <remarks>
/// <para>
/// The list: each card the map's own picture, an arrow, the game's stand-in, the texture's name and why it matched, a bar of how
/// much of the map it covers, a dot of how sure the match is, and a Keep / I.G.I. toggle on the card itself; select several
/// (Ctrl, Shift) and a toggle flips them all.
/// </para>
/// <para>
/// The detail: the two pictures large, the eight candidates (click one to use it), the fit (scale, turn, tone, the source's
/// own size), and Keep its own, Back to suggestion and Use for all alike. Every change is one step of the editor's history.
/// </para>
/// <para>
/// The review queue (<c>R</c>, or the Review button) walks the doubtful matches in order: <c>1</c>-<c>8</c> take a candidate,
/// <c>C</c> keeps the map's own, <c>Enter</c> accepts and moves on, <c>J</c>/<c>K</c> step, <c>Esc</c> leaves.
/// </para>
/// </remarks>
internal sealed class AssetsPanel : EditorElement
{
    private const int Thumb = 96;

    private static readonly int[] Turns = [0, 90, 180, 270];

    private readonly AssetsLinks _links;
    private readonly RhiPictures _pictures;
    private readonly Selection<SurfacePlan> _selection = new();
    private readonly PairGrid<SurfacePlan> _list;
    private readonly Button[] _looks;
    private readonly Button _review;
    private readonly Button _apply;
    private readonly Button _keep;
    private readonly Button _reset;
    private readonly Button _alike;
    private readonly Button[] _turns;
    private readonly Slider _scale;
    private readonly Slider _tone;
    private readonly CheckBox _sourceSize;
    private readonly List<Button> _candidates = [];
    private IReadOnlyList<SurfacePlan> _shown = [];
    private bool _reviewing;

    public AssetsPanel(EditorTheme theme, AssetsLinks links, UI.Rhi.RhiImageFactory images)
        : base(theme)
    {
        _links = links;
        _pictures = new RhiPictures(images);
        _list = new PairGrid<SurfacePlan>(
            theme,
            new PairSource<SurfacePlan>
            {
                Items = () => _shown,
                Label = static p => p.Name,
                Detail = static p => p.Signature is null ? "Missing in the map's game files: I.G.I.'s match stands in."
                    : p.Choice.KeepsSource ? (p.Choice.Origin == ChoiceOrigin.Person ? "Kept as it is, by you" : "Kept as it is")
                    : p.Candidates.FirstOrDefault(c => c.Entry.Name == p.Choice.Igi)?.Why ?? p.Choice.Igi,
                Left = p => _pictures.Get("cs:" + p.Name, () => _links.SourcePicture(p.Name)),
                Right = p => Stand(p) is { } igi ? _pictures.Get("igi:" + igi, () => _links.GamePicture(igi)) : null,
                Share = static p => p.Share,
                Confidence = static p => p.Candidates.FirstOrDefault(c => c.Entry.Name == p.Choice.Igi)?.Confidence,
                UsesRight = static p => !p.Choice.KeepsSource,
                CanUseRight = static p => p.Candidates.Count > 0,
                Choices = ("Keep", "I.G.I."),
            },
            _selection)
        { EmptyText = "Open an imported map to see its surfaces here." };
        _list.Toggled += (plans, igi) => Change(igi ? "Use I.G.I.'s surface" : "Keep the map's own surface", board =>
        {
            foreach (SurfacePlan plan in plans)
            {
                board.Choose([plan.Name], igi ? Best(plan) : null);
            }
        });
        _list.HoverChanged += plan => _links.Hover(plan);

        string[] names = ["Original", "I.G.I.", "Mixed"];
        _looks = [.. Enumerable.Range(0, 3).Select(i => LookButton(names[i], (AssetLook)i))];
        _review = new Button(theme, "Review", KitIcon.Search) { Style = ButtonStyle.Flat, Tooltip = "Step through the matches worth a look (R)" };
        _review.Clicked += StartReview;
        _apply = new Button(theme, "Apply to Map", KitIcon.History) { Tooltip = "Rebuild the mission with these surfaces and reload it" };
        _apply.Clicked += () => _links.Apply();

        _keep = new Button(theme, "Keep Its Own") { Tooltip = "Draw this texture as the map's game drew it (C)" };
        _keep.Clicked += () => Change("Keep the map's own surface", b => b.Choose(Selected(), null));
        _reset = new Button(theme, "Back to Suggestion") { Style = ButtonStyle.Flat, Tooltip = "Forget your choice: the look decides again" };
        _reset.Clicked += () => Change("Back to the suggested surface", b => b.Suggest(Selected()));
        _alike = new Button(theme, "Use for All Alike") { Style = ButtonStyle.Flat, Tooltip = "The same choice for every texture made of the same stuff that looks close" };
        _alike.Clicked += UseForAlike;
        _turns = [.. Turns.Select(degrees =>
        {
            Button turn = new(theme, string.Create(CultureInfo.InvariantCulture, $"{degrees}°")) { IsToggle = true, Style = ButtonStyle.Flat };
            turn.Clicked += () => Fit(f => f with { RotationDegrees = degrees });
            return turn;
        })];
        _scale = new Slider(theme) { Minimum = 0.25, Maximum = 4, Logarithmic = true };
        _scale.ValueChanged += (value, done) =>
        {
            if (done)
            {
                Fit(f => f with { Scale = value });
            }
        };
        _tone = new Slider(theme) { Minimum = 0, Maximum = 1 };
        _tone.ValueChanged += (value, done) =>
        {
            if (done)
            {
                Fit(f => f with { Tone = value });
            }
        };
        _sourceSize = new CheckBox(theme, "Repeat as often as the map's own did");
        _sourceSize.Clicked += () => Fit(f => f with { MatchSourceSize = !f.MatchSourceSize });

        foreach (UiElement child in (UiElement[])[_list, .. _looks, _review, _apply, _keep, _reset, _alike, .. _turns, _scale, _tone, _sourceSize])
        {
            AddChild(child);
        }
    }

    /// <inheritdoc/>
    public override bool Focusable => true;

    private SurfaceBoard? Board => _links.Board();

    private SurfacePlan? Primary => _selection.Primary is { } p ? Board?.Find(p.Name) : null;

    private float Bar => Theme.ControlHeight + Theme.Px(12f);

    /// <summary>Frees the pictures.</summary>
    public void Release() => _pictures.Release();

    /// <summary>Starts the review queue at its first doubtful match, as the banner's Review does.</summary>
    public void StartReview()
    {
        if (Board?.ReviewQueue is not { Count: > 0 } queue)
        {
            _reviewing = false;
            return;
        }

        _reviewing = true;
        Select(queue[0]);
    }

    /// <inheritdoc/>
    protected override UiVec2 MeasureContent(LayoutContext context, UiVec2 available) => available;

    /// <inheritdoc/>
    protected override void ArrangeContent(LayoutContext context, UiRect contentRect)
    {
        _shown = Board?.Plans ?? [];
        _pictures.Pump();

        // A plan is a new object after every change: the selection follows its textures by name.
        if (_selection.Items.Any(p => !_shown.Contains(p)))
        {
            HashSet<string> names = [.. _selection.Items.Select(static p => p.Name)];
            _selection.Set(_shown.Where(p => names.Contains(p.Name)));
        }
        float pad = Theme.Px(6f);
        float y = contentRect.Y + Theme.Px(6f);

        // The bar: the look, then Review and Apply at the right.
        float x = contentRect.X + Theme.Px(200f);
        foreach (Button look in _looks)
        {
            float w = Theme.Font.MeasureWidth(look.Text, Theme.TextSize) + Theme.Px(22f);
            look.Place(context, new UiRect(x, y, w, Theme.ControlHeight));
            look.IsChecked = Board is { } board && (int)board.Look == Array.IndexOf(_looks, look);
            x += w + Theme.Px(2f);
        }

        float right = contentRect.Right - pad;
        float applyWidth = Theme.Font.MeasureWidth(_apply.Text, Theme.TextSize) + Theme.Px(44f);
        _apply.Place(context, new UiRect(right - applyWidth, y, applyWidth, Theme.ControlHeight));
        _apply.IsEnabled = Board is not null && !_links.IsApplying();
        int queued = Board?.Counts.Review ?? 0;
        _review.Text = queued > 0 ? string.Create(CultureInfo.InvariantCulture, $"Review {queued}") : "Review";
        _review.IsEnabled = queued > 0;
        float reviewWidth = Theme.Font.MeasureWidth(_review.Text, Theme.TextSize) + Theme.Px(44f);
        _review.Place(context, new UiRect(right - applyWidth - reviewWidth - Theme.Px(6f), y, reviewWidth, Theme.ControlHeight));

        // The list on the left, the selected texture on the right.
        float split = contentRect.X + MathF.Round(contentRect.Width * 0.56f);
        _list.Place(context, UiRect.FromEdges(contentRect.X, contentRect.Y + Bar, split, contentRect.Bottom));

        float dx = split + Theme.Px(12f), dw = MathF.Max(Theme.Px(160f), contentRect.Right - dx - pad);
        float picture = MathF.Min(Theme.Px(128f), (dw - Theme.Px(30f)) * 0.5f);
        float row = contentRect.Y + Bar + picture + (Theme.RowHeight * 2f) + Theme.Px(16f);
        SurfacePlan? plan = Primary;
        bool show = plan is not null;

        // Candidates: up to eight small buttons, each a game texture's name, in a row that wraps.
        while (_candidates.Count < EquivalentMatcher.Offered)
        {
            int at = _candidates.Count;
            Button candidate = new(Theme) { Style = ButtonStyle.Flat, IsToggle = true };
            candidate.Clicked += () => Pick(at);
            _candidates.Add(candidate);
            AddChild(candidate);
        }

        float cx = dx, cy = row + Theme.RowHeight;
        for (int i = 0; i < _candidates.Count; i++)
        {
            Button button = _candidates[i];
            EquivalentCandidate? offered = plan is not null && i < plan.Candidates.Count ? plan.Candidates[i] : null;
            button.Visibility = offered is null ? Visibility.Collapsed : Visibility.Visible;
            if (offered is null)
            {
                continue;
            }

            button.Text = string.Create(CultureInfo.InvariantCulture, $"{i + 1}  {offered.Entry.Name}");
            button.Tooltip = string.Create(CultureInfo.InvariantCulture, $"{offered.Why} · sure {offered.Confidence:P0}");
            button.IsChecked = plan!.Choice.Igi == offered.Entry.Name;
            float w = Theme.Font.MeasureWidth(button.Text, Theme.TextSize) + Theme.Px(18f);
            if (cx + w > dx + dw)
            {
                cx = dx;
                cy += Theme.ControlHeight + Theme.Px(4f);
            }

            button.Place(context, new UiRect(cx, cy, w, Theme.ControlHeight));
            cx += w + Theme.Px(4f);
        }

        // The fit, then what to do with the choice.
        float fy = cy + Theme.ControlHeight + Theme.RowHeight + Theme.Px(14f);
        float label = Theme.Px(70f);
        bool stood = plan is { Choice.KeepsSource: false };
        _scale.Place(context, new UiRect(dx + label, fy, dw - label, Theme.ControlHeight));
        _tone.Place(context, new UiRect(dx + label, fy + Theme.ControlHeight + Theme.Px(6f), dw - label, Theme.ControlHeight));
        float ty = fy + ((Theme.ControlHeight + Theme.Px(6f)) * 2f);
        float tx = dx + label;
        foreach (Button turn in _turns)
        {
            float w = Theme.Px(44f);
            turn.Place(context, new UiRect(tx, ty, w, Theme.ControlHeight));
            turn.IsChecked = plan is not null && Math.Abs(plan.Choice.Fit.RotationDegrees - double.Parse(turn.Text.TrimEnd('°'), CultureInfo.InvariantCulture)) < 0.5;
            tx += w + Theme.Px(2f);
        }

        _sourceSize.Place(context, new UiRect(dx, ty + Theme.ControlHeight + Theme.Px(6f), dw, Theme.ControlHeight));
        float by = ty + ((Theme.ControlHeight + Theme.Px(6f)) * 2f) + Theme.Px(6f);
        float bx = dx;
        foreach (Button button in (Button[])[_keep, _reset, _alike])
        {
            float w = Theme.Font.MeasureWidth(button.Text, Theme.TextSize) + Theme.Px(24f);
            button.Place(context, new UiRect(bx, by, w, Theme.ControlHeight));
            bx += w + Theme.Px(4f);
        }

        if (plan is not null)
        {
            if (!_scale.IsDragging)
            {
                _scale.Value = plan.Choice.Fit.Scale;
            }

            if (!_tone.IsDragging)
            {
                _tone.Value = plan.Choice.Fit.Tone;
            }

            _sourceSize.IsChecked = plan.Choice.Fit.MatchSourceSize;
            int alike = Board!.Alike(plan.Name).Count;
            _alike.Text = alike > 1 ? string.Create(CultureInfo.InvariantCulture, $"Use for All {alike} Alike") : "Use for All Alike";
            _alike.IsEnabled = alike > 1;
            _reset.IsEnabled = plan.Choice.Origin != ChoiceOrigin.Suggested;
            _keep.IsEnabled = !plan.Choice.KeepsSource;
        }

        foreach (UiElement fit in (UiElement[])[_scale, _tone, _sourceSize, .. _turns])
        {
            fit.Visibility = show && stood ? Visibility.Visible : Visibility.Collapsed;
        }

        foreach (Button act in (Button[])[_keep, _reset, _alike])
        {
            act.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    /// <inheritdoc/>
    protected override bool OnKeyDown(in KeyEvent e)
    {
        if (Board is not { } board || Primary is not { } plan)
        {
            if (e.Key == KeyCode.R)
            {
                StartReview();
                return true;
            }

            return false;
        }

        int digit = e.Key - KeyCode.D1;
        if (digit is >= 0 and < EquivalentMatcher.Offered)
        {
            Pick(digit);
            return true;
        }

        switch (e.Key)
        {
            case KeyCode.R:
                StartReview();
                return true;
            case KeyCode.C:
                Change("Keep the map's own surface", b => b.Choose([plan.Name], null));
                return true;
            case KeyCode.Return or KeyCode.NumpadEnter when _reviewing:
                // Accepted as it stands: the suggestion becomes the person's, and the queue moves on.
                if (plan.Choice.Origin == ChoiceOrigin.Suggested)
                {
                    Change("Accept the suggested surface", b => b.Choose([plan.Name], plan.Choice.Igi));
                }

                StepReview(1);
                return true;
            case KeyCode.J:
                StepReview(1);
                return true;
            case KeyCode.K:
                StepReview(-1);
                return true;
            case KeyCode.Escape when _reviewing:
                _reviewing = false;
                return true;
            default:
                return false;
        }

        void StepReview(int by)
        {
            IReadOnlyList<SurfacePlan> queue = board.ReviewQueue;
            if (queue.Count == 0)
            {
                _reviewing = false;
                return;
            }

            int at = queue.ToList().FindIndex(p => p.Name == plan.Name);
            Select(queue[Math.Clamp(at + by, 0, queue.Count - 1)]);
        }
    }

    /// <inheritdoc/>
    protected override void OnDraw(UiPainter painter)
    {
        painter.FillRect(Bounds, Theme.Panel);
        float pad = Theme.Px(8f);
        string summary = Board?.Counts is { } counts
            ? string.Create(CultureInfo.InvariantCulture, $"{counts.Total} textures · {counts.Igi} I.G.I. · {counts.Own} own{(counts.Review > 0 ? $" · {counts.Review} to review" : string.Empty)}")
            : _links.IsApplying() ? "Rebuilding…" : "No imported map open";
        EditorDraw.Label(painter, Theme, summary, new UiRect(Bounds.X + pad, Bounds.Y + Theme.Px(6f), Theme.Px(190f), Theme.ControlHeight), Theme.TextMuted);
        if (_reviewing && Board?.ReviewQueue is { Count: > 0 } queue && Primary is { } reviewed)
        {
            int at = queue.ToList().FindIndex(p => p.Name == reviewed.Name) + 1;
            string line = at > 0
                ? string.Create(CultureInfo.InvariantCulture, $"Reviewing {at} of {queue.Count} · 1-8 pick · C keep · Enter accept · J/K step · Esc stop")
                : "All set";
            EditorDraw.Label(painter, Theme, line, new UiRect(_list.Bounds.X + pad, _list.Bounds.Y - Theme.RowHeight - Theme.Px(2f), _list.Bounds.Width, Theme.RowHeight), Theme.Accent);
        }

        if (Primary is not { } plan)
        {
            return;
        }

        // The two pictures large, the texture's name and what it is.
        float dx = _list.Bounds.Right + Theme.Px(12f), dy = _list.Bounds.Y;
        float dw = Bounds.Right - dx - Theme.Px(6f);
        float size = MathF.Min(Theme.Px(128f), (dw - Theme.Px(30f)) * 0.5f);
        DrawLarge(painter, _pictures.Get("cs:" + plan.Name, () => _links.SourcePicture(plan.Name)), new UiRect(dx, dy, size, size), "The map's own");
        DrawLarge(painter, Stand(plan) is { } igi ? _pictures.Get("igi:" + igi, () => _links.GamePicture(igi)) : null, new UiRect(dx + size + Theme.Px(30f), dy, size, size), Stand(plan) ?? "No match");
        EditorDraw.Label(painter, Theme, plan.Name, new UiRect(dx, dy + size + Theme.Px(18f), dw, Theme.RowHeight), Theme.Text, strong: true);
        string facts = string.Create(CultureInfo.InvariantCulture,
            $"{plan.Surface.ToString().ToLowerInvariant()} · covers {plan.Share:P0} of the map · {(plan.Choice.Origin == ChoiceOrigin.Person ? "chosen by you" : plan.Choice.Origin == ChoiceOrigin.Library ? "from your library" : "suggested")}");
        EditorDraw.Label(painter, Theme, facts, new UiRect(dx, dy + size + Theme.Px(18f) + Theme.RowHeight, dw, Theme.RowHeight), Theme.TextMuted);
        float candidatesY = _candidates.FirstOrDefault(static c => c.Visibility == Visibility.Visible)?.Bounds.Y ?? 0f;
        if (candidatesY > 0f)
        {
            EditorDraw.Label(painter, Theme, "CANDIDATES", new UiRect(dx, candidatesY - Theme.RowHeight, dw, Theme.RowHeight), Theme.TextDisabled, strong: true);
        }

        if (_scale.Visibility == Visibility.Visible)
        {
            EditorDraw.Label(painter, Theme, "FIT", new UiRect(dx, _scale.Bounds.Y - Theme.RowHeight, dw, Theme.RowHeight), Theme.TextDisabled, strong: true);
            EditorDraw.Label(painter, Theme, "Scale", new UiRect(dx, _scale.Bounds.Y, Theme.Px(70f), Theme.ControlHeight), Theme.TextMuted);
            EditorDraw.Label(painter, Theme, "Tone", new UiRect(dx, _tone.Bounds.Y, Theme.Px(70f), Theme.ControlHeight), Theme.TextMuted);
            EditorDraw.Label(painter, Theme, "Turn", new UiRect(dx, _turns[0].Bounds.Y, Theme.Px(70f), Theme.ControlHeight), Theme.TextMuted);
        }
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

    private Button LookButton(string text, AssetLook look)
    {
        Button button = new(Theme, text) { IsToggle = true, Style = ButtonStyle.Flat, Tooltip = "The look for the whole map; your own choices stay" };
        button.Clicked += () => Change(string.Create(CultureInfo.InvariantCulture, $"Give the map the {text} look"), b => b.SetLook(look));
        return button;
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
        if (Primary is { Choice.KeepsSource: false } plan)
        {
            Change("Lay the surface another way", b => b.SetFit(plan.Name, fit(plan.Choice.Fit)));
        }
    }

    private void Pick(int candidate)
    {
        if (Primary is { } plan && candidate < plan.Candidates.Count)
        {
            string chosen = plan.Candidates[candidate].Entry.Name;
            Change($"Use {chosen} for {plan.Name}", b => b.Choose(Selected(), chosen));
        }
    }

    private void UseForAlike()
    {
        if (Primary is { } plan && Board is { } board)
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

    private IReadOnlyList<string> Selected() => [.. _selection.Items.Select(static p => p.Name)];

    private void Select(SurfacePlan plan)
    {
        SurfacePlan? current = _shown.FirstOrDefault(p => p.Name == plan.Name) ?? plan;
        _selection.Set(current);
        _list.Reveal(current);
    }

    private static string? Stand(SurfacePlan plan) => plan.Choice.Igi ?? (plan.Candidates.Count > 0 ? plan.Candidates[0].Entry.Name : null);

    private static string? Best(SurfacePlan plan) => plan.Candidates.Count > 0 ? plan.Candidates[0].Entry.Name : null;

    // Pictures shown small, made a few a frame and kept by name.
    private sealed class RhiPictures(UI.Rhi.RhiImageFactory images)
    {
        private const int PerFrame = 4;
        private readonly Dictionary<string, (UiImage Image, int Width, int Height)?> _made = new(StringComparer.Ordinal);
        private int _madeThisFrame;

        public (UiImage Image, int Width, int Height)? Get(string key, Func<TextureImage?> make)
        {
            if (_made.TryGetValue(key, out var made))
            {
                return made;
            }

            if (_madeThisFrame >= PerFrame)
            {
                return null;
            }

            _madeThisFrame++;
            (UiImage, int, int)? picture = null;
            if (make() is { } image)
            {
                TextureImage small = Small(image);
                picture = (images.CreateImage(small.Width, small.Height, small.Pixels), small.Width, small.Height);
            }

            _made[key] = picture;
            return picture;
        }

        public void Pump() => _madeThisFrame = 0;

        public void Release()
        {
            foreach ((UiImage Image, int, int)? made in _made.Values)
            {
                if (made is { } picture)
                {
                    images.DestroyImage(picture.Image);
                }
            }

            _made.Clear();
        }

        // The smallest level of its chain that still fills a thumbnail.
        private static TextureImage Small(TextureImage image)
        {
            if (image.Width <= Thumb && image.Height <= Thumb)
            {
                return image;
            }

            TextureImage chain = image.MipLevels > 1 ? image : image.WithMipChain();
            for (int level = 1; level < chain.MipLevels; level++)
            {
                (int w, int h) = chain.GetLevelSize(level);
                if (w <= Thumb && h <= Thumb)
                {
                    return TextureImage.FromPixels(w, h, chain.GetLevel(level).ToArray());
                }
            }

            return image;
        }
    }
}
