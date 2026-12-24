using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Ai.Stealth;

/// <content>
/// What he does with his friends: the guard nearest a thing goes to look into it and the next nearest is called to help --
/// he walks over to his friend, then looks about the place apart from him, and goes looking himself if his friend goes quiet;
/// joins a friend's fight he hears or is called to, at the place the base knows of, never at the friend; and, the enemy lost,
/// holds and watches the place while the one sent checks it. <b>Not retail.</b>
/// </content>
public sealed partial class GuardMind
{
    // How long a guard seized from behind counts as held: long enough for any hold to end in his going down.
    private const int HeldTicks = 10 * StealthTuning.TicksPerSecond;

    private (int Subject, Vector3d At, int Tick)? _pendingCheck;

    // The friend he helps look into something, how far along his help is, and when that friend went quiet (-1: he has not).
    private GuardMind? _friend;
    private AssistStage _stage;
    private int _quietSince = -1;

    // Helping a friend: walking over to him, looking at him once there, then looking about the place apart from him.
    private enum AssistStage
    {
        Joining,
        Meeting,
        Looking,
    }

    /// <summary>Gets or sets the tick he was last seized from behind (<see cref="IStealthBodyEvents.GuardGrabbed"/>).</summary>
    internal int HeldTick { get; set; } = -1_000_000;

    /// <summary>Gets a value indicating whether he is going to see something himself, rather than helping a friend who is.</summary>
    internal bool Investigating =>
        Tier == StealthTier.Suspicious && Step is StealthStep.Notice or StealthStep.Approach or StealthStep.LookAround;

    /// <summary>Gets a value indicating whether he is going to the very place a search is about.</summary>
    internal bool Rallying => Tier == StealthTier.Searching && Step == StealthStep.Approach;

    /// <summary>Gets whether he has set off for the place he rallies to, not only been sent.</summary>
    internal bool OnHisWay => Rallying && _ordered;

    // Whether he is the one his fight sent to charge where their enemy was lost, and whether he has dropped to a walk for the
    // last of the way.
    private bool _charging;
    private bool _chargeWalks;

    /// <summary>Gets a value indicating whether he is charging where the enemy his fight lost was last known.</summary>
    public bool Charging => _charging && Rallying;

    /// <summary>Gets the friend he helps look into something, or <see langword="null"/>.</summary>
    public GuardMind? Assisting => Step == StealthStep.Assist ? _friend : null;

    /// <summary>Gets whether he is held at a tick: seized lately, and so neither free to help a friend nor to be trusted to be well.</summary>
    /// <param name="tick">The tick.</param>
    /// <returns>Whether he is held.</returns>
    internal bool HeldAt(int tick) => tick - HeldTick <= HeldTicks;

    /// <summary>Sends him to look into a thing: only an unaware guard his script can spare goes.</summary>
    /// <param name="at">Where it was, in world units.</param>
    /// <param name="tick">The tick.</param>
    /// <param name="why">Why, for the debug display.</param>
    /// <param name="errand">How he goes about it, or <see langword="null"/> for the usual way.</param>
    private void LookInto(Vector3d at, int tick, string why, Errand? errand)
    {
        if (Tier == StealthTier.Unaware && _agent.CanBeTakenOver)
        {
            Enter(StealthTier.Suspicious, StealthStep.Notice, at, tick, why);
            _errand = errand ?? CalmErrand;
        }
    }

    /// <summary>Calls him to help a friend look into something: only an unaware guard his script can spare comes.</summary>
    /// <param name="friend">The friend.</param>
    /// <param name="tick">The tick.</param>
    /// <returns>Whether he comes.</returns>
    internal bool Assist(GuardMind friend, int tick)
    {
        if (Tier != StealthTier.Unaware || !_agent.CanBeTakenOver || ReferenceEquals(friend, this))
        {
            return false;
        }

        _searchSubject = StealthDirector.NoIntruder;
        Enter(StealthTier.Suspicious, StealthStep.Assist, friend.Focus, tick, "called to help");
        _friend = friend;
        _stage = AssistStage.Joining;
        _quietSince = -1;
        return true;
    }

