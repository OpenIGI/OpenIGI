using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;
using OpenIGI.Presentation.Hud.Remastered.Widgets;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Presentation.Text;
using OpenIGI.Rendering;
using OpenIGI.UI.Drawing;
using OpenIGI.UI.Kit;
using OpenIGI.UI.Layout;
using OpenIGI.UI.Text;
using OpenIGI.UI;
using OpenIGI.UI.Widgets;

namespace OpenIGI.Presentation.Hud.Remastered;

/// <summary>The remaster's tactical, resolution-independent in-game HUD, and every session's overlays on it, for either title.</summary>
/// <remarks>
/// The status screen remains the faithful retail renderer.  This deliberately consumes the same live
/// player, weapon and objective data but presents it with the modern shell's distance-field fonts and
/// layout system, so changing the surface cannot change the simulation behind it.
/// </remarks>
public sealed partial class RemasteredHudRenderer : IRemasteredHudPresenter
{
    /// <summary>Leaves breathing room below the compact objective readout for the modern comms cards.</summary>
    public const float MessageTopInsetDesign = 116f;

    /// <inheritdoc/>
    public float MessageTopInset => MessageTopInsetDesign;

    /// <summary>How much of the world one of the marker's design units covers.</summary>
    /// <remarks>
    /// The session's marks over players and places are laid out against it; perspective does the rest: a mark grows as the
    /// player closes on it and foreshortens when they look down at it, because it is standing there.
    /// </remarks>
    public const float MetresPerUnit = 0.0019f;

    private readonly IGraphicsDevice _device;
    private readonly IOpenIgiLogger _logger;
    private readonly HudTheme _look;
    private readonly CombatActionArt _combatArt;
    private UiFont? _body;
    private UiTheme? _theme;
    private OverlayText? _text;
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="RemasteredHudRenderer"/> class.</summary>
    /// <param name="device">The graphics device it uploads through.</param>
    /// <param name="logger">Where its load reports.</param>
    /// <param name="look">The played title's look, which the session's overlays are drawn in: its colours, glass and corners.</param>
    public RemasteredHudRenderer(IGraphicsDevice device, IOpenIgiLogger logger, HudTheme look)
    {
        ArgumentNullException.ThrowIfNull(device);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(look);
        _device = device;
        _combatArt = new(device);
        _logger = logger;
        _look = look;
    }

    // One overlay's frame: the painter over the batch, the layout, and the overlays' text begun on them, in the title's look.
    private HudOverlay? Overlay(SpriteBatch batch, int screenWidth, int screenHeight)
    {
        if (_text is not { } text)
        {
            return null;
        }

        var context = new LayoutContext(Math.Max(1, screenWidth), Math.Max(1, screenHeight));
        var painter = UiPainter.Create(batch, context);
        text.Begin(painter);
        return new HudOverlay(painter, context, _look, text, Environment.TickCount64 / 1000f) { Icons = UiFontLibrary.Icons(_device) };
    }

    /// <inheritdoc/>
    public bool IsReady => _body is not null;

