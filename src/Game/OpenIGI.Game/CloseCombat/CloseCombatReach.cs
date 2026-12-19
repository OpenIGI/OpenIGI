using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.CloseCombat;

/// <summary>The attacker, as the start check sees them.</summary>
/// <param name="Position">Where their feet are, in world units.</param>
/// <param name="FreeOnFeet">Whether they are standing or walking under their own control, and in no other move.</param>
/// <param name="HandsFree">Whether their hands are free of any action: no reload, throw, placing or healing under way.</param>
public readonly record struct CloseCombatAttacker(Vector3d Position, bool FreeOnFeet, bool HandsFree);

/// <summary>The victim, as the start check sees them.</summary>
/// <param name="Position">Where their feet are, in world units.</param>
/// <param name="Facing">Which way they face, in radians about the up axis: forward is <c>(-sin, cos)</c> across the ground.</param>
/// <param name="Down">Whether they are dead, out cold, or getting back up.</param>
/// <param name="Exempt">Whether they may not be taken at all, like a cutscene actor or a scripted body.</param>
/// <param name="PoseAllows">Whether their pose is one a move can start from: standing or walking.</param>
public readonly record struct CloseCombatVictim(Vector3d Position, float Facing, bool Down, bool Exempt, bool PoseAllows);

/// <summary>Whether a move can start on a victim.</summary>
/// <remarks>
/// <para>
/// The checks run in this order: the attacker free to move, their hands free, the victim not down, not exempt, in reach,
/// on level ground with the attacker, in a pose a move starts from, and last the attacker behind.
/// </para>
/// <para>
/// <b>Behind.</b> The flattened line from the victim to the attacker, dotted with the victim's flattened backward, must
/// be over <see cref="BehindConeCosine"/>, which is <c>cos 45°</c>. The attacker must stand within 45 degrees of straight
/// behind.
/// </para>
/// <para>
/// <b>Reach.</b> Within the move's reach across the ground (arm's length, <see cref="ReachMetres"/>, for all but the garrote's lunge), and nothing in the way: the world's line test
/// between the two at waist height must meet nothing.
/// </para>
/// <para>
/// <b>Level ground.</b> The two pairs of feet may differ in height by at most <see cref="StepMetres"/>, which keeps a move
/// from starting across a stair or a ledge.
/// </para>
/// </remarks>
public static class CloseCombatReach
{
    /// <summary>The cosine of the half-angle of the cone behind the victim the attacker must stand in.</summary>
    public const double BehindConeCosine = 0.70710677;

    /// <summary>How far across the ground the attacker may stand from the victim, in metres.</summary>
    public const double ReachMetres = 1.25;

    /// <summary>The most the two pairs of feet may differ in height, in metres.</summary>
    public const double StepMetres = 0.35;

    /// <summary>The height above the feet the line between them is tested at, in metres.</summary>
    public const double WaistMetres = 0.9;

    /// <summary>Checks a move can start.</summary>
    /// <param name="attacker">The attacker.</param>
    /// <param name="victim">The victim.</param>
    /// <param name="clear">Whether the straight line between two points, in world units, meets nothing.</param>
    /// <param name="reachMetres">How far across the ground the move reaches, in metres (<see cref="CloseCombatTiming.ReachMetresOf"/>).</param>
    /// <returns>The first refusal, or <see cref="CloseCombatRefusal.None"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="clear"/> is <see langword="null"/>.</exception>
    public static CloseCombatRefusal Check(
        in CloseCombatAttacker attacker,
        in CloseCombatVictim victim,
        Func<Vector3d, Vector3d, bool> clear,
        double reachMetres = ReachMetres)
    {
        ArgumentNullException.ThrowIfNull(clear);

        if (!attacker.FreeOnFeet)
        {
            return CloseCombatRefusal.AttackerBusy;
        }

        if (!attacker.HandsFree)
        {
            return CloseCombatRefusal.HandsBusy;
        }

        if (victim.Down)
        {
            return CloseCombatRefusal.VictimDown;
        }

        if (victim.Exempt)
        {
            return CloseCombatRefusal.VictimExempt;
        }

        double reach = WorldUnits.FromMetres(reachMetres);
        double dx = attacker.Position.X - victim.Position.X;
        double dy = attacker.Position.Y - victim.Position.Y;
        double across = Math.Sqrt((dx * dx) + (dy * dy));
        if (across > reach)
        {
            return CloseCombatRefusal.OutOfReach;
        }

        Vector3d waist = new(0.0, 0.0, WorldUnits.FromMetres(WaistMetres));
        if (!clear(attacker.Position + waist, victim.Position + waist))
        {
            return CloseCombatRefusal.OutOfReach;
        }

        if (Math.Abs(attacker.Position.Z - victim.Position.Z) > WorldUnits.FromMetres(StepMetres))
        {
            return CloseCombatRefusal.UnevenGround;
        }

        if (!victim.PoseAllows)
        {
            return CloseCombatRefusal.VictimPose;
        }

        return IsBehind(attacker.Position, victim.Position, victim.Facing) ? CloseCombatRefusal.None : CloseCombatRefusal.NotBehind;
    }

    /// <summary>Gets whether a point stands within the cone behind someone.</summary>
    /// <param name="point">The point, in world units.</param>
    /// <param name="position">Their position, in world units.</param>
    /// <param name="facing">Which way they face, in radians about the up axis.</param>
    /// <returns>Whether the point is behind them.</returns>
    public static bool IsBehind(Vector3d point, Vector3d position, float facing)
    {
        double dx = point.X - position.X;
        double dy = point.Y - position.Y;
        double length = Math.Sqrt((dx * dx) + (dy * dy));
        if (length <= 0.0)
        {
            // Standing on the very spot is no direction at all, so it is not behind.
            return false;
        }

        // Forward is (-sin, cos); behind is its negation.
        double backX = SimMath.Sin(facing);
        double backY = -SimMath.Cos(facing);
        return ((dx * backX) + (dy * backY)) / length > BehindConeCosine;
    }
}
