using OpenIGI.Core.Configuration;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Config;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using OpenIGI.Host.Audio;
using OpenIGI.Presentation;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;

namespace OpenIGI.Host;

/// <content>A title's own player: stood up, fed its input once a tick, and looked through.</content>
/// <remarks>
/// <para>
/// Present only for a title whose composition root supplies an <see cref="ITitleGameplay"/>. Everything here is
/// behind <see cref="TitlePlayer"/>, which stays <see langword="null"/> for a title that walks the host's own rig,
/// so that rig's path is the one it always was.
/// </para>
/// <para>
/// The host's rig and a title's player are never both standing: when the title stands its own, the host's is let go
/// and every system that reads the host's rig sees no player.
/// </para>
/// </remarks>
public sealed partial class GameHost
{
    // Crouch made a toggle where the player has it so (in_crouch_toggle).
    private readonly HoldToggle _crouchToggle = new();

    private const double TitleUnitsPerMetre = WorldUnits.PerMetre;

    // What stood the player now standing: the title's own gameplay, or one the session's content provides in its stead.
    private ITitleGameplay? _standingGameplay;

    // The gameplay whose input the player reads: the one that stood it, else the title's.
    private ITitleGameplay? Gameplay => _standingGameplay ?? _hosted;
    // The title's own player, with what it can do; null when the host's rig is the player.
    private TitlePlayerFeatures? _titleFeatures;

    private ITitlePlayer? TitlePlayer => _titleFeatures?.Player;

    // What a session serves or follows: the mission itself where the mission is the level (I.G.I.), else the title's own
    // player that runs its level behind it (I.G.I. 2). Handed the mission alone, an I.G.I. 2 joiner never found its level.
    private object? ReplicatedTitle => _hosted is Game.Multiplayer.IReplicatedTitle ? _hosted : TitlePlayer as Game.Multiplayer.IReplicatedTitle;
    private readonly OpenIGI.Presentation.Cameras.TitlePlayerPresentation _titlePresentation = new();
    private float _titlePresentationBlend = 1f;
    private ITitleViewModelPresenter? _titleArms;

    // The same presenter, when it also draws what the player has lying in its level.
    // The level's own models where the arms are not their drawer too: another's arms, a mod's player standing in.
    private ITitleWorldModelPresenter? _titleWorldModels;

    private ITitleWorldModelPresenter? TitleWorldModelPresenter => _titleArms as ITitleWorldModelPresenter ?? _titleWorldModels;
    private ITitleHudPresenter? _titleHud;
    private float _titleMouseX;
    private float _titleMouseY;
    private PlayerAction _titlePressed;
    private ulong _titleExtraPressed;
    private float _titleWheel;
    private TitleRawKeys _titleScriptRaw;
    private PlayerAction _titleScriptHeld;

    // A script's holds of the title's own controls, and both kinds of hold as the last tick saw them: a hold is pressed on the
    // tick it starts, as a key going down is.
    private ulong _titleScriptTitleHeld;
    private PlayerAction _titleScriptHeldLast;
    private ulong _titleScriptTitleHeldLast;
    private double _titleTickMilliseconds;
    private double _titleTickMaximumMilliseconds;
    private int _titleMeasuredTicks;
    private bool _titleLastLiveLook;
    private bool _titleLastCameraMatches;

