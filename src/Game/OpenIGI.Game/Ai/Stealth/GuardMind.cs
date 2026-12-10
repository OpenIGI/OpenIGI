using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Ai.Stealth;

/// <summary>
/// One guard's modern mind: the ladder he climbs from unaware to suspicious, searching and fighting, and what he does on each
/// rung. <b>Not retail.</b>
/// </summary>
/// <remarks>
/// <para>
/// Unaware, he is his script's: his patrol, his idles, the level's own business for him. His eyes still fill a meter for each
/// human they sweep (<see cref="AwarenessMeter"/>). A meter past <see cref="StealthTuning.SuspicionThreshold"/>, or a noise,
/// takes him from his script: he stops and turns to it, walks to where it was and looks about, and gives himself back once
/// nothing more comes of it. A second thing noticed, a meter past <see cref="StealthTuning.SearchThreshold"/>, a loud shot or a
/// body has him search; a full meter, or being hit, has him fight. Out of sight of whom he fights for
/// <see cref="StealthTuning.LostContactTicks"/>, he searches from where he last saw them.
/// </para>
/// <para>
/// Only while he fights does the game hear that he sees the intruder (<see cref="Observe"/>), so the game's own ENEMYDETECTION,
/// its count of the times the player was spotted and a run's "spotted" rule all keep meaning "he knew it was you".
/// </para>
/// </remarks>
public sealed class GuardMind
{
    private readonly IStealthAgent _agent;
    private readonly StealthDirector _director;
    private readonly List<AwarenessMeter> _meters = [];

    // Where the step is about, when it began and how long it may last; and the tick he last noticed something.
    private Vector3d _focus;
    private int _stepTick;
    private int _stepTicks;
    private int _tierTick;
    private int _noticedTick = -1;
    private int _nextGlanceTick;
    private int _lastContactTick;
    private bool _ordered;

    // Whom he searches for, and the node he walks to: its index in his graph's search, and where it is.
    private int _searchSubject = StealthDirector.NoIntruder;
    private int _goalIndex = -1;
    private Vector3d _goal;

    // His part in a fight: the way he was given, by node id, and when he last moved or last saw his enemy.
    private readonly int[] _path = new int[64];
    private bool _roleDone;
    private int _movedTick = -1_000_000;
    private int _blindSince;

    // Whether he came after the level did -- a reinforcement -- and has yet to think: he joins whatever search the base is on.
    private bool _lateArrival;

    // The rung a save read him back onto, taken up on his next think, once the whole level has been read; and where.
    private StealthTier? _restoreTier;
    private Vector3d _restoreFocus;

    /// <summary>Initializes a new instance of the <see cref="GuardMind"/> class.</summary>
    /// <param name="agent">The guard.</param>
    /// <param name="director">The base.</param>
    internal GuardMind(IStealthAgent agent, StealthDirector director)
    {
        _agent = agent ?? throw new ArgumentNullException(nameof(agent));
        _director = director ?? throw new ArgumentNullException(nameof(director));
        _lateArrival = director.Tick > 0;
    }

    /// <summary>Gets or sets where he last checked in by radio from, in world units.</summary>
    internal Vector3d CheckInAt { get; set; }

    /// <summary>Gets or sets a value indicating whether he has checked in at all.</summary>
    internal bool CheckedIn { get; set; }

    /// <summary>Gets or sets a value indicating whether the base knows he is down: his body found, or his silence followed up.</summary>
    internal bool AccountedFor { get; set; }

    /// <summary>
    /// Gets how far his head is turned from where his body faces, radians, the way his eye is turned (<c>IGuardSenses.EyeTurn</c>):
    /// toward what he heard or glimpsed while he goes to see, swept from side to side while he looks about, and straight while
    /// he is unaware (his script's) or fighting (his aim's).
    /// </summary>
    public float HeadTurn { get; private set; }

    /// <summary>Gets his part in the fight his group is in.</summary>
    public SquadRole Role { get; private set; }

    /// <summary>Gets the tick he was given his part.</summary>
    public int RoleTick { get; private set; }

