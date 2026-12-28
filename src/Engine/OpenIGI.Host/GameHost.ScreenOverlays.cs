using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Core.Titles;
using OpenIGI.Game.Config;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using OpenIGI.Presentation;
using OpenIGI.Presentation.Hud;
using OpenIGI.Presentation.Hud.Remastered;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;
using OpenIGI.UI;
using OpenIGI.UI.Layout;

namespace OpenIGI.Host;

public sealed partial class GameHost
{
    private SpriteResource? PromptIcon(string? sprite)
    {
        if (string.IsNullOrEmpty(sprite))
        {
            return null;
        }

        var icons = (_hudOverlay as ITouchHudSource)?.Icons ?? (_titleHud as ITouchHudSource)?.Icons;
        return icons?.Resolve(new HudIcon(sprite));
    }

    // The retail HUD and the remaster's, built with the player's loadout.
    private IHudPresenter? _hud;
    private IRemasteredHudPresenter? _remasteredHud;

    // The title's mission HUD, made from the title's presentation the first time a frame draws it.
    private IMissionHudOverlay? _hudOverlay;

    // The interaction marker's own wall clock: which offer is on screen and how far it has faded up.
    // Kept on the host for the same reason as the binocular optics -- a fade measured in real seconds cannot live on a
    // renderer that is only asked to draw.
    private readonly InteractionPromptAnimation _interactionPrompt = new();

    // The close-combat prompt's own fade: drawn whatever the display, since what a move wants pressed is never optional.
    private readonly PromptAnimation<Game.CloseCombat.CloseCombatPrompt> _closeCombatPrompt = new(static prompt => prompt.Id);
    private int _lastInteractionPromptMilliseconds;