    /// <summary>
    /// Stands the title's own player where the level places it, when the title brings one; or the player the session's content
    /// provides instead (an <see cref="ITitleGameplay"/> among its services), a mod's, which may decline a mission and leave it to
    /// the title.
    /// </summary>
    /// <param name="loaded">The mission.</param>
    /// <param name="levelRoot">The level's tree.</param>
    /// <param name="scene">The placements the scene walk produced.</param>
    private void StandTitlePlayer(LoadedMission loaded, LevelTask levelRoot, WorldScene scene)
    {
        RestoreTitleInputBindings();
        _inspection.Reset();
        _inspectRequested = false;
        _titleFeatures = null;
        _titleHud?.Dispose();
        _titleHud = null;
        _titleArms?.Dispose();
        _titleArms = null;
        _titleWorldModels?.Dispose();
        _titleWorldModels = null;
        _standingGameplay = null;
        TitlePlayerRequest request = new(
            new WorldBuildRequest(
                loaded, levelRoot, _resources, _mission.MagicObjects, _logger, _mission.VehiclePhysics, _title.Services),
            new WorldBuildResult(scene, 0, 0, _mission.Ground, _mission.Spins, _mission.Solids),
            _title.Services,
            (AiDifficulty)Math.Clamp(_mission.PlayerDifficulty, 0, 2),
            _audioOut.Sounds is { } sounds && _audioOut.Bank is { } bank ? new TitleAudio(sounds, bank) : null,
            _loop.Natives);

        // Content's own player first, which stands in the title's stead; declining, it leaves the mission to the title.
        ITitlePlayer? player = null;
        if (_title.Services.TryGet(out ITitleGameplay? provided) && provided.CreatePlayer(request) is { } stood)
        {
            player = stood;
            _standingGameplay = provided;
            RestoreTitleInputBindings();
        }
        else if (_hosted is { } titleGameplay)
        {
            // The mission being played makes its player: a game's own gameplay behind it, or the mission's own rig.
            player = titleGameplay.CreatePlayer(request);
            _standingGameplay = titleGameplay;

            // A hosted mission that keeps its player on its own path declines, and that is no fault of the level's.
            if (player is null && !_hosted.OwnsLevel)
            {
                _logger.Warning("Player", "The level places no player for the title to stand.");
            }
        }

        if (player is null)
        {
            _standingGameplay = null;
            return;
        }

        _titleFeatures = new TitlePlayerFeatures(player);

        // The hosted mission's own player is still the mission's: the mission keeps it, and while its HUD and arms are the
        // mission's presenters the title's are not made beside them.
        bool missionsOwn = _hosted.OwnsLevel && ReferenceEquals(_standingGameplay, _hosted);
        _titleHud = missionsOwn ? null : _presentation.Presenters.Create<HudPresentationRequest, ITitleHudPresenter>(new HudPresentationRequest(_device, _logger));
        _titleHud?.Load(_resources.FileSystem);
        _titleTickMilliseconds = 0;
        _titleTickMaximumMilliseconds = 0;
        _titleMeasuredTicks = 0;
        _titleLastLiveLook = false;
        _titleLastCameraMatches = false;
        _titlePresentation.Reset(_titleFeatures);
        ResetTitleOverShoulder();
        if (!missionsOwn)
        {
            _mission.ForgetPlayer();

            // What moves and breaks in the level is the title's player's world's, as it brings its own.
            _world?.Motions = player.Motions;
            _world?.Presence = player.Presence;
            _world?.Destruction = player.Destruction;
        }

        if (player.Visibility is { } visibility)
        {
            _world?.Visibility = visibility;
        }
        if (player.Variants is { } variants)
        {
            _world?.Variants = variants;
        }

        // What the title's player holds in front of its eyes, drawn from the title's own packs.
        if (_titleFeatures.FirstPerson is not null && !missionsOwn)
        {
            _titleArms = _presentation.Presenters.Create<ViewModelPresentationRequest, ITitleViewModelPresenter>(ViewModelRequest());
            if (_titleArms is not null && !_titleArms.Load(loaded))
            {
                _titleArms.Dispose();
                _titleArms = null;
            }

            // Lit as the world's unbaked objects are: the arms and the weapon carry no lightmap.
            ObjectShading shading = _presentation.ReadObjectShading(levelRoot) ?? ObjectShading.Default;
            _titleArms?.Shading = shading;

            // Arms that do not draw the level's own models -- another game's, standing in -- leave them to the level's game.
            if (_titleArms is not ITitleWorldModelPresenter)
            {
                _titleWorldModels = _presentation.Presenters.Create<ViewModelPresentationRequest, ITitleWorldModelPresenter>(ViewModelRequest());
                if (_titleWorldModels is not null && !_titleWorldModels.Load(loaded))
                {
                    _titleWorldModels.Dispose();
                    _titleWorldModels = null;
                }

                _titleWorldModels?.Shading = shading;
            }
        }
        ForgetTitleInput();
        _playerMode = !_options.StartFlying;

        // The eye, spelled the way the capture flags take it. Walking and flying are supposed to draw the same picture from the
        // same place, and the only way to check that is to put the free camera exactly where the walking eye is.
        Vector3d eye = player.EyePosition;
        _logger.Information(
            "Player",
            string.Create(System.Globalization.CultureInfo.InvariantCulture, $"The title's player stands at {player.Position}; F1 for the free camera; eye at -campos ")
                + string.Create(System.Globalization.CultureInfo.InvariantCulture,
                    $"{eye.X / TitleUnitsPerMetre:F3},{eye.Y / TitleUnitsPerMetre:F3},{eye.Z / TitleUnitsPerMetre:F3}")
                + (player.Heading is { } heading ? string.Create(System.Globalization.CultureInfo.InvariantCulture, $" -yaw {heading:F4}") : string.Empty)
                + ".");
    }

