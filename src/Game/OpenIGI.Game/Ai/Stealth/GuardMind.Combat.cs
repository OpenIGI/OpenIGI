using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Ai.Stealth;

/// <content>
/// His fight: keeping it while he, or a friend, has the enemy; his part in the group's fight (<see cref="SquadRole"/>); the
/// cover he makes for, and fights from (<see cref="Peek"/>); and, the enemy lost, checking where he was or holding while another
/// does. <b>Not retail.</b>
/// </content>
public sealed partial class GuardMind
{
    // His part in a fight: the way he was given, by node id; when he last moved and last saw his enemy; whether he has already
    // moved once for a sight he lost (moving keeps a fight alive, so moving again and again would keep it alive for good); and
    // when he was last hit on the move.
    private readonly int[] _path = new int[64];
    private bool _roleDone;
    private int _movedTick = -1_000_000;
    private int _blindSince;
    private bool _relocated;
    private int _hitMovingTick = -1_000_000;
    private int _blockedSince = -1;
    private bool _movingForSight;
    private Vector3d _progressFrom;
    private int _progressTick;

    // Whether the spot he fights from has been weighed for cover from his enemy since he last moved.
    private bool _coverWeighed;

    // The way to his enemy, level and of unit length, when he took the cover he fights from: what it was weighed against.
    private Vector3d _coverTakenToward;

    /// <summary>Gets his fight from cover: whether he fights from it, and whether he is behind it or looking out.</summary>
    public CoverPeek Peek { get; }

    /// <summary>Gets the tick he was last hit in his fight.</summary>
    internal int LastHitTick { get; private set; } = -1_000_000;

    /// <summary>Gets or sets the tick his last time pinned down began, so one hit pins him once.</summary>
    internal int PinnedTick { get; set; } = -1_000_000;

    /// <summary>Gets his part in the fight his group is in.</summary>
    public SquadRole Role { get; private set; }

    /// <summary>Gets the tick he was given his part.</summary>
    public int RoleTick { get; private set; }

    /// <summary>Gets or sets the round of dealing that last gave him a part.</summary>
    internal int RoleRound { get; set; }

    /// <summary>Gets or sets where his flank takes him, by node index in his graph; -1 for none.</summary>
    internal int FlankGoal { get; set; } = -1;

    /// <summary>Gets the approach to watch on reaching a concealed flank. Never a firing target.</summary>
    public Vector3d? FlankWatch { get; internal set; }

    /// <summary>Gets a value indicating whether his flank is walked: he is there, or could not go.</summary>
    internal bool FlankDone => Role == SquadRole.Flank && _roleDone && !_agent.Moving;

    /// <summary>Gets or sets a value indicating whether it is his turn, of those closing in, to move.</summary>
    internal bool MayBound { get; set; }

    /// <summary>Gets a value indicating whether he is walking to a place of his part's choosing.</summary>
    public bool HasMoveGoal { get; private set; }

    /// <summary>Gets where he is walking to, in world units, while <see cref="HasMoveGoal"/>.</summary>
    public Vector3d MoveGoal { get; private set; }

    /// <summary>Gives him a part; a new one starts afresh.</summary>
    /// <param name="role">The part.</param>
    /// <param name="tick">The tick.</param>
    internal void SetRole(SquadRole role, int tick)
    {
        if (role == Role)
        {
            return;
        }

        Role = role;
        RoleTick = tick;
        _roleDone = false;
        _coverWeighed = false;
        MayBound = false;
        FlankGoal = -1;
        FlankWatch = null;
        _blindSince = tick;
        _relocated = false;
    }

    // Another enemy he sees and has made out, to turn on in place of the one he fights (TargetChoice): the nearest such.
    private AwarenessMeter? NearerEnemy(int tick)
    {
        AwarenessMeter? best = null;
        double nearest = double.MaxValue;
        foreach (AwarenessMeter meter in _meters)
        {
            if (meter.HumanId == FocusHuman || !meter.Alive || !meter.SeenNow || !meter.Full)
            {
                continue;
            }

            double distance = Vector3d.Distance(_agent.Feet, meter.LastSeenAt);
            if (distance < nearest)
            {
                (best, nearest) = (meter, distance);
            }
        }

        if (best is null)
        {
            return null;
        }

        AwarenessMeter? mine = Find(FocusHuman);
        double own = mine is null ? double.MaxValue : Vector3d.Distance(_agent.Feet, mine.LastSeenAt);
        int unseen = mine is null || mine.LastSeenTick < 0 ? int.MaxValue : tick - mine.LastSeenTick;
        return TargetChoice.Switches(Tuning, mine is { SeenNow: true }, own, nearest, unseen) ? best : null;
    }