    /// <summary>Settles what the HUD shows over the frame, and scans the binocular detector once.</summary>
    private void ResolveFrameHud(ref FrameView view)
    {
        SightZoomFrame sight = view.Sight;
        bool smoothPresentation = view.SmoothPresentation;
        float tickBlend = view.TickBlend;
        Camera3D eye = view.Eye;

        // The remastered-optics decisions and the binocular detector are resolved here, before
        // the soldiers are drawn, for two reasons: the detector is stateful and must be scanned
        // exactly once per frame, and the through-wall glow pass below has to mark the very
        // contacts it finds while the scene is still being captured. The HUD after the resolve
        // reuses this same target list rather than advancing the detector a second time.
        bool remasterHud = RemasteredHudPresentation.UsesRemasteredHud(HudCVars.RemasteredHud.Value);
        bool remasteredOptics = RemasteredOpticsUp();
        bool tacticalMessages = RemasteredHudPresentation.UsesTacticalMessages(
            remasterHud,
            HudCVars.TacticalMessages.Value);
        bool playing = _playerMode && !_computerOpen && !_entry.IsCameraActive
            && _mission.Scenes?.IsPlaying != true
            && Viewpoint?.IsDeathViewActive != true
            && _demoWatched is null;
        bool showPlayerHud = playing && Viewpoint?.HasPlayerHud == true;

        // On a stand retail draws no HUD at all -- captured in mission 4, the stance figure shown
        // beside the gun is gone the moment its sight takes the view -- hence the last condition.
        bool showFirstPersonHud = showPlayerHud
            && Viewpoint?.HasFirstPersonHud == true;

        // The arms and the held weapon hang off the eye, so the moment the camera leaves it they
        // are either filling the frame or behind it. When they stand down, and when they come
        // back, is the camera's own call -- see ThirdPersonCamera.ShowsViewModel.
        bool showViewModel = showFirstPersonHud && Viewpoint?.ShowsViewModel != false;

        // The mission modifiers' no HUD: nothing drawn over the view, the hands and the gun still held in it.
        if (Game.Modifiers.ModifierCVars.NoHud.Value)
        {
            showPlayerHud = false;
            showFirstPersonHud = false;
        }

        // IGI 2 owns its HUD and supplies prompts directly, without an IGI 1 viewpoint.
        // The hands can disappear during a timed action while the prompt remains active.
        bool showPrompts = showPlayerHud || (playing && !Game.Modifiers.ModifierCVars.NoHud.Value
            && Viewpoint is null && TitlePlayer is { IsComputerOpen: false, IsCutscenePlaying: false });
        bool worldInteractionPrompt = InteractionPromptPresentation.UsesWorldPrompt(
            remasterHud,
            HudCVars.InteractionPrompt.Value);
        int interactionPromptNow = _loop.TimeSource.Milliseconds;
        float interactionPromptElapsed =
            Math.Clamp((interactionPromptNow - _lastInteractionPromptMilliseconds) / 1000f, 0f, 0.1f);
        _lastInteractionPromptMilliseconds = interactionPromptNow;
        // The walking player's viewpoint offers it where the title has one; a title that brings its own player offers it itself.
        IInteractionPromptSource? promptSource = Viewpoint ?? TitlePlayer as IInteractionPromptSource;
        var combat = showPrompts && TitlePlayer is Game.CloseCombat.ICloseCombatPromptSource source ? source.CloseCombatPrompt : null;
        var interaction = worldInteractionPrompt && showPrompts && combat is null
            ? promptSource?.InteractionPrompt(smoothPresentation ? tickBlend : 1f) : null;
        if (!showPrompts || combat is not null)
        {
            _interactionPrompt.Reset();
        }

        if (!showPrompts || interaction is not null ||
            (combat is null && _closeCombatPrompt.Visible is { } previous && previous.Rows.Count > 0 && previous.Rows[0].Press == Game.CloseCombat.CloseCombatPress.Timed))
        {
            _closeCombatPrompt.Reset();
        }

        _interactionPrompt.Update(interaction, interactionPromptElapsed);
        _closeCombatPrompt.Update(combat, interactionPromptElapsed);

        // The remastered detector's range grows with the zoom: from the base range at the
        // default field of view up to the zoomed range at the tightest magnification, so leaning
        // into the optics resolves a distant figure the wide view does not. The vanilla optics
        // stay retail-uncapped (positive infinity).
        float binocularZoomIn = Viewpoint?.BinocularZoomIn(sight.TanX) ?? 0f;
        float binocularDetectionRange = remasteredOptics
            ? HudCVars.BinocularRange.Value
                + ((HudCVars.BinocularRangeZoomed.Value - HudCVars.BinocularRange.Value) * binocularZoomIn)
            : float.PositiveInfinity;
        IReadOnlyList<EnemyOverlayBox> binocularTargets =
            ((showFirstPersonHud && Viewpoint?.IsBinocularsOpen == true) || TitleBinocularsOpen)
            && ActorRoster is { } binocularSoldiers
                ? binocularSoldiers.BinocularTargets(
                    // Use the same presented eye that rendered the world. The detector owns
                    // authoritative slot lifetime, but its screen rectangle must be projected
                    // through the frame's smoothed camera or moving/zooming binoculars make the
                    // box visibly lag behind the soldier it is meant to surround.
                    eye,
                    view.HorizontalTangent,
                    _window.Width,
                    _window.Height,
                    // FUN_00471F60/FUN_00471B60 use Sys_GetTickCount (the retail
                    // millisecond counter), not the 30 Hz simulation index. Passing
                    // TickCount here stretched the native 250 ms entry pulse and
                    // 3000 ms retention window by a factor of thirty-three.
                    _loop.Clock.Now,
                    binocularDetectionRange,
                    _loop.Clock.TickCount)
                : [];

        view.RemasterHud = remasterHud;
        view.RemasteredOptics = remasteredOptics;
        view.TacticalMessages = tacticalMessages;
        view.ShowPlayerHud = showPlayerHud;
        view.ShowFirstPersonHud = showFirstPersonHud;
        view.ShowViewModel = showViewModel;
        view.WorldInteractionPrompt = worldInteractionPrompt;
        view.BinocularTargets = binocularTargets;
    }

    /// <summary>What the mission's HUD draws from this frame.</summary>
    private MissionHudFrame HudFrame(
        bool remasterHud,
        bool remasteredOptics,
        bool showFirstPersonHud,
        bool showPlayerHud,
        bool tacticalMessages,
        bool worldInteractionPrompt,
        IReadOnlyList<EnemyOverlayBox> binocularTargets,
        float? binocularRangeMetres)
    {
        _hudOverlay ??= _presentation.Presenters.Create<MissionPresentationRequest, IMissionHudOverlay>(
            new MissionPresentationRequest(_device, _hosted, _logger) { Sounds = new InterfaceCueSounds(this) });
        return new MissionHudFrame(
            _window.Width,
            _window.Height,
            SafeWindowWidth,
            SafeWindowHeight,
            UiScale.Resolve(_options.UiScale, _window.Width, _window.Height),
            _loop.Clock.TickCount,
            _binocularOptics.Seconds,
            remasterHud,
            remasteredOptics,
            showFirstPersonHud,
            showPlayerHud,
            tacticalMessages,
            worldInteractionPrompt,
            binocularTargets,
            binocularRangeMetres,
            _hud,
            _remasteredHud,
            // The original HUD's own size: hud_retail_scale, or a -uiscale given on the command line over it.
            UiScale.Resolve(
                _options.UiScale != UiScale.Automatic ? _options.UiScale : HudCVars.RetailHudScale.Value,
                _window.Width,
                _window.Height),
            _inspectorEye,
            _inspectorTangent);
    }

