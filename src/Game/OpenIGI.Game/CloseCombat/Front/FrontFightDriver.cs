using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.CloseCombat.Front;

/// <summary>One attacker's face-to-face fights: offering a foe in front, starting a chain or a defence, and running it to its end.</summary>
/// <remarks>
/// <para>
/// The foe is posed by the fight's take in the attacker's frame, eased from where they stood over <see cref="AlignSeconds"/>. The
/// attacker's game feeds the key pressed each tick, and is told the moments: a blow landing on the attacker is theirs to hurt.
/// </para>
/// <para>
/// The foe's outcome lands as the fight ends, once its finish has played them to the ground, so the body lies where the take left it.
/// A fight that ends with the foe still standing hands them back to themselves.
/// </para>
/// </remarks>
public sealed class FrontFightDriver
{
    /// <summary>How near a foe must stand to be fought, in metres, feet to feet.</summary>
    public const double ReachMetres = 1.4025;

    /// <summary>How nearly the attacker must face a foe to fight them: the cosine of the widest angle off their facing.</summary>
    public const double FacingCosine = 0.7071;

    /// <summary>How much of the attacker's health a foe's blow takes.</summary>
    public const float BlowHealth = 0.1f;

    /// <summary>How long a foe is eased from where they stood into the take's place, in seconds.</summary>
    public const float AlignSeconds = 0.25f;

    // The move a foe is told it is in: a fight takes hold of a body as a blow does.
    private const CloseCombatMove Held = CloseCombatMove.KnockOut;

    private Vector3d _foeStart;
    private float _foeStartFacing;
    private float _aligned;
    private bool _landed;

    /// <summary>Gets the fight under way, or <see langword="null"/>.</summary>
    public FrontFight? Fight { get; private set; }

    /// <summary>Gets the foe of the fight under way, or <see langword="null"/>.</summary>
    public ICloseCombatTarget? Foe { get; private set; }

    /// <summary>Gets whether a fight is under way: the attacker's body is the fight's until it ends.</summary>
    public bool Busy => Fight is not null;

    /// <summary>Gets the clock the fight wants the world run at: slowed through a window where the slowing is on (<see cref="FrontSlowMotion"/>).</summary>
    public float TimeScale => FrontSlowMotion.Scale(
        Fight, GameplayCVars.CloseCombatSlowMotion.Value ? GameplayCVars.CloseCombatWindowSeconds.Value : 0f);

    /// <summary>Gets or sets whether every window is answered with the key it wants, for staging a fight in a test or a capture.</summary>
    public bool AnswersItself { get; set; }

    /// <summary>Finds the foe in front of the attacker to fight: in reach, faced, on their feet, and in the clear.</summary>
    /// <param name="attacker">Where the attacker's feet are, in world units.</param>
    /// <param name="attackerFacing">Which way the attacker faces, in radians, forward <c>(-sin, cos)</c>.</param>
    /// <param name="targets">The bodies around.</param>
    /// <param name="clear">Whether the line between two points meets nothing.</param>
    /// <returns>The foe, or <see langword="null"/>.</returns>
    /// <remarks>Of the foes that pass, the one nearest the line the attacker faces along wins.</remarks>
    public ICloseCombatTarget? Offer(Vector3d attacker, float attackerFacing, IEnumerable<ICloseCombatTarget> targets, Func<Vector3d, Vector3d, bool> clear)
    {
        ArgumentNullException.ThrowIfNull(targets);
        ArgumentNullException.ThrowIfNull(clear);
        if (Busy)
        {
            return null;
        }

        double reach = WorldUnits.FromMetres(ReachMetres);
        double forwardX = -SimMath.Sin(attackerFacing);
        double forwardY = SimMath.Cos(attackerFacing);
        ICloseCombatTarget? best = null;
        double bestAim = FacingCosine;
        foreach (ICloseCombatTarget target in targets)
        {
            if (target.IsDown || target.IsExempt || !target.PoseAllows)
            {
                continue;
            }

            double dx = target.Position.X - attacker.X;
            double dy = target.Position.Y - attacker.Y;
            double length = Math.Sqrt((dx * dx) + (dy * dy));
            if (length > reach || Math.Abs(target.Position.Z - attacker.Z) > WorldUnits.FromMetres(CloseCombatReach.StepMetres))
            {
                continue;
            }

            double aim = length > 0.0 ? ((dx * forwardX) + (dy * forwardY)) / length : 1.0;
            Vector3d waist = new(0.0, 0.0, WorldUnits.FromMetres(CloseCombatReach.WaistMetres));
            if (aim >= bestAim && clear(attacker + waist, target.Position + waist))
            {
                bestAim = aim;
                best = target;
            }
        }

        return best;
    }