    // Ticks the fight: keeps it installed while he has them, and turns it into a search once they are lost.
    private void ThinkInCombat(int tick)
    {
        if (NearerEnemy(tick) is { } other)
        {
            Fight(other.HumanId, other.LastSeenAt, tick, "turned on a nearer enemy");
            return;
        }

        AwarenessMeter? meter = Find(FocusHuman);
        if (meter is { SeenNow: true })
        {
            _lastContactTick = tick;
            _focus = meter.LastSeenAt;
            Step = StealthStep.Engage;
            CallOutSighting(tick);
            if (!_agent.Fighting)
            {
                _agent.Engage(FocusHuman);
            }

            Maneuver(tick, seen: true);
            return;
        }

        Step = StealthStep.LostContact;
        Maneuver(tick, seen: false);

        // A squadmate can refresh contact. A route alone cannot. A flanker making progress still
        // gets to finish his move behind a wall before reassessing the last report.
        if (_director.TryLastKnown(FocusHuman, out _, out int heard) && heard > _lastContactTick)
        {
            _lastContactTick = heard;
        }

        if (_agent.Moving)
        {
            return;
        }

        // Where he was seen last holds them a good while; where he was only heard, a moment -- but what he has yet to tell the
        // base he knows for himself, whatever the base has heard about it meanwhile.
        bool onlyAbout = !KeepsItToHimself && _director.KnownOnlyAbout(FocusHuman);
        if (tick - _lastContactTick > (onlyAbout ? Tuning.LostContactAboutTicks : Tuning.LostContactTicks))
        {
            // The one the fight sends charges where they were; the rest hold and watch the place till he has.
            Vector3d from = ThreatAt;
            int subject = FocusHuman;
            bool goes = _director.GoesToCheck(this, subject, from);
            _searchSubject = subject;
            WeighFightSighting();
            Enter(StealthTier.Searching, goes ? StealthStep.Approach : StealthStep.Hold, from, tick, goes ? "going to check where he was" : "holding, watching where he was");
            _charging = goes;
            StartAfter(_director.StartOf(this, subject, from), tick);
        }
    }

