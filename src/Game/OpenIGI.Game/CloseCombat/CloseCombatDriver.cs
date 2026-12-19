using OpenIGI.Core.Numerics;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.CloseCombat.Animation;

namespace OpenIGI.Game.CloseCombat;

/// <summary>What a driver offers the attacker this tick: a target in reach and the move what is in hand would make on it.</summary>
/// <param name="Target">The target.</param>
/// <param name="Move">The non-lethal move, or the only one if it has no other.</param>
/// <param name="LethalMove">The lethal move, the same as <paramref name="Move"/> when there is no choice.</param>
public readonly record struct CloseCombatOffer(ICloseCombatTarget Target, CloseCombatMove Move, CloseCombatMove LethalMove)
{
    /// <summary>Gets whether the attacker has a choice of finish.</summary>
    public bool HasChoice => Move != LethalMove;
}

/// <summary>One attacker's moves from behind: offering a target, starting a move on it, and running the move to its end.</summary>
/// <remarks>
/// <para>
/// The attacker's game feeds it each tick: who the attacker is, what is in their hands, and which bodies stand around.
/// It answers with the offer the prompt shows. On the use press it starts the move and, from then until
/// <see cref="CloseCombatClock.AttackerControls"/>, the move owns both bodies.
/// </para>
/// <para>
/// <b>The hold.</b> A victim posed by the takes stays where they stood, and the attacker is carried onto the spot the take
/// starts them from against it, over the align phase (<see cref="Carry"/>): the offset and the turn added in step with the
/// take's own motion (<see cref="MotionWarp"/>), so the attacker steps into it rather than the victim sliding. Any other victim
/// is eased from where they stood to <see cref="HoldMetres"/> in front of the attacker, facing the same way. Either way the
/// attacker's own movement is held still. The outcome lands on the limp moment, and the victim is let go of over the release.
/// </para>
/// </remarks>
public sealed class CloseCombatDriver
{
    /// <summary>How far in front of the attacker's feet the victim's are held, in metres.</summary>
    public const double HoldMetres = 0.55;

    private Vector3d _victimStart;
    private float _victimStartFacing;

    // Where the take starts the victim against the attacker, and the whole of what the attacker is carried by: worked out on
    // the move's first step, from where the attacker stood then.
    private Vector3f? _takeStart;
    private bool _hasCorrection;
    private Vector3f _correction;
    private float _correctionTurn;
    private float _attackerStartFacing;
    private MotionWarp _warp = MotionWarp.Even;

    /// <summary>Gets the move under way, or <see langword="null"/>.</summary>
    public CloseCombatClock? Clock { get; private set; }

    /// <summary>Gets the victim of the move under way, or <see langword="null"/>.</summary>
    public ICloseCombatTarget? Victim { get; private set; }

    /// <summary>
    /// Gets how far the move has carried the attacker onto the victim this step: an offset across the ground, in world units, and a
    /// turn, in radians, both added to where the attacker's own game stands and faces it; or <see langword="null"/> while it carries
    /// nothing. The attacker's game passes <see cref="Tick"/> its own placement without them, and stands its body with them.
    /// </summary>
    public (Vector3d Offset, float Turn)? Carry { get; private set; }

    /// <summary>Gets whether a move is under way and the attacker does not have control.</summary>
    public bool Busy => Clock is { AttackerControls: false };

    /// <summary>Gets or sets what is told when a move's struggle is loud enough to be heard: where, and which move.</summary>
    public Action<Vector3d, CloseCombatMove>? Noise { get; set; }

    /// <summary>Gets or sets what is told when a move starts, finishes or is broken off.</summary>
    public Action<CloseCombatMoments, CloseCombatMove, ICloseCombatTarget>? Moment { get; set; }