    /// <summary>Starts a chain against a foe.</summary>
    /// <param name="foe">The foe.</param>
    /// <param name="lethal">Whether its finish kills.</param>
    /// <param name="low">Whether it goes in low.</param>
    /// <exception cref="InvalidOperationException">A fight is already under way.</exception>
    public void Attack(ICloseCombatTarget foe, bool lethal, bool low = false)
    {
        ArgumentNullException.ThrowIfNull(foe);
        Start(foe, FrontFight.Attack(foe.Foe, low, lethal));
    }

    /// <summary>Starts the defence against a blow a foe throws.</summary>
    /// <param name="foe">The foe.</param>
    /// <param name="side">The side it comes in from.</param>
    /// <exception cref="InvalidOperationException">A fight is already under way.</exception>
    public void Defend(ICloseCombatTarget foe, FrontSide side)
    {
        ArgumentNullException.ThrowIfNull(foe);
        Start(foe, FrontFight.Incoming(foe.Foe, side));
    }

    /// <summary>Puts a saved or replicated fight back.</summary>
    /// <param name="foe">The foe.</param>
    /// <param name="fight">The fight.</param>
    public void Restore(ICloseCombatTarget foe, FrontFight fight)
    {
        ArgumentNullException.ThrowIfNull(foe);
        ArgumentNullException.ThrowIfNull(fight);
        Fight = fight;
        Foe = foe;
        _foeStart = foe.Position;
        _foeStartFacing = foe.Facing;
        _aligned = AlignSeconds;
        _landed = false;
        foe.Confront();
    }

    /// <summary>Runs the fight one step.</summary>
    /// <param name="seconds">The step, in seconds.</param>
    /// <param name="pressed">The key pressed this step.</param>
    /// <param name="attacker">Where the attacker's feet are, in world units.</param>
    /// <param name="attackerFacing">Which way the attacker faces, in radians.</param>
    /// <returns>The moments the step passed.</returns>
    public FrontMoments Tick(float seconds, FrontKey pressed, Vector3d attacker, float attackerFacing)
    {
        if (Fight is not { } fight || Foe is not { } foe)
        {
            return FrontMoments.None;
        }

        FrontMoments moments = fight.Tick(seconds, AnswersItself && fight.Wanted != FrontKey.None ? fight.Wanted : pressed);
        _landed |= moments.HasFlag(FrontMoments.Landed);
        _aligned = Math.Min(AlignSeconds, _aligned + seconds);
        if (fight.Node != FrontNode.Done)
        {
            float weight = _aligned / AlignSeconds;
            foe.Hold(new CloseCombatHold(
                Held, CloseCombatPhase.Hold, fight.Progress, foe.Position, _foeStartFacing, attacker, attackerFacing, weight, _foeStart,
                fight.Take.Name, fight.Progress));
        }

        if (fight.Node == FrontNode.Done)
        {
            End(foe, fight, attacker);
        }

        return moments;
    }

    /// <summary>Breaks off the fight under way: a foe already beaten falls where they are, any other is their own again.</summary>
    public void BreakOff()
    {
        if (Fight is { } fight && Foe is { } foe)
        {
            End(foe, fight, foe.Position);
        }
    }

    private void Start(ICloseCombatTarget foe, FrontFight fight)
    {
        if (Busy)
        {
            throw new InvalidOperationException("A fight is already under way.");
        }

        Fight = fight;
        Foe = foe;
        _foeStart = foe.Position;
        _foeStartFacing = foe.Facing;
        _aligned = 0f;
        _landed = false;
        foe.Confront();
    }

    private void End(ICloseCombatTarget foe, FrontFight fight, Vector3d attacker)
    {
        if (_landed)
        {
            foe.Finish(fight.Outcome, Held, attacker);
        }
        else
        {
            foe.Free();
        }

        Fight = null;
        Foe = null;
    }
}
