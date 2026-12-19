using OpenIGI.Core.Numerics;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.CloseCombat.Front;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.Player;

/// <summary>The player's face-to-face fights.</summary>
/// <remarks>
/// <b>Controls.</b> Facing a soldier within reach, use starts a chain that knocks them out; fire, where what is in hand does not
/// shoot, one that kills. The fight then takes the movement keys (<see cref="FrontKeys.FromMoves"/>): forward answers a chain's
/// window, right a blow coming in, left starts the next chain once the player has control back, and back answers nothing. A window
/// missed, or met with another of those keys, fails: the soldier hits back.
/// </remarks>
public sealed partial class PlayerCamera
{
    private ICloseCombatTarget? _frontOffer;
    private int _frontRound;

    // Where the player stood as the take playing began, which its own step is measured from, and which take that was.
    private Vector3d _frontTakeStart;
    private string? _frontTake;

    /// <summary>Gets the player's face-to-face fights.</summary>
    public FrontFightDriver Front { get; } = new();

    /// <summary>Gets the soldiers squaring up to the player in arm's reach.</summary>
    public FrontMelee Melee { get; } = new();

    /// <summary>Gets or sets what is told when a blow lands on the player in a fight: from where, and how much of their health.</summary>
    public Action<Vector3d, float>? FrontBlowTaken { get; set; }

    /// <summary>Gets the foe offered face to face this tick, for the prompt, or <see langword="null"/>.</summary>
    public ICloseCombatTarget? FrontOffer => _frontOffer;

    // The clip the player's body plays in the fight under way, or -1.
    private int FrontAnimation => Front.Fight is { Node: not FrontNode.Done } fight ? FrontTakes.ClipId(fight.Take.Name) : -1;

    /// <summary>Starts a chain against a foe from where the player stands.</summary>
    /// <param name="foe">The foe.</param>
    /// <param name="lethal">Whether its finish kills.</param>
    /// <param name="low">Whether it goes in low.</param>
    public void BeginFront(ICloseCombatTarget foe, bool lethal, bool low)
    {
        Front.Attack(foe, lethal, low);
        _frontTake = null;
    }

    /// <summary>Starts the defence against a blow a soldier throws at the player.</summary>
    /// <param name="foe">The soldier.</param>
    /// <param name="side">The side the blow comes in from.</param>
    /// <returns>Whether it began: not while the player is in another move.</returns>
    public bool DefendFront(ICloseCombatTarget foe, FrontSide side)
    {
        if (CloseCombat.Busy || Front.Busy || Drag.Active)
        {
            return false;
        }

        Front.Defend(foe, side);
        _frontTake = null;
        return true;
    }

    // One step of the fight under way. True while it holds the player.
    private bool TickFront(float seconds, float facing)
    {
        if (!Front.Busy)
        {
            return false;
        }

        FrontKey pressed = FrontKeys.FromMoves(
            _input.IsRisingEdge(PlayerInputSlot.MoveUp),
            _input.IsRisingEdge(PlayerInputSlot.MoveRight),
            _input.IsRisingEdge(PlayerInputSlot.MoveDown),
            _input.IsRisingEdge(PlayerInputSlot.MoveLeft));
        ICloseCombatTarget? foe = Front.Foe;
        FrontMoments moments = Front.Tick(seconds, pressed, _body.Position, facing);
        if (moments.HasFlag(FrontMoments.AttackerHurt) && foe is not null)
        {
            FrontBlowTaken?.Invoke(foe.Position, FrontFightDriver.BlowHealth);
        }

        if (moments.HasFlag(FrontMoments.Hit) && foe is not null)
        {
            CloseCombat.Noise?.Invoke(foe.Position, CloseCombatMove.KnockOut);
        }

        FollowFrontTravel(facing);
        return Front.Busy;
    }

    // A soldier in arm's reach whose clock has run swings: the player's chance to counter. False when none did.
    private bool TickMelee(float seconds, float facing)
    {
        if (CloseCombat.Busy || Front.Busy || Drag.Active || CloseCombatTargets?.Invoke() is not { } targets)
        {
            Melee.Reset();
            return false;
        }

        return Melee.Tick(seconds, _body.Position, targets) is { } swinger
            && DefendFront(swinger, FrontMelee.SideOf(_body.Position, facing, swinger.Position));
    }

    // Offers a foe in front, when no move from behind is offered.
    private void OfferFront(IEnumerable<ICloseCombatTarget> targets, Func<Vector3d, Vector3d, bool> clear) =>
        _frontOffer = Front.Offer(_body.Position, CloseCombatFacing, targets, clear);

    // Takes the foe offered on use (a knock-out) or fire (a kill, where what is in hand does not shoot). True when a fight began.
    private bool TakeFrontOffer()
    {
        if (_frontOffer is not { } foe)
        {
            return false;
        }

        bool use = _input.IsRisingEdge(PlayerInputSlot.Activate);
        bool fire = ShootsNothing() && _input.IsRisingEdge(PlayerInputSlot.Fire);
        if (!use && !fire)
        {
            return false;
        }

        // Chains alternate high and low, as a fight's do.
        BeginFront(foe, lethal: fire, low: (_frontRound++ & 1) == 1);
        _frontOffer = null;
        return true;
    }

    // The body carried along the ground as the take's hips travel, measured from where the take began.
    private void FollowFrontTravel(float facing)
    {
        if (Front.Fight is not { Node: not FrontNode.Done } fight
            || BodyAnimations is not { } set
            || Igi1CloseCombatClips.BuilderFor(set) is not { } builder)
        {
            return;
        }

        if (!string.Equals(_frontTake, fight.Take.Name, StringComparison.Ordinal))
        {
            _frontTake = fight.Take.Name;
            _frontTakeStart = _body.Position;
        }

        Vector3f travel = CloseCombatFrame.ToWorld(facing, builder.AttackerTravel(fight.Take.Name, fight.Progress));
        _body.Position = new Vector3d(_frontTakeStart.X + travel.X, _frontTakeStart.Y + travel.Y, _body.Position.Z);
    }
}