    /// <summary>Gets or sets the round of dealing that last gave him a part.</summary>
    internal int RoleRound { get; set; }

    /// <summary>Gets or sets where his flank takes him, by node index in his graph; -1 for none.</summary>
    internal int FlankGoal { get; set; } = -1;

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
        MayBound = false;
        FlankGoal = -1;
        _blindSince = tick;
    }

    /// <summary>Gets the tick he was last sent to the alarm, which he is not sent to again soon after.</summary>
    internal int AlarmTriedTick { get; private set; } = -1_000_000;

    /// <summary>Gets the guard.</summary>
    public IStealthAgent Agent => _agent;

    /// <summary>Gets how far onto an intruder he is.</summary>
    public StealthTier Tier { get; private set; }

    /// <summary>Gets the step he is on inside his tier.</summary>
    public StealthStep Step { get; private set; }

    /// <summary>Gets whom his attention is on: the human of his fullest meter, or of his fight; -1 for nobody.</summary>
    public int FocusHuman { get; private set; } = -1;

    /// <summary>Gets where his attention is, in world units: what he goes to see, or where he last saw whom he fights.</summary>
    public Vector3d Focus => _focus;

    /// <summary>Gets a value indicating whether the mind has him, his script none of him.</summary>
    public bool HoldsScript => Tier != StealthTier.Unaware;

    /// <summary>Gets a value indicating whether he is walking to a place his search chose, which the other searchers leave him.</summary>
    public bool HasSearchGoal => Tier == StealthTier.Searching && _goalIndex >= 0;

    /// <summary>Gets the place his search walks him to, in world units, while <see cref="HasSearchGoal"/>.</summary>
    public Vector3d SearchGoal => _goal;

    /// <summary>Gets whom he searches for: an intruder's id, or <see cref="StealthDirector.NoIntruder"/>.</summary>
    public int SearchSubject => _searchSubject;

    /// <summary>Gets why he is where he is, in a few words, for the debug display.</summary>
    public string Reason { get; private set; } = string.Empty;

    private StealthTuning Tuning => _director.Tuning;

    /// <summary>Gets his fullest meter, on whomever: how near he is to being sure of anyone.</summary>
    public float HighestAwareness
    {
        get
        {
            float most = 0f;
            foreach (AwarenessMeter meter in _meters)
            {
                most = Math.Max(most, meter.Value);
            }

            return most;
        }
    }

    /// <summary>Gets how sure he is of a human, nought to one.</summary>
    /// <param name="humanId">The human.</param>
    /// <returns>His meter on them, or nought.</returns>
    public float AwarenessOf(int humanId) => Find(humanId)?.Value ?? 0f;

    /// <summary>Gets his meter on a human, or <see langword="null"/>.</summary>
    /// <param name="humanId">The human.</param>
    /// <returns>The meter.</returns>
    public AwarenessMeter? Find(int humanId)
    {
        foreach (AwarenessMeter meter in _meters)
        {
            if (meter.HumanId == humanId)
            {
                return meter;
            }
        }

        return null;
    }

    /// <summary>Weighs one sweep of his eyes over a living enemy.</summary>
    /// <param name="sighting">What the sweep made of them.</param>
    /// <param name="tick">The tick.</param>
    /// <returns>Whether the game should take it that he sees them: only while he fights them, and sees them.</returns>
    public bool Observe(in StealthSighting sighting, int tick)
    {
        AwarenessMeter meter = MeterOf(sighting.HumanId);
        bool seen = meter.Observe(sighting, tick, Tuning, TierGainScale, _director.Heightened);
        if (seen && Tier == StealthTier.Combat && sighting.HumanId == FocusHuman)
        {
            _director.ReportSighting(sighting.HumanId, sighting.Feet, tick);
        }

        return seen && Tier == StealthTier.Combat;
    }

    /// <summary>Weighs something he heard or felt.</summary>
    /// <param name="stimulus">What.</param>
    /// <param name="tick">The tick.</param>
    /// <returns>Whether the mind took it: if not, the game hears it as it always does.</returns>
    public bool Hear(in StealthStimulus stimulus, int tick)
    {
        switch (stimulus.Kind)
        {
            case StealthStimulusKind.Damage:
            case StealthStimulusKind.NearMiss:
                if (Tier == StealthTier.Combat)
                {
                    // His fight reads its own hits and near misses for when to dodge.
                    return false;
                }

                // He knows roughly where it came from: one more look and he has them.
                MeterOf(stimulus.Source).Raise(Tuning.SearchingCombatThreshold, stimulus.Position, tick);
                if (stimulus.Kind == StealthStimulusKind.Damage)
                {
                    Fight(stimulus.Source, stimulus.Position, tick, "hit");
                }
                else
                {
                    Search(stimulus.Position, tick, "round cracked past", stimulus.Source, stimulus.Spread);
                }

                _director.Raise(BaseAlert.Alert);
                return true;

            case StealthStimulusKind.Gunshot:
            case StealthStimulusKind.Explosion:
                if (Tier < StealthTier.Searching)
                {
                    Search(stimulus.Position, tick, stimulus.Kind == StealthStimulusKind.Gunshot ? "heard a shot" : "heard an explosion", stimulus.Source, stimulus.Spread);
                }

                _director.Raise(BaseAlert.Alert);
                return true;

            case StealthStimulusKind.Alert:
                if (Tier < StealthTier.Searching)
                {
                    // The caller's fight is where the intruder was; somewhere about it.
                    Search(stimulus.Position, tick, "called to help", _director.LastIntruder, CalledSpread);
                }

                return true;

            default:
                Notice(stimulus.Position, tick, "heard something", stimulus.Source, stimulus.Spread);
                return true;
        }
    }

    /// <summary>
    /// Weighs a body of his own side he sees. One the base already knows of, or one hidden away, is nothing to him; a new one puts
    /// the base on alert and has him search about it -- and, if he has an alarm of his own, run to set it off first.
    /// </summary>
    /// <param name="guardId">Whose body.</param>
    /// <param name="at">Where it lies, in world units.</param>
    /// <param name="tick">The tick.</param>
    /// <returns>Whether it was news to the base.</returns>
    public bool FoundBody(int guardId, Vector3d at, int tick)
    {
        if (!_director.ReportBody(guardId, at))
        {
            return false;
        }

        _director.Raise(BaseAlert.Alert);
        if (Tier < StealthTier.Searching)
        {
            // Whoever did it may be anywhere near.
            Search(at, tick, "found a body", _director.LastIntruder, BodySpread);
        }

        if (Tier == StealthTier.Searching && _agent.CanRaiseAlarm)
        {
            _director.CallAlarm(this, at, tick, himself: true);
        }

        return true;
    }

    /// <summary>Has him go and see why a guard did not answer the radio: to where that guard was last heard from.</summary>
    /// <param name="at">Where, in world units.</param>
    /// <param name="tick">The tick.</param>
    /// <param name="why">Why, for the debug display.</param>
    /// <returns>Whether he went: only an unaware guard his script can spare does.</returns>
    public bool CheckOn(Vector3d at, int tick, string why)
    {
        if (Tier != StealthTier.Unaware || !_agent.CanBeTakenOver)
        {
            return false;
        }

        _searchSubject = StealthDirector.NoIntruder;
        Enter(StealthTier.Suspicious, StealthStep.Approach, at, tick, why);
        return true;
    }

    /// <summary>Sends him to set off his alarm, and to search from <paramref name="at"/> once it sounds.</summary>
    /// <param name="at">Where the trouble is, in world units.</param>
    /// <param name="tick">The tick.</param>
    internal void RunToAlarm(Vector3d at, int tick)
    {
        AlarmTriedTick = tick;
        if (Tier == StealthTier.Combat)
        {
            _searchSubject = FocusHuman;
        }

        Enter(StealthTier.Searching, StealthStep.RaiseAlarm, at, tick, "running to the alarm");
    }

    /// <summary>Thinks for one tick: the meters let go, the rung is climbed or left, and the step on it is taken.</summary>
    /// <param name="tick">The tick.</param>
    public void Think(int tick)
    {
        if (_restoreTier is { } restored)
        {
            _restoreTier = null;
            Enter(restored, StealthStep.Approach, _restoreFocus, tick, "after a load");
        }

        if (_lateArrival)
        {
            // A reinforcement sent in while the alarm sounds goes straight to where the intruder was last known.
            _lateArrival = false;
            if (_director.Alert == BaseAlert.Alarm && _director.TryLastKnown(_director.LastIntruder, out Vector3d known, out _))
            {
                Search(known, tick, "sent to the search", _director.LastIntruder, CalledSpread);
            }
        }

        bool searching = Tier == StealthTier.Searching;
        AwarenessMeter? top = null;
        foreach (AwarenessMeter meter in _meters)
        {
            meter.Fade(tick, Tuning, searching);
            if (meter.Alive && (top is null || meter.Value > top.Value))
            {
                top = meter;
            }
        }

        switch (Tier)
        {
            case StealthTier.Unaware:
                if (top is { Full: true })
                {
                    Fight(top.HumanId, top.LastSeenAt, tick, "saw an enemy");
                }
                else if (top is not null && top.SeenNow && top.Value >= Tuning.SuspicionThreshold)
                {
                    Notice(top.LastSeenAt, tick, "glimpsed someone", top.HumanId, spread: 0.0);
                }

                break;

            case StealthTier.Suspicious:
                if (top is { Full: true })
                {
                    Fight(top.HumanId, top.LastSeenAt, tick, "made them out");
                }
                else if (top is not null && top.SeenNow && top.Value >= Tuning.SearchThreshold)
                {
                    Search(top.LastSeenAt, tick, "sure someone is here", top.HumanId, spread: 0.0);
                }
                else
                {
                    if (top is { SeenNow: true } && top.Value >= Tuning.SuspicionThreshold)
                    {
                        // Still glimpsing them: what he goes to see moves with them.
                        _focus = top.LastSeenAt;
                    }

                    Investigate(tick, run: false);
                }

                break;

            case StealthTier.Searching:
                if (top is { SeenNow: true } && top.Value >= Tuning.SearchingCombatThreshold)
                {
                    Fight(top.HumanId, top.LastSeenAt, tick, "spotted while searching");
                }
                else if (tick - _tierTick > (_director.Alert == BaseAlert.Alarm ? Tuning.AlarmSearchTicks : Tuning.SearchTicks))
                {
                    StandDown(tick, "search over");
                }
                else
                {
                    Hunt(tick);
                }

                break;

            case StealthTier.Combat:
                ThinkInCombat(tick);
                break;
        }

        TurnHead(tick);
    }

    // Turns his head toward where it should be, no faster than a head turns.
    private void TurnHead(int tick)
    {
        float want = 0f;
        if (_agent.Alive && Tier is StealthTier.Suspicious or StealthTier.Searching)
        {
            if (Step is StealthStep.LookAround or StealthStep.Sweep or StealthStep.StandDown)
            {
                // Side to side, each guard to his own beat.
                int phase = (tick + (_agent.Id * 37)) % Tuning.HeadSweepTicks;
                want = Tuning.HeadSweep * (float)SimMath.Sin(phase * (2.0 * Math.PI) / Tuning.HeadSweepTicks);
            }
            else
            {
                want = Glance(_focus);
            }
        }

        float step = Math.Clamp(want - HeadTurn, -Tuning.HeadTurnPerTick, Tuning.HeadTurnPerTick);
        HeadTurn += step;
    }

    // How far, the way his eye turns, a point is off where he faces, no farther than a glance goes. Positive is to his right:
    // the eye turns clockwise seen from above (Igi1HumanAi.TurnedBy's RotationZ of the turn negated).
    private float Glance(Vector3d at)
    {
        Vector3d feet = _agent.Feet;
        Vector3d forward = _agent.Forward;
        double dx = at.X - feet.X, dy = at.Y - feet.Y;
        if ((dx * dx) + (dy * dy) < 1.0)
        {
            return 0f;
        }

        double ahead = (dx * forward.X) + (dy * forward.Y);
        double right = (dx * forward.Y) - (dy * forward.X);
        return Math.Clamp((float)SimMath.Atan2(right, ahead), -Tuning.HeadGlanceLimit, Tuning.HeadGlanceLimit);
    }

    // Ticks the fight: keeps it installed while he has them, and turns it into a search once they are lost.
    private void ThinkInCombat(int tick)
    {
        AwarenessMeter? meter = Find(FocusHuman);
        if (meter is { SeenNow: true })
        {
            _lastContactTick = tick;
            _focus = meter.LastSeenAt;
            Step = StealthStep.Engage;
            if (!_agent.Fighting)
            {
                _agent.Engage(FocusHuman);
            }

            Maneuver(tick, seen: true);
            return;
        }

        Step = StealthStep.LostContact;
        Maneuver(tick, seen: false);

        // Contact is the base's: while another guard still sees or hears whom he fights, or he walks the way his part gave him,
        // he is not lost -- a flanker out of sight behind a wall is where he was sent.
        if (_director.TryLastKnown(FocusHuman, out _, out int heard) && heard > _lastContactTick)
        {
            _lastContactTick = heard;
        }

        if (_agent.Moving)
        {
            _lastContactTick = tick;
        }

        if (tick - _lastContactTick > Tuning.LostContactTicks)
        {
            Vector3d from = _director.TryLastKnown(FocusHuman, out Vector3d known, out _) ? known : _focus;
            _searchSubject = FocusHuman;
            Enter(StealthTier.Searching, StealthStep.Approach, from, tick, "lost contact");
        }
    }

    // Plays his part in the group's fight: where to go, if anywhere, now that he is not walking.
    private void Maneuver(int tick, bool seen)
    {
        HasMoveGoal = HasMoveGoal && _agent.Moving;
        if (seen)
        {
            _blindSince = tick;
        }

        if (_agent.Moving || Role == SquadRole.None)
        {
            return;
        }

        Vector3d threat = _director.TryLastKnown(FocusHuman, out Vector3d known, out _) ? known : _focus;
        switch (Role)
        {
            case SquadRole.Retreat:
                if (!_roleDone)
                {
                    _roleDone = true;
                    Go(_director.ChoosePosition(this, threat, SquadRole.Retreat), null, tick);
                }

                break;

            case SquadRole.Flank:
                if (!_roleDone)
                {
                    _roleDone = true;
                    Go(FlankGoal, threat, tick);
                }

                break;

            case SquadRole.Grenade:
                if (!_roleDone)
                {
                    _roleDone = true;
                    _agent.ThrowGrenade();
                }

                break;

            case SquadRole.Advance:
                if (MayBound)
                {
                    // Close enough already, he holds where he is and lets the next move.
                    MayBound = false;
                    if (Vector3d.Distance(_agent.Feet, threat) > Tuning.AdvanceRange)
                    {
                        Go(_director.ChoosePosition(this, threat, SquadRole.Advance), null, tick);
                    }
                }

                break;

            case SquadRole.Suppress:
                if (tick - _blindSince > Tuning.BlindTicks && tick - _movedTick > Tuning.BlindTicks)
                {
                    _blindSince = tick;
                    Go(_director.ChoosePosition(this, threat, SquadRole.Suppress), null, tick);
                }

                break;

            default:
                break;
        }
    }

    // Walks him to a node of his graph, round an enemy's sight if one is given.
    private void Go(int goal, Vector3d? unseenBy, int tick)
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
            _movedTick = tick;
            Reason = Role switch
            {
                SquadRole.Flank => "flanking",
                SquadRole.Retreat => "falling back",
                SquadRole.Advance => "closing in",
                _ => "moving to see him",
            };
        }
    }

    // Walks (or runs) to the focus, then looks about it, then stands down.
    private void Investigate(int tick, bool run)
    {
        switch (Step)
        {
            case StealthStep.Notice:
                if (!_ordered)
                {
                    _agent.LookAt(_focus, (float)Tuning.NoticeTicks / StealthTuning.TicksPerSecond);
                    _ordered = true;
                }

                if (tick - _stepTick >= Tuning.NoticeTicks)
                {
                    SetStep(StealthStep.Approach, tick);
                }

                break;

            case StealthStep.Approach:
                if (!_ordered)
                {
                    _agent.MoveTo(_focus, run);
                    _ordered = true;
                }

                if ((_agent.Arrived && tick > _stepTick) || tick - _stepTick > Tuning.ApproachTimeoutTicks)
                {
                    SetStep(StealthStep.LookAround, tick);
                    _stepTicks = Tuning.LookAroundMinTicks
                        + _agent.NextRandom(Math.Max(1, Tuning.LookAroundMaxTicks - Tuning.LookAroundMinTicks));
                    _nextGlanceTick = tick;
                }

                break;

            case StealthStep.LookAround:
                Glance(tick);
                if (Tier == StealthTier.Suspicious && tick - _stepTick > _stepTicks)
                {
                    StandDown(tick, "nothing there");
                }

                break;

            default:
                SetStep(StealthStep.Approach, tick);
                break;
        }
    }

    // A searcher: to where the intruder was last known (the rally), then from one likely place to the next, looking about at each
    // and clearing what he sees, until the belief is searched out or his time is up.
    private void Hunt(int tick)
    {
        if (Step == StealthStep.RaiseAlarm)
        {
            RunToAlarm(tick);
            return;
        }

        OccupancyMap? map = _agent.SearchGraph is { } graph ? _director.MapFor(_searchSubject, graph, tick) : null;
        if (map is not null)
        {
            _director.Look(_agent, map, tick, HeadTurn);
            if (map.Exhausted && tick - _tierTick >= Tuning.SearchLeastTicks)
            {
                StandDown(tick, "searched everywhere");
                return;
            }
        }

        switch (Step)
        {
            case StealthStep.Approach:
            case StealthStep.Sweep:
                bool rally = Step == StealthStep.Approach;
                if (!_ordered)
                {
                    _agent.MoveTo(rally ? _focus : _goal, run: rally || _director.Alert == BaseAlert.Alarm);
                    _ordered = true;
                }

                // A goal he has seen on his way is cleared: no need to walk the rest.
                bool seenOnTheWay = !rally && map is not null && _goalIndex >= 0 && _goalIndex < map.Graph.Count && map[_goalIndex] == 0f
                    && SearchGraph.Spread(_agent.Feet, _goal) > Tuning.SearchClearNear;
                if (seenOnTheWay)
                {
                    NextGoal(map!, tick);
                }
                else if ((_agent.Arrived && tick > _stepTick) || tick - _stepTick > Tuning.ApproachTimeoutTicks)
                {
                    SetStep(StealthStep.LookAround, tick);
                    _stepTicks = Tuning.SearchLookMinTicks
                        + _agent.NextRandom(Math.Max(1, Tuning.SearchLookMaxTicks - Tuning.SearchLookMinTicks));
                    _nextGlanceTick = tick;
                }

                break;

            case StealthStep.LookAround:
                Glance(tick);
                if (tick - _stepTick > _stepTicks)
                {
                    if (map is not null)
                    {
                        NextGoal(map, tick);
                    }
                    else if (tick - _tierTick > Tuning.LookAroundMaxTicks)
                    {
                        // No graph to search over: he looks about where he was sent, and gives up.
                        StandDown(tick, "nothing found");
                    }
                }

                break;

            default:
                SetStep(StealthStep.Approach, tick);
                break;
        }
    }

    // On his way to the alarm: done once it sounds, his run ends, or he has been too long about it; then he searches.
    private void RunToAlarm(int tick)
    {
        if (!_ordered)
        {
            _ordered = true;
            _agent.TakeOver();
            if (!_agent.RaiseAlarm(run: true))
            {
                SetStep(StealthStep.Approach, tick);
            }

            return;
        }

        if (_agent.AlarmSounding || (tick - _stepTick > 1 && !_agent.RaisingAlarm) || tick - _stepTick > Tuning.AlarmRunTicks)
        {
            Reason = _agent.AlarmSounding ? "raised the alarm" : "could not raise the alarm";
            _agent.TakeOver();
            SetStep(StealthStep.Approach, tick);
        }
    }

    // Picks the next place to search, or stands down with none left worth a walk.
    private void NextGoal(OccupancyMap map, int tick)
    {
        _goalIndex = -1;
        int goal = _director.NextGoal(_agent, map);
        if (goal < 0)
        {
            StandDown(tick, "nowhere left to look");
            return;
        }

        _goalIndex = goal;
        _goal = map.Graph.Position(goal);
        SetStep(StealthStep.Sweep, tick);
    }

    // A glance somewhere about the place, two to three seconds each.
    private void Glance(int tick)
    {
        if (tick < _nextGlanceTick)
        {
            return;
        }

        double angle = _agent.NextRandom(360) * (Math.PI / 180.0);
        (double sin, double cos) = SimMath.SinCos(angle);
        Vector3d feet = _agent.Feet;
        const double Reach = 8.0 * StealthTuning.Metre;
        _agent.LookAt(new Vector3d(feet.X + (cos * Reach), feet.Y + (sin * Reach), feet.Z), 1.5f);
        _nextGlanceTick = tick + (2 * StealthTuning.TicksPerSecond) + _agent.NextRandom(StealthTuning.TicksPerSecond);
    }

    // Something caught his attention: suspicion, or more if it is the second thing in a while.
    private void Notice(Vector3d at, int tick, string why, int subject, double spread)
    {
        bool again = _noticedTick >= 0 && tick - _noticedTick <= Tuning.SecondStimulusTicks;
        _noticedTick = tick;
        switch (Tier)
        {
            case StealthTier.Unaware:
                if (_agent.CanBeTakenOver)
                {
                    Enter(StealthTier.Suspicious, StealthStep.Notice, at, tick, why);
                }

                break;

            case StealthTier.Suspicious:
                if (again && tick - _tierTick > Tuning.NoticeTicks)
                {
                    Search(at, tick, why + ", again", subject, spread);
                }
                else
                {
                    _focus = at;
                }

                break;

            case StealthTier.Searching:
                // A searcher goes to whatever he hears next, and the base's belief is laid afresh about it.
                _director.Inform(subject, at, tick, spread);
                _searchSubject = subject;
                _focus = at;
                _goalIndex = -1;
                SetStep(StealthStep.Approach, tick);
                break;

            default:
                break;
        }
    }

    // He knows someone is here: he searches, unless he fights already. The base learns of it, and its belief is laid about it.
    private void Search(Vector3d at, int tick, string why, int subject, double spread)
    {
        _noticedTick = tick;
        if (Tier == StealthTier.Combat)
        {
            return;
        }

        _director.Inform(subject, at, tick, spread);
        _searchSubject = subject;
        if (Tier == StealthTier.Searching)
        {
            _focus = at;
            _goalIndex = -1;
            SetStep(StealthStep.Approach, tick);
            Reason = why;
            return;
        }

        Enter(StealthTier.Searching, StealthStep.Approach, at, tick, why);
    }

    // He fights a human.
    private void Fight(int humanId, Vector3d at, int tick, string why)
    {
        _director.Raise(BaseAlert.Alarm);
        _director.ReportSighting(humanId, at, tick);
        if (Tier == StealthTier.Combat && humanId == FocusHuman)
        {
            return;
        }

        FocusHuman = humanId;
        _lastContactTick = tick;
        Enter(StealthTier.Combat, StealthStep.Engage, at, tick, why);
        _agent.Engage(humanId);
    }

    // Gives him back to his script.
    private void StandDown(int tick, string why)
    {
        Step = StealthStep.StandDown;
        Tier = StealthTier.Unaware;
        _tierTick = tick;
        Reason = why;
        FocusHuman = -1;
        _goalIndex = -1;
        _agent.HandBack();
        Step = StealthStep.Scripted;
    }

    private void Enter(StealthTier tier, StealthStep step, Vector3d focus, int tick, string why)
    {
        // Taking him from his script, or from a fight he is leaving for a search: either way what he was doing is dropped.
        if (Tier == StealthTier.Unaware || (Tier == StealthTier.Combat && tier != StealthTier.Combat))
        {
            _agent.TakeOver();
        }

        Tier = tier;
        _tierTick = tick;
        _focus = focus;
        _goalIndex = -1;
        Reason = why;
        SetStep(step, tick);
    }

    private void SetStep(StealthStep step, int tick)
    {
        Step = step;
        _stepTick = tick;
        _ordered = false;
    }

    // How far about a call for help, and about a body, whoever caused it may be.
    private const double CalledSpread = 8.0 * StealthTuning.Metre;
    private const double BodySpread = 12.0 * StealthTuning.Metre;

    /// <summary>
    /// Keeps a guard's mind in a save game, or reads it back onto him: his rung, whom and what his attention is on, where he last
    /// checked in, and each meter. A fight is not kept -- his gun and his orders start afresh -- so a guard saved fighting, or
    /// searching, is read back searching from where his attention was; a suspicious one goes to look again.
    /// </summary>
    /// <param name="exchange">The save being written or read.</param>
    /// <param name="mind">His mind; <see langword="null"/> to read past one the level no longer has.</param>
    /// <param name="now">The level's tick.</param>
    internal static void Exchange(Saves.StateExchange exchange, GuardMind? mind, int now)
    {
        // One read back and not yet thought is written as it was read.
        StealthTier tier = (StealthTier)exchange.Int((int)(mind?._restoreTier ?? mind?.Tier ?? StealthTier.Unaware));
        int focusHuman = exchange.Int(mind?.FocusHuman ?? -1);
        int subject = exchange.Int(mind?._searchSubject ?? StealthDirector.NoIntruder);
        Vector3d focus = exchange.Position(mind is { _restoreTier: not null } ? mind._restoreFocus : mind?._focus ?? default);
        Vector3d checkInAt = exchange.Position(mind?.CheckInAt ?? default);
        bool checkedIn = exchange.Bool(mind?.CheckedIn ?? false);
        bool accountedFor = exchange.Bool(mind?.AccountedFor ?? false);
        int meters = exchange.Int(mind?._meters.Count ?? 0);
        for (int i = 0; i < meters; i++)
        {
            AwarenessMeter? meter = exchange.IsReading ? null : mind!._meters[i];
            int humanId = exchange.Int(meter?.HumanId ?? 0);
            float value = exchange.Real(meter?.Value ?? 0f);
            Vector3d seenAt = exchange.Position(meter?.LastSeenAt ?? default);
            int seenAge = exchange.Int(meter is { LastSeenTick: >= 0 } ? now - meter.LastSeenTick : -1);
            if (exchange.IsReading && mind is not null)
            {
                // Read back short of sure: he must see them again to fight them.
                mind.MeterOf(humanId).Restore(Math.Min(value, 0.95f), seenAt, seenAge >= 0 ? now - seenAge : -1);
            }
        }

        if (!exchange.IsReading || mind is null)
        {
            return;
        }

        mind.CheckInAt = checkInAt;
        mind.CheckedIn = checkedIn;
        mind.AccountedFor = accountedFor;
        mind._lateArrival = false;
        mind.FocusHuman = tier == StealthTier.Combat ? -1 : focusHuman;
        mind._searchSubject = tier == StealthTier.Combat ? focusHuman : subject;
        mind._restoreFocus = focus;
        mind._restoreTier = tier switch
        {
            StealthTier.Suspicious => StealthTier.Suspicious,
            StealthTier.Searching or StealthTier.Combat => StealthTier.Searching,
            _ => null,
        };
    }

    private AwarenessMeter MeterOf(int humanId)
    {
        if (Find(humanId) is { } found)
        {
            return found;
        }

        AwarenessMeter made = new(humanId);
        _meters.Add(made);
        return made;
    }

    private float TierGainScale => Tier switch
    {
        StealthTier.Suspicious => Tuning.SuspiciousGainScale,
        StealthTier.Searching or StealthTier.Combat => Tuning.SearchingGainScale,
        _ => 1f,
    };
}
