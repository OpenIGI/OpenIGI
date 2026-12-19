using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.CloseCombat.Front;

/// <summary>
/// The soldiers squaring up to one attacker in arm's reach: each runs a clock while it stays in reach, and swings once the clock
/// reaches <see cref="SwingSeconds"/>. The swing is the attacker's to counter (<see cref="FrontFightDriver.Defend"/>).
/// </summary>
public sealed class FrontMelee
{
    /// <summary>How long a soldier in reach squares up before it swings, in seconds.</summary>
    public const float SwingSeconds = 3.0f;

    /// <summary>The most a soldier's clock runs to while it waits its turn, in seconds.</summary>
    public const float MostSeconds = 4.0f;

    private readonly Dictionary<int, float> _clocks = [];

    /// <summary>Runs every clock one step, and gives the soldier that swings now, if one does.</summary>
    /// <param name="seconds">The step, in seconds.</param>
    /// <param name="attacker">Where the attacker's feet are, in world units.</param>
    /// <param name="foes">The soldiers around.</param>
    /// <returns>The soldier whose clock reached the swing, its clock started again; or <see langword="null"/>.</returns>
    /// <remarks>Of several ready at once, the one whose clock is nearest the swing goes first; a soldier out of reach forgets its clock.</remarks>
    public ICloseCombatTarget? Tick(float seconds, Vector3d attacker, IEnumerable<ICloseCombatTarget> foes)
    {
        ArgumentNullException.ThrowIfNull(foes);
        double reach = WorldUnits.FromMetres(FrontFightDriver.ReachMetres);
        HashSet<int> seen = [];
        ICloseCombatTarget? swinger = null;
        float nearest = float.PositiveInfinity;
        foreach (ICloseCombatTarget foe in foes)
        {
            double dx = foe.Position.X - attacker.X;
            double dy = foe.Position.Y - attacker.Y;
            if (!foe.FightsBack || foe.IsDown || (dx * dx) + (dy * dy) >= reach * reach)
            {
                continue;
            }

            seen.Add(foe.Id);
            float clock = Math.Min(MostSeconds, _clocks.GetValueOrDefault(foe.Id) + seconds);
            _clocks[foe.Id] = clock;
            float gap = Math.Abs(clock - SwingSeconds);
            if (clock >= SwingSeconds && gap < nearest)
            {
                nearest = gap;
                swinger = foe;
            }
        }

        foreach (int gone in _clocks.Keys.Where(id => !seen.Contains(id)).ToList())
        {
            _clocks.Remove(gone);
        }

        if (swinger is not null)
        {
            _clocks[swinger.Id] = 0f;
        }

        return swinger;
    }

    /// <summary>Forgets every clock: the attacker was in another move, or left.</summary>
    public void Reset() => _clocks.Clear();

    /// <summary>Gets the side of the attacker a blow from a point comes in from.</summary>
    /// <param name="attacker">The attacker's feet.</param>
    /// <param name="attackerFacing">Which way the attacker faces, in radians, forward <c>(-sin, cos)</c>.</param>
    /// <param name="from">Where the blow comes from.</param>
    /// <returns>The side.</returns>
    public static FrontSide SideOf(Vector3d attacker, float attackerFacing, Vector3d from)
    {
        double dx = from.X - attacker.X;
        double dy = from.Y - attacker.Y;
        double ahead = (dx * -SimMath.Sin(attackerFacing)) + (dy * SimMath.Cos(attackerFacing));
        double right = (dx * SimMath.Cos(attackerFacing)) + (dy * SimMath.Sin(attackerFacing));
        return Math.Abs(ahead) >= Math.Abs(right)
            ? (ahead >= 0.0 ? FrontSide.Front : FrontSide.Back)
            : (right >= 0.0 ? FrontSide.Right : FrontSide.Left);
    }
}