    // Plays his part in the group's fight: where to go, if anywhere, now that he is not walking. Hit on the move, he makes for
    // cover first, whatever his part.
    private void Maneuver(int tick, bool seen)
    {
        HasMoveGoal = HasMoveGoal && _agent.Moving;
        // Turning to step around a teammate may put the target outside the cone. Keep checking
        // the last observed line so he can turn back as soon as the teammate passes.
        bool clearingLine = HasMoveGoal && _movingForSight && _blockedSince >= 0;
        bool blocked = (seen || clearingLine) && _agent.FireBlocked;
        if (!blocked)
        {
            _blockedSince = -1;
        }
        else if (_blockedSince < 0)
        {
            _blockedSince = tick;
        }

        if (seen)
        {
            FlankWatch = null;
            _blindSince = tick;
            _relocated = false;
        }
        else if (Peek.Hidden(tick))
        {
            // Behind his cover he does not look for them: only the time he is out and does not see them counts as lost.
            _blindSince++;
        }

        if (_agent.Moving)
        {
            Peek.Leave(tick);
            // A route to regain a shot has served its purpose as soon as the line clears.
            // A stranded walker must also give up the route or he keeps contact alive forever.
            bool clear = _movingForSight && (seen || clearingLine) && !blocked;
            if (HasMoveGoal && (clear || Stalled(tick)))
            {
                _agent.StopPath();
                FlankWatch = null;
                HasMoveGoal = false;
                _blockedSince = -1;
                _coverWeighed = !clear;
                Reason = clear ? "clear shot" : "route blocked";
            }

            return;
        }

        if (Peek.Ducking || Peek.Held(tick) || (_agent.Spraying && !blocked))
        {
            // Crouched in the open with his head down, he goes nowhere till he is up; nor while he lets fly at an enemy he came
            // upon, which he does from where he stands.
            return;
        }

        Vector3d threat = ThreatAt;
        if (SeekCover(tick, threat))
        {
            return;
        }

        // Where he stands, he fights from the cover there is, if he can fight from it.
        bool pressured = HurtWithin(tick, Tuning.HitOnTheMoveTicks) || SuppressedAt(tick);
        FightFromWhereHeStands(threat, tick, keepAim: seen && !pressured);

        if (seen && Role != SquadRole.Retreat)
        {
            if (blocked && tick - _blockedSince < Tuning.BlockedShotTicks)
            {
                return;
            }

            if (blocked)
            {
                _blockedSince = tick;
                Go(_director.ClearShotBeside(this, threat), null, tick, "clearing his line of fire", forSight: true);
                if (HasMoveGoal)
                {
                    return;
                }
            }

            // Give the gun the first burst. Only break a clear line for a reason, during a pause.
            if (!blocked && !_agent.BetweenBursts)
            {
                return;
            }

            if (((pressured || MayBound) && TakeCover(tick, threat)) || MoveCloser(tick, threat))
            {
                return;
            }
        }

        if (Role == SquadRole.None)
        {
            return;
        }

        switch (Role)
        {
            case SquadRole.Retreat:
                if (FirstMove())
                {
                    Go(_director.ChoosePosition(this, threat, SquadRole.Retreat), null, tick);
                }

                break;

            case SquadRole.Flank:
                if (FirstMove())
                {
                    Go(FlankGoal, threat, tick);
                }

                break;

            case SquadRole.Grenade:
                if (FirstMove())
                {
                    _agent.ThrowGrenade();
                }

                break;

            case SquadRole.Advance:
                // Close enough already, he holds where he is and lets the next move.
                if (MayBound)
                {
                    MayBound = false;
                    if (Vector3d.Distance(_agent.Feet, threat) > Tuning.AdvanceRange)
                    {
                        Go(_director.ChoosePosition(this, threat, SquadRole.Advance), null, tick);
                    }
                }

                break;

            case SquadRole.Suppress:
                // Out of his line for a while, he moves once to where he has one; if that does not find them, they are lost.
                if (!_relocated && tick - _blindSince > Tuning.BlindTicks && tick - _movedTick > Tuning.BlindTicks)
                {
                    _relocated = true;
                    Go(_director.ChoosePosition(this, threat, SquadRole.Suppress), null, tick, forSight: true);
                }

                break;

            default:
                break;
        }
    }

    // How he fights from where he stands: from the cover there, over it or round it, or from none. Fighting from cover already,
    // he keeps it while the enemy stays within the turn it holds against (CoverHoldCosine) of the way they were when he took it,
    // and weighs it again only once they are past that. Its cover is felt only in ways forty-five degrees wide (CoverMap), and
    // weighing it afresh each tick had him stand up out of it and get back down behind it each time the enemy stepped across
    // from one way into the next.
    private void FightFromWhereHeStands(Vector3d threat, int tick, bool keepAim)
    {
        Vector3d toward = LevelWay(_agent.Feet, threat);
        if (Peek.InCover && Vector3d.Dot(toward, _coverTakenToward) >= Tuning.CoverHoldCosine)
        {
            return;
        }

        if (_director.PeekAt(this, threat) is { } peek)
        {
            Peek.Take(peek, tick, keepAim);
            _coverTakenToward = toward;
        }
    }

    // The level way from one point to another, of unit length; none where one is over the other.
    private static Vector3d LevelWay(Vector3d from, Vector3d to)
    {
        Vector3d flat = new(to.X - from.X, to.Y - from.Y, 0.0);
        double length = flat.Length;
        return length > 1e-6 ? flat / length : default;
    }

