using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Presentation.Text;
using OpenIGI.Rendering;
using OpenIGI.UI.Layout;
using OpenIGI.UI.Text;
using OpenIGI.UI.Widgets;
using OpenIGI.UI;

namespace OpenIGI.Presentation.Rendering;

/// <summary>Renders the developer diagnostics panels with the shared, modern UI vocabulary.</summary>
/// <remarks>
/// This renderer is deliberately separate from <c>StatusScreenRenderer</c>. The retail HUD uses
/// the game's bitmap status face, which is the right choice for faithful gameplay presentation but made
/// the F12 diagnostics inherit its green colour and pixel font. Diagnostics are a developer surface, so
/// they use the same Barlow widgets as the rest of the modern interface and never read a graphics preset
/// or menu renderer setting.
/// </remarks>
public sealed class DebugOverlayRenderer : IDisposable
{
    private const float InsetDesign = 18f;
    private const float PanelGapDesign = 10f;
    private const float PanelWidthDesign = 720f;
    private const float RuleWidthDesign = 112f;
    private const float RuleHeightDesign = 2f;
    private const float SpacingDesign = 6f;
    private const float PaddingHorizontalDesign = 14f;
    private const float PaddingVerticalDesign = 12f;
    private const float HeadingSizeDesign = 20f;
    private const float BodySizeDesign = 16f;

    private readonly IGraphicsDevice _device;
    private readonly IOpenIgiLogger _logger;
    private UiFont? _body;
    private UiTheme? _theme;
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="DebugOverlayRenderer"/> class.</summary>
    /// <param name="device">The device the panels are drawn with.</param>
    /// <param name="logger">Told when the interface font cannot be found.</param>
    public DebugOverlayRenderer(IGraphicsDevice device, IOpenIgiLogger logger)
    {
        ArgumentNullException.ThrowIfNull(device);
        ArgumentNullException.ThrowIfNull(logger);
        _device = device;
        _logger = logger;
    }

    /// <summary>Gets whether the font and theme the panels are set in have loaded.</summary>
    public bool IsReady => _body is not null && _theme is not null;

