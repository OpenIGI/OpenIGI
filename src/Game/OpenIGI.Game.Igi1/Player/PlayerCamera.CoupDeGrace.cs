using OpenIGI.Core.Numerics;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.Player;

/// <summary>The player finishing off a soldier left out cold.</summary>
/// <remarks>
/// <b>Controls.</b> Facing a soldier out cold on the ground, with nothing in hand that shoots, fire kills it where it lies. Use still
/// drags it.
/// </remarks>
public sealed partial class PlayerCamera
{
    private IFinishableBody? _finishOffer;

    /// <summary>Gets the player's finishes of bodies out cold.</summary>
    public CoupDeGrace Finisher { get; } = new();

    /// <summary>Gets or sets the bodies out cold that could be finished off, or <see langword="null"/> for none.</summary>
    public Func<IEnumerable<IFinishableBody>>? FinishableBodies { get; set; }

    /// <summary>Finishes off a body where the player stands, as fire over it would.</summary>
    /// <param name="body">The body.</param>
    public void BeginFinish(IFinishableBody body) => Finisher.Begin(body, _body.Position);

    // One step of a finish under way. True while it holds the player.
    private bool TickFinisher(float seconds)
    {
        if (!Finisher.Busy)
        {
            return false;
        }

        Finisher.Tick(seconds);
        return Finisher.Busy;
    }

    private void OfferFinish()
    {
        if (FinishableBodies?.Invoke() is { } bodies)
        {
            _finishOffer = Finisher.Offer(_body.Position, CloseCombatFacing, bodies);
        }
    }

    // Takes the body offered on fire. True when a finish began.
    private bool TakeFinishOffer()
    {
        if (_finishOffer is not { } body || !_input.IsRisingEdge(PlayerInputSlot.Fire))
        {
            return false;
        }

        BeginFinish(body);
        _finishOffer = null;
        _dragOffer = null;
        return true;
    }
}
