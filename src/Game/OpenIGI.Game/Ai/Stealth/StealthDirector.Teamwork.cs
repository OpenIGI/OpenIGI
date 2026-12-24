using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Ai.Stealth;

/// <content>
/// Who of a base sees to a thing: the guard nearest something heard or seen goes to look, and the next nearest is called to
/// help him; when a fight loses its enemy, the guard nearest the leader -- the one nearest where the enemy was -- goes to
/// check the place while the rest hold and watch it; and a guard pinned down in cover is covered by a friend. <b>Not retail.</b>
/// </content>
public sealed partial class StealthDirector
{
    // The checks under way of places enemies were lost at.
    private readonly List<LostCheck> _checks = [];

    // The guards pinned down in cover, and the friends covering them.
    private readonly List<Pinned> _pinned = [];

    /// <summary>
    /// Sends the guard nearest a thing to look into it, and calls the next nearest to help him: of the guards of the noticer's
    /// base who are unaware and can be spared, the nearest within <see cref="StealthTuning.InvestigateRange"/> (and
    /// <see cref="StealthTuning.InvestigateHeight"/> above or below) goes; the next, within <see cref="StealthTuning.AssistRange"/>,
    /// helps. A thing already being looked into is left to whoever is looking.
    /// </summary>
    /// <param name="noticer">The guard who noticed it.</param>
    /// <param name="at">Where it was, in world units.</param>
    /// <returns>
    /// The guard who goes -- one already looking into it, or none of them, so that the noticer sees to it himself -- and the guard
    /// called to help him, if any.
    /// </returns>
    public (GuardMind? Looker, GuardMind? Helper) SendToLook(GuardMind noticer, Vector3d at)
    {
        ArgumentNullException.ThrowIfNull(noticer);
        if (LookingInto(at, noticer) is { } already)
        {
            return (already, null);
        }

        (GuardMind? nearest, GuardMind? next) = NearestTwo(noticer.Agent.Base, at);
        return next is not null && Vector3d.Distance(next.Agent.Feet, at) <= Tuning.AssistRange ? (nearest, next) : (nearest, null);
    }

    /// <summary>Gets a guard already looking into a thing about a place, other than the one asking, or <see langword="null"/>.</summary>
    /// <param name="at">The place, in world units.</param>
    /// <param name="asking">The guard asking.</param>
    /// <returns>The guard seeing to it.</returns>
    public GuardMind? LookingInto(Vector3d at, GuardMind asking)
    {
        foreach (GuardMind mind in _minds)
        {
            if (!ReferenceEquals(mind, asking) && mind.Agent.Alive && mind.Investigating && !mind.HeldAt(Tick)
                && SearchGraph.Spread(mind.Focus, at) < Tuning.InvestigateShareRadius)
            {
                return mind;
            }
        }

        return null;
    }

    /// <summary>
    /// Gets whether a guard who lost his enemy goes to check where the enemy was, or holds and watches it while another does.
    /// The first of a fight to lose the enemy sets the check: of those fighting him, the leader is the one nearest the place,
    /// and the one nearest the leader goes; alone, a guard goes himself.
    /// </summary>
    /// <param name="mind">The guard.</param>
    /// <param name="subject">Whom they fought.</param>
    /// <param name="at">Where he was last known, in world units.</param>
    /// <returns>Whether he is the one who goes.</returns>
    internal bool GoesToCheck(GuardMind mind, int subject, Vector3d at)
    {
        LostCheck? check = CheckOf(subject, at);
        if (check is null)
        {
            (GuardMind leader, GuardMind checker) = ChooseChecker(mind, subject, at);
            check = new LostCheck(subject, at, leader, checker);
            _checks.Add(check);
            LostInFight(subject);
            if (!ReferenceEquals(check.Checker, mind))
            {
                check.Checker.SendToCheck(subject, at, Tick);
            }
        }

        return ReferenceEquals(check.Checker, mind);
    }

    /// <summary>
    /// Gets whether the place an enemy was lost at has been checked: the guard sent has been and looked, or is gone -- or nobody
    /// was sent.
    /// </summary>
    /// <param name="subject">Whom they fought.</param>
    /// <param name="at">Where he was last known, in world units.</param>
    /// <returns>Whether it has.</returns>
    internal bool Checked(int subject, Vector3d at) => CheckOf(subject, at) is null;