    // Something noticed while unaware: the base sends the guard nearest it -- perhaps him -- and calls the next to help; a thing
    // already being looked into is left to whoever is looking. Nobody near enough to send, he sees to it himself.
    private void SendToLook(Vector3d at, int tick, string why, Errand? errand)
    {
        (GuardMind? looker, GuardMind? helper) = _director.SendToLook(this, at);
        if (looker is null)
        {
            LookInto(at, tick, why, errand);
            return;
        }

        if (looker.Tier != StealthTier.Unaware)
        {
            return;
        }

        looker.LookInto(at, tick, ReferenceEquals(looker, this) ? why : "sent to look", errand);
        if (looker.Investigating)
        {
            helper?.Assist(looker, tick);
        }
    }

    // Helping his friend: he follows him onto a search or a fight, gives up when the friend does, and, the friend gone quiet --
    // down, or seized -- waits a while, calls him, and goes to look where he went.
    private void AssistFriend(int tick)
    {
        if (_friend is not { } friend)
        {
            StandDown(tick, "nobody to help");
            return;
        }

        if (!friend.Agent.Alive || friend.HeldAt(tick))
        {
            FriendQuiet(friend, tick);
            return;
        }

        switch (friend.Tier)
        {
            case StealthTier.Unaware:
                StandDown(tick, "his friend found nothing");
                return;

            case StealthTier.Searching or StealthTier.Combat:
                int subject = friend.Tier == StealthTier.Combat ? friend.FocusHuman : friend.SearchSubject;
                Search(friend.Focus, tick, "his friend found something", subject, CalledSpread, inform: false);
                return;

            default:
                _focus = friend.Focus;
                break;
        }

        HelpLook(friend, tick);
        if (tick - _tierTick > AssistTicks)
        {
            StandDown(tick, "done helping");
        }
    }

    // How long he helps at most: as long as his friend could take to get there and look about.
    private int AssistTicks => Tuning.ApproachTimeoutTicks + Tuning.LookAroundMaxTicks;

    // Over to his friend -- stopping a little short, if far enough off to walk -- a look at him, then to a place by the thing
    // looked into, to one side of it from his friend, where he looks about.
    private void HelpLook(GuardMind friend, int tick)
    {
        Vector3d feet = _agent.Feet;
        Vector3d mate = friend.Agent.Feet;
        switch (_stage)
        {
            case AssistStage.Joining when !_ordered:
                _ordered = true;
                double apart = Vector3d.Distance(feet, mate);
                if (apart > Tuning.AssistJoinDistance)
                {
                    _agent.MoveTo(mate + ((feet - mate) * (Tuning.AssistStopShort / apart)), run: false);
                }

                break;

            case AssistStage.Joining when (_agent.Arrived && tick > _stepTick) || tick - _stepTick > Tuning.ApproachTimeoutTicks:
                _agent.LookAt(mate, (float)Tuning.AssistLookTicks / StealthTuning.TicksPerSecond);
                _stage = AssistStage.Meeting;
                _stepTick = tick;
                break;

            case AssistStage.Meeting when tick - _stepTick >= Tuning.AssistLookTicks:
                _stage = AssistStage.Looking;
                _stepTick = tick;
                _agent.MoveTo(Beside(friend), run: false);
                Reason = "looking about apart from his friend";
                break;

            case AssistStage.Looking:
                Glance(tick);
                break;

            default:
                break;
        }
    }

    // A place by what his friend looks into, to one side of his friend's way to it.
    private Vector3d Beside(GuardMind friend)
    {
        Vector3d way = _focus - friend.Agent.Feet;
        double length = Math.Sqrt((way.X * way.X) + (way.Y * way.Y));
        if (length < 1e-6)
        {
            return _focus;
        }

        double side = _agent.NextRandom(2) == 0 ? -1.0 : 1.0;
        double scale = side * Tuning.AssistSpread / length;
        return new Vector3d(_focus.X - (way.Y * scale), _focus.Y + (way.X * scale), _focus.Z);
    }

    // His friend has gone quiet: after a while he calls him, and with no answer goes to look where the friend went.
    private void FriendQuiet(GuardMind friend, int tick)
    {
        if (_quietSince < 0)
        {
            _quietSince = tick;
            return;
        }

        if (tick - _quietSince < Tuning.ReportInTicks)
        {
            return;
        }

        Search(friend.Focus, tick, "his friend did not answer", _director.LastIntruder, BodySpread);
    }