    /// <summary>Finds the best target in reach and the moves the attacker could make on it.</summary>
    /// <param name="attacker">The attacker.</param>
    /// <param name="attackerFacing">Which way the attacker faces, in radians.</param>
    /// <param name="held">The category of what is in hand, or <see langword="null"/> for empty hands.</param>
    /// <param name="targets">The bodies around.</param>
    /// <param name="clear">Whether the line between two points meets nothing.</param>
    /// <returns>The offer, or <see langword="null"/> if none.</returns>
    /// <remarks>Of the targets that pass every check, the one nearest the line the attacker faces along wins: the one they are looking at.</remarks>
    public CloseCombatOffer? Offer(
        in CloseCombatAttacker attacker,
        float attackerFacing,
        WeaponCategory? held,
        IEnumerable<ICloseCombatTarget> targets,
        Func<Vector3d, Vector3d, bool> clear)
    {
        ArgumentNullException.ThrowIfNull(targets);
        if (Busy)
        {
            return null;
        }

        CloseCombatMove move = CloseCombatSelection.Select(held, lethal: false);
        CloseCombatMove lethalMove = CloseCombatSelection.Select(held, lethal: true);
        if (move == CloseCombatMove.None)
        {
            return null;
        }

        double reach = Math.Max(CloseCombatTiming.ReachMetresOf(move), CloseCombatTiming.ReachMetresOf(lethalMove));
        double forwardX = -SimMath.Sin(attackerFacing);
        double forwardY = SimMath.Cos(attackerFacing);
        ICloseCombatTarget? best = null;
        double bestAim = double.NegativeInfinity;
        foreach (ICloseCombatTarget target in targets)
        {
            CloseCombatVictim victim = new(target.Position, target.Facing, target.IsDown, target.IsExempt, target.PoseAllows);
            if (CloseCombatReach.Check(attacker, victim, clear, reach) != CloseCombatRefusal.None)
            {
                continue;
            }

            double dx = target.Position.X - attacker.Position.X;
            double dy = target.Position.Y - attacker.Position.Y;
            double length = Math.Sqrt((dx * dx) + (dy * dy));
            double aim = length > 0.0 ? ((dx * forwardX) + (dy * forwardY)) / length : 1.0;
            if (aim > bestAim)
            {
                bestAim = aim;
                best = target;
            }
        }

        if (best is null)
        {
            return null;
        }

        // The garrote is lunged from further back.
        if (move == CloseCombatMove.Garrote)
        {
            double metres = WorldUnits.ToMetres(Math.Sqrt(
                ((best.Position.X - attacker.Position.X) * (best.Position.X - attacker.Position.X))
                + ((best.Position.Y - attacker.Position.Y) * (best.Position.Y - attacker.Position.Y))));
            move = lethalMove = CloseCombatTiming.GarroteAt(metres);
        }

        return new CloseCombatOffer(best, move, lethalMove);
    }

    /// <summary>Starts a move.</summary>
    /// <param name="offer">The offer taken.</param>
    /// <param name="lethal">Whether the lethal finish was asked for.</param>
    /// <exception cref="InvalidOperationException">A move is already under way.</exception>
    public void Begin(CloseCombatOffer offer, bool lethal)
    {
        if (Busy)
        {
            throw new InvalidOperationException("A move is already under way.");
        }

        CloseCombatMove move = lethal ? offer.LethalMove : offer.Move;
        Clock = new CloseCombatClock(move);
        Victim = offer.Target;
        _victimStart = offer.Target.Position;
        _victimStartFacing = offer.Target.Facing;
        _hasCorrection = false;
        Carry = null;
        offer.Target.Seize(move);
        _takeStart = offer.Target.TakeStart(move);
        _warp = _takeStart is null ? MotionWarp.Even : CloseCombatWarps.Of(move);
    }

    /// <summary>Puts a saved or replicated move back.</summary>
    /// <param name="victim">The victim.</param>
    /// <param name="move">The move.</param>
    /// <param name="phase">Its phase.</param>
    /// <param name="progress">How far through it.</param>
    /// <param name="presses">How many times a choke's key had been pressed.</param>
    public void Restore(ICloseCombatTarget victim, CloseCombatMove move, CloseCombatPhase phase, float progress, int presses = 0)
    {
        ArgumentNullException.ThrowIfNull(victim);
        Clock = new CloseCombatClock(move);
        Clock.Restore(phase, progress, presses);
        Victim = victim;
        _victimStart = victim.Position;
        _victimStartFacing = victim.Facing;

        // Put back part way, the attacker already stands where the move has it.
        _hasCorrection = false;
        _takeStart = null;
        Carry = null;
        if (phase < CloseCombatPhase.Release)
        {
            victim.Seize(move);
        }
    }