    /// <summary>
    /// Gets a guard's place in the search a fight turns into as its enemy is lost: the leader, the one he sends to check the
    /// place, or one of the rest. Alone, he leads it.
    /// </summary>
    /// <param name="mind">The guard.</param>
    /// <param name="subject">Whom they fought.</param>
    /// <param name="at">Where he was last known, in world units.</param>
    /// <returns>His place.</returns>
    internal SearchStart StartOf(GuardMind mind, int subject, Vector3d at)
    {
        LostCheck? check = CheckOf(subject, at);
        return check is null || ReferenceEquals(check.Leader, mind) ? SearchStart.Leader
            : ReferenceEquals(check.Checker, mind) ? SearchStart.Second
            : SearchStart.Other;
    }

    /// <summary>
    /// Gets whether the place a searcher is sent to is another's to go to: another guard, searching too, stands by it already,
    /// charges it, has set off for it while he has not, or -- both set off, or neither -- is the nearer to it. One guard goes
    /// to a place and the rest look elsewhere, however many were sent to it at once; and one on his way is not called off
    /// because a nearer guard is sent after him.
    /// </summary>
    /// <param name="mind">The searcher.</param>
    /// <param name="at">The place, in world units.</param>
    /// <returns>Whether it is another's.</returns>
    internal bool RallyIsAnothers(GuardMind mind, Vector3d at)
    {
        double mine = SearchGraph.Spread(mind.Agent.Feet, at);
        foreach (GuardMind other in _minds)
        {
            IStealthAgent agent = other.Agent;
            if (ReferenceEquals(other, mind) || !agent.Alive || other.Tier != StealthTier.Searching)
            {
                continue;
            }

            double his = SearchGraph.Spread(agent.Feet, at);
            if (!other.Rallying)
            {
                // There already, about something else of his search: he sees what there is to see of it.
                if (his <= Tuning.RallyTakenRadius)
                {
                    return true;
                }

                continue;
            }

            bool nearer = his < mine || (his == mine && agent.Id < mind.Agent.Id);
            if (SearchGraph.Spread(other.Focus, at) < Tuning.SearchClaimRadius
                && (other.Charging || (other.OnHisWay == mind.OnHisWay ? nearer : other.OnHisWay)))
            {
                return true;
            }
        }

        return false;
    }

    // The check of a place a subject was lost at, if one is under way.
    private LostCheck? CheckOf(int subject, Vector3d at)
    {
        _checks.RemoveAll(static check => !check.Checker.Agent.Alive || !(check.Checker.Rallying || check.Checker.CheckPending));
        foreach (LostCheck check in _checks)
        {
            if (check.Subject == subject && SearchGraph.Spread(check.At, at) < Tuning.SearchClaimRadius)
            {
                return check;
            }
        }

        return null;
    }

    // Of the guard and those still fighting the subject, the leader is the one nearest the place; the one nearest him checks.
    private (GuardMind Leader, GuardMind Checker) ChooseChecker(GuardMind mind, int subject, Vector3d at)
    {
        GuardMind leader = mind;
        double best = Vector3d.Distance(mind.Agent.Feet, at);
        foreach (GuardMind other in _minds)
        {
            double distance = Vector3d.Distance(other.Agent.Feet, at);
            if (InFight(other, mind, subject) && distance < best)
            {
                (leader, best) = (other, distance);
            }
        }

        GuardMind? checker = null;
        best = double.MaxValue;
        foreach (GuardMind other in _minds)
        {
            double distance = Vector3d.Distance(other.Agent.Feet, leader.Agent.Feet);
            if (!ReferenceEquals(other, leader) && (ReferenceEquals(other, mind) || InFight(other, mind, subject)) && distance < best)
            {
                (checker, best) = (other, distance);
            }
        }

        return (leader, checker ?? leader);
    }

    // Whether another guard of the same base is in the fight with the subject.
    private static bool InFight(GuardMind other, GuardMind mind, int subject) =>
        !ReferenceEquals(other, mind) && other.Agent.Alive && other.Agent.Base == mind.Agent.Base
        && other.Tier == StealthTier.Combat && other.FocusHuman == subject;

    // The two unaware guards of a base, spare to his script, nearest a place within reach of it.
    private (GuardMind? Nearest, GuardMind? Next) NearestTwo(int baseId, Vector3d at)
    {
        GuardMind? nearest = null;
        GuardMind? next = null;
        double first = double.MaxValue;
        double second = double.MaxValue;
        foreach (GuardMind mind in _minds)
        {
            IStealthAgent agent = mind.Agent;
            double distance = Vector3d.Distance(agent.Feet, at);
            if (agent.Base != baseId || !agent.Alive || mind.Tier != StealthTier.Unaware || !agent.CanBeTakenOver || mind.HeldAt(Tick)
                || distance > Tuning.InvestigateRange || Math.Abs(agent.Feet.Z - at.Z) > Tuning.InvestigateHeight)
            {
                continue;
            }

            if (distance < first)
            {
                (next, second) = (nearest, first);
                (nearest, first) = (mind, distance);
            }
            else if (distance < second)
            {
                (next, second) = (mind, distance);
            }
        }

        return (nearest, next);
    }

