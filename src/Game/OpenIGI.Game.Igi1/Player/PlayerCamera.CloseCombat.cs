using OpenIGI.Core.Numerics;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.CloseCombat.Animation;
using OpenIGI.Game.Player;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.Player;

/// <summary>The player's moves from behind and their body drag.</summary>
/// <remarks>
/// <para>
/// <b>Controls.</b> Behind a soldier, use makes the move what is in hand offers: a choke with empty hands, a blow with a
/// gun, the garrote with the garrote. Fire makes the lethal one where there is a choice and the weapon in hand does not
/// shoot: a neck break with empty hands. Over a body on the ground, use takes hold of it, and use
/// again lets go. The level's own interactions, doors, ladders, computers, come first.
/// </para>
/// <para>
/// While a move holds the player, the body stands still and the weapon machine does not run. While a body is dragged,
/// the player walks and does not run, jump or fire.
/// </para>
/// </remarks>
public sealed partial class PlayerCamera
{
    private CloseCombatOffer? _closeCombatOffer;
    private IDraggableBody? _dragOffer;
    private BodyGrip _dragOfferGrip;

    // The player's yaw as they began to stoop for a body, and the yaw that faces the part they take it by.
    private float _gripTurnFrom;
    private float _gripTurnTo;

    // Where the player stood as the move began, which the take's own step back is measured from.
    private Vector3d _closeCombatStart;

    // How far the move has carried the player onto its victim, as last stood: taken back off for the move's own reckoning.
    private Vector3d _carried;
    private float _carriedTurn;

    /// <summary>Gets the player's moves from behind.</summary>
    public CloseCombatDriver CloseCombat { get; } = new();

    /// <summary>Gets the player's body drag.</summary>
    public BodyDrag Drag { get; } = new();

    /// <summary>Gets or sets the soldiers a move could be made on, or <see langword="null"/> for none.</summary>
    public Func<IEnumerable<ICloseCombatTarget>>? CloseCombatTargets { get; set; }

    /// <summary>Gets or sets the bodies that could be dragged, or <see langword="null"/> for none.</summary>
    public Func<IEnumerable<IDraggableBody>>? DraggableBodies { get; set; }

    /// <summary>Gets or sets whether the line between two points meets nothing, for a move's reach.</summary>
    public Func<Vector3d, Vector3d, bool>? CloseCombatClear { get; set; }

    /// <summary>Gets the move offered this tick, for the prompt, or <see langword="null"/>.</summary>
    public CloseCombatOffer? CloseCombatOffer => _closeCombatOffer;

    /// <summary>Gets whether a body on the ground is offered to take hold of this tick.</summary>
    public bool DragOffered => _dragOffer is not null;

    /// <summary>Gets whether a move from behind holds the player: the view leaves the eye for the orbit round the body.</summary>
    public bool IsInCloseCombat => CloseCombat.Busy || Front.Busy || Finisher.Busy || Dump.Busy;

    /// <summary>Gets the whole-body clip the player plays in the move under way, or -1 for none.</summary>
    /// <remarks>The clip the contact solve made for the move's phase (<see cref="Igi1CloseCombatClips"/>), one a phase.</remarks>
    public int CloseCombatAnimation => FrontAnimation >= 0 ? FrontAnimation
        : EdgeAnimation >= 0 ? EdgeAnimation
        : Finisher.Busy ? CloseCombatChoreography.CoupDeGraceClipId
        : CloseCombat.Busy && CloseCombat.Clock is { } clock && clock.Phase != CloseCombatPhase.Done
            ? CloseCombatChoreography.ClipId(clock.Move, clock.Phase)
            : -1;

    /// <summary>Gets how the body eases into, through and out of the clips of the move or the drag it is in.</summary>
    public ClipBlend CloseCombatBlend => CloseCombatBlends.Of(
        !IsInCloseCombat ? CloseCombatBlendKind.Drag
        : FrontAnimation >= 0 || EdgeAnimation >= 0 ? CloseCombatBlendKind.Fight
        : Finisher.Busy ? CloseCombatBlendKind.Finish
        : CloseCombat.Clock is { } clock ? CloseCombatBlends.KindOf(clock.Move)
        : CloseCombatBlendKind.Takedown);

    /// <summary>Gets whether the player's body is in a move or a drag, and so plays its clip rather than walking.</summary>
    public bool HasCloseCombatBody => IsInCloseCombat || DragAnimation >= 0;

    /// <summary>Gets whether the player is taking hold of, dragging or letting go of a body, out of any move: watched from behind meanwhile.</summary>
    public bool IsDragging => !IsInCloseCombat && DragAnimation >= 0;

    /// <summary>Gets the whole-body clip the player plays while dragging a body, or -1 for none: stooping, dragging, letting go.</summary>
    public int DragAnimation => Drag.Stage is { } stage ? CloseCombatChoreography.Drag(stage).Id : -1;

    /// <summary>Gets the player's facing as a soldier's is measured: forward <c>(-sin, cos)</c>, where the player's is <c>(sin, cos)</c>.</summary>
    public float CloseCombatFacing => -_body.Yaw;