    /// <summary>Loads the interface font and theme the panels are set in.</summary>
    /// <returns><see langword="true"/> when they loaded and the overlay can draw.</returns>
    public bool Load()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!UiFontLibrary.TypographyAvailable)
        {
            _logger.Warning(
                "DebugOverlay",
                $"No interface font at {UiFontLibrary.FontsDirectory}; diagnostics cannot draw.");
            return false;
        }

        try
        {
            // The design's shared faces and palette, so F12 reads as part of the same interface. It does
            // not depend on the menus having loaded: the shared set is made on first use, so diagnostics
            // stay available under the vanilla menu or any render preset.
            UI.Kit.IgiTypography typography = UiFontLibrary.Typography(_device);
            _body = typography.Body;
            _theme = typography.CreateTheme();
            _theme.BodyTextSize = BodySizeDesign;
            _theme.HeadingTextSize = HeadingSizeDesign;
            _theme.Panel = UI.Widgets.UiPalette.GlassMenu;
            _theme.Shadow = Bgra32.FromRgba(0, 0, 0, 190);
            return true;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException)
        {
            _logger.Warning("DebugOverlay", $"Could not load the diagnostics font: {ex.Message}");
            _body = null;
            _theme = null;
            return false;
        }
    }

    /// <summary>Draws the F12 state panel in the top-right corner.</summary>
    /// <returns>The rendered panel height in pixels.</returns>
    public float Draw(SpriteBatch batch, IReadOnlyList<string> lines, int screenWidth, int screenHeight)
    {
        return DrawPanel(batch, "DEBUG TELEMETRY", lines, screenWidth, screenHeight, topOffsetPixels: 0f);
    }

    /// <summary>Draws a diagnostics panel in the top-right corner, optionally below another panel.</summary>
    /// <param name="batch">The 2D batch, already begun under a 2D projection.</param>
    /// <param name="lines">The lines, top to bottom.</param>
    /// <param name="screenWidth">The back buffer's width in pixels.</param>
    /// <param name="screenHeight">The back buffer's height in pixels.</param>
    /// <param name="topOffsetPixels">Additional top offset in pixels for stacking below another panel.</param>
    /// <returns>The rendered panel height in pixels.</returns>
    public float DrawTopRight(
        SpriteBatch batch,
        IReadOnlyList<string> lines,
        int screenWidth,
        int screenHeight,
        float topOffsetPixels = 0f)
    {
        return DrawPanel(batch, "FRAME TIMING", lines, screenWidth, screenHeight, topOffsetPixels);
    }

    /// <summary>Draws marks placed in the world — lines, filled capsules and labels — already projected to the screen.</summary>
    /// <param name="batch">The batch, begun under a 2D projection of the window.</param>
    /// <param name="marks">The marks.</param>
    /// <param name="screenWidth">The window width, in pixels.</param>
    /// <param name="screenHeight">The window height, in pixels.</param>
    /// <remarks>
    /// A capsule is drawn as its silhouette from where the eye is: a band as wide as it looks between two
    /// discs at its ends, translucent so the body under it still shows.
    /// </remarks>
    public void DrawScreenMarks(SpriteBatch batch, IReadOnlyList<ScreenMark> marks, int screenWidth, int screenHeight)
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentNullException.ThrowIfNull(marks);
        if (_body is not { } font)
        {
            return;
        }

        var context = new LayoutContext(Math.Max(1, screenWidth), Math.Max(1, screenHeight));
        var painter = UiPainter.Create(batch, context);
        float size = MathF.Max(10f, context.Px(13f));
        foreach (ScreenMark mark in marks)
        {
            if (mark.Label is null)
            {
                painter.StrokeLine(mark.From, mark.To, mark.FromRadius + mark.ToRadius, mark.Color);
                painter.FillArc(mark.From, 0f, mark.FromRadius, 0f, MathF.Tau, mark.Color);
                painter.FillArc(mark.To, 0f, mark.ToRadius, 0f, MathF.Tau, mark.Color);
                continue;
            }

            painter.StrokeLine(mark.From, mark.To, MathF.Max(1f, context.Px(1.5f)), mark.Color);
            painter.FillDiamond(mark.From, MathF.Max(3f, context.Px(4f)), mark.Color);
            painter.DrawLabel(
                font, mark.Label, new UiVec2(mark.From.X + 4f, mark.From.Y - (size * 0.5f)), size, Bgra32.FromRgba(0, 0, 0, 200), 0f);
            painter.DrawLabel(
                font, mark.Label, new UiVec2(mark.From.X + 3f, mark.From.Y - (size * 0.5f) - 1f), size, Bgra32.FromRgba(255, 255, 255, 240), 0f);
        }
    }

    /// <summary>Brief feedback for a material comparison, away from the crosshair.</summary>
    public void DrawMaterialStatus(SpriteBatch batch, string message, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(batch);
        if (_body is not { } font)
        {
            return;
        }

        var context = new LayoutContext(width, height);
        var painter = UiPainter.Create(batch, context);
        float size = Math.Max(14f, context.Px(18f));
        float pad = size * 0.6f;
        var box = new UiRect(2 * pad, 2 * pad, font.MeasureWidth(message, size) + (2 * pad), font.LineHeight(size) + pad);
        painter.FillRect(box, Bgra32.FromRgba(8, 15, 23, 222));
        painter.DrawLabel(font, message, new UiVec2(box.X + pad, box.Y + (pad * 0.5f)), size, Bgra32.FromRgba(159, 244, 209, 255), 0f);
    }

    /// <summary>Pin the texture key and resolved base properties to each sampled surface.</summary>
    public void DrawMaterialLabels(SpriteBatch batch, MaterialLabelGrid grid, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentNullException.ThrowIfNull(grid);
        if (_body is not { } font)
        {
            return;
        }

        var context = new LayoutContext(width, height);
        var painter = UiPainter.Create(batch, context);
        float size = Math.Max(13f, context.Px(16f));
        float line = font.LineHeight(size);
        var drawn = new HashSet<(string?, int, int, SurfaceMaterial)>();
        var boxes = new List<UiRect>();
        const int horizontal = MaterialLabelGrid.HalfWidth;
        const int vertical = MaterialLabelGrid.HalfHeight;
        if (MaterialCVars.ModelInspection.Value == 3 && MaterialCVars.MaterialLabels.Value == 2)
        {
            var hit = grid.At(0, 0);
            var m = hit.Material;
            _logger.Information("Inspector", FormattableString.Invariant(
                $"HDHit {hit.Texture ?? "-"} {hit.Image.Width} {hit.Image.Height} {hit.Image.Replaced} {m.AuthoredDetail} {m.Glass} {m.Emissive} {hit.Depth}"));
        }

        // The crosshair always gets first choice, then expand outwards until the screen is covered.
        for (int ring = 0; ring <= horizontal; ring++)
        {
            int rows = Math.Min(vertical, ring);
            for (int y = -rows; y <= rows; y++)
            {
                for (int x = -ring; x <= ring; x++)
                {
                    if (Math.Max(Math.Abs(x), Math.Abs(y)) != ring)
                    {
                        continue;
                    }

                    var hit = grid.At(x, y);
                    var m = hit.Material;
                    var key = (hit.Texture, hit.Tile, hit.Layer, m);
                    if (hit.Depth == 0 || drawn.Contains(key))
                    {
                        continue;
                    }

                    string name = hit.Texture ?? "(untextured)";
                    if (hit.Tile < 0)
                    {
                        name += "   /   " + grid.Library.LabelFor(hit.Texture);
                    }
                    else if (hit.TileName is not null)
                    {
                        name += "   /   " + hit.TileName;
                    }

                    string detail = hit.Tile >= 0 && hit.Layer == -1 ? $"Atlas tile {hit.Tile}"
                        : hit.Tile >= 0
                        ? $"Tile {hit.Tile}   Material {hit.Layer}"
                        : m.AuthoredDetail ? "PBR   R / M from maps"
                        : FormattableString.Invariant($"R {m.Roughness:F2}   M {m.Metallic:F2}")
                            + (m.PorousAlbedoScale is float scale ? FormattableString.Invariant($"   Porous {scale:F2}")
                                : m.Emissive > 0 ? "   Emissive" : m.Matte ? "   Matte" : "");
                    var image = hit.Image;
                    string source = image.Width > 0
                        ? $"{image.Width}x{image.Height}   {(image.Replaced ? "override" : "base")}   {(image.PackedDetail ? "packed detail" : "")}"
                        : "";
                    float w = Math.Max(font.MeasureWidth(source, size),
                        Math.Max(font.MeasureWidth(name, size), font.MeasureWidth(detail, size))) + 16;
                    float h = (line * (source.Length == 0 ? 2 : 3)) + 10;
                    var point = new UiVec2(width * (0.5f + (x * 0.5f / (horizontal + 1))),
                        height * (0.5f + (y * 0.5f / (vertical + 1))));
                    float left = Math.Clamp(point.X - (0.5f * w), 4, Math.Max(4, width - w - 4));
                    float top = point.Y > h + 18 ? point.Y - h - 12 : point.Y + 12;
                    var box = new UiRect(left, top, w, h);
                    if (boxes.Exists(b => b.X < box.Right + 5 && b.Right > left - 5 && b.Y < box.Bottom + 18 && b.Bottom > top - 18))
                    {
                        continue;
                    }

                    boxes.Add(box);
                    drawn.Add(key);
                    var ink = ring == 0 ? Bgra32.FromRgba(255, 202, 92, 255) : Bgra32.FromRgba(125, 230, 219, 255);
                    painter.StrokeLine(point, new UiVec2(point.X, top > point.Y ? top : box.Bottom), 1.5f, ink);
                    painter.FillDiamond(point, 4, ink);
                    painter.FillRect(box, Bgra32.FromRgba(8, 15, 23, 222));
                    painter.DrawLabel(font, name, new UiVec2(left + 8, top + 4), size, ink, 0f);
                    painter.DrawLabel(font, detail, new UiVec2(left + 8, top + 4 + line), size, Bgra32.FromRgba(238, 242, 245, 255), 0f);
                    if (source.Length != 0)
                    {
                        painter.DrawLabel(font, source, new UiVec2(left + 8, top + 4 + (2 * line)), size, Bgra32.FromRgba(195, 209, 224, 255), 0f);
                    }
                }
            }
        }
    }

    /// <summary>Gets the gap used when a second top-right diagnostics panel is stacked below the first.</summary>
    public static float PanelGapPixels(int screenWidth, int screenHeight) =>
        new LayoutContext(Math.Max(1, screenWidth), Math.Max(1, screenHeight)).Px(PanelGapDesign);

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        // The face is the device's shared set, not this renderer's to free.
        _body = null;
        _theme = null;
    }

    private float DrawPanel(
        SpriteBatch batch,
        string title,
        IReadOnlyList<string> lines,
        int screenWidth,
        int screenHeight,
        float topOffsetPixels)
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentNullException.ThrowIfNull(lines);
        if (_theme is not { } theme)
        {
            return 0f;
        }

        var context = new LayoutContext(Math.Max(1, screenWidth), Math.Max(1, screenHeight));
        Panel panel = BuildPanel(theme, title, lines);
        panel.Measure(context, new UiVec2(context.SafeRect.Width, context.SafeRect.Height));

        float topInset = context.Px(InsetDesign) + MathF.Max(0f, topOffsetPixels);
        panel.Arrange(PositionPanel(
            context.SafeRect,
            panel.DesiredSize,
            horizontalInset: context.Px(InsetDesign),
            topInset: topInset,
            topRight: true));

        var painter = UiPainter.Create(batch, context);
        panel.Draw(painter);
        painter.StrokeRect(panel.Bounds, MathF.Max(1f, context.Px(1f)), theme.Border);
        return panel.Bounds.Height;
    }

    internal static UiRect PositionPanel(
        UiRect safeRect,
        UiVec2 size,
        float horizontalInset,
        float topInset,
        bool topRight)
    {
        float minX = safeRect.X;
        float maxX = MathF.Max(minX, safeRect.Right - size.X);
        float x = topRight
            ? safeRect.Right - size.X - horizontalInset
            : safeRect.X + horizontalInset;
        x = Math.Clamp(x, minX, maxX);

        float minY = safeRect.Y;
        float maxY = MathF.Max(minY, safeRect.Bottom - size.Y);
        float y = safeRect.Y + topInset;
        y = Math.Clamp(y, minY, maxY);

        return new UiRect(x, y, size.X, size.Y);
    }

    internal static Panel BuildPanel(UiTheme theme, string title, IReadOnlyList<string> lines)
    {
        var panel = new Panel
        {
            Background = theme.Panel,
            Width = PanelWidthDesign,
            Padding = new Thickness(PaddingHorizontalDesign, PaddingVerticalDesign),
            IsHitTestVisible = false,
        };

        var stack = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Spacing = SpacingDesign,
            IsHitTestVisible = false,
        };
        panel.AddChild(stack);

        stack.AddChild(new Label(theme.Heading, title, theme.HeadingTextSize, theme.Accent)
        {
            Shadow = theme.Shadow,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            IsHitTestVisible = false,
        });

        stack.AddChild(new Panel
        {
            Background = theme.Accent.WithAlpha(190),
            Width = RuleWidthDesign,
            Height = RuleHeightDesign,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            IsHitTestVisible = false,
        });

        foreach (string line in lines)
        {
            stack.AddChild(new Label(theme.Body, line, theme.BodyTextSize, theme.Text)
            {
                Shadow = theme.Shadow,
                Wrap = true,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                IsHitTestVisible = false,
            });
        }

        return panel;
    }
}