    /// <summary>Forgets what the mouse and the keys did since the title's player last ticked.</summary>
    private void ForgetTitleInput()
    {
        _titleMouseX = 0f;
        _titleMouseY = 0f;
        _titlePressed = default;
        _titleExtraPressed = 0;
    }

    /// <summary>Gets the input a title's player is steered by: a script's where one drives the view, still under a pause menu that does not pause, else the window's.</summary>
    /// <remarks>As <see cref="ViewInput"/> is for the free camera; the weapon wheel and the computer hold a title's player still in its own tick.</remarks>
    private OpenIGI.Input.InputState TitleInput => (_menuFlow.PauseMenu && !MenuPausesGame) || _touchEditor.IsOpen
        ? _stillInput
        : ScriptedViewInput ?? _window.Input;

    /// <summary>Gathers a frame's input for the title's player: the mouse adds up and presses are kept until a tick.</summary>
    private void GatherTitleInput()
    {
        _titleMouseX += TitleInput.Mouse.DeltaX;
        _titleMouseY += TitleInput.Mouse.DeltaY;
        _titleWheel += TitleInput.Mouse.WheelDelta;
        if (_titleFeatures?.Look is { } look)
        {
            if (FrameCVars.SmoothPresentation.Value && !_options.Lockstep)
            {
                PlayerProfile? profile = _configuration.Active;
                look.GatherLook(TitleInput.Mouse.DeltaX, TitleInput.Mouse.DeltaY,
                    profile?.MouseSensitivity ?? MouseLookSettings.DefaultSensitivity, profile?.InvertMouse ?? false);
            }
            else { look.ResetLook(); }
        }
        foreach ((PlayerInputSlot _, PlayerAction action) in PlayerInputBindings.All)
        {
            if (PlayerProfileInputBindings.WasPressed(_configuration.Active, TitleInput, PlayerInputBindings.ConfigName(action)))
            {
                _titlePressed |= action;
            }
        }
        if (Gameplay is { } gameplay)
        {
            _titleExtraPressed |= TitleInputBindings.Sample(_configuration.Active, TitleInput, gameplay.InputBindings, pressed: true);
        }
    }

    // The input the player's last tick was given, gathered or replayed: what the mission's computer reads in that tick.
    private TitlePlayerInput _tickInput;

    // The weapon the wheel picked since the last tick, for the next tick's input.
    private int? _wheelPick;

