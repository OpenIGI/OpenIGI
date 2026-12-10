using System.Globalization;
using OpenIGI.Core.Collections;
using OpenIGI.Formats.Textures;
using OpenIGI.Import.Equivalents;
using OpenIGI.Input;
using OpenIGI.UI;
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
/// whole map, the matches to review, and the selected one's candidates and fit below or beside the list.
/// </summary>
/// <remarks>
/// <para>
/// The list: each card the map's own picture, an arrow, the game's stand-in, the texture's name and why it matched, a bar of how
/// much of the map it covers, a dot of how sure the match is, and a Keep / I.G.I. toggle on the card itself; select several
/// (Ctrl, Shift) and a toggle flips them all.
/// </para>
/// <para>
/// Docked narrow, the summary takes a row of its own, the look and the actions the next, and the selected texture goes under
/// the list in a pane that scrolls; wide, it goes beside the list. Every change is one step of the editor's history.
/// </para>
/// <para>
/// The review queue (<c>R</c>, or the Review button) walks the doubtful matches in order: <c>1</c>-<c>8</c> take a candidate,
/// <c>C</c> keeps the map's own, <c>Enter</c> accepts and moves on, <c>J</c>/<c>K</c> step, <c>Esc</c> leaves.
/// </para>
/// </remarks>
internal sealed class AssetsPanel : EditorElement
{
    private readonly AssetsLinks _links;
    private readonly AssetPictures _pictures;
    private readonly Selection<SurfacePlan> _selection = new();
    private readonly PairGrid<SurfacePlan> _list;
    private readonly AssetDetail _detail;
    private readonly ScrollPane _detailPane;
    private readonly Button[] _looks;
    private readonly Button _review;
    private readonly Button _apply;
    private IReadOnlyList<SurfacePlan> _shown = [];
    private bool _reviewing;
    private bool _narrow;
    private string? _detailFor;