    // A place a fight lost its enemy at, the guard who leads the search for him, and the guard sent to check the place.
    private sealed record LostCheck(int Subject, Vector3d At, GuardMind Leader, GuardMind Checker);

    // Each tick: a guard in cover hit, or put down by fire, within PinnedHitTicks, within PinnedRange of the enemy, is pinned
    // down. The friend nearest him fighting the same enemy from cover looks out for CoveringFireTicks to draw the fire while he stays behind his; then he
    // looks out for PinnedFireTicks, his friend still on them; then both get back behind cover. With no friend there to cover
    // him he fights on as he was.
    private void PressPinned(int tick)
    {
        for (int i = _pinned.Count - 1; i >= 0; i--)
        {
            Pinned pinned = _pinned[i];
            GuardMind down = pinned.Down;
            int covered = pinned.Start + Tuning.CoveringFireTicks;
            bool fighting = down.Agent.Alive && down.Tier == StealthTier.Combat && down.Peek.InCover;
            if (!fighting || tick >= covered + Tuning.PinnedFireTicks)
            {
                down.Peek.Hold(PeekStance.In, tick, 0);
                pinned.Cover.Peek.Hold(PeekStance.In, tick, 0);
                _pinned.RemoveAt(i);
            }
            else if (!pinned.Answering && tick >= covered)
            {
                pinned.Answering = true;
                down.Peek.Hold(PeekStance.Out, tick, Tuning.PinnedFireTicks);
                down.Explain("firing back, covered");
            }
        }

        foreach (GuardMind mind in _minds)
        {
            if (mind.Tier != StealthTier.Combat || !mind.Peek.InCover || !mind.Agent.Alive || mind.PressedTick <= mind.PinnedTick
                || tick - mind.PressedTick > Tuning.PinnedHitTicks || IsPinnedOrCovering(mind)
                || !TryLastKnown(mind.FocusHuman, out Vector3d enemy, out _)
                || Vector3d.Distance(mind.Agent.Feet, enemy) > Tuning.PinnedRange
                || CoverFor(mind) is not { } cover)
            {
                continue;
            }

            mind.PinnedTick = tick;
            mind.Peek.Hold(PeekStance.In, tick, Tuning.CoveringFireTicks);
            mind.Explain("pinned down");
            cover.Peek.Hold(PeekStance.Out, tick, Tuning.CoveringFireTicks);
            cover.Explain("drawing his fire");
            _pinned.Add(new Pinned(mind, cover, tick));
        }
    }

    // The friend nearest a guard pinned down who fights the same enemy from cover and is not busy with another.
    private GuardMind? CoverFor(GuardMind down)
    {
        GuardMind? nearest = null;
        double best = double.MaxValue;
        foreach (GuardMind mind in _minds)
        {
            if (ReferenceEquals(mind, down) || !mind.Agent.Alive || mind.Tier != StealthTier.Combat || !mind.Peek.InCover
                || mind.FocusHuman != down.FocusHuman || IsPinnedOrCovering(mind))
            {
                continue;
            }

            double distance = Vector3d.Distance(mind.Agent.Feet, down.Agent.Feet);
            if (distance < best)
            {
                (nearest, best) = (mind, distance);
            }
        }

        return nearest;
    }

    /// <summary>Gets whether a guard is pinned down, or covering one who is.</summary>
    /// <param name="mind">The guard.</param>
    /// <returns>Whether he is.</returns>
    public bool IsPinnedOrCovering(GuardMind mind)
    {
        foreach (Pinned pinned in _pinned)
        {
            if (ReferenceEquals(pinned.Down, mind) || ReferenceEquals(pinned.Cover, mind))
            {
                return true;
            }
        }

        return false;
    }

    // A guard pinned down, his friend covering him, when it began, and whether he has looked out to fire back yet.
    private sealed class Pinned(GuardMind down, GuardMind cover, int start)
    {
        public GuardMind Down { get; } = down;

        public GuardMind Cover { get; } = cover;

        public int Start { get; } = start;

        public bool Answering { get; set; }
    }
}
