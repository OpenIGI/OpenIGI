using OpenIGI.Core.Numerics;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using OpenIGI.Input;

namespace OpenIGI.Game.Igi1.Player;

public sealed partial class PlayerCamera
{
    /// <summary>Gets or sets where the player's grenade cook comes from, or <see langword="null"/> for the setting (<see cref="GameplayCVars.GrenadeCook"/>).</summary>
    /// <remarks>A co-op server's copy of a client's player reads the client's choice from its command.</remarks>
    public Func<GrenadeCook>? GrenadeCookSource { get; set; }

    /// <summary>Gets whether the grenade in hand ticks (<see cref="PlayerWeapons.IsGrenadeTicking"/>).</summary>
    public bool IsGrenadeTicking => _weapons?.IsGrenadeTicking ?? false;

    /// <summary>Advances the body by one simulation tick.</summary>
    /// <param name="input">The window's input.</param>
    /// <param name="terrain">The level's terrain.</param>
    /// <exception cref="ArgumentNullException">A required argument is <see langword="null"/>.</exception>
    /// <remarks>
    /// <para>
    /// The order is <c>HumanPlayer_Update</c>'s, and it is load-bearing in two places. The weapon
    /// machine runs <b>before</b> the rig's clips advance, so it sees the clip-end flag as of the last
    /// advance — which is what makes "the animation has finished" a one-tick-late signal in the original
    /// too. And the trigger message goes to the gun <b>after</b> the rig has been placed, because the
    /// muzzle is this tick's eye.
    /// </para>
    /// </remarks>
    public void Tick(InputState input, IGroundHeightField? terrain)
    {
        ArgumentNullException.ThrowIfNull(input);
        TickFrame(PlayerInputSampler.SampleFrame(input, InputProfile), terrain);
    }

    /// <summary>Advances the body by one simulation tick, with the actions held as a title path reads them.</summary>
    /// <param name="held">The actions held this tick.</param>
    /// <param name="terrain">The level's terrain.</param>
    public void Tick(PlayerAction held, IGroundHeightField? terrain) => TickFrame(PlayerInputSampler.FromActions(held), terrain);

