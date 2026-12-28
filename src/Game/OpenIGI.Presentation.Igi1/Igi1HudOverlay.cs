using OpenIGI.Core.Numerics;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Presentation.Hud.Remastered;
using OpenIGI.Presentation.Igi1.Hud;
using OpenIGI.Presentation.Igi1.World;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Igi1;

/// <summary>Project I.G.I.'s mission HUD over the finished frame: the weapon readout or the optics, the status, the washes and the remaster's HUD.</summary>
/// <param name="device">The device it draws with.</param>
/// <param name="gameplay">The first game's mission, whose player and objectives it reads.</param>
/// <param name="sounds">This client's detection cue output, or <see langword="null"/> for silence.</param>
internal sealed class Igi1HudOverlay(IGraphicsDevice device, Igi1Gameplay gameplay, UI.IUiSoundSink? sounds) : IMissionHudOverlay, ITouchHudSource, IKillFeedArt
{
    private readonly IGraphicsDevice _device = device;
    private readonly Igi1Gameplay _gameplay = gameplay;
    private readonly HudModel _model = new();
    private RemasteredHud? _remastered;
    private IHudIconSource? _icons;

    /// <inheritdoc/>
    public HudTheme Theme => Igi1HudTheme.Theme;

    /// <inheritdoc cref="ITouchHudSource.Icons"/>
    public IHudIconSource? Icons => _icons;

    /// <inheritdoc/>
    public HudModel Model => _model;

    /// <inheritdoc/>
    /// <remarks>The status screen's weapons are drawn muzzle to the left.</remarks>
    public bool WeaponsFaceLeft => true;

    /// <inheritdoc/>
    public HudIcon WeaponIcon(string weaponKey) =>
        string.IsNullOrEmpty(weaponKey) ? HudIcon.None : new HudIcon(StatusScreenRenderer.IconFor(weaponKey));

    /// <inheritdoc/>
    public string WeaponName(string weaponKey) =>
        !string.IsNullOrEmpty(weaponKey) && _gameplay.PlayerSetup?.Weapons is { } types && types.TryGetByScriptId(weaponKey, out Game.Weapons.WeaponType type)
            ? type.DisplayName
            : string.Empty;

    /// <inheritdoc/>
    public void DrawWeaponHud(SpriteBatch batch, in MissionHudFrame frame)
    {
        ArgumentNullException.ThrowIfNull(batch);
        MissionWorld mission = _gameplay.World;

        // The status archive's pictures, kept for what draws outside the mission's own HUD: a session's kill feed.
        _icons = frame.Hud as IHudIconSource ?? _icons;
    if (RemasteredHudPresentation.UsesRetailWeaponHud(
            frame.RemasterHud,
            mission.Player?.IsBinocularsOpen == true,
            frame.RemasteredOptics)
        && frame.ShowFirstPersonHud
        && mission.Player is { Weapons: { } carried }
        && frame.Hud is { IsReady: true } retailHud)
    {
        _device.Set2DProjection(frame.SafeWidth, frame.SafeHeight);
        batch.Begin();
        Igi1HudSections.Weapon(
            batch, retailHud, mission.Player, carried, mission.AmmoTypes, frame.Width, frame.Height, frame.RetailUiScale, frame.TickCount,
            frame.BinocularTargets, frame.BinocularRangeMetres);

        // The original's crosshair marks a hit and a kill as the remastered one does: a soldier's, and in a session a
        // player's, which its server tells of.
        if (!mission.Player.IsBinocularsOpen && HudCVars.ShowsHitMarkers && (_remastered ??= CreateRemastered()).IsReady)
        {
            _remastered.DrawHitMarks(
                batch,
                Game.Igi1.Player.Igi1Crosshair.Feedback(mission.Player, mission.Soldiers),
                Igi1HudTheme.Theme,
                HudFrame.FromSettings(frame.Width, frame.Height, frame.UiScale, frame.TickCount / 30f, crosshairSpread: 0f));
        }

        batch.End();
    }
    }

    /// <inheritdoc/>
    public void DrawRetailStatus(SpriteBatch batch, in MissionHudFrame frame)
    {
        ArgumentNullException.ThrowIfNull(batch);
        MissionWorld mission = _gameplay.World;
    // Retail action sprites are deliberately retained for the faithful UI. The remaster's
    // corresponding context label is part of the single modern HUD draw below.
    if (!frame.RemasterHud
        && frame.ShowFirstPersonHud
        && frame.Hud is { IsReady: true } retailActions
        && mission.Player?.ActionSprite is { } actionSprite)
    {
        _device.Set2DProjection(frame.SafeWidth, frame.SafeHeight);
        batch.Begin();
        retailActions.DrawAction(
            batch,
            actionSprite,
            frame.Width,
            frame.Height,
            frame.RetailUiScale);
        batch.End();
    }

    // The mission's status messages. Kept off screen while the computer is up, as the rest
    // of the HUD is: the map is a full-screen readout of the same mission and a comms card
    // over it would be the same information twice.
    if (!frame.TacticalMessages
        && frame.ShowFirstPersonHud
        && mission.Objectives is { } messageRuntime
        && frame.Hud is { IsReady: true } retailMessages)
    {
        _device.Set2DProjection(frame.SafeWidth, frame.SafeHeight);
        batch.Begin();
        retailMessages.DrawStatusMessages(
            batch,
            messageRuntime.DisplayedMessages.Where(static message => !message.IsCutscene),
            frame.Width,
            frame.Height,
            frame.RetailUiScale);
        batch.End();
    }

    // The human-owned retail display remains alive when a full-body interaction hides the hands and weapon (Igi1HudSections.Status).
    if (!frame.RemasterHud
        && frame.ShowPlayerHud
        && mission.Player is { } retailPlayer
        && frame.Hud is { IsReady: true } retailStatus)
    {
        _device.Set2DProjection(frame.SafeWidth, frame.SafeHeight);
        batch.Begin();
        Igi1HudSections.Status(
            batch, retailStatus, retailPlayer, mission.PlayerLife.Health.RemainingFraction, mission.Objectives?.InterfaceTimerRemainingTicks,
            frame.Width, frame.Height, frame.RetailUiScale);

        // Against the clock's countdown, an instrument of the display's own beside the mission's timer line.
        if (mission.TimeLimitRemainingTicks is int clockLeft && mission.TimeLimitTicks is int clockTotal)
        {
            retailStatus.DrawMissionClock(batch, clockLeft, clockTotal, frame.Width, frame.Height, frame.RetailUiScale);
        }
        batch.End();
    }
    }