    /// <summary>The mission's status messages, for a title's player standing in it in the mission's own player's stead.</summary>
    /// <param name="tactical">Whether the player's display keeps completed notifications on screen longer.</param>
    /// <returns>The messages, or none where the mission has its own player or no messages.</returns>
    /// <remarks>
    /// Another game's player standing in the mission is not the mission's player, so the mission's HUD stands down for it; its
    /// radio and status lines -- Anya's, in the first mission -- are the mission's to say all the same, and the player's own
    /// display shows them in its own look.
    /// </remarks>
    private List<StatusMessageDisplay> GuestMissionMessages(bool tactical)
    {
        _guestMessages.Clear();
        if (!_mission.HasOwnPlayer && _mission.Progress is { } runtime)
        {
            _guestMessages.AddRange(runtime.MessagesWithHistory(tactical ? RemasteredHudPresentation.TacticalMessageHistoryTicks : 0));
        }

        return _guestMessages;
    }

    private readonly List<StatusMessageDisplay> _guestMessages = [];

    // The other players' names and fallen marks a title running its own level tells of; the soldier renderer's are the rest.
    private Game.Multiplayer.ICoopMarks? CoopMarks => TitlePlayer as Game.Multiplayer.ICoopMarks;

    /// <summary>Draws what the mods lay over the player's view, after the game's HUD and status and before a cut-scene's framing.</summary>
    /// <param name="state">The frame loop's state, whose sprite batch they draw into.</param>
    /// <param name="view">The frame's view, whose eye and projection place their markers.</param>
    private void DrawModHudOverlays(FrameLoopState state, in FrameView view)
    {
        if (_hudOverlays.Count == 0 || !_playerMode || _computerOpen || _mission.Scenes?.IsPlaying == true
            || _shellType?.Body is not { } font)
        {
            return;
        }

        _device.Set2DProjection(SafeWindowWidth, SafeWindowHeight);
        state.Batch.Begin();
        UiPainter painter = UiPainter.Create(state.Batch, new LayoutContext(_window.Width, _window.Height));
        HudOverlayFrame frame = new(painter, font, _window.Width, _window.Height, view.Eye, view.Projection, _loop.Clock.TickCount);
        foreach (IHudOverlay overlay in _hudOverlays)
        {
            overlay.Draw(frame);
        }

        state.Batch.End();
    }

    /// <summary>The player's brightness over a world drawn straight into the back buffer, which no resolve exposes.</summary>
    /// <remarks>Drawn where the resolve would have run, so it reaches the world and not the interface; see <see cref="DirectBrightness"/>.</remarks>
    private void DrawDirectBrightness(FrameLoopState state)
    {
        Span<OpenIGI.Core.Graphics.Bgra32> fills = stackalloc OpenIGI.Core.Graphics.Bgra32[DirectBrightness.MaximumFills];
        int count = DirectBrightness.Fills(ExposureCVars.Exposure.Value, _device.DisplayEncodes, fills);
        if (count == 0)
        {
            return;
        }

        _device.Set2DProjection(SafeWindowWidth, SafeWindowHeight);
        state.Batch.Begin();
        var screen = new RectF(0f, 0f, SafeWindowWidth, SafeWindowHeight);
        foreach (OpenIGI.Core.Graphics.Bgra32 fill in fills[..count])
        {
            state.Batch.FillRect(screen, fill, BlendMode.Modulate2X);
        }

        state.Batch.End();
    }