    /// <summary>Runs the title's player for one tick, with the input gathered since the last.</summary>
    /// <returns><see langword="true"/> when the title has its own player, whether or not it ran this tick.</returns>
    private bool TickTitlePlayer()
    {
        if (TitlePlayer is not { } player)
        {
            return false;
        }

        if (_mission.PlayerTicked || !_playerMode || _mission.Scenes?.IsPlaying == true)
        {
            return true;
        }

        _mission.PlayerTicked = true;
        PlayerAction held = default;
        foreach ((PlayerInputSlot _, PlayerAction action) in PlayerInputBindings.All)
        {
            if (PlayerProfileInputBindings.IsDown(_configuration.Active, TitleInput, PlayerInputBindings.ConfigName(action)))
            {
                held |= action;
            }
        }

        held |= _titleScriptHeld;
        PlayerAction scriptPressed = _titleScriptHeld & ~_titleScriptHeldLast;
        ulong titleScriptPressed = _titleScriptTitleHeld & ~_titleScriptTitleHeldLast;
        _titleScriptHeldLast = _titleScriptHeld;
        _titleScriptTitleHeldLast = _titleScriptTitleHeld;

        // The weapon wheel holds the player still while it is open: nothing it was given goes through. So does the mission's
        // computer, while it serves this player.
        PlayerAction heldForComputer = held;
        bool still = WheelHoldsInput || (_computerOpen && TitleUsesMissionComputer);
        if (still)
        {
            held = default;
            ForgetTitleInput();
        }

        PlayerProfile? profile = _configuration.Active;
        PlayerAction replaced = Gameplay is { } titleGameplay ? TitleInputBindings.ReplacedActions(titleGameplay.InputBindings) : 0;
        ulong titleHeld = !still && Gameplay is { } sampled ? TitleInputBindings.Sample(profile, TitleInput, sampled.InputBindings, pressed: false) : 0;
        if (!still)
        {
            titleHeld |= _titleScriptTitleHeld | _touchTitleHeld;
        }

        // Crouch, held or toggled as the player has it: a shared action, or the title's own bit that stands for it.
        ulong titleCrouch = Gameplay is { } crouching ? crouching.InputBindings.Where(static b => b.Replaces == PlayerAction.Crouch).Aggregate(0UL, static (mask, b) => mask | b.Mask) : 0;
        bool crouch = _crouchToggle.Apply((held & PlayerAction.Crouch) != 0 || (titleHeld & titleCrouch) != 0, PlayerControlCVars.CrouchToggle.Value);
        held = crouch ? held | PlayerAction.Crouch : held & ~PlayerAction.Crouch;
        titleHeld = crouch ? titleHeld | titleCrouch : titleHeld & ~titleCrouch;

        // The computer's keys open the mission's computer, not the title's own, where the mission's serves it.
        if (TitleUsesMissionComputer)
        {
            replaced |= PlayerAction.MapComputer | PlayerAction.ComputerObjectives | PlayerAction.ComputerLog;
        }
        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        // A mission that serves a session itself is observed around its own tick (GameHost.Mission), which this one is
        // inside: a session seen here as well would read and send twice a tick.
        IHostTickObserver? observer = _hosted is Game.Multiplayer.IReplicatedTitle ? null : TickObserver;
        observer?.BeforeTitleTick(player);
        // Recorded for a play-test's replay, or replaced by the recording being played back.
        TitlePlayerInput given = PlaytestInput(new TitlePlayerInput(
            _titleMouseX,
            _titleMouseY,
            held & ~replaced,
            (_titlePressed | (still ? default : scriptPressed)) & ~replaced,
            profile?.MouseSensitivity ?? MouseLookSettings.DefaultSensitivity,
            profile?.InvertMouse ?? false,
            TitleBreakKey(),
            UnfilteredMouse: FrameCVars.SmoothPresentation.Value && !_options.Lockstep,
            TitleHeld: titleHeld,
            TitlePressed: _titleExtraPressed | (still ? 0UL : titleScriptPressed),
            Raw: SampleRawKeys(),
            ViewBlend: _drawnTickBlend,
            Aim: TickAim(player),
            WheelPick: _wheelPick,
            Computer: ComputerTickInput(heldForComputer)));
        _wheelPick = null;
        _tickInput = given;
        RecordRunInput(given);

        // The remaster's computer holds the player from the tick it is up for, as the input says -- not from the frame it opened on.
        if (TacticalComputer is not null)
        {
            _mission.SetPlayerComputerOpen(given.Computer.Open);
        }

        // The blend the player saw the soldiers at, from the input as given (a replay's as recorded): what its rounds meet.
        _soldiers?.ShotViewBlend = given.ViewBlend;
        player.Tick(given);
        observer?.AfterTitleTick(player);
        _titlePresentation.CaptureTick(_titleFeatures!);
        double milliseconds = System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        _titleTickMilliseconds += milliseconds;
        _titleTickMaximumMilliseconds = Math.Max(_titleTickMaximumMilliseconds, milliseconds);
        _titleMeasuredTicks++;
        ForgetTitleInput();
        _titleWheel = 0f;
        return true;
    }