    /// <inheritdoc/>
    public bool Load()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!UiFontLibrary.TypographyAvailable)
        {
            _logger.Warning("Hud", $"No interface font at {UiFontLibrary.FontsDirectory}; remaster HUD cannot draw.");
            return false;
        }

        try
        {
            // The design's faces, shared with the menus: the HUD labels in monospace, its values in the
            // condensed faces, and the binocular's marker labels in the distance-field title face so a
            // range digit can carry the outline and glow that make it read as projected onto the optics.
            IgiTypography typography = UiFontLibrary.Typography(_device);
            _theme = typography.CreateTheme();
            _body = typography.Body;
            _text = new OverlayText(typography.Heading, typography.Body);

            return true;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException)
        {
            _logger.Warning("Hud", $"Could not load the remaster HUD fonts: {ex.Message}");
            return false;
        }
    }

    /// <inheritdoc/>
    public void Draw(SpriteBatch batch, in RemasteredHudSnapshot snapshot, int screenWidth, int screenHeight)
    {
        ArgumentNullException.ThrowIfNull(batch);
        if (_theme is not { } theme)
        {
            return;
        }

        var context = new LayoutContext(Math.Max(1, screenWidth), Math.Max(1, screenHeight));
        var painter = UiPainter.Create(batch, context);
        HudCompassStrip.Draw(painter, context, theme, snapshot.HeadingRadians);
        DrawObjectives(painter, context, theme, snapshot.Objectives);
        DrawVitals(painter, context, theme, snapshot.HealthFraction);
        DrawWeapon(painter, context, theme, snapshot);
        DrawCrosshair(painter, context, snapshot.Weapon, snapshot.SniperScoped);
        if (!snapshot.WorldInteractionPrompt)
        {
            DrawInteraction(painter, context, theme, snapshot.ActionSprite);
        }
    }

    /// <summary>Draws the modern presentation of the same timed state progress the retail HUD exposes.</summary>
    public void DrawInteractionProgress(SpriteBatch batch, float progress, int screenWidth, int screenHeight)
    {
        ArgumentNullException.ThrowIfNull(batch);
        if (_theme is not { } theme)
        {
            return;
        }

        var context = new LayoutContext(Math.Max(1, screenWidth), Math.Max(1, screenHeight));
        var painter = UiPainter.Create(batch, context);
        float width = MathF.Min(context.Px(430f), context.SafeRect.Width * 0.52f);
        float x = context.SafeRect.X + ((context.SafeRect.Width - width) * 0.5f);
        float y = context.SafeRect.Bottom - context.Px(118f);
        painter.DrawLabel(theme.Mono, "INTERACTING", new UiVec2(x, y), context.Px(11f), Accent, 0.28f);
        DrawMeter(
            painter,
            new UiRect(x, y + context.Px(25f), width, context.Px(6f)),
            progress,
            Accent);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _combatArt.Dispose();

        // The faces are the device's shared set, not this renderer's to free.
        _body = null;
        _theme = null;
        _text = null;
        _silhouettes?.Dispose();
        _silhouettes = null;
    }

    private static void DrawObjectives(
        UiPainter painter,
        LayoutContext context,
        UiTheme type,
        IReadOnlyList<MissionObjective> objectives)
    {
        MissionObjective? primary = RemasteredHudPresentation.PrimaryObjective(objectives);
        if (primary is null && objectives.Count == 0)
        {
            return;
        }

        float x = context.SafeRect.X + context.Px(34f);
        float y = context.SafeRect.Y + context.Px(30f);
        float width = MathF.Min(context.Px(470f), context.SafeRect.Width * 0.36f);
        float accentWidth = context.Px(3f);
        float textX = x + context.Px(18f);
        float labelSize = context.Px(11f);
        float textSize = context.Px(22f);
        string text = primary?.Text.Length > 0 ? primary.Text : primary?.TextResource ?? "OBJECTIVES COMPLETE";
        string wrapped = type.Body.WrapText(text, textSize, width - (textX - x));
        float labelHeight = type.Mono.LineHeight(labelSize);
        float height = labelHeight + context.Px(8f) + type.Body.Measure(wrapped, textSize).Y + context.Px(6f);

        // The design's selected-row treatment: an accent bar down the leading edge over a wash that fades
        // out to the right, which keeps the text legible over any sky without boxing it in.
        var block = new UiRect(x, y - context.Px(8f), width + context.Px(40f), height + context.Px(16f));
        Span<UiGradientStop> wash = [new(0f, UiPalette.InkAt(0.55f)), new(1f, UiPalette.InkAt(0f))];
        painter.FillGradient(block, wash, UiGradientDirection.Horizontal);
        painter.FillRect(new UiRect(x, block.Y, accentWidth, block.Height), Accent);
        painter.DrawLabel(type.Mono, "MISSION OBJECTIVE", new UiVec2(textX, y), labelSize, Accent, 0.28f);
        painter.DrawText(type.Body, wrapped, new UiVec2(textX, y + labelHeight + context.Px(8f)), textSize, Text);
    }

    private static void DrawVitals(UiPainter painter, LayoutContext context, UiTheme type, float health)
    {
        float width = context.Px(326f);
        float height = context.Px(74f);
        float x = context.SafeRect.X + context.Px(34f);
        float y = context.SafeRect.Bottom - context.Px(38f) - height;
        float fraction = Math.Clamp(health, 0f, 1f);
        Bgra32 healthColour = RemasteredHudPresentation.HealthColour(fraction);

        painter.DrawLabel(type.Mono, "HEALTH", new UiVec2(x, y), context.Px(11f), Muted, 0.28f);
        float valueSize = context.Px(52f);
        var valueBox = new UiRect(x, y + context.Px(18f), context.Px(92f), valueSize * 0.85f);
        painter.DrawLabel(
            type.Display,
            $"{(int)MathF.Round(fraction * 100f):00}",
            new UiVec2(x, UiRowStyle.CapsCenterY(type.Display, valueSize, valueBox)),
            valueSize,
            healthColour,
            0.02f);

        float barX = x + context.Px(92f);
        float barY = y + context.Px(56f);
        float barWidth = width - context.Px(92f);
        DrawMeter(painter, new UiRect(barX, barY, barWidth, context.Px(4f)), fraction, healthColour);

        // A planted bomb's share of the bar flashes over it, and the label says what it would take.
        (float riskFrom, float riskTo) = OpenIGI.Presentation.Hud.HudBlastRisk.Span(fraction);
        if (riskTo > riskFrom)
        {
            bool lethal = OpenIGI.Presentation.Hud.HudBlastRisk.IsLethal(fraction);
            float pulse = OpenIGI.Presentation.Hud.HudBlastRisk.Pulse(Environment.TickCount64 / 1000.0, lethal);
            painter.FillRect(
                new UiRect(barX + (barWidth * riskFrom), barY - context.Px(1f), barWidth * (riskTo - riskFrom), context.Px(6f)),
                BlastRed.WithAlpha((byte)(255f * pulse)));
            string said = lethal ? "BOMB  ·  LETHAL" : $"BOMB  ·  -{(int)MathF.Round((riskTo - riskFrom) * 100f)}";
            painter.DrawLabel(type.Mono, said, new UiVec2(barX, y), context.Px(11f), BlastRed.WithAlpha((byte)(140f + (115f * pulse))), 0.28f);
        }

        // One segment per tenth, the design's progress marks, under the bar.
        KitDraw.Segments(painter, new UiVec2(barX, barY + context.Px(9f)), (int)MathF.Ceiling(fraction * 10f), 10, (326f - 92f - 36f) / 10f, 2f, 4f, UiPalette.Fade(healthColour, 0.7f));
    }

    private static void DrawWeapon(
        UiPainter painter,
        LayoutContext context,
        UiTheme type,
        in RemasteredHudSnapshot snapshot)
    {
        if (snapshot.Weapon is not { } weapon)
        {
            return;
        }

        float right = context.SafeRect.Right - context.Px(34f);
        float y = context.SafeRect.Bottom - context.Px(118f);
        float left = right - context.Px(380f);
        float ammoGap = context.Px(26f);
        float ammoAreaWidth = context.Px(176f);
        float weaponRight = right - ammoAreaWidth - ammoGap;
        float labelSize = context.Px(11f);

        painter.DrawLabel(type.Mono, RemasteredHudPresentation.WeaponClass(weapon).ToUpperInvariant(), new UiVec2(left, y), labelSize, Muted, 0.28f);
        float nameSize = context.Px(30f);
        var nameBox = new UiRect(left, y + context.Px(20f), weaponRight - left, nameSize * 0.85f);
        painter.DrawLabel(type.Heading, weapon.DisplayName.ToUpperInvariant(), new UiVec2(left, UiRowStyle.CapsCenterY(type.Heading, nameSize, nameBox)), nameSize, Text, 0.06f);
        painter.FillRect(
            new UiRect(left, y + context.Px(55f), Math.Max(context.Px(42f), weaponRight - left), context.Px(2f)),
            Accent.WithAlpha(185));

        string state = RemasteredHudPresentation.WeaponStateLabel(snapshot.WeaponState);
        if (state.Length > 0)
        {
            painter.FillDiamond(new UiVec2(left + context.Px(3f), y + context.Px(71f)), context.Px(6f), Accent);
            painter.DrawLabel(type.Mono, state.ToUpperInvariant(), new UiVec2(left + context.Px(14f), y + context.Px(64f)), labelSize, Accent, 0.18f);
        }

        (string magazine, string reserve) =
            RemasteredHudPresentation.AmmoColumns(weapon, snapshot.RoundsInClip, snapshot.ReserveAmmo);
        float ammoSize = context.Px(48f);
        float reserveWidth = UiPainter.MeasureLabel(type.Display, reserve, ammoSize, 0.02f);
        float reserveX = right - reserveWidth;
        float ammoTop = y + context.Px(18f);
        var ammoBox = new UiRect(0f, ammoTop, 0f, ammoSize * 0.85f);
        const string ReserveLabel = "RESERVE";
        float reserveLabelWidth = UiPainter.MeasureLabel(type.Mono, ReserveLabel, labelSize, 0.28f);
        painter.DrawLabel(type.Mono, ReserveLabel, new UiVec2(right - reserveLabelWidth, y), labelSize, Muted, 0.28f);
        painter.DrawLabel(type.Display, reserve, new UiVec2(reserveX, UiRowStyle.CapsCenterY(type.Display, ammoSize, ammoBox)), ammoSize, Muted, 0.02f);

        float magazineWidth = UiPainter.MeasureLabel(type.Display, magazine, ammoSize, 0.02f);
        float magazineRight = reserveX - context.Px(30f);
        const string MagazineLabel = "MAG";
        float magazineLabelWidth = UiPainter.MeasureLabel(type.Mono, MagazineLabel, labelSize, 0.28f);
        painter.DrawLabel(type.Mono, MagazineLabel, new UiVec2(magazineRight - magazineLabelWidth, y), labelSize, Accent, 0.28f);
        painter.DrawLabel(type.Display, magazine, new UiVec2(magazineRight - magazineWidth, UiRowStyle.CapsCenterY(type.Display, ammoSize, ammoBox)), ammoSize, Text, 0.02f);
        painter.FillRect(
            new UiRect(reserveX - context.Px(15f), ammoTop + context.Px(4f), context.Px(1f), context.Px(34f)),
            UiPalette.White(0.18f));
    }

    private static void DrawCrosshair(
        UiPainter painter,
        LayoutContext context,
        WeaponType? weapon,
        bool sniperScoped)
    {
        if (!RemasteredHudPresentation.ShowsCrosshair(weapon, sniperScoped))
        {
            return;
        }

        // Dead centre, in every view. Third person does not move it: the shot converges on what the
        // centre of the screen is over (PlayerCamera.AimConvergencePointUnits), rather than the cross
        // chasing a shot that leaves an eye the camera is no longer sitting at.
        float centreX = context.SafeRect.X + (context.SafeRect.Width * 0.5f);
        float centreY = context.SafeRect.Y + (context.SafeRect.Height * 0.5f);
        float gap = context.Px(7f);
        float arm = context.Px(7f);
        float thickness = MathF.Max(1f, context.Px(1.5f));
        Bgra32 cross = Text.WithAlpha(220);
        painter.FillRect(new UiRect(centreX - gap - arm, centreY - (thickness * 0.5f), arm, thickness), cross);
        painter.FillRect(new UiRect(centreX + gap, centreY - (thickness * 0.5f), arm, thickness), cross);
        painter.FillRect(new UiRect(centreX - (thickness * 0.5f), centreY - gap - arm, thickness, arm), cross);
        painter.FillRect(new UiRect(centreX - (thickness * 0.5f), centreY + gap, thickness, arm), cross);
        painter.FillRect(new UiRect(centreX - (thickness * 0.5f), centreY - (thickness * 0.5f), thickness, thickness), Accent);
    }

    private static void DrawInteraction(UiPainter painter, LayoutContext context, UiTheme type, string? actionSprite)
    {
        string label = RemasteredHudPresentation.InteractionLabel(actionSprite);
        if (label.Length == 0)
        {
            return;
        }

        // The design's key hint: the key in a cap, then what it does, centred under the crosshair.
        const string Key = "E";
        float textSize = context.Px(16f);
        string action = label.ToUpperInvariant();
        UiVec2 cap = KitDraw.MeasureKeyCap(context, type, Key);
        float actionWidth = UiPainter.MeasureLabel(type.Heading, action, textSize, 0.16f);
        float total = cap.X + context.Px(10f) + actionWidth;
        float x = context.SafeRect.X + ((context.SafeRect.Width - total) * 0.5f);
        float y = context.SafeRect.Y + (context.SafeRect.Height * 0.5f) + context.Px(47f);
        UiRect box = KitDraw.KeyCap(painter, type, Key, new UiVec2(x, y));
        painter.DrawLabel(type.Heading, action, new UiVec2(box.Right + context.Px(10f), UiRowStyle.CapsCenterY(type.Heading, textSize, box)), textSize, Text, 0.16f);
    }

    private static void DrawMeter(UiPainter painter, UiRect rect, float value, Bgra32 colour)
    {
        painter.FillRect(rect, UiPalette.White(0.1f));
        float fill = rect.Width * Math.Clamp(value, 0f, 1f);
        if (fill > 0f)
        {
            painter.FillRect(new UiRect(rect.X, rect.Y, fill, rect.Height), colour);
        }
    }

    private static Bgra32 BlastRed => Bgra32.FromRgb(255, 72, 48);

    private static Bgra32 Text => UiPalette.Text;
    private static Bgra32 Muted => UiPalette.TextSecondary;
    private static Bgra32 Accent => UiPalette.Accent;
}