    /// <summary>Resolves the frame and draws everything 2D over it: the HUD, the messages, the computer, the damage wash and the flash.</summary>
    private void DrawScreenOverlays(
        FrameLoopState state, bool captured, in FrameView view, float? binocularRangeMetres, bool cameraIndoors)
    {
        PostProcessSettings postProcess = view.PostProcess;
        bool remasterHud = view.RemasterHud;
        bool remasteredOptics = view.RemasteredOptics;
        bool showFirstPersonHud = view.ShowFirstPersonHud;
        IReadOnlyList<EnemyOverlayBox> binocularTargets = view.BinocularTargets;
        bool tacticalMessages = view.TacticalMessages;
        bool showPlayerHud = view.ShowPlayerHud;
        bool smoothPresentation = view.SmoothPresentation;
        float tickBlend = view.TickBlend;
        bool worldInteractionPrompt = view.WorldInteractionPrompt;
        Camera3D eye = view.Eye;
        float horizontalTangent = view.HorizontalTangent;
        float aspectRatio = view.AspectRatio;

        // What a planted bomb would take from the player where it stands, for whichever health bar is drawn to flash.
        OpenIGI.Presentation.Hud.HudBlastRisk.Share = CurrentMatchHud()?.BlastRisk ?? 0f;

        // Everything 2D belongs AFTER the resolve, on the back buffer: the HUD, the damage wash,
        // the menus and the console are authored in display colours and must never be tone mapped.
        // Unconditional, and outside the player-mode block on purpose -- a free-camera frame draws
        // no view model, and leaving the capture open would strand it until the next frame threw.
        if (!captured)
        {
            _device.EndStageTiming();
        }

        if (captured)
        {
            _device.EndPass();
            _device.EndSceneCapture();
            UpdateModPostPasses();
            _device.ResolveScene(postProcess);
            EndStageIfSlow("the resolve (tone map, bloom, depth of field, temporal)");
        }
        else
        {
            DrawDirectBrightness(state);
        }

        _device.BeginStageTiming(RenderStage.UserInterface);

        // StatusScreen is a display-space layer. Keep every retail HUD component out of the
        // captured scene so camera motion blur, depth of field, bloom and tone mapping can only
        // affect the world and first-person rig. The damage and flash washes intentionally remain
        // later in the draw order and still cover the HUD exactly as they did before this separation.
        if (TitlePlayer is { } titleHudPlayer && _titleHud is { } titleHud
            && _playerMode && !_computerOpen && !_entry.IsCameraActive && _mission.Scenes?.IsPlaying != true
            && Viewpoint?.ShowsViewModel != false)
        {
            _device.Set2DProjection(SafeWindowWidth, SafeWindowHeight);
            state.Batch.Begin();
            titleHud.ShowMissionMessages(GuestMissionMessages(tacticalMessages));
            titleHud.ShowView(_inspectorEye, _inspectorTangent);
            titleHud.Draw(state.Batch, titleHudPlayer, _window.Width, _window.Height, _options.UiScale);
            state.Batch.End();
        }

        MissionHudFrame hudFrame = HudFrame(remasterHud, remasteredOptics, showFirstPersonHud, showPlayerHud, tacticalMessages, worldInteractionPrompt, binocularTargets, binocularRangeMetres);
        _hudOverlay?.DrawWeaponHud(state.Batch, hudFrame);
        DrawRemasteredBinoculars(state, view, binocularRangeMetres);
        DrawRemasteredThermal(state);

        _hudOverlay?.DrawRetailStatus(state.Batch, hudFrame);
        DrawModHudOverlays(state, view);

        if (CutsceneFrameShown is { } cinematicFraming)
        {
            CutsceneFramingRenderer.Draw(
                _device, state.Batch, cinematicFraming, _window.Width, _window.Height, _hud, _loop.Clock.TickCount);
        }

        // The original's computer: its screen's far layers, the device held before the eye, then the controls and the pointer
        // nearer than the casing. The tactical interface has no casing; it draws all of itself at once.
        if (_computerOpen && TacticalComputer is null && _mapComputer is { IsReady: true } retailComputer)
        {
            retailComputer.Scene = _scene;
            _device.Set2DProjection(SafeWindowWidth, SafeWindowHeight);
            state.Batch.Begin();
            retailComputer.DrawBehindDevice(state.Batch, _window.Width, _window.Height);
            state.Batch.End();

            // 0x46BB10 gives the computer task the mapcomputer model only while the level grants the map.
            if (retailComputer.ShowsDevice
                && _mapComputerDevice is { IsReady: true } deviceModel
                && _playerMode
                && Viewpoint?.IsDeathViewActive != true
                && Viewpoint?.WalkingEye(smoothPresentation, tickBlend) is { } computerEye)
            {
                // Drawn through the 4:3 lens spread across the window, as retail draws it at every shape: the
                // screens' pages are laid out across the whole window, so the casing has to frame the whole window
                // too. Fitting it Hor+ like the rig would leave the pages spilling past its sides.
                deviceModel.DrawHeld(
                    computerEye,
                    ViewModelProjection.Create(HumanView.DefaultTanX, FarPlane, WidescreenLens.AuthoredAspect),
                    _world?.Shading.Sun);
                _device.SetDepthState(DepthState.Disabled);
            }

            _device.Set2DProjection(SafeWindowWidth, SafeWindowHeight);
            state.Batch.Begin();
            retailComputer.DrawInFrontOfDevice(state.Batch, _window.Width, _window.Height);
            state.Batch.End();
        }
        else if (_computerOpen
            && TacticalComputer is { } tacticalChrome
            && ComputerObjectives is { } computerObjectives
            && ComputerBodyUnits is { } computerBody)
        {
            // The feed over the picture, then the display through the visor: passes of the computer's own, between which
            // it opens and closes the batch itself.
            _device.Set2DProjection(SafeWindowWidth, SafeWindowHeight);
            tacticalChrome.Draw(
                state.Batch,
                computerObjectives,
                computerBody,
                ComputerContacts(),
                ComputerHighlights(),
                new ComputerFrame(
                    _window.Width,
                    _window.Height,
                    _options.UiScale,
                    _computerFlight.ChromeOpacity,
                    _computerFlight.Display,
                    ComputerSubject() is { } computerSubject ? OpenIGI.Presentation.Cameras.CameraPose.FromCamera(computerSubject.Camera).Yaw : 0f)
                {
                    CloseKey = PlayerProfileInputBindings.BoundKeyName(_configuration.Active, PlayerInputBindings.ConfigName(PlayerAction.MapComputer)) ?? string.Empty,
                    PixelDensity = _window.PixelDensity,
                    Touch = _window.Input.Touch.InUse,
                });
        }

        _hudOverlay?.DrawWashes(state.Batch, hudFrame);

        _hudOverlay?.DrawRemasteredHud(state.Batch, hudFrame);

        // Position object prompts with the same camera and lens used for this frame.
        if (worldInteractionPrompt
            && _interactionPrompt.Visible is { } promptTarget
            && _remasteredHud is { IsReady: true } promptHud)
        {
            _device.Set2DProjection(SafeWindowWidth, SafeWindowHeight);
            state.Batch.Begin();
            promptHud.DrawInteractionPrompt(
                state.Batch,
                new InteractionPromptView(
                    promptTarget.AnchorUnits / WorldScene.UnitsPerMetre,
                    _interactionPrompt.Opacity,
                    _interactionPrompt.Pop,
                    InteractionPromptPresentation.BadgeLabel(
                        PlayerProfileInputBindings.BoundKeyName(
                            _configuration.Active,
                            PlayerInputBindings.ConfigName(PlayerAction.Activate))),
                    InteractionPromptPresentation.Title(promptTarget),
                    InteractionPromptPresentation.Detail(promptTarget),
                    InteractionPromptPresentation.RingProgress(promptTarget))
                {
                    Icon = PromptIcon(promptTarget.Locked ? "action_picklock.spr" : promptTarget.ActionSprite),
                },
                eye,
                horizontalTangent,
                aspectRatio,
                SafeWindowWidth,
                SafeWindowHeight);
            state.Batch.End();
        }

        // Short input windows must be readable from their first frame.
        if (_closeCombatPrompt.Visible is { } closeCombatPrompt && _remasteredHud is { IsReady: true } closeCombatHud)
        {
            _device.Set2DProjection(SafeWindowWidth, SafeWindowHeight);
            state.Batch.Begin();
            closeCombatHud.DrawCloseCombatPrompt(
                state.Batch,
                CloseCombatPromptView(closeCombatPrompt),
                eye,
                horizontalTangent,
                aspectRatio,
                SafeWindowWidth,
                SafeWindowHeight);
            state.Batch.End();
        }

        // A session's scoreboard, while its key is held -- or, between matches, up for everyone beside the vote for the next map:
        // over everything but the console.
        bool voteBesideBoard = VoteBesideBoard();
        if (TickObserver is ISessionScoreboard session
            && session.CurrentScoreboard is { } board
            && _remasteredHud is { IsReady: true } boardHud
            && (_scoreboardUp || voteBesideBoard))
        {
            _device.Set2DProjection(SafeWindowWidth, SafeWindowHeight);
            state.Batch.Begin();
            boardHud.DrawScoreboard(
                state.Batch,
                board,
                session.LocalEntity,
                session.RoomCode,
                MissionPlaceName(session.Place),
                SafeWindowWidth,
                SafeWindowHeight,
                _scoreboardUp ? ScoreboardHand(board) : null,
                session.Relayed,
                session.Mode,
                besideVote: voteBesideBoard,
                avatarOf: BoardAvatar);
            state.Batch.End();
        }

        // A completed mission's rank screen, over the level it stands still.
        DrawScoreScreen(state);

        // The mission modifiers in force, down the left; opened out while the scoreboard's key is held, over the score card too.
        DrawModifierStrip(state, showPlayerHud);

        // The fallen teammates, each marked where it lies: a cross in a disc, its ring the revival; and a fall told as it happens.
        IReadOnlyList<Game.Ai.ReviveMarker> fallen = [.. _soldiers?.ReviveMarkers() ?? [], .. CoopMarks?.ReviveMarkers() ?? []];
        UpdateDownedAlerts(fallen);
        if (_remasteredHud is { IsReady: true } reviveHud && (fallen.Count > 0 || _downAlerts.Count > 0))
        {
            _device.Set2DProjection(SafeWindowWidth, SafeWindowHeight);
            state.Batch.Begin();
            foreach (Game.Ai.ReviveMarker mark in fallen)
            {
                reviveHud.DrawReviveMarker(state.Batch, mark, eye, horizontalTangent, aspectRatio, SafeWindowWidth, SafeWindowHeight);
            }

            int line = 0;
            foreach ((string name, double metres, float opacity) in DownedAlertsShown(eye.Position))
            {
                reviveHud.DrawDownedAlert(state.Batch, line++, name, metres, opacity, SafeWindowWidth, SafeWindowHeight);
            }

            state.Batch.End();
        }

        // This player's spawn protection while it lasts: the bar a share of what it began with.
        float shieldLeft = (TickObserver as ISessionScoreboard)?.OwnShield ?? 0f;
        _shieldTotal = shieldLeft <= 0f ? 0f : Math.Max(_shieldTotal, shieldLeft);
        if (shieldLeft > 0f && _remasteredHud is { IsReady: true } shieldHud)
        {
            _device.Set2DProjection(SafeWindowWidth, SafeWindowHeight);
            state.Batch.Begin();
            shieldHud.DrawShield(state.Batch, shieldLeft, _shieldTotal, SafeWindowWidth, SafeWindowHeight);
            state.Batch.End();
        }

        // This player fallen in co-op: down, not out, and how far a teammate has got with bringing it back.
        if (TickObserver is ISessionScoreboard { OwnRevive: { } revival } && _remasteredHud is { IsReady: true } downedHud)
        {
            _device.Set2DProjection(SafeWindowWidth, SafeWindowHeight);
            state.Batch.Begin();
            downedHud.DrawDowned(state.Batch, revival, SafeWindowWidth, SafeWindowHeight);
            state.Batch.End();
        }

        // A match's HUD -- the score strip, the bomb, a plant under way, a decided round's card -- and, out of the map's bounds,
        // the word to get back. A session with no HUD of its own shows the plain banner.
        if (TickObserver is ISessionScoreboard scored && _remasteredHud is { IsReady: true } matchHud
            && (CurrentMatchHud() is { } modeHud ? (object)modeHud : scored.Banner) is { } shown)
        {
            string? warning = TickObserver is Multiplayer.ISessionMode { Layout: { Bounds.Length: > 0 } layout }
                && TitlePlayer is { } own && !layout.InBounds(own.Position)
                ? "RETURN TO THE MATCH"
                : null;
            _device.Set2DProjection(SafeWindowWidth, SafeWindowHeight);
            state.Batch.Begin();
            if (shown is Game.Multiplayer.Modes.MatchHud hud)
            {
                string useKey = PlayerProfileInputBindings.BoundKeyName(_configuration.Active, PlayerInputBindings.ConfigName(PlayerAction.Activate)) ?? "E";
                // A menu up over play takes the line under the crosshair's place: what could be done there waits until it shuts.
                bool menuUp = _teamMenuUp || _buyMenuUp;
                matchHud.DrawMatchHud(state.Batch, menuUp ? hud with { Hint = null } : hud, warning, useKey, SafeWindowWidth, SafeWindowHeight, BuyKeyName());
                if (hud.MapVote is { } vote)
                {
                    matchHud.DrawMapVote(
                        state.Batch, vote, hud.Clock, (_window.Input.Mouse.X, _window.Input.Mouse.Y), SafeWindowWidth, SafeWindowHeight, besideBoard: voteBesideBoard);
                }

                if (_buyMenuUp && (hud is { BuyClock: not null, Money: not null } || hud.FreeLoadout))
                {
                    matchHud.DrawBuyMenu(
                        state.Batch, BuyItems, hud.FreeLoadout ? null : hud.Money, hud.BuyClock, (_window.Input.Mouse.X, _window.Input.Mouse.Y), SafeWindowWidth, SafeWindowHeight);
                }

                if (_teamMenuUp && hud.Teams is { } pick)
                {
                    matchHud.DrawTeamMenu(state.Batch, pick, hud.Title, TeamKeyName(), (_window.Input.Mouse.X, _window.Input.Mouse.Y), SafeWindowWidth, SafeWindowHeight);
                }
            }
            else if (shown is Game.Multiplayer.Modes.MatchBanner banner)
            {
                matchHud.DrawMatchBanner(state.Batch, banner, warning, SafeWindowWidth, SafeWindowHeight);
            }

            state.Batch.End();
        }

        // What every key does, while its key is held; else the corner's reminder of that key.
        DrawControlsHelp(state);

        // Dead in a match, watching a living player.
        if (Spectated() is { } watched && _remasteredHud is { IsReady: true } spectateHud)
        {
            _device.Set2DProjection(SafeWindowWidth, SafeWindowHeight);
            state.Batch.Begin();
            spectateHud.DrawSpectating(state.Batch, watched, KillFeedShown(), SafeWindowWidth, SafeWindowHeight);
            state.Batch.End();
        }

        // The connection, as net_graph asks.
        if (Game.Multiplayer.NetCVars.NetGraph.Value && TickObserver is ISessionScoreboard { NetGraph: { Count: > 0 } graph } && _remasteredHud is { IsReady: true } graphHud)
        {
            _device.Set2DProjection(SafeWindowWidth, SafeWindowHeight);
            state.Batch.Begin();
            graphHud.DrawNetGraph(state.Batch, graph, SafeWindowWidth, SafeWindowHeight);
            state.Batch.End();
        }

        // The local player's fight: the hit marker and where shots that struck it came from.
        if (TickObserver is ISessionScoreboard fighting && TitlePlayer is { } eyes && _remasteredHud is { IsReady: true } combatHud
            && fighting.Combat(eyes.EyePosition, eyes.ViewOrientation) is { } combat)
        {
            _device.Set2DProjection(SafeWindowWidth, SafeWindowHeight);
            state.Batch.Begin();
            combatHud.DrawCombat(state.Batch, combat, SafeWindowWidth, SafeWindowHeight);
            state.Batch.End();
        }

        // The kills of late, down the top right corner, and the player's own announced.
        if (HudCVars.KillFeed.Value && KillFeedShown() is { } feed && _remasteredHud is { IsReady: true } feedHud)
        {
            _device.Set2DProjection(SafeWindowWidth, SafeWindowHeight);
            state.Batch.Begin();
            feedHud.DrawKillFeed(state.Batch, feed, SafeWindowWidth, SafeWindowHeight);
            state.Batch.End();
        }

        // Co-op talk: the lines said and being typed, and the places marked.
        string? linkWarning = TickObserver is ISessionScoreboard { PoorConnection: true } ? "Poor connection to the host" : null;
        Game.Multiplayer.ScoreboardLine[] talkLines = (TickObserver as ISessionScoreboard)?.CurrentScoreboard?.Lines.ToArray() ?? [];
        string[] talking = [.. Talking().Select(e => e < 0 ? "You" : talkLines.FirstOrDefault(l => l.Entity == e).Name ?? "Teammate")];
        if (_remasteredHud is { IsReady: true } talkHud && Talk is not null && CoopTalkShown() is var (chat, chatEntry, talkMarks)
            && ModePointMarks(talkMarks) is var marks
            && (chat.Count > 0 || marks.Count > 0 || _chatEntry is not null || linkWarning is not null || talking.Length > 0))
        {
            _device.Set2DProjection(SafeWindowWidth, SafeWindowHeight);
            state.Batch.Begin();
            talkHud.DrawCoopTalk(state.Batch, chat, chatEntry, linkWarning, talking, marks, eye, horizontalTangent, aspectRatio, SafeWindowWidth, SafeWindowHeight);
            state.Batch.End();
        }

        // The other players' names over their heads, on the same eye and lens as the marker.
        IReadOnlyList<Game.Ai.WorldNameTag> tags = [.. _soldiers?.NameTags() ?? [], .. CoopMarks?.NameTags() ?? []];
        if (_remasteredHud is { IsReady: true } tagHud && tags.Count > 0)
        {
            _device.Set2DProjection(SafeWindowWidth, SafeWindowHeight);
            state.Batch.Begin();
            tagHud.DrawNameTags(state.Batch, tags, eye, horizontalTangent, aspectRatio, SafeWindowWidth, SafeWindowHeight);
            state.Batch.End();
        }

        // A developer's look at the session's overlays, with made-up players.
        DrawOverlayPreview(state, eye, horizontalTangent, aspectRatio);

        // A replay watched: its transport bar, over all of it; a race: its timer and splits.
        DrawReplayBar(state);
        DrawRaceHud(state, eye, horizontalTangent, aspectRatio);

        // In play the mission's messages are the remastered display's, each title's in its own look (Igi1HudOverlay and the
        // title's own display); the cards below stand in only for a cutscene's subtitles where the original's face is missing.

        // Cutscene StatusMessages are subtitles, not HUD. They remain visible while the authored
        // camera owns the frame even though the arms, weapon and ordinary mission UI are hidden.
        if (_mission.Scenes?.IsPlaying == true && _mission.Progress is { } subtitleRuntime)
        {
            _device.Set2DProjection(SafeWindowWidth, SafeWindowHeight);
            state.Batch.Begin();
            // Retail cutscenes always use StatusMessageScreen's shipped bitmap face and its
            // left-aligned 620/640-width line. TacticalMessages only replaces the in-game feed;
            // letting it replace dialogue produced a centred modern subtitle unlike the original.
            if (_hud is { IsReady: true } subtitleHud)
            {
                subtitleHud.DrawStatusMessages(
                    state.Batch,
                    subtitleRuntime.DisplayedMessages,
                    _window.Width,
                    _window.Height,
                    // Retail scales this full-width normalized subtitle face with framebuffer
                    // height. Keeping the HUD's integer auto scale here made a 938px capture use
                    // the unscaled 480p glyphs, less than half the size of the original.
                    // The retail text objects use the shipped face at their 0.9 presentation
                    // scale; retain that calibration while growing it with framebuffer height.
                    Math.Max(1f, (_window.Height / (float)UiScale.AuthoredHeight) * 0.87f));
            }
            else if (_messages is { IsReady: true } subtitleCards)
            {
                subtitleCards.Draw(state.Batch, subtitleRuntime.DisplayedMessages, _window.Width, _window.Height);
            }
            state.Batch.End();
        }

        DrawTouchControls(state);
        DrawCutsceneSkip(state);

        _device.EndStageTiming();

        _debugOverlays.Draw(state, eye, cameraIndoors, horizontalTangent);
    }