    /// <summary>
    /// Where the crosshair pointed with the camera over the shoulder as the last frame drew it, from the player's eye as this tick
    /// begins: the title's own over-the-shoulder camera, or Project I.G.I.'s viewpoint's. <see langword="null"/> at the eye.
    /// </summary>
    private Game.Player.TitleAim? TickAim(Game.Player.ITitlePlayer player)
    {
        (Core.Numerics.Vector3d OriginUnits, Core.Numerics.Vector3f Direction)? ray = player is Game.Player.ITitleOverShoulder
            ? _titleOverShoulder.AimRay
            : Viewpoint?.AimRay;
        return ray is { } aim ? new Game.Player.TitleAim(aim.OriginUnits - player.EyePosition, aim.Direction) : null;
    }

    /// <summary>The fixed keys and buttons a title's own screens read, held now, and the wheel turned since the last tick.</summary>
    private TitleRawKeys SampleRawKeys()
    {
        OpenIGI.Input.KeyboardState keys = TitleInput.Keyboard;
        OpenIGI.Input.MouseState mouse = TitleInput.Mouse;
        TitleRawKeys raw = _titleScriptRaw;
        if (mouse.IsDown(OpenIGI.Input.MouseButton.Left)) { raw |= TitleRawKeys.MouseLeft; }
        if (mouse.IsDown(OpenIGI.Input.MouseButton.Right)) { raw |= TitleRawKeys.MouseRight; }
        if (_titleWheel > 0f) { raw |= TitleRawKeys.WheelUp; }
        if (_titleWheel < 0f) { raw |= TitleRawKeys.WheelDown; }
        if (keys.IsDown(OpenIGI.Input.KeyCode.Up)) { raw |= TitleRawKeys.Up; }
        if (keys.IsDown(OpenIGI.Input.KeyCode.Down)) { raw |= TitleRawKeys.Down; }
        if (keys.IsDown(OpenIGI.Input.KeyCode.Left)) { raw |= TitleRawKeys.Left; }
        if (keys.IsDown(OpenIGI.Input.KeyCode.Right)) { raw |= TitleRawKeys.Right; }
        if (keys.IsDown(OpenIGI.Input.KeyCode.Return)) { raw |= TitleRawKeys.Enter; }
        if (keys.IsDown(OpenIGI.Input.KeyCode.Home)) { raw |= TitleRawKeys.Home; }
        if (keys.IsDown(OpenIGI.Input.KeyCode.LeftControl) || keys.IsDown(OpenIGI.Input.KeyCode.RightControl)) { raw |= TitleRawKeys.Control; }
        return raw;
    }

    private void RestoreTitleInputBindings()
    {
        IReadOnlyList<TitleInputBinding> extra = ExtraBindings;
        foreach (PlayerProfile profile in _configuration.Profiles) { TitleInputBindings.RestoreMissing(profile, extra); }
    }

    /// <summary>Applies pending mouse motion to this rendered frame while gameplay remains on its tick.</summary>
    /// <param name="smooth">Whether Smooth Motion is enabled for this frame.</param>
    private void PresentTitleLook(bool smooth)
    {
        PlayerProfile? profile = _configuration.Active;

        // Not while a recording plays back: its look is the tape's, given a tick at a time, with no mouse of the viewer's ahead of
        // it -- the preview held the view on each tick's look, stepping thirty times a second. Without it the view is drawn
        // between the last two ticks' looks, as smooth as the run was played.
        bool available = smooth && _playerMode && !_computerOpen && !_entry.IsCameraActive
            && !_session.FailedMenu && !Replaying;
        if (!available && _titleFeatures?.Look is { } stopped) { stopped.ResetLook(); }
        _titlePresentation.SetLookPreview(available && _titleFeatures?.Look is { CanPreviewLook: true } look
            ? look.PreviewLook(_titleMouseX, _titleMouseY, profile?.MouseSensitivity ?? MouseLookSettings.DefaultSensitivity,
                profile?.InvertMouse ?? false)
            : null);

        // The orbit round the body, likewise: turned by the mouse waiting for the next tick, round the body as it is drawn. A
        // recording's orbit turns a tick at a time, and is drawn between its ticks' eyes as the walking eye is.
        _titlePresentation.SetOrbitPreview(available && _titleFeatures?.Orbit is { IsOrbiting: true } orbit
            ? orbit.PreviewOrbit(_titlePresentationBlend, _titleMouseX, _titleMouseY,
                profile?.MouseSensitivity ?? MouseLookSettings.DefaultSensitivity, profile?.InvertMouse ?? false)
            : null);
    }