    // Holding while another checks where their enemy was: he watches the place, and once it is checked joins the search.
    private void HoldForCheck(OccupancyMap? map, int tick)
    {
        if (!_ordered)
        {
            _ordered = true;
            _agent.LookAt(_focus, (float)Tuning.ApproachTimeoutTicks / StealthTuning.TicksPerSecond);
        }

        if (!_joining && !_director.Checked(_searchSubject, _focus) && tick - _stepTick <= Tuning.ApproachTimeoutTicks)
        {
            return;
        }

        if (!_joining)
        {
            // Told the place is checked, he stands a while yet, each his own while, before he joins the search.
            _joining = true;
            StartAfter(SearchStart.Told, tick);
            return;
        }

        if (map is not null)
        {
            NextGoal(map, tick);
        }
        else
        {
            SetStep(StealthStep.LookAround, tick);
            _stepTicks = Tuning.SearchLookMaxTicks;
            _nextGlanceTick = tick;
        }
    }

    /// <summary>Sends him, fighting still, to check where the enemy his fight lost was; the others hold and watch.</summary>
    /// <param name="subject">Whom they fought.</param>
    /// <param name="at">Where he was last known, in world units.</param>
    /// <param name="tick">The tick.</param>
    internal void SendToCheck(int subject, Vector3d at, int tick)
    {
        // The guard giving the order may act after this one has already moved and turned.
        // Change the recipient's action and posture together on his own turn.
        _pendingCheck = (subject, at, tick);
    }

    /// <summary>Gets whether a check is waiting for his next turn in the current or following tick.</summary>
    internal bool CheckPending => _pendingCheck is { } order && _director.Tick - order.Tick <= 1;

    private void AcceptCheck(int tick)
    {
        if (_pendingCheck is not { } order)
        {
            return;
        }

        _pendingCheck = null;
        if (Tier == StealthTier.Combat && FocusHuman == order.Subject && tick - order.Tick <= 1
            && Find(FocusHuman) is not { SeenNow: true })
        {
            _searchSubject = order.Subject;
            WeighFightSighting();
            Enter(StealthTier.Searching, StealthStep.Approach, order.At, tick, "sent to check where he was");
            _charging = true;
            StartAfter(SearchStart.Second, tick);
        }
    }

    // Whether he goes to his focus at a run. Charging where his enemy was lost, he runs, and walks the last of the way.
    private bool RunsToFocus()
    {
        if (!_charging)
        {
            return _searchRun;
        }

        if (!_chargeWalks && SearchGraph.Spread(_agent.Feet, _focus) <= Tuning.ChargeWalkDistance)
        {
            // Told again, at a walk.
            _chargeWalks = true;
            _ordered = false;
        }

        return !_chargeWalks;
    }

    // A friend's fire heard: his friend fights someone, so he joins the search about where the base knows that someone to be.
    // Fire of a friend who is not fighting (the level's own shooting) is nothing to him.
    private void HearFriendFiring(in StealthStimulus stimulus, int tick)
    {
        if (_director.MindOf(stimulus.Source) is not { Tier: StealthTier.Combat } shooter)
        {
            return;
        }

        _director.Raise(BaseAlert.Alert);
        JoinFight(shooter.FocusHuman, stimulus.Position, tick, "a friend opened fire", told: false);
    }

    // Goes to help with a fight about a subject: searching from where the base last knew them, or, knowing nothing of them, from
    // where the call came from -- without telling the base that the subject was there. A searcher leaves his search for it. Told
    // of it by a friend's call, rather than hearing the fight himself, he stands a while before he sets off.
    private void JoinFight(int subject, Vector3d calledFrom, int tick, string why, bool told)
    {
        if (Tier == StealthTier.Combat)
        {
            return;
        }

        bool known = _director.TryLastKnown(subject, out Vector3d at, out _);
        if (told)
        {
            SearchWhenTold(known ? at : calledFrom, tick, why, subject, inform: !known);
        }
        else
        {
            Search(known ? at : calledFrom, tick, why, subject, CalledSpread, inform: !known);
        }
    }
}