    // The places a mode plays for -- search and destroy's bomb sites -- marked as a player's marks are, always up, so they are
    // found from anywhere: held on the screen's edge when out of view, with their distance.
    private IReadOnlyList<HudMark> ModePointMarks(IReadOnlyList<HudMark> marks)
    {
        if (TickObserver is not Multiplayer.ISessionMode { Mode: MatchModes.SearchAndDestroy, Layout: { } layout })
        {
            return marks;
        }

        List<HudMark> all = [.. marks];
        Game.Multiplayer.Modes.ModeReport? report = (TickObserver as ISessionScoreboard)?.ModeReport;
        if (report?.BombAt is { } bomb)
        {
            // Planted: the bomb is all that matters.
            all.Add(new HudMark((bomb / WorldScene.UnitsPerMetre) + new Vector3d(0, 0, 1.0), "BOMB", 1f));
            return all;
        }

        // Dropped: shown to the attackers, who must fetch it.
        if (CurrentMatchHud()?.BombMarkAt is { } dropped)
        {
            all.Add(new HudMark((dropped / WorldScene.UnitsPerMetre) + new Vector3d(0, 0, 0.5), "BOMB", 1f));
        }

        foreach (Game.Multiplayer.Modes.MpPoint point in layout.Points)
        {
            if (point.Kind == Game.Multiplayer.Modes.MpPointKind.BombSite)
            {
                Vector3d metres = new Vector3d(point.Position[0], point.Position[1], point.Position[2]) / WorldScene.UnitsPerMetre;
                all.Add(new HudMark(metres + new Vector3d(0, 0, 2.5), $"SITE {point.Id}", 1f));
            }
        }

        return all;
    }

    // A close-combat prompt as the display draws it: each action's key read from the player's own bindings.
    private CloseCombatPromptView CloseCombatPromptView(Game.CloseCombat.CloseCombatPrompt prompt)
    {
        CloseCombatPromptRowView[] rows = new CloseCombatPromptRowView[prompt.Rows.Count];
        for (int i = 0; i < rows.Length; i++)
        {
            Game.CloseCombat.CloseCombatPromptRow row = prompt.Rows[i];
            rows[i] = new CloseCombatPromptRowView(
                InteractionPromptPresentation.BadgeLabel(
                    PlayerProfileInputBindings.BoundKeyName(_configuration.Active, PlayerInputBindings.ConfigName(row.Key))),
                row.Verb,
                row.Press,
                row.Progress);
        }

        bool timed = rows.Length > 0 && rows[0].Press == Game.CloseCombat.CloseCombatPress.Timed;
        return new CloseCombatPromptView(
            prompt.AnchorUnits / WorldScene.UnitsPerMetre,
            timed ? 1f : _closeCombatPrompt.Opacity,
            timed ? 1f : _closeCombatPrompt.Pop,
            rows,
            _loop.TimeSource.Milliseconds / 1000f);
    }
}