    /// <summary>Whether the title's cutscene break key is down this tick.</summary>
    /// <remarks>
    /// Escape held until the skip ring fills (<see cref="Services.CutsceneSkipHold"/>), then read as held until the cutscene
    /// ends, as retail's <c>LevelFlow_GetBreakCutSceneKey</c> reads the key's state. With cinematics off it is held, the same
    /// path the host's own intro skip takes: the level's scripts end every cutscene the way the key does.
    /// <c>OPENIGI_BREAK_CUTSCENE=1</c> holds it too, for a lockstep run. A co-op client never holds it: its host's skip ends the
    /// scene for everyone, and a client that ended its own (cinematics off, or its own hold) played on while its host watched,
    /// until the host's state took the scene back.
    /// </remarks>
    private bool TitleBreakKey() =>
        TickObserver is not Multiplayer.ISessionFollower
        && (!PlaysCutscenes
        || _cutsceneSkip.Breaking
        || string.Equals(Environment.GetEnvironmentVariable("OPENIGI_BREAK_CUTSCENE"), "1", StringComparison.Ordinal));

    /// <summary>Registers the console's hold on the title player's controls, for a capture to drive it without keys.</summary>
    /// <param name="console">The console to register with.</param>
    /// <remarks>
    /// <c>-runat 60 "title_hold Fire"</c> holds fire from frame 60 until a later <c>title_hold none</c>; several actions
    /// may be named at once. Only a title's own player reads it; the host's rig never does.
    /// </remarks>
    private void RegisterTitlePlayerCommands(ConsoleSystem console)
    {
        // -runat 120 "menu_action MenuManager_ActivatePopupScreen(934)" opens the quit popup with no pointer.
        console.Commands.Add("menu_action", "Runs an expression through the retail menus, as an entry's script runs.", context =>
        {
            if (_retailMenus is not { } menus)
            {
                context.Print("The retail menus are not running.");
                return;
            }

            // A menu script can do what any menu entry can -- end a mission, load another -- so not in a session.
            if (Game.Player.PlayerCheatLock.IsHeld)
            {
                context.Error("menu_action is off in co-op.");
                return;
            }

            menus.RunAction(string.Join(' ', context.Arguments));
        }, "<expression...>");

        console.Commands.Add("title_ai", "Reports title guards' AI startup, script, graph and animation state.", context =>
        {
            if (_titleFeatures?.Diagnostics is not { } diagnostics)
            {
                context.Print("The active title player exposes no actor diagnostics.");
                return;
            }
            foreach (string line in diagnostics.DescribeActors()) { context.Print(line); }
        });

        console.Commands.Add(
            "title_presentation",
            "Reports the active build, title camera smoothing gates and measured title tick cost.",
            context =>
            {
                context.Print($"Game directory: {AppContext.BaseDirectory}; process: {Environment.ProcessPath}");
                if (TitlePlayer is not { } player)
                {
                    context.Print("No title player is active; the host player or fly camera supplies the view.");
                    return;
                }

                string gates = $"r_smooth={FrameCVars.SmoothPresentation.Value}, lockstep={_options.Lockstep}, "
                    + $"walking={_playerMode}, computer={_computerOpen}, entry={_entry.IsCameraActive}, "
                    + $"hostCutscene={_mission.Scenes?.IsPlaying == true}, titleCutscene={player.IsCutscenePlaying}, "
                    + $"canPreview={_titleFeatures?.Look is { CanPreviewLook: true }}, "
                    + $"lastGameplayLiveLook={_titleLastLiveLook}, lastGameplayCameraMatches={_titleLastCameraMatches}";
                context.Print(gates);
                context.Print(string.Create(System.Globalization.CultureInfo.InvariantCulture,
                    $"blend={_titlePresentationBlend:F4}, pendingMouse=({_titleMouseX:F3},{_titleMouseY:F3}), ticks={_loop.Clock.TickCount}, renders={_loop.Clock.FrameCount}, titleTickMs mean={_titleTickMilliseconds / Math.Max(1, _titleMeasuredTicks):F3} max={_titleTickMaximumMilliseconds:F3} samples={_titleMeasuredTicks}"));
                _pacing.Report("title_presentation");
            });

        console.Commands.Add(
            "title_hold",
            "Holds the title player's controls as if their keys were down, pressed on the tick the hold starts: action names (Fire, Reload, MoveUp, ...), the title's own controls by their bound names (Title_igi2_Thermal, ...), the fixed keys a title's screens read (Up, Enter, MouseLeft, WheelUp, ...) or none. Not in the original.",
            context =>
            {
                PlayerAction held = default;
                ulong titleHeld = 0;
                TitleRawKeys raw = TitleRawKeys.None;
                for (int i = 0; i < context.Count; i++)
                {
                    if (string.Equals(context[i], "none", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (Enum.TryParse(context[i], ignoreCase: true, out PlayerAction action))
                    {
                        held |= action;
                    }
                    else if (Enum.TryParse(context[i], ignoreCase: true, out TitleRawKeys key))
                    {
                        raw |= key;
                    }
                    else if (Gameplay?.InputBindings.FirstOrDefault(b => string.Equals(b.Default.Action, context[i], StringComparison.OrdinalIgnoreCase)) is { Mask: not 0 } own)
                    {
                        titleHeld |= own.Mask;
                    }
                    else
                    {
                        context.Warn($"'{context[i]}' is neither a player action, a control of the title's nor a fixed key.");
                        return;
                    }
                }

                _titleScriptHeld = held;
                _titleScriptTitleHeld = titleHeld;
                _titleScriptRaw = raw;
                context.Print($"Title player holds {held}, the title's own 0x{titleHeld:X}, keys {raw}.");
            },
            "<action ...|none>");
    }

    /// <summary>Draws what the title's player holds, after the world and over it, as the host's own rig draws its arms.</summary>
    /// <param name="eye">The camera the frame is drawn from.</param>
    /// <remarks>
    /// Only while walking with nothing else holding the view: not in the free camera, a cutscene, the computer or a
    /// camera entry, nor while the camera is over the shoulder (<see cref="TitleShowsViewModel"/>). Depth is cleared first so a
    /// wall the eyes stand against cannot cut through the hands, and the geometry is flagged first-person so the lighting neither
    /// meters nor bounces off it.
    /// </remarks>
    /// <param name="inspection">The current inspection pose, if any.</param>
    private void DrawTitleFirstPerson(in Camera3D eye, InspectionFrame? inspection)
    {
        if (_titleFeatures?.FirstPerson is null || _titleArms is not { } arms
            || !TitleShowsViewModel
            || !_playerMode || _computerOpen || _entry.IsCameraActive || _mission.Scenes?.IsPlaying == true
            || _titlePresentation.FirstPerson(_titlePresentationBlend) is not { } held)
        {
            return;
        }

        ViewModelDepth.Begin(_device);
        _device.SetFirstPersonGeometry(true);
        arms.Inspection = inspection;
        arms.Draw(held, eye, ViewModelProjection.Create(held.ObjectFieldOfView, FarPlane, (float)_window.Width / Math.Max(1, _window.Height)));
        _device.SetFirstPersonGeometry(false);
    }

    /// <summary>Draws the models the title's player has lying in its level, with the world's projection and depth.</summary>
    /// <param name="eye">The camera the frame is drawn from.</param>
    /// <param name="projection">The world's projection.</param>
    private void DrawTitleWorldModels(in Camera3D eye, in Matrix4f projection)
    {
        if (_titleFeatures?.WorldModels is { } owned && TitleWorldModelPresenter is { } models)
        {
            // The original's levels of detail only when asked for, as the world's models give theirs up.
            models.Lod = ActiveModelLod();
            models.LodBiasHeld = TitlePlayer?.IsCutscenePlaying == true;
            models.DrawWorld(owned.WorldModels, eye, projection, _titlePresentationBlend);
            models.DrawWorldSprites(owned.WorldSprites, eye, projection);
        }
    }

    /// <summary>Draws the 2-D particles of the title's level, over the lit picture.</summary>
    /// <param name="eye">The camera the frame is drawn from.</param>
    /// <param name="projection">The world's projection.</param>
    /// <param name="blend">How far the frame is between the last two ticks.</param>
    private void DrawTitleParticles(in Camera3D eye, in Matrix4f projection, float blend)
    {
        // Explosion0's FireBalls first, so its smoke lies over its fire.
        if (_titleFeatures?.WorldModels?.Explosions is { } explosions && TitleWorldModelPresenter is { } burning)
        {
            burning.DrawExplosions(explosions, eye, projection, blend);
        }

        if (_titleFeatures?.WorldModels?.Particles is { } particles && TitleWorldModelPresenter is { } models)
        {
            models.DrawParticles(particles, eye, projection, blend);
        }
    }

    /// <summary>Draws the muzzle flashes of the title's world models, over the lit picture.</summary>
    /// <param name="eye">The camera the frame is drawn from.</param>
    /// <param name="projection">The world's projection.</param>
    private void DrawTitleMuzzleFlashes(in Camera3D eye, in Matrix4f projection)
    {
        if (_titleFeatures?.WorldModels is not null && TitleWorldModelPresenter is { } models)
        {
            models.DrawWorldMuzzleFlashes(eye, projection);
        }
    }

    /// <summary>Draws the marks the title's player has laid on surfaces, over the lit picture.</summary>
    /// <param name="eye">The camera the frame is drawn from.</param>
    /// <param name="projection">The world's projection.</param>
    /// <remarks>They blend, so they follow the lit world as the water does; drawn into the G-buffer they would be opaque squares.</remarks>
    private void DrawTitleSurfaceMarks(in Camera3D eye, in Matrix4f projection)
    {
        if (_titleFeatures?.WorldModels is { } owned && TitleWorldModelPresenter is { } models)
        {
            models.DrawSurfaceMarks(owned.SurfaceMarks, eye, projection);
            models.DrawWorldPolygons(owned.WorldPolygons, eye, projection);
        }
    }

    /// <summary>The camera the title's player looks through, in metres.</summary>
    private static Camera3D TitleCamera(ITitlePlayer player)
    {
        Vector3d eye = player.EyePosition;
        return new Camera3D(
            new Vector3d(eye.X / TitleUnitsPerMetre, eye.Y / TitleUnitsPerMetre, eye.Z / TitleUnitsPerMetre),
            player.ViewOrientation);
    }

    /// <summary>F1 swaps cameras; returning places the title's player beneath the free camera as IGI1 does.</summary>
    private void ToggleTitlePlayer()
    {
        if (TitlePlayer is not { } player || _camera is null)
        {
            return;
        }

        _playerMode = !_playerMode;
        if (!_playerMode)
        {
            Camera3D eye = TitleCamera(player);
            Vector3f forward = eye.Orientation.Row3;
            float yaw = MathF.Atan2(forward.X, forward.Y);
            float pitch = MathF.Asin(Math.Clamp(forward.Z, -1f, 1f));
            _camera.MoveTo(eye.Position, yaw, pitch);
        }
        else if (_titleFeatures?.Placement is { } placement)
        {
            if (!placement.TryPlace(_camera.Position * TitleUnitsPerMetre, _camera.Yaw))
            {
                _playerMode = false;
                _logger.Warning("Player", "Cannot stand here; staying with the free camera.");
            }
            else
            {
                _titlePresentation.Reset(_titleFeatures);
                _titlePresentationBlend = 1f;
            }
        }

        ForgetTitleInput();
        _titleFeatures?.Look?.ResetLook();

        _logger.Information("Player", _playerMode ? "Walking." : "Flying.");
    }
}