    /// <summary>Runs the move under way one step.</summary>
    /// <param name="seconds">The step, in seconds.</param>
    /// <param name="attacker">Where the attacker's feet are, in world units.</param>
    /// <param name="attackerFacing">Which way the attacker faces, in radians.</param>
    /// <returns>The moments the step passed.</returns>
    public CloseCombatMoments Tick(float seconds, Vector3d attacker, float attackerFacing)
    {
        if (Clock is not { } clock || Victim is not { } victim)
        {
            return CloseCombatMoments.None;
        }

        CloseCombatMoments moments = clock.Advance(seconds);
        if (clock.Phase != CloseCombatPhase.Done)
        {
            float weight = clock.AlignWeight;
            if (_takeStart is { } start)
            {
                // The victim stays where they stood, held as if the attacker already stood where it is being carried to; the
                // attacker is carried there in step with its take.
                Correct(start, attacker, attackerFacing);
                Vector3f whole = CloseCombatFrame.ToWorld(_attackerStartFacing, _correction);
                bool paired = CloseCombatChoreography.IsPairedTake(clock.Move);
                // In-place steps and changes of direction make the recorded pelvis a poor
                // measure of progress for paired takes. Ease the initial correction once.
                WarpWeights weights = paired ? MotionWarp.Even.At(Ease(weight))
                    : clock.Phase == CloseCombatPhase.Align ? _warp.At(clock.Progress) : WarpWeights.Full;
                (Vector3f carried, float turned) = MotionWarp.Carry(_correction, _correctionTurn, weights);
                Vector3f moved = CloseCombatFrame.ToWorld(_attackerStartFacing, carried);
                if (paired)
                {
                    // Both poses subtract the attacker's pelvis at this sample. Put that same
                    // displacement back in both world origins, independent of last tick's yaw.
                    Vector3f travel = CloseCombatFrame.ToWorld(_victimStartFacing, victim.TakeTravel(clock));
                    whole += travel;
                    moved += travel;
                }

                Carry = (new Vector3d(moved.X, moved.Y, 0.0), turned);
                Vector3d held = new(attacker.X + whole.X, attacker.Y + whole.Y, attacker.Z);
                victim.Hold(new CloseCombatHold(
                    clock.Move, clock.Phase, clock.Progress, _victimStart, _victimStartFacing, held, attackerFacing + _correctionTurn, 1f, _victimStart));
            }
            else
            {
                Vector3d hold = HoldPoint(attacker, attackerFacing);
                Vector3d position = Vector3d.Lerp(_victimStart, hold, Ease(weight));
                float facing = LerpAngle(_victimStartFacing, attackerFacing, Ease(weight));
                victim.Hold(new CloseCombatHold(clock.Move, clock.Phase, clock.Progress, position, facing, attacker, attackerFacing, weight, _victimStart));
            }
        }

        if (moments.HasFlag(CloseCombatMoments.Noise))
        {
            Noise?.Invoke(victim.Position, clock.Move);
        }

        // The outcome lands once the victim has been let down, so the body ends where the release left it: limp, the moment it
        // went so, is the hold's end, but the body is still in the attacker's hands until then.
        if (moments.HasFlag(CloseCombatMoments.Finished))
        {
            victim.Finish(CloseCombatSelection.OutcomeOf(clock.Move), clock.Move, attacker);
        }

        if (moments != CloseCombatMoments.None)
        {
            Moment?.Invoke(moments, clock.Move, victim);
        }

        if (clock.Phase == CloseCombatPhase.Done)
        {
            Clock = null;
            Victim = null;
            Carry = null;
        }

        return moments;
    }

    // On the move's first step, the whole of what the attacker is carried by: onto the spot from which the take starts the victim
    // where they stand, facing the way they face. In the attacker's frame as it began, across and along it.
    private void Correct(Vector3f takeStart, Vector3d attacker, float attackerFacing)
    {
        if (_hasCorrection)
        {
            return;
        }

        Vector3f start = CloseCombatFrame.ToWorld(_victimStartFacing, new Vector3f(takeStart.X, takeStart.Y, 0f));
        Vector3f gap = new((float)(_victimStart.X - start.X - attacker.X), (float)(_victimStart.Y - start.Y - attacker.Y), 0f);
        _attackerStartFacing = attackerFacing;
        _correction = CloseCombatFrame.ToLocal(attackerFacing, gap);
        _correctionTurn = WrapAngle(_victimStartFacing - attackerFacing);
        _hasCorrection = true;
    }

    /// <summary>Asks the move under way for its lethal finish: a choke pressed far enough into becomes a neck break.</summary>
    /// <returns>Whether the finish changed.</returns>
    public bool RequestLethal() => Clock?.TryFinishLethally() ?? false;

    /// <summary>Counts a press of the move's key: a choke's victim goes out after <see cref="CloseCombatClock.ChokePresses"/>.</summary>
    /// <returns>Whether it was counted.</returns>
    public bool Press() => Clock?.Press() ?? false;

    /// <summary>Breaks off the move under way, before the victim went limp: the victim is let go and is their own again.</summary>
    public void BreakOff()
    {
        if (Clock is not { } clock || Victim is not { } victim)
        {
            return;
        }

        // Broken off before the victim went limp, they are their own again; after it, they are already beaten and fall where they are.
        if (clock.Phase < CloseCombatPhase.Release)
        {
            victim.Free();
        }
        else
        {
            victim.Finish(CloseCombatSelection.OutcomeOf(clock.Move), clock.Move, victim.Position);
        }

        Moment?.Invoke(CloseCombatMoments.Finished, clock.Move, victim);

        Clock = null;
        Victim = null;
        Carry = null;
    }

    /// <summary>Gets where the hold puts a victim's feet.</summary>
    /// <param name="attacker">The attacker's feet, in world units.</param>
    /// <param name="attackerFacing">Which way the attacker faces, in radians.</param>
    /// <returns>The point.</returns>
    public static Vector3d HoldPoint(Vector3d attacker, float attackerFacing)
    {
        double reach = WorldUnits.FromMetres(HoldMetres);
        return new Vector3d(
            attacker.X - (SimMath.Sin(attackerFacing) * reach),
            attacker.Y + (SimMath.Cos(attackerFacing) * reach),
            attacker.Z);
    }

    private static float Ease(float t) => t * t * (3f - (2f * t));

    private static float LerpAngle(float from, float to, float t) => from + (WrapAngle(to - from) * t);

    // An angle brought into a half turn either way.
    private static float WrapAngle(float angle)
    {
        while (angle > MathF.PI)
        {
            angle -= MathF.Tau;
        }

        while (angle < -MathF.PI)
        {
            angle += MathF.Tau;
        }

        return angle;
    }
}