    /// <inheritdoc/>
    public void DrawWashes(SpriteBatch batch, in MissionHudFrame frame)
    {
        ArgumentNullException.ThrowIfNull(batch);
        MissionWorld mission = _gameplay.World;
    // The damage wash goes over everything, in its own 2D pass, and the flashbang's white over it (Igi1HudSections.Washes).
    // Outside the player-mode block on purpose -- it has to survive the player's death, when the arms and the HUD are gone but
    // the last thing the screen showed is still red.
    float flashStrength = Math.Clamp(HudCVars.DamageFlash.Value, 0f, 1f);
    if ((mission.PlayerLife.DamageFlash.IsActive && flashStrength > 0f) || mission.PlayerLife.FlashbangFlash.IsActive)
    {
        _device.Set2DProjection(frame.SafeWidth, frame.SafeHeight);
        batch.Begin();
        Igi1HudSections.Washes(batch, mission.PlayerLife, frame.Width, frame.Height, flashStrength);
        batch.End();
    }
    }

    /// <inheritdoc/>
    public void DrawRemasteredHud(SpriteBatch batch, in MissionHudFrame frame)
    {
        ArgumentNullException.ThrowIfNull(batch);
        MissionWorld mission = _gameplay.World;
    // HumanPlayer_DrawStatus keeps drawing states 30/31/32/35/36 in third person and adds
    // the current/total bar at 0x413120. It must therefore sit outside the first-person arms
    // block, which interactions deliberately suppress.
    // The world-anchored marker carries the same progress on its own ring, at the object,
    // so the centred bar would be the same reading twice.
    if (frame.RemasterHud
        && !frame.WorldInteractionPrompt
        && mission.Player?.InteractionProgress is float interactionProgress
        && frame.RemasteredHud is { IsReady: true } interactionHud)
    {
        _device.Set2DProjection(frame.SafeWidth, frame.SafeHeight);
        batch.Begin();
        interactionHud.DrawInteractionProgress(
            batch, interactionProgress, frame.Width, frame.Height);
        batch.End();
    }

    // The modern HUD is intentionally the last gameplay overlay. Rendering it only after the
    // scene resolve, close foreground device and damage wash means no hand, weapon, world mesh
    // or post-process pass can cover it.
    // The scope overlay under the modern HUD: the retail sprite machinery draws it in
    // both HUD flavours, so the scope is the scope whatever the player's UI taste.
    if (frame.RemasterHud
        && frame.ShowFirstPersonHud
        && mission.Player is { IsSniperScoped: true }
        && frame.Hud is { IsReady: true } scopeHud)
    {
        _device.Set2DProjection(frame.SafeWidth, frame.SafeHeight);
        batch.Begin();
        scopeHud.DrawSniperScope(batch, frame.Width, frame.Height);
        batch.End();
    }

    // The remastered display, shared with I.G.I. 2's and drawn in Project I.G.I.'s theme, its pictures the status archive's.
    if (frame.RemasterHud
        && frame.ShowFirstPersonHud
        && mission.Player is { } modernPlayer
        && !modernPlayer.IsBinocularsOpen
        && frame.Hud is IHudIconSource icons
        && (_remastered ??= CreateRemastered()).IsReady)
    {
        _icons = icons;
        Igi1HudTheme.Build(mission, frame.WorldInteractionPrompt, StatusScreenRenderer.IconFor, _model, messages: frame.TacticalMessages);
        _device.Set2DProjection(frame.SafeWidth, frame.SafeHeight);
        batch.Begin();
        // Through the camera the frame was drawn from, between ticks, so a marker stays on what it marks as the view glides.
        HudProjector? projector = frame.Eye is { } drawn
            ? HudProjector.FromCamera(drawn, frame.HorizontalTangent, frame.Width, frame.Height)
            : modernPlayer.View is { } view
            ? HudProjector.FromYawPitch(modernPlayer.EyeUnits, modernPlayer.Yaw, modernPlayer.Pitch, WidescreenLens.HorizontalTangent(view.TanX, frame.Width, frame.Height), frame.Width, frame.Height)
            : null;
        _remastered.Draw(batch, _model, Igi1HudTheme.Theme, icons, HudFrame.FromSettings(frame.Width, frame.Height, frame.UiScale, frame.TickCount / 30f, crosshairSpread: 8f) with
        {
            Projector = projector,
        });
        batch.End();
    }

    }

    private RemasteredHud CreateRemastered()
    {
        RemasteredHud hud = new(_device, NullLogger.Instance) { Sounds = sounds };
        hud.Load();
        return hud;
    }
}