    // One step of the moves and the drag, before the body's own machines. True when a move holds the body this tick.
    // The knockout blow's jolt through the view: shorter and sharper than a bullet's hit, a little over a degree for a fifth of a
    // second.
    private const float BlowShakeUnits = 122.88f;
    private const float BlowShakeRadians = 0.022f;
    private const int BlowShakeTicks = 6;

    private bool TickCloseCombat()
    {
        const float Seconds = 1f / 30f;
        float facing = CloseCombatFacing;
        if (TickFront(Seconds, facing) || TickFinisher(Seconds) || TickEdgeMoves(Seconds, facing) || TickMelee(Seconds, facing))
        {
            return true;
        }

        if (CloseCombat.Clock is { } running)
        {
            // Use, pressed again and again, puts a choked victim out; fire, once enough presses are in, breaks the neck instead.
            if (_input.IsRisingEdge(PlayerInputSlot.Activate))
            {
                CloseCombat.Press();
            }

            if (_input.IsRisingEdge(PlayerInputSlot.Fire))
            {
                CloseCombat.RequestLethal();
            }

            CloseCombatMove move = running.Move;
            ICloseCombatTarget? victim = CloseCombat.Victim;
            CloseCombatMoments moments = CloseCombat.Tick(Seconds, _body.Position - _carried, facing - _carriedTurn);
            if (moments.HasFlag(CloseCombatMoments.Noise) && move == CloseCombatMove.KnockOut)
            {
                // The blow lands on the moment it is heard: its jolt runs back up the arm into the view.
                InstallViewShake(BlowShakeUnits, BlowShakeRadians, BlowShakeTicks);
            }

            if (CloseCombat.Busy)
            {
                FollowTakeTravel(facing - _carriedTurn);
                return true;
            }

            if (moments.HasFlag(CloseCombatMoments.Finished) && move.EndsInDrag() && victim is not null && DragOn(victim.Id))
            {
                return false;
            }
        }

        // Ticked on past the let-go, for the straightening that plays until it ends or the player walks off.
        if (Drag.Active || Drag.PuttingDown)
        {
            if (TakeDumpOffer(facing))
            {
                return true;
            }

            TurnToGrip();
            Drag.Tick(Seconds, _body.Position, CloseCombatFacing);
            if (Drag.Active && !Drag.PuttingDown && _input.IsRisingEdge(PlayerInputSlot.Activate))
            {
                Drag.Release();
            }

            return Drag.HoldsDraggerStill;
        }

        Offer();
        if (_closeCombatOffer is { } offer)
        {
            bool use = _input.IsRisingEdge(PlayerInputSlot.Activate);
            bool fire = offer.HasChoice && ShootsNothing() && _input.IsRisingEdge(PlayerInputSlot.Fire);
            if (use || fire)
            {
                BeginCloseCombat(offer, lethal: fire);
                _closeCombatOffer = null;
                return true;
            }
        }
        else if (TakeFrontOffer() || TakeFinishOffer())
        {
            return true;
        }
        else if (_dragOffer is { } body && _input.IsRisingEdge(PlayerInputSlot.Activate))
        {
            Drag.Begin(body, _dragOfferGrip);
            Vector3d toGrip = body.GripPoint(_dragOfferGrip) - _body.Position;
            _gripTurnFrom = _body.Yaw;
            _gripTurnTo = SimMathF.Atan2((float)toGrip.X, (float)toGrip.Y);
            _dragOffer = null;
            return true;
        }

        return false;
    }

    /// <summary>Starts a move from where the player stands.</summary>
    /// <param name="offer">The move and its victim.</param>
    /// <param name="lethal">Whether the lethal move of the two is made.</param>
    public void BeginCloseCombat(CloseCombatOffer offer, bool lethal)
    {
        CloseCombat.Begin(offer, lethal);
        _closeCombatStart = _body.Position;
        _carried = default;
        _carriedTurn = 0f;
    }

    // Stooping for a body, the player turns to face the part they take it by, all the way round by the time their hands close.
    private void TurnToGrip()
    {
        if (Drag.PickingUp)
        {
            float turn = Drag.GripTurn;
            _body.Yaw = Interpolation.LerpAngle(_gripTurnFrom, _gripTurnTo, turn * turn * (3f - (2f * turn)));
        }
    }

    // A move that ends in a drag hands its body straight to the drag: still held by the head where the kill ended, no stooping to take it.
    private bool DragOn(int victimId)
    {
        if (Drag.Active || DraggableBodies?.Invoke() is not { } bodies)
        {
            return false;
        }

        foreach (IDraggableBody body in bodies)
        {
            if (body.Id == victimId && body.CanBeDragged)
            {
                Drag.Continue(body, BodyGrip.Head, body.GripPoint(BodyGrip.Head));
                return true;
            }
        }

        return false;
    }

