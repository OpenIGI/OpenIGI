using OpenIGI.Game.CloseCombat.Edges;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.Player;

public sealed partial class PlayerCamera
{
    private Edge? _dumpOffer;

    /// <summary>Gets the player's dumps of dragged bodies over edges.</summary>
    public EdgeDump Dump { get; } = new();

    /// <summary>Gets or sets the level's surfaces, which ledges and rails are found from, or <see langword="null"/> for none.</summary>
    public WorldRayCast? EdgeCast { get; set; }

    // The whole-body clip of an edge move under way, or -1.
    private int EdgeAnimation => Dump.Busy ? EdgeMoves.ClipId(Dump.Kind) : -1;

    // One step of an edge move under way. True while it holds the player.
    private bool TickEdgeMoves(float seconds, float facing)
    {
        if (Dump.Busy)
        {
            Dump.Tick(seconds, Drag, _body.Position, facing);
            return true;
        }

        return false;
    }

    // Dragging, whether an edge is ahead to send the body over; and on fire, sends it. True when it began. A body is only heaved over
    // a rail for now: the ledge the finder reports for a roll off turns up on flat ground as well as at a drop.
    private bool TakeDumpOffer(float facing)
    {
        _dumpOffer = Drag.IsHauling && EdgeCast is { } cast && EdgeMoves.DumpEdge(cast, _body.Position, facing) is { Kind: EdgeKind.Rail } rail
            ? rail
            : null;
        if (_dumpOffer is not { } edge || !_input.IsRisingEdge(PlayerInputSlot.Fire))
        {
            return false;
        }

        _dumpOffer = null;
        return Dump.Begin(Drag, edge, _body.Position, facing);
    }

    private void BreakOffEdgeMoves()
    {
        Dump.BreakOff();
        _dumpOffer = null;
    }
}