    /// <summary>Advances the body by one simulation tick on a frame of input already sampled.</summary>
    /// <param name="frame">The tick's input frame: the host's own controls, or a client's command on a server.</param>
    /// <param name="terrain">The level's terrain.</param>
    /// <remarks>The rest of <see cref="Tick(InputState, IGroundHeightField?)"/>: everything after the controls are read is the same for a player at the keyboard and one across the network.</remarks>
    public void TickFrame(in PlayerInputFrame frame, IGroundHeightField? terrain)
    {
        ScopeClickSound = null;
        ApplyCheats(PlayerCheatOptions.Current);
        _weapons?.GrenadeCook = GrenadeCookSource?.Invoke() ?? GameplayCVars.GrenadeCook.Value;

        FrameYaw = _body.Yaw;
        FramePitch = _body.Pitch;
        FrameAim = _shots.AimConvergenceRay is { } aim ? (aim.OriginUnits - _body.Eye, aim.Direction) : null;
        PlayerInputFrame taken = HeldStill ? Held(frame) : frame;
        if (_wheelChoice >= 0)
        {
            taken[(int)PlayerInputSlot.SelectedWeaponScratch] = _wheelChoice + 1;
            _wheelChoice = -1;
        }

        // Modern aim takes the alternate-fire button for the sights before the original's machines read the frame.
        _input.Accept(TakeModernAimInput(taken));
        TickAds();

        // A mod has the body (ControlTaken): it reads the controls, so its edges stay true, and does nothing with them. The
        // level's switches and fences still pulse, and what the player threw before still flies and goes off.
        if (ControlTaken)
        {
            _interactions?.Tick();
            TickProjectilesAlone();
            return;
        }

        // The body's state machine reads the walk/run latch as it stood, and the toggle flips it after (HumanPlayer_Update,
        // 0x4109A0: the machine at 0x4105C0 builds its walking bit from the latch, and the press is taken once the machines
        // have run): a press shows on the next tick's gait.
        bool running = _locomotion.Running;
        _locomotion.TakeToggle(_input);
        _interactions?.Tick();

        // On a ladder the ordinary walk, gravity and collision do not run. The rung-by-rung climb (state
        // 37) is driven by the host once per tick through DecideLadderStep and the body clip, because
        // it is coupled to the third-person body's animation; nothing to do here.
        if (_ladder.IsOnLadder)
        {
            return;
        }

        bool fellFromTraversal = false;
        if (_interaction.Active is { } active)
        {
            InteractionActivateType type = active.Type;
            _interaction.Tick(terrain);

            // A finished fence vault or a released wire enters state 29 inside HumanPlayer_Update (0x4109A0): the
            // vault in its state machine, the wire in the ride's update after it. The same update's mover then makes
            // the fall's first move. Every other interaction stays put for the tick it ends on, as before.
            if (_interaction.Active is not null
                || type is not (InteractionActivateType.Fence or InteractionActivateType.Wire))
            {
                return;
            }

            // Human_UpdateUse (0x460EE0) ran before the state machine, while the traversal still held the human off
            // the ground and in use, and offered nothing: the press that let go of a wire does not take hold of it again.
            fellFromTraversal = true;
        }

        if (!fellFromTraversal && _interaction.OfferAndActivate(_ladder, _interactions, terrain))
        {
            return;
        }

        // A move from behind holds the body still; a body in hand slows it to a walk and keeps the weapon down.
        if (TickCloseCombat())
        {
            return;
        }

        PlayerCommand command = PlayerInputSampler.Command(_input, running, CanJump);
        if (Drag.Active)
        {
            command = command with { Run = false, Jump = false, Crouch = false };
        }

        // A brace on a top lower than a standing body can bend to is held from a crouch.
        if (MountCrouches)
        {
            command = command with { Crouch = true };
        }

        Vector3d previousPosition = _body.Position;

        // The weapon machine, before the clips advance: 0x4EC1E0 over the weapon table runs in
        // HumanPlayer_Update ahead of 0x464800, so its clip-end flag is last tick's.
        if (!Drag.Active)
        {
            TickWeapons();
            TickDrop();
        }

        TickDistraction();

        // The weapon machine's lean (0x40F370) forces the body into state 44 and its exit (0x40F3F0) puts it back in state 0,
        // both before the body's own machine runs this tick.
        command = command with { Lean = _weapons?.State == HumanWeaponState.Peeking };
        _locomotion.Move(command, terrain);

        // State 44's per-tick (0x40DFC0) eases the lean from the move keys, which no longer move the body.
        _firstPerson.AdvanceLean(
            _locomotion.State == HumanBodyStateMachine.Lean,
            _input.IsSet(PlayerInputSlot.MoveLeft),
            _input.IsSet(PlayerInputSlot.MoveRight),
            _input.IsSet(PlayerInputSlot.MoveUp),
            _body.IsCrouched,
            _body.Parameters);

        _interaction.TouchFences(_interactions, previousPosition);

        // Diagnostic: name whatever the wall sweep stopped the body against, so a doorway you cannot walk
        // through can be traced to the exact model and task blocking it. Only while trying to move.
        _wallBlocks.LogIfAny(_walls, _interactions, command.Forward, command.Strafe);

        _pickups.Collect(_weapons);

        _firstPerson.Rig?.Tick();

        // Retail probes the normal placed-object collision level and terrain from the eye, not the
        // enlarged collision LOD used to keep the player's body out of narrow gaps. This affects only
        // the first-person rig: the camera and the fired round still begin at the true eye.
        SyncView();
        if (_firstPerson.Rig is { } view)
        {
            view.TickWallPullback(PlayerWorldTraces.ViewModel(_walls, TerrainTrace));
        }

        // Where 0x464BD0 steps it: after the state machines have read it and before the rig is placed.
        _weapons?.Sway.Advance();

        // The hit shake and the landing dip are stepped by the same function, in the same place, and for
        // the same reason: they displace the camera this tick places rather than the body the state
        // machines just moved. The shake comes first (0x464BD0).
        _firstPerson.AdvanceKicks(_random.NextDouble);

        PoseChanged = true;
        SyncView();

        // 0x462E50, which HumanPlayer_Update calls after 0x464BD0 has committed the view.
        if (!Drag.Active)
        {
            ResolveFire();
        }

        // After the fire, so a grenade or rocket let go this tick flies its first segment in the same tick.
        _shots.TickProjectiles();

        // After the fire has (possibly) started a new clip, so the pair describes what this tick
        // actually shows.
        CaptureViewTickState();
        ViewError.Tick();
    }

    // A round's freeze time: the moves, the jump, the fire and the use let go of, the look, the switch and the reload kept.
    private static PlayerInputFrame Held(in PlayerInputFrame frame)
    {
        PlayerInputFrame kept = frame;
        Span<float> slots = kept.AsSpan();
        ReadOnlySpan<PlayerInputSlot> let =
        [
            PlayerInputSlot.MoveLeft, PlayerInputSlot.MoveRight, PlayerInputSlot.MoveUp, PlayerInputSlot.MoveDown,
            PlayerInputSlot.Fire, PlayerInputSlot.AlternateFire, PlayerInputSlot.Activate, PlayerInputSlot.Jump, PlayerInputSlot.Peek,
            PlayerInputSlot.Underbarrel, PlayerInputSlot.LeanLeft, PlayerInputSlot.LeanRight, PlayerInputSlot.Mount,
        ];
        foreach (PlayerInputSlot slot in let)
        {
            slots[(int)slot] = 0f;
        }

        return kept;
    }
}