    public AssetsPanel(EditorTheme theme, AssetsLinks links, UI.Rhi.RhiImageFactory images)
        : base(theme)
    {
        _links = links;
        _pictures = new AssetPictures(images);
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
                board.Choose([plan.Name], igi ? Stand(plan) : null);
            }
        });
        _list.HoverChanged += plan => _links.Hover(plan);
        _detail = new AssetDetail(theme, links, _pictures, () => Primary, () => [.. _selection.Items.Select(static p => p.Name)]);
        _detailPane = new ScrollPane(theme, _detail);

        string[] names = ["Original", "I.G.I.", "Mixed"];
        _looks = [.. Enumerable.Range(0, 3).Select(i => LookButton(names[i], (AssetLook)i))];
        _review = new Button(theme, "Review", KitIcon.Search) { Style = ButtonStyle.Flat, Tooltip = "Step through the matches worth a look (R)" };
        _review.Clicked += StartReview;
        _apply = new Button(theme, "Apply to Map", KitIcon.History) { Tooltip = "Rebuild the mission with these surfaces and reload it" };
        _apply.Clicked += () => _links.Apply();
        foreach (UiElement child in (UiElement[])[_list, _detailPane, .. _looks, _review, _apply])
        {
            AddChild(child);
        }
    }

    /// <inheritdoc/>
    public override bool Focusable => true;

    private SurfaceBoard? Board => _links.Board();

    private SurfacePlan? Primary => _selection.Primary is { } p ? Board?.Find(p.Name) : null;

    /// <summary>Frees the pictures.</summary>
    public void Release() => _pictures.Release();

    /// <summary>Selects the first match worth a look, else the texture covering most of the map, so the detail shows something at once.</summary>
    public void SelectFirst()
    {
        if (Board is { } board && (board.ReviewQueue.Count > 0 ? board.ReviewQueue[0] : board.Plans.Count > 0 ? board.Plans[0] : null) is { } first)
        {
            Select(first);
        }
    }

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

        // Another texture selected: its detail starts at its top.
        if (Primary?.Name != _detailFor)
        {
            _detailFor = Primary?.Name;
            _detailPane.Offset = 0f;
        }

        float pad = Theme.Px(6f);
        _narrow = contentRect.Width < Theme.Px(720f);
        float y = contentRect.Y + Theme.Px(6f) + (_narrow ? Theme.ControlHeight + Theme.Px(4f) : 0f);

        // The bar: the look, then Review and Apply at the right.
        float x = contentRect.X + (_narrow ? pad : Theme.Px(200f));
        foreach (Button look in _looks)
        {
            float w = Theme.Font.MeasureWidth(look.Text, Theme.TextSize) + Theme.Px(_narrow ? 14f : 22f);
            look.Place(context, new UiRect(x, y, w, Theme.ControlHeight));
            look.IsChecked = Board is { } board && (int)board.Look == Array.IndexOf(_looks, look);
            x += w + Theme.Px(2f);
        }

        float right = contentRect.Right - pad;
        _apply.Text = _narrow ? "Apply" : "Apply to Map";
        float applyWidth = Theme.Font.MeasureWidth(_apply.Text, Theme.TextSize) + Theme.Px(40f);
        _apply.Place(context, new UiRect(right - applyWidth, y, applyWidth, Theme.ControlHeight));
        _apply.IsEnabled = Board is not null && !_links.IsApplying();
        int queued = Board?.Counts.Review ?? 0;
        _review.Text = queued > 0 ? string.Create(CultureInfo.InvariantCulture, $"Review {queued}") : "Review";
        _review.IsEnabled = queued > 0;
        float reviewWidth = Theme.Font.MeasureWidth(_review.Text, Theme.TextSize) + Theme.Px(40f);
        _review.Place(context, new UiRect(MathF.Max(x + Theme.Px(4f), right - applyWidth - reviewWidth - Theme.Px(4f)), y, reviewWidth, Theme.ControlHeight));

        // The list, and the selected texture under it (narrow) or beside it (wide).
        float top = y + Theme.ControlHeight + Theme.Px(6f) + (_reviewing ? Theme.RowHeight : 0f);
        if (_narrow)
        {
            float listBottom = top + MathF.Round((contentRect.Bottom - top) * 0.45f);
            _list.Place(context, UiRect.FromEdges(contentRect.X, top, contentRect.Right, listBottom));
            _detailPane.Place(context, UiRect.FromEdges(contentRect.X + pad, listBottom + Theme.Px(8f), contentRect.Right, contentRect.Bottom));
        }
        else
        {
            float split = contentRect.X + MathF.Round(contentRect.Width * 0.56f);
            _list.Place(context, UiRect.FromEdges(contentRect.X, top, split, contentRect.Bottom));
            _detailPane.Place(context, UiRect.FromEdges(split + Theme.Px(12f), top, contentRect.Right, contentRect.Bottom));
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
            _detail.Pick(digit);
            return true;
        }

        switch (e.Key)
        {
            case KeyCode.R:
                StartReview();
                return true;
            case KeyCode.C:
                _detail.Keep();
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
        EditorDraw.Label(painter, Theme, summary, new UiRect(Bounds.X + pad, Bounds.Y + Theme.Px(6f), _narrow ? Bounds.Width - (pad * 2f) : Theme.Px(190f), Theme.ControlHeight), Theme.TextMuted);
        if (_reviewing && Board?.ReviewQueue is { } queue)
        {
            int at = Primary is { } reviewed ? queue.ToList().FindIndex(p => p.Name == reviewed.Name) + 1 : 0;
            string line = queue.Count == 0 ? "All set"
                : at > 0 ? string.Create(CultureInfo.InvariantCulture, $"Reviewing {at} of {queue.Count} · 1-8 pick · C keep · Enter accept · J/K step · Esc stop")
                : string.Create(CultureInfo.InvariantCulture, $"{queue.Count} left to review · J next");
            EditorDraw.Label(painter, Theme, Theme.Font.Fit(line, Theme.TextSize, Bounds.Width - (pad * 2f)), new UiRect(Bounds.X + pad, _list.Bounds.Y - Theme.RowHeight, Bounds.Width - (pad * 2f), Theme.RowHeight), Theme.Accent);
        }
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

    private void Select(SurfacePlan plan)
    {
        SurfacePlan current = _shown.FirstOrDefault(p => p.Name == plan.Name) ?? plan;
        _selection.Set(current);
        _list.Reveal(current);
    }

    private static string? Stand(SurfacePlan plan) => plan.Choice.Igi ?? (plan.Candidates.Count > 0 ? plan.Candidates[0].Entry.Name : null);
}
