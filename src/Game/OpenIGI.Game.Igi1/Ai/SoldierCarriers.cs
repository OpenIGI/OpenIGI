using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.Ai;

/// <summary>
/// The vehicles soldiers ride: a soldier on a nav graph laid out in a vehicle's frame is that vehicle's passenger, and goes
/// where it goes.
/// </summary>
/// <remarks>
/// <para>
/// An AI-driven Human never casts for its ground: <c>0x462390</c>'s AI branch reads the node under it from its graph, and
/// when that graph is authored in a placed model's frame (AIGraph <c>+100</c>) and the Human has no parent yet, calls
/// <c>Human_SetParent</c> (<c>0x463310</c>) with the graph's owner. From then on <c>0x4610C0</c> rebuilds the Human from
/// its parent's pose every tick, and the Human's own steps are taken in the parent's frame (<c>Human_AttachedMovement</c>,
/// <c>0x462CF0</c>).
/// </para>
/// <para>
/// Every AI Human, not only a cutscene's: mission 6's Uzi guard 435 stands on helicopter 802's graph 25 and flies off with
/// it. Left on the pad, he stood in the air where the cabin had been, unseen, and kept shooting.
/// </para>
/// </remarks>
/// <param name="context">The soldiers and the cutscene runtime that keeps what rides what.</param>
internal sealed class SoldierCarriers(SoldierContext context)
{
    private readonly SoldierContext _context = context;

    /// <summary>The vehicle whose frame a soldier's graph is laid out in, which carries it.</summary>
    /// <param name="context">The soldiers.</param>
    /// <param name="view">The soldier.</param>
    /// <returns>The vehicle, or <see langword="null"/> for a soldier on a graph of the level's own.</returns>
    public static GameTask? GraphCarrierOf(SoldierContext context, SoldierView view) =>
        context.Brains.TryGetValue(view, out Igi1HumanAi? brain)
        && brain.GraphInParentFrame
        && SoldierContext.FindMind(view) is { GraphId: > 0 } mind
        && view.Soldier.Tree.FromId(mind.GraphId)?.Parent is { } owner
        && CinematicActor.IsVehicle(owner)
            ? owner
            : null;

    /// <summary>Puts a soldier on its graph's vehicle, once, and where that vehicle has carried it since its last tick.</summary>
    /// <param name="view">The soldier.</param>
    /// <param name="brain">Its AI, whose position is the body's.</param>
    /// <returns>Where it was carried to, in engine units; <see langword="null"/> for a soldier riding nothing.</returns>
    public Vector3d? Carry(SoldierView view, Igi1HumanAi brain)
    {
        if (_context.Cutscenes is not { } cutscenes)
        {
            return null;
        }

        if (!cutscenes.TryGetAttachedDrawTransform(view.Soldier, out Vector3d carried, out _))
        {
            if (GraphCarrierOf(_context, view) is not { } carrier
                || !cutscenes.TryAttachActorToTask(view.Soldier, carrier, brain.Position, view.Orientation)
                || !cutscenes.TryGetAttachedDrawTransform(view.Soldier, out carried, out _))
            {
                return null;
            }
        }

        Vector3d position = carried * WorldScene.UnitsPerMetre;
        brain.SeparateTo(position);
        CarryGraph(cutscenes, view, brain);
        return position;
    }

    // The graph he walks is in his vehicle's frame too (0x4F9770 reads the parent as it stands): its nodes go with it, or
    // his AI would steer him back to where it was parked.
    private void CarryGraph(CutsceneRuntime cutscenes, SoldierView view, Igi1HumanAi brain)
    {
        if (brain.Graph is { InParentFrame: true } graph
            && GraphCarrierOf(_context, view) is { } carrier
            && cutscenes.TryGetDrawTransform(carrier, out Vector3d at, out Matrix3f m))
        {
            graph.MoveParentTo(
                at * WorldScene.UnitsPerMetre,
                [m.M11, m.M12, m.M13, m.M21, m.M22, m.M23, m.M31, m.M32, m.M33]);
        }
    }

    /// <summary>Takes the step a carried soldier's AI made this tick on its vehicle, so the next carry keeps it.</summary>
    /// <param name="view">The soldier.</param>
    /// <param name="carried">Where its vehicle had put it before the AI ran, from <see cref="Carry"/>.</param>
    /// <param name="stepped">Where the AI left it.</param>
    public void Step(SoldierView view, Vector3d carried, Vector3d stepped) =>
        _context.Cutscenes?.MoveAttachedActor(view.Soldier, stepped - carried);
}
