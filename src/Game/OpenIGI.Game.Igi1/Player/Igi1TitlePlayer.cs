using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.Player;
using OpenIGI.Game.Player.Aim;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.Player;

/// <summary>
/// Project I.G.I.'s player as the host's title path runs it (<see cref="ITitlePlayer"/>): where it stands and looks, and its
/// tick from the title input -- the look first, then <c>HumanPlayer_Update</c> over the actions held.
/// </summary>
/// <remarks>
/// As I.G.I. 2's own (<c>Igi2TitlePlayer</c>): the player the level's walk runs where it reaches the player's task, whichever
/// level it stands in. A dead player takes no input, as the original's death state takes none, but the mouse still turns the death
/// camera about the body (<see cref="BeginDeathView"/>), whose eye the view is then.
/// </remarks>
/// <param name="human">The player.</param>
/// <param name="ground">The ground it walks on.</param>
public sealed class Igi1TitlePlayer(Igi1HumanPlayer human, IGroundHeightField? ground)
    : ITitlePlayer, ITitleFirstPerson, ITitlePlayerLook, ITitlePlayerPlacement, IWeaponWheelPlayer, ITitleMatchPlayer, ITitleBinoculars,
        ITitleOrbitView, IPlayerTimeScale, ICloseCombatPromptSource
{
    private TitleLookPreview? _look;


    /// <summary>Gets the player.</summary>
    public Igi1HumanPlayer Human { get; } = human ?? throw new ArgumentNullException(nameof(human));

    /// <inheritdoc/>
    public AdsProfileTable AimProfiles => Human.Rig.AimProfiles;

    private readonly HumanOrbitCamera _death = new();
    private Vector3d _deathFeet;

    // Frame climbing and manual interactions with a mode-3 orbit when the mission has no Igi1Viewpoint.
    private readonly HumanOrbitCamera _interaction = new();
    private Vector3d _interactionOrigin;

    /// <summary>
    /// Gets what runs a tick of the rig where the player is the game's own mission's: the mission's steps around it
    /// (<c>Igi1MissionTick.StepPlayer</c>), which answer whether the player ticks at all. <see langword="null"/> to tick the rig
    /// alone when no mission tick is available.
    /// </summary>
    public Func<Action<PlayerCamera>, bool>? Step { get; init; }

    /// <summary>
    /// Gets what reads the player's mission score where the player is the game's own mission's; <see langword="null"/> in another
    /// game's level, which ranks its own.
    /// </summary>
    public Flow.Igi1MissionScorer? Scorer { get; init; }

    /// <inheritdoc/>
    public Scoring.MissionScoreSheet? ScoreSheet(int missionId) => Scorer?.Sheet(missionId);

    /// <inheritdoc/>
    /// <remarks>
    /// Not while dead, nor on a mounted gun, whose look turns the gun rather than the head, nor while the orbit frames a climb or
    /// an interaction, whose look turns the orbit.
    /// </remarks>
    public bool CanPreviewLook => !Human.Life.IsDead && Human.Rig.MountedStationaryGun is null && !IsInteractionViewActive;

    /// <inheritdoc/>
    public Matrix3f LookOrientation => Look.Orientation;

    /// <inheritdoc/>
    public bool IsBinocularsRaised => !Human.Life.IsDead && Human.Rig.IsBinocularsOpen;

    /// <summary>Gets the ticks the player has run.</summary>
    public long Ticks { get; private set; }

    /// <inheritdoc/>
    public Vector3d Position => Human.Rig.PositionUnits;

    /// <inheritdoc/>
    public Vector3d EyePosition => Orbit is { } orbit ? orbit.Camera.Position * WorldScene.UnitsPerMetre : Human.Rig.EyeUnits;

    /// <inheritdoc/>
    public Matrix3f ViewOrientation => Orbit is { } orbit ? orbit.Camera.Orientation : Human.Rig.Camera.Orientation;

    /// <inheritdoc/>
    public WeaponWheel Wheel => Human.Rig.Wheel;

    /// <inheritdoc/>
    public float TimeScale => Human.Rig.Front.TimeScale;

    /// <inheritdoc/>
    public CloseCombatPrompt? CloseCombatPrompt => Human.Rig.CloseCombatPromptNow;

    /// <inheritdoc/>
    public PlayerWeapons? Weapons => Human.Rig.Weapons;

    /// <inheritdoc/>
    public bool HeldStill
    {
        get => Human.Rig.HeldStill;
        set => Human.Rig.HeldStill = value;
    }

    /// <inheritdoc/>
    public void HoldStill() => Human.Rig.HoldStill();

    /// <inheritdoc/>
    public (IReadOnlyList<string> Choices, int Current) WheelChoices() => Human.Rig.WheelChoices();

    /// <inheritdoc/>
    public void ChooseFromWheel(string choice) => Human.Rig.ChooseFromWheel(choice);

    /// <inheritdoc/>
    /// <remarks>The rig's own placement: a teleport, onto the ground below.</remarks>
    public bool TryPlace(Vector3d cameraPosition, float yaw) => Human.Rig.Place(ground, cameraPosition / WorldScene.UnitsPerMetre, yaw);

    /// <inheritdoc/>
    /// <remarks>The body's yaw: its forward is (sin yaw, cos yaw).</remarks>
    public float? Heading => Human.Rig.Yaw;

    /// <inheritdoc/>
    public InspectableWeapon? Inspectable => Human.Rig.Inspectable;

    /// <inheritdoc/>
    public bool IsComputerOpen => Human.Rig.IsMapComputerOpen;

    /// <summary>Gets a value indicating whether the death camera has the view: the player is dead and its camera pulled back.</summary>
    public bool IsDeathViewActive => Human.Life.IsDead && _death.IsActive;

    /// <summary>
    /// Gets a value indicating whether the orbit round the body has the view while it climbs a ladder or works something by hand
    /// (the human camera's mode 3), as the game's own missions frame theirs.
    /// </summary>
    public bool IsInteractionViewActive => !Human.Life.IsDead && _interaction.IsActive;

    /// <inheritdoc/>
    /// <remarks>
    /// The death camera, or the orbit round a climb or an interaction: each turned by the tick's mouse and drawn by the frame
    /// between ticks.
    /// </remarks>
    public bool IsOrbiting => Orbit is not null;

    /// <inheritdoc/>
    public Camera3D PreviewOrbit(float tickBlend, float mouseX, float mouseY, float sensitivity, bool invertMouse) =>
        (Orbit ?? _death).Preview(tickBlend, mouseX, mouseY, MouseLookSettings.FromSensitivity(sensitivity, invertMouse));

    // The orbit that has the view, or none while the eye has it.
    private HumanOrbitCamera? Orbit => IsDeathViewActive ? _death : IsInteractionViewActive ? _interaction : null;

    /// <summary>Takes the view round the body as it gets on a ladder or begins to work something (the human camera's mode 3).</summary>
    /// <param name="origin">The human's origin, in world units, which the orbit looks over.</param>
    /// <param name="facing">The body's facing; the orbit starts straight behind it.</param>
    /// <param name="walls">What the camera keeps off, or <see langword="null"/> for nothing.</param>
    public void BeginInteractionView(Vector3d origin, float facing, WorldRayCast? walls)
    {
        _interactionOrigin = origin;
        _interaction.Begin(EyeOverOrigin(origin), origin, facing, walls, death: false);
    }

    /// <summary>Follows the body the orbit frames as the climb or the interaction carries it.</summary>
    /// <param name="origin">The human's origin, in world units.</param>
    public void FollowInteractionView(Vector3d origin) => _interactionOrigin = origin;

    /// <summary>Hands the view back to the eye as the climb or the interaction ends.</summary>
    public void ResetInteractionView() => _interaction.Reset();

    /// <summary>Pulls the camera back from the player's body as it falls (the human camera's mode 5).</summary>
    /// <param name="feet">Where the body lies, in world units.</param>
    /// <param name="facing">The facing the body falls along; the orbit starts behind it.</param>
    /// <param name="walls">What the camera keeps off, or <see langword="null"/> for nothing.</param>
    public void BeginDeathView(Vector3d feet, float facing, WorldRayCast? walls)
    {
        _deathFeet = feet;
        _death.Begin(EyeOver(feet), feet, facing, walls, death: true);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The rig holds what the game's own view model draws from -- the arms' pose, the weapon's bones, its magazine and moving part,
    /// the shot it fired -- and the game's presenter draws from the rig itself: this says when there is anything to draw, from
    /// where, and at the width the rig's view holds it (a scope's zoom narrows it). Nothing while dead, nor before the rig has a
    /// clip, nor while the binoculars or a scope replace the view.
    /// </remarks>
    public TitleFirstPersonView? FirstPerson =>
        Human.Life.IsDead || IsInteractionViewActive || Human.Rig is { IsBinocularsOpen: true } or { IsSniperScoped: true } || Human.Rig.View is not { IsPosed: true } view
            ? null
            : new TitleFirstPersonView(Human.Rig.EyeUnits, Human.Rig.Camera.Orientation, view.ViewModelTanX, Ticks, []);

    /// <inheritdoc/>
    public void Tick(in TitlePlayerInput input)
    {
        TitlePlayerInput given = input;

        // The weapon wheel's pick since the last tick, taken as the tick begins as a number key's would be.
        if (input.WheelPick is { } pick)
        {
            ChooseFromWheel(pick.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        // The crosshair's ray over the shoulder, from the eye it was measured from as the tick began.
        Human.Rig.AimConvergenceRay = input.Aim is { } aim ? (EyePosition + aim.EyeOffset, aim.Direction) : null;

        // Whatever look the frames were shown is the rig's own from here: this tick takes it.
        Human.Rig.ShowLook(null);

        // In the game's own mission the mission decides whether the player ticks at all, and its death is the mission's camera's.
        if (Step is { } step)
        {
            step(rig => TickRig(rig, given));
            Look.Reset();
            return;
        }

        if (Human.Life.IsDead)
        {
            if (_death.IsActive)
            {
                _death.LookSettings = MouseLookSettings.FromSensitivity(input.MouseSensitivity, input.InvertMouse);
                _death.Control(input.MouseX, input.MouseY);
                _death.Tick(EyeOver(_deathFeet), _deathFeet);
                _death.Present(1f);
            }

            return;
        }

        // While the orbit frames a climb or an interaction the mouse turns the orbit, not the head, as the game's own missions
        // hand it to their interaction view (HumanCamera_ThirdPersonControlInput).
        if (IsInteractionViewActive)
        {
            _interaction.LookSettings = MouseLookSettings.FromSensitivity(input.MouseSensitivity, input.InvertMouse);
            _interaction.Control(input.MouseX, input.MouseY);
            given = given with { MouseX = 0f, MouseY = 0f };
        }

        TickRig(Human.Rig, given);
        if (IsInteractionViewActive)
        {
            _interaction.Tick(EyeOverOrigin(_interactionOrigin), _interactionOrigin);
            _interaction.Present(1f);
        }

        // The look gathered since the last tick is the rig's now.
        Look.Reset();
    }

    /// <inheritdoc/>
    public void GatherLook(float mouseX, float mouseY, float sensitivity, bool invertMouse) => Look.Gather(mouseX, mouseY, sensitivity, invertMouse);

    /// <inheritdoc/>
    public void ResetLook()
    {
        Look.Reset();
        Human.Rig.ShowLook(null);
    }

    /// <inheritdoc/>
    public Matrix3f PreviewLook(float mouseX, float mouseY, float sensitivity, bool invertMouse)
    {
        // The rig draws its eye and its arms from the same look, so the gun stays welded to the view between ticks.
        if (CanPreviewLook)
        {
            Human.Rig.ShowLook(Look.Next(mouseX, mouseY, sensitivity, invertMouse));
        }

        return Look.Preview(mouseX, mouseY, sensitivity, invertMouse);
    }

    // The tick's look, the mouse's counts since the last as the rig turns them, then HumanPlayer_Update over the actions held.
    private void TickRig(PlayerCamera rig, in TitlePlayerInput input)
    {
        rig.LookSettings = MouseLookSettings.FromSensitivity(input.MouseSensitivity, input.InvertMouse);
        rig.Look(input.MouseX, input.MouseY);

        // A press that began and ended between two ticks is held for this one. The rig reads levels, as the original reads
        // its keys' states, and a tick is 33 ms: a wheel notch, a touchpad's tap or a quick click lasts a frame and fell
        // between two ticks more often than not, so an action bound to one fired now and then.
        rig.Tick(input.Held | input.Pressed, ground);
        Ticks++;
    }

    // The look between ticks, from where the rig faced at its last: the shared Smooth Motion policy, turned as the rig turns.
    private TitleLookPreview Look => _look ??= new(() => CanPreviewLook, () => (Human.Rig.Yaw, Human.Rig.Pitch), Turn, LookAxes);

    /// <summary>The look a heading and a pitch make, as the shared presenter reads one: local to world, its columns the right, forward and up axes.</summary>
    /// <param name="yaw">The heading, in radians; zero looks along +Y.</param>
    /// <param name="pitch">The pitch, in radians; positive looks up.</param>
    /// <returns>The orientation.</returns>
    /// <remarks>
    /// The camera's own matrix (<see cref="Core.Graphics.Camera3D.LookRotation"/>) has those axes as its rows, up before
    /// forward. Handed over as it is, the presenter read its columns as axes: right only at each tick, and turned about
    /// the wrong axes between them.
    /// </remarks>
    public static Matrix3f LookAxes(float yaw, float pitch)
    {
        Matrix3f camera = Core.Graphics.Camera3D.LookRotation(yaw, pitch);
        return Matrix3f.FromRows(camera.Row1, camera.Row3, camera.Row2).Transposed();
    }

    // The rig's turn (PlayerFirstPersonView.Turn): right turns right, the profile's invert in the pitch, slowed with a zoom.
    private (float Gamma, float Pitch) Turn(float mouseX, float mouseY, float sensitivity, bool invertMouse, float yaw, float pitch)
    {
        MouseLookSettings settings = MouseLookSettings.FromSensitivity(sensitivity, invertMouse);
        float zoom = (Human.Rig.View is { } view ? MouseLookSettings.ZoomSensitivityScale(view.TanX) : 1f) * Human.Rig.AimLookScale;
        (float Yaw, float Pitch) turned = (yaw + (settings.YawDelta(mouseX) * zoom),
            Math.Clamp(pitch + (settings.PitchDelta(mouseY) * zoom), -PlayerBody.PitchLimit, PlayerBody.PitchLimit));

        // A braced weapon holds the look to its sector between ticks as on them, or the frames would show a turn the tick takes back.
        return Human.Rig.LookLimit is { } limit ? limit.Clamp(turned.Yaw, turned.Pitch) : turned;
    }

    // The eye of a body standing on these feet, which the death camera orbits and looks at.
    private static Vector3d EyeOver(Vector3d feet) => new(feet.X, feet.Y, feet.Z + PlayerBody.StandingEyeHeight);

    // The eye over a climbing or interacting human's origin, which the mode-3 orbit looks at (HumanView_GetEye, 0x465800).
    private static Vector3d EyeOverOrigin(Vector3d origin) => new(origin.X, origin.Y, origin.Z + PlayerBody.StandingEyeOverOrigin);
}
