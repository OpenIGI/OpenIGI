using OpenIGI.Core.Numerics;
using OpenIGI.Game.Animation;

namespace OpenIGI.Game.Ai.Stealth;

/// <summary>
/// One guard's modern mind: the ladder he climbs from unaware to suspicious, searching and fighting, and what he does on each
/// rung. <b>Not retail.</b>
/// </summary>
/// <remarks>
/// <para>
/// Unaware, he is his script's: his patrol, his idles, the level's own business for him. His eyes still fill a meter for each
/// human they sweep (<see cref="AwarenessMeter"/>). Someone lost from his sight past <see cref="StealthTuning.HalfSeenThreshold"/>,
/// or a noise, takes him from his script: he stops and turns to it, walks to where it was and looks about, and gives himself back
/// once nothing more comes of it. A second thing noticed, a loud shot or a
/// body has him search; a full meter, or being hit, has him fight. Out of sight of whom he fights for
/// <see cref="StealthTuning.LostContactTicks"/>, he searches from where he last saw them.
/// </para>
/// <para>
/// Only while he fights does the game hear that he sees the intruder (<see cref="Observe"/>), so the game's own ENEMYDETECTION,
/// its count of the times the player was spotted and a run's "spotted" rule all keep meaning "he knew it was you".
/// </para>
/// </remarks>
public sealed partial class GuardMind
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

    // Where he was last sent to see, and when.
    private Vector3d _sentTo;
    private int _sentTick;

    // Whom he searches for, and the node he walks to: its index in his graph's search, and where it is.
    private int _searchSubject = StealthDirector.NoIntruder;
    private int _goalIndex = -1;
    private Vector3d _goal;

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
        Peek = new CoverPeek(director.Tuning);
        _suppression = new Suppression(director.Tuning);
    }

    /// <summary>Gets or sets where he last checked in by radio from, in world units.</summary>
    internal Vector3d CheckInAt { get; set; }

    /// <summary>Gets or sets a value indicating whether he has checked in at all.</summary>
    internal bool CheckedIn { get; set; }

    /// <summary>Gets or sets a value indicating whether the base knows he is down: his body found, or his silence followed up.</summary>
    internal bool AccountedFor { get; set; }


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

    /// <summary>Gets when the weapon should be raised for the most apparent close threat.</summary>
    public int? RaiseWeaponBy { get; private set; }

    /// <summary>Weighs one sweep of his eyes over a living enemy.</summary>
    /// <param name="sighting">What the sweep made of them.</param>
    /// <param name="tick">The tick.</param>
    /// <returns>Whether the game should take it that he sees them: only while he fights them, and sees them.</returns>
    public bool Observe(in StealthSighting sighting, int tick)
    {
        AwarenessMeter meter = MeterOf(sighting.HumanId);
        var response = Tuning.CloseResponse;
        int ticks = HurtBy == sighting.HumanId && HurtWithin(tick, StealthTuning.TicksPerSecond)
            ? response.Hit
            : Tier switch
            {
                StealthTier.Unaware => response.Calm,
                StealthTier.Combat => response.Combat,
                _ => response.Suspicious,
            };
        bool seen = meter.Observe(sighting, tick, Tuning, SightNow, _director.Heightened,
            sighting.Unwatched ? Tuning.UnwatchedTimeScale : 1f, ticks);
        if (seen && Tier == StealthTier.Combat && sighting.HumanId == FocusHuman && !KeepsItToHimself)
        {
            _director.ReportSighting(sighting.HumanId, sighting.Feet, tick);
        }

        return seen && Tier == StealthTier.Combat;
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

        AcceptCheck(tick);
        bool searching = Tier == StealthTier.Searching;
        AwarenessMeter? top = null;
        foreach (AwarenessMeter meter in _meters)
        {
            meter.Fade(tick, Tuning, searching);
            if (meter.Alive && (top is null || meter.Value > top.Value
                || (meter.Value == top.Value && meter.SeenNow && !top.SeenNow)))
            {
                top = meter;
            }
        }

        RaiseWeaponBy = top is { SeenNow: true } ? top.ReadyTick : null;
        WeighSight(top);
        Carry(tick);
        CarryTorch(tick);
        PassOn(tick);

        // A live grenade by him comes before anything else.
        if (Escape(tick))
        {
            Peek.Leave(tick);
            TurnHead(tick);
            return;
        }

        switch (Tier)
        {
            case StealthTier.Unaware:
                if (top is { Full: true })
                {
                    Detect(top, tick, "saw an enemy");
                }
                else if (SawSomething(top, tick))
                {
                    React(ReactionKind.Small, top!.LastSeenAt, tick);
                    // Give a glimpse time to reappear between sight sweeps before
                    // the first waypoint takes the guard's eyes off the place.
                    Notice(top.LastSeenAt, tick, "saw something there", top.HumanId, spread: 0.0,
                        CalmErrand with { NoticeTicks = Math.Max(Tuning.NoticeTicks, Tuning.HoldTicks) });
                }

                break;

            case StealthTier.Suspicious:
                if (Step == StealthStep.Surprised)
                {
                    StaySurprised(top, tick);
                }
                else if (top is { Full: true })
                {
                    Detect(top, tick, "made them out");
                }
                else if (SawSomething(top, tick))
                {
                    Notice(top!.LastSeenAt, tick, "saw something there", top.HumanId, spread: 0.0);
                }
                else if (Step == StealthStep.Assist)
                {
                    AssistFriend(tick);
                }
                else if (top is { SeenNow: true } && top.Value >= Tuning.HalfSeenThreshold)
                {
                    // Finish identifying the person in view. Starting an approach or a
                    // random glance now can turn the eyes away just before recognition.
                    if (Step != StealthStep.Notice || SearchGraph.Spread(_focus, top.LastSeenAt) > Tuning.RefocusDistance)
                    {
                        _agent.Halt();
                        SetStep(StealthStep.Notice, tick);
                        _leadTick = _leadUntil = int.MinValue;
                    }

                    _focus = top.LastSeenAt;
                    _stepTick = tick;
                    Investigate(tick, run: false);
                }
                else
                {
                    Investigate(tick, run: false);
                }

                break;

            case StealthTier.Searching:
                if (top is { SeenNow: true, Full: true })
                {
                    // One who has fought already, and finds his enemy again, lets fly before he aims.
                    bool keyedUp = _fought;
                    Fight(top.HumanId, top.LastSeenAt, tick, "spotted while searching");
                    if (keyedUp)
                    {
                        _agent.Spray(Tuning.SprayTicks);
                    }
                }
                else if (SawSomething(top, tick))
                {
                    Notice(top!.LastSeenAt, tick, "saw something there", top.HumanId, spread: 0.0);
                }
                else if (tick - _tierTick > SearchLength)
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

        // Out of a fight he stands out of cover; in one, crouched in the open with his head down, he is up once it is over.
        if (Tier != StealthTier.Combat || (Peek.Ducking && !Peek.Held(tick)))
        {
            Peek.Leave(tick);
        }

        TurnHead(tick);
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

                if (tick - _stepTick >= _errand.NoticeTicks)
                {
                    SetStep(StealthStep.Approach, tick);
                }

                break;

            case StealthStep.Approach:
                GoToFocus(run || _errand.Run, tick);
                if (StopsShort(tick) || (_agent.Arrived && tick > _stepTick) || tick - _stepTick > Tuning.ApproachTimeoutTicks)
                {
                    SetStep(StealthStep.LookAround, tick);
                    _stepTicks = _errand.LookAboutTicks > 0
                        ? _errand.LookAboutTicks
                        : Tuning.LookAroundMinTicks + _agent.NextRandom(Math.Max(1, Tuning.LookAroundMaxTicks - Tuning.LookAroundMinTicks));
                    _nextGlanceTick = tick;
                }

                break;

            case StealthStep.LookAround:
                if (Tier == StealthTier.Suspicious && tick - _stepTick > _stepTicks)
                {
                    // Nothing there: he shakes his head over it, and goes back to what he was about.
                    if (ShakesHead(tick))
                    {
                        StandDown(tick, "nothing there");
                    }

                    break;
                }

                Glance(tick);
                break;

            default:
                SetStep(StealthStep.Approach, tick);
                break;
        }
    }

    // Whether, on his way to look into something, he is as near it as he goes and sees the place: he stops there, short of it.
    private bool StopsShort(int tick)
    {
        if (_errand.StopDistance <= 0.0 || tick <= _stepTick || Flat(_agent.Feet, _focus) > _errand.StopDistance)
        {
            return false;
        }

        Vector3d eye = new(0.0, 0.0, Tuning.SearchEyeHeight);
        if (!_agent.CanSee(_agent.Feet + eye, _focus + eye))
        {
            return false;
        }

        // He was sent no farther, so nothing turned him its way: he turns to the place he came to look at.
        _agent.Halt();
        _agent.LookAt(_focus, (float)Tuning.NoticeTicks / StealthTuning.TicksPerSecond);
        return true;
    }

    // Sends him to his focus, and on to where it is now once it has moved on far enough from where he was sent -- at most once a
    // second, so a focus that follows someone he keeps glimpsing does not have him start a fresh walk every tick.
    private void GoToFocus(bool run, int tick)
    {
        bool moved = SearchGraph.Spread(_sentTo, _focus) > Tuning.RefocusDistance && tick - _sentTick >= StealthTuning.TicksPerSecond;
        if (!_ordered || moved)
        {
            _agent.MoveTo(_focus, run);
            _ordered = true;
            _sentTo = _focus;
            _sentTick = tick;
        }
    }

    // A searcher: to where the intruder was last known (the rally), then from one likely place to the next, looking about at each
    // and clearing what he sees, until the belief is searched out or his time is up.
    private void Hunt(int tick)
    {
        if (Rooted(tick))
        {
            return;
        }

        if (Step == StealthStep.RaiseAlarm)
        {
            RunToAlarm(tick);
            return;
        }

        if (_checking >= 0)
        {
            SeeToBody(tick);
            return;
        }

        if (WaitsToStart(tick))
        {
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
                if (rally && !_charging && _director.RallyIsAnothers(this, _focus))
                {
                    LeaveRallyToAnother(map, tick);
                    break;
                }

                if (rally)
                {
                    bool runs = RunsToFocus();
                    GoToFocus(runs, tick);
                    if (!runs)
                    {
                        WatchHisBack(_focus, tick);
                    }
                }
                else if (!_ordered)
                {
                    _agent.MoveTo(_goal, run: _spreadRun || _director.Alert == BaseAlert.Alarm);
                    _ordered = true;
                }
                else
                {
                    WatchHisBack(_goal, tick);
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

            case StealthStep.Hold:
                HoldForCheck(map, tick);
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
        _spreadRun = false;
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


    // Something caught his attention: suspicion, or more if it is the second thing in a while.
    private void Notice(Vector3d at, int tick, string why, int subject, double spread, Errand? errand = null)
    {
        bool again = _noticedTick >= 0 && tick - _noticedTick <= Tuning.SecondStimulusTicks;
        _noticedTick = tick;
        switch (Tier)
        {
            case StealthTier.Unaware:
                SendToLook(at, tick, why, errand);
                break;

            case StealthTier.Suspicious:
                if (again && tick - _tierTick > Tuning.NoticeTicks)
                {
                    Search(at, tick, why + ", again", subject, spread);
                }
                else
                {
                    // More of what his friend is looking into leaves him helping; something of his own to see, he leaves his friend
                    // and goes to see it.
                    if (Assisting is { Investigating: true } friend && SearchGraph.Spread(friend.Focus, at) < Tuning.InvestigateShareRadius)
                    {
                        break;
                    }

                    _focus = at;
                    _errand = errand ?? CalmErrand;
                    if (Step == StealthStep.Assist)
                    {
                        _friend = null;
                        SetStep(StealthStep.Notice, tick);
                    }
                }

                break;

            case StealthTier.Searching:
                Refocus(at, tick, why, subject, spread, inform: true);
                break;

            default:
                break;
        }
    }

    // He knows someone is here: he searches, unless he fights already. The base learns of it, and its belief is laid about it.
    // With inform false he goes on what the base already knows of the subject, and tells it nothing new.
    private void Search(Vector3d at, int tick, string why, int subject, double spread, bool inform = true, bool run = true)
    {
        _noticedTick = tick;
        if (Tier == StealthTier.Combat)
        {
            return;
        }

        _searchRun = run;

        if (Tier == StealthTier.Searching)
        {
            Refocus(at, tick, why, subject, spread, inform);
            return;
        }

        if (inform)
        {
            _director.Inform(subject, at, tick, spread);
        }

        _searchSubject = subject;
        Enter(StealthTier.Searching, StealthStep.Approach, at, tick, why);
    }

    // A searcher goes to whatever he hears next, and the base's belief is laid afresh about it: already on his way to about there,
    // he goes on; on his run to the alarm, he runs on, and searches from there after.
    private void Refocus(Vector3d at, int tick, string why, int subject, double spread, bool inform)
    {
        if (inform)
        {
            _director.Inform(subject, at, tick, spread);
        }

        bool same = SearchGraph.Spread(_focus, at) <= Tuning.RefocusDistance;
        _searchSubject = subject;
        _focus = at;
        _checking = -1;
        if (Step == StealthStep.RaiseAlarm || (Step == StealthStep.Approach && same))
        {
            return;
        }

        _goalIndex = -1;
        Reason = why;
        SetStep(StealthStep.Approach, tick);
    }

    // He fights a human.
    private void Fight(int humanId, Vector3d at, int tick, string why)
    {
        _fought = true;
        TakeOn(humanId, at, tick);
        if (Tier == StealthTier.Combat && humanId == FocusHuman)
        {
            return;
        }

        SetRole(SquadRole.None, tick);
        _coverWeighed = false;
        _blockedSince = -1;
        _relocated = false;
        _blindSince = tick;
        _leadUntil = int.MinValue;
        FocusHuman = humanId;
        _lastContactTick = tick;
        _sawFoeTick = -1;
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
        _friend = null;
        _checking = -1;
        _agent.HandBack();
        Step = StealthStep.Scripted;
    }

    private void Enter(StealthTier tier, StealthStep step, Vector3d focus, int tick, string why)
    {
        // Entering combat cancels an investigation or a previous target's route and burst. Leaving
        // combat, his script or an alarm run also drops the old orders.
        if (Tier is StealthTier.Unaware or StealthTier.Combat || tier == StealthTier.Combat
            || (Step == StealthStep.RaiseAlarm && step != StealthStep.RaiseAlarm))
        {
            _agent.TakeOver();
            HasMoveGoal = false;
        }

        Tier = tier;
        _tierTick = tick;
        _focus = focus;
        _charging = false;
        _chargeWalks = false;
        _checking = -1;
        _searchTicks = 0;
        _startTick = int.MinValue;
        _joining = false;
        _errand = CalmErrand;
        _goalIndex = -1;
        _friend = null;
        Reason = why;
        SetStep(step, tick);
    }

    private void SetStep(StealthStep step, int tick)
    {
        Step = step;
        _stepTick = tick;
        _ordered = false;
        _shakeTick = int.MinValue;
        EndWalk();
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
        mind._fought = tier == StealthTier.Combat;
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
}