    // Hit in his fight: on the move, he makes for cover once he can; by the enemy he fights while he cannot see him, he knows
    // where the shot came from -- the base learns it, and he is not lost.
    private void HitInFight(in StealthStimulus stimulus, int tick)
    {
        LastHitTick = tick;
        if (_agent.Moving)
        {
            _hitMovingTick = tick;
        }

        if (stimulus.Source == FocusHuman && Find(FocusHuman) is not { SeenNow: true })
        {
            _director.Inform(FocusHuman, stimulus.Position, tick, stimulus.Spread);
            _focus = stimulus.Position;
            _lastContactTick = tick;
        }
    }

    // Hit on the move lately, with the enemy near, he makes for the best cover near him -- if it is better than where he stands
    // -- once for that hit, whatever his part.
    private bool SeekCover(int tick, Vector3d threat)
    {
        if (tick - _hitMovingTick > Tuning.HitOnTheMoveTicks || Vector3d.Distance(_agent.Feet, threat) > Tuning.HitCoverRange)
        {
            return false;
        }

        _hitMovingTick = -1_000_000;
        Go(_director.ChooseCover(this, threat), threat, tick, "taking cover");
        return HasMoveGoal;
    }

    // Under fire or advancing, look for cover he can still shoot from. Weigh it once per position.
    private bool TakeCover(int tick, Vector3d threat)
    {
        if (_coverWeighed || Role is SquadRole.Flank or SquadRole.Retreat or SquadRole.Grenade)
        {
            return false;
        }

        bool? covered = _director.AtCover(this, threat);
        if (covered is null)
        {
            return false;
        }

        if (covered.Value)
        {
            _coverWeighed = true;
            return false;
        }

        CoverNeed need = Role == SquadRole.Advance ? CoverNeed.Advancing : CoverNeed.Engaged;
        int goal = _director.ChooseCover(this, threat, need, out bool felt);
        _coverWeighed = goal >= 0 || felt;
        Go(goal, threat, tick, "taking cover");
        return HasMoveGoal;
    }

    // Twice running his fire has had every chance to hit and has hit nothing: he moves to a place a quarter nearer that sees
    // them -- unless his part has a move of its own to make. With no such place, he fights on where he is.
    private bool MoveCloser(int tick, Vector3d threat)
    {
        if (_agent.CleanMisses < Tuning.MissesToMove || Role is SquadRole.Flank or SquadRole.Retreat or SquadRole.Grenade
            || (Role == SquadRole.Advance && !MayBound) || (Role == SquadRole.Suppress && _director.CoveringMove(this)))
        {
            return false;
        }

        _agent.ForgetMisses();
        Go(_director.ChooseCloser(this, threat), null, tick, "moving closer");
        return HasMoveGoal;
    }

    /// <summary>Gives the reason he does what he does now, as the base ordered it.</summary>
    /// <param name="why">The reason.</param>
    internal void Explain(string why) => Reason = why;

    // Whether his part's one move is still to make; it counts as made from now.
    private bool FirstMove()
    {
        bool first = !_roleDone;
        _roleDone = true;
        return first;
    }

    private bool Stalled(int tick)
    {
        if (Vector3d.Distance(_progressFrom, _agent.Feet) >= 0.5 * StealthTuning.Metre)
        {
            _progressFrom = _agent.Feet;
            _progressTick = tick;
        }

        return tick - _progressTick >= Tuning.RouteStallTicks || tick - _movedTick >= Tuning.ApproachTimeoutTicks;
    }

    // Walks him to a node of his graph, round an enemy's sight if one is given.
    private void Go(int goal, Vector3d? unseenBy, int tick, string? why = null, bool forSight = false)
    {
        if (goal < 0 || _agent.SearchGraph is not { } graph)
        {
            return;
        }

        int count = _director.Route(this, goal, unseenBy, _path);
        if (count > 0 && _agent.FollowPath(_path.AsSpan(0, count)))
        {
            HasMoveGoal = true;
            MoveGoal = graph.Position(goal);
            _movingForSight = forSight;
            _progressFrom = _agent.Feet;
            _progressTick = tick;
            MayBound = false;
            _movedTick = tick;
            _coverWeighed = false;
            Peek.Leave(tick);
            Reason = why ?? Role switch
            {
                SquadRole.Flank => "flanking",
                SquadRole.Retreat => "falling back",
                SquadRole.Advance => "closing in",
                _ => "moving to see him",
            };
        }
    }
}