    // The body carried along the ground as the take's hips travel, so its feet stay planted while it steps back with its victim.
    // The player stood by the take's own step and by what the move has carried them onto the victim; facing as the carry turns them.
    private void FollowTakeTravel(float facing)
    {
        if (CloseCombat.Clock is not { Phase: not CloseCombatPhase.Done } clock)
        {
            return;
        }

        (Vector3d offset, float turn) = CloseCombat.Carry ?? default;
        float drawn = facing + turn;
        // A paired take already carries this sample's travel on both bodies.
        Vector3f travel = !CloseCombatChoreography.IsPairedTake(clock.Move) && BodyAnimations is { } set && Igi1CloseCombatClips.BuilderFor(set) is { } builder
            ? CloseCombatFrame.ToWorld(drawn, builder.AttackerTravel(clock.Move, clock.Phase, clock.Progress))
            : Vector3f.Zero;
        _body.Position = new Vector3d(_closeCombatStart.X + travel.X + offset.X, _closeCombatStart.Y + travel.Y + offset.Y, _body.Position.Z);
        _body.Yaw = -drawn;
        _carried = new Vector3d(offset.X, offset.Y, 0.0);
        _carriedTurn = turn;
    }

    // What the player could do from where they stand: a move on a soldier first, else a body to drag.
    private void Offer()
    {
        _closeCombatOffer = null;
        _frontOffer = null;
        _finishOffer = null;
        _dragOffer = null;
        if (_ladder.IsOnLadder || !_body.IsGrounded)
        {
            return;
        }

        bool handsFree = _weapons is null
            || _weapons.State is HumanWeaponState.Ready or HumanWeaponState.Suspended;
        CloseCombatAttacker attacker = new(_body.Position, FreeOnFeet: true, HandsFree: handsFree);
        if (CloseCombatTargets?.Invoke() is { } targets)
        {
            _closeCombatOffer = CloseCombat.Offer(attacker, CloseCombatFacing, HeldCategory(), targets, CloseCombatClear ?? Clear);
            if (_closeCombatOffer is null && handsFree)
            {
                OfferFront(targets, CloseCombatClear ?? Clear);
            }
        }

        if (_closeCombatOffer is null && DraggableBodies?.Invoke() is { } bodies && Drag.Offer(_body.Position, bodies, EdgeCast) is { } found)
        {
            (_dragOffer, _dragOfferGrip) = found;
        }

        if (_closeCombatOffer is null && _frontOffer is null && ShootsNothing())
        {
            OfferFinish();
        }

        static bool Clear(Vector3d from, Vector3d to) => true;
    }

    // What is in hand, as the move selection reads it: nothing for empty hands.
    private WeaponCategory? HeldCategory() => _weapons?.InHand?.Weapon.Category;

    // Whether the fire button would do nothing of its own with what is in hand, so it is free to mean the lethal finish.
    private bool ShootsNothing() => HeldCategory() is null or WeaponCategory.Garrote;

    /// <summary>Gets the close-combat prompt on offer now: over a soldier a move can be made on, one in hand or fought, or a body.</summary>
    public CloseCombatPrompt? CloseCombatPromptNow
    {
        get
        {
            // What is under way first: an offer left from before it began is not what the keys do now.
            if (CloseCombat is { Busy: true, Clock: { } clock, Victim: { } victim })
            {
                return CloseCombatPrompts.Hold(victim, clock);
            }

            if (Front is { Fight: { } fight, Foe: { } foe })
            {
                return CloseCombatPrompts.Fight(foe, fight);
            }

            if (Drag.Body is { } body)
            {
                return CloseCombatPrompts.Dragging(body.Id, body.Hips, _dumpOffer.HasValue ? "Heave over" : null);
            }

            // A finish, a push or a dump playing out, or a hold past its presses, has nothing to press.
            if (IsInCloseCombat)
            {
                return null;
            }

            if (_closeCombatOffer is { } offer)
            {
                string? fire = offer.HasChoice && ShootsNothing() ? CloseCombatPrompts.Verb(offer.LethalMove) : null;
                return CloseCombatPrompts.Takedown(offer.Target, offer.Move, fire);
            }

            if (_frontOffer is { } offered)
            {
                return CloseCombatPrompts.FightOffer(offered, lethalToo: ShootsNothing());
            }

            return _finishOffer is { } finish
                ? CloseCombatPrompts.Body(finish.Id, finish.Hips, drag: _dragOffer is not null, finish: true)
                : _dragOffer is { } dragged ? CloseCombatPrompts.Body(dragged.Id, dragged.Hips, drag: true, finish: false) : null;
        }
    }

    /// <summary>Lets go of the move and the body in hand at once, as a co-op client does when its server has the player in neither.</summary>
    public void LetGoOfCloseCombat() => BreakOffCloseCombat();

    // Lets go of everything at once: the player was killed, or the level is left.
    private void BreakOffCloseCombat()
    {
        CloseCombat.BreakOff();
        Front.BreakOff();
        Finisher.BreakOff();
        BreakOffEdgeMoves();
        Drag.DropNow();
        _closeCombatOffer = null;
        _frontOffer = null;
        _dragOffer = null;
    }
}
