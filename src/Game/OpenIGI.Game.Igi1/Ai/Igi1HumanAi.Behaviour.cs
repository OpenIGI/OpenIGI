using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Ai;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Player;

namespace OpenIGI.Game.Igi1.Ai;

/// <content>
/// The behaviours mods attach to the guard (<see cref="IGuardBehaviour"/>), and the operations <see cref="GuardControl"/> hands
/// them. With none attached nothing below is called, and none of the operations changes what the game's own code does.
/// <b>Not retail.</b>
/// </content>
public sealed partial class Igi1HumanAi
{
    private GuardBehaviourSet? _behaviours;
    private GuardControl? _control;

    // What the tick was offered: the humans themselves, or by reference (then read from what he tracks, on the first ask).
    private IReadOnlyList<AiDetectionCandidate> _offeredCandidates = [];
    private bool _offeredByReference;
    private readonly List<AiDetectionCandidate> _offeredRead = [];
    private bool _offeredReadThisTick;

    /// <summary>Gets the behaviours attached to him, or <see langword="null"/> while he is the game's alone.</summary>
    internal GuardBehaviourSet? Behaviours => _behaviours is { Any: true } attached ? attached : null;

    /// <summary>Gets the first behaviour a mod has attached to him that is a <typeparamref name="T"/>. <b>Not retail.</b></summary>
    /// <typeparam name="T">What is looked for: a mod's own behaviour type, or an interface of its own.</typeparam>
    /// <returns>It, or <see langword="null"/>.</returns>
    public T? BehaviourOf<T>()
        where T : class => _behaviours?.Find<T>();

    /// <summary>Gets the hit chance the burst his fight last started was given, before any change a behaviour made to it. <b>Not retail.</b></summary>
    public float BurstHitProbability { get; private set; } = 1f;

    /// <summary>Attaches what a factory makes for him, under the factory; it may decline him.</summary>
    /// <param name="factory">The factory.</param>
    /// <param name="logger">Where a factory or a behaviour that throws is reported.</param>
    internal void Attach(Func<GuardControl, IGuardBehaviour?> factory, IOpenIgiLogger logger)
    {
        _control ??= new GuardControl(this);
        if (!Contained.Run(logger, "Ai.Behaviour", "A guard behaviour's factory", (factory, Control: _control), static f => f.factory(f.Control), out IGuardBehaviour? made)
            || made is not { } behaviour)
        {
            return;
        }

        bool sensed = _behaviours?.HasSenses == true;
        (_behaviours ??= new GuardBehaviourSet(logger)).Add(factory, behaviour);

        // The first say in what he sees takes up the sweep where it stands, so a human he sees now stays seen until the
        // sweep itself says otherwise.
        if (!sensed && _behaviours.HasSenses)
        {
            foreach (Igi1AiTrackedHuman human in _tracked.Values)
            {
                human.SweepVisible = human.Slot.IsVisible;
            }
        }
    }

    /// <summary>Lets go of what a factory attached to him.</summary>
    /// <param name="factory">The factory.</param>
    internal void Detach(Func<GuardControl, IGuardBehaviour?> factory) => _behaviours?.Remove(factory);

    /// <summary>Gets the route he is walking, waypoint by waypoint.</summary>
    internal IReadOnlyList<AiWaypoint> Waypoints => _route;

    /// <summary>Gets or sets the point he looks at until he gets there or is told otherwise, or <see langword="null"/> for none.</summary>
    internal Vector3d? LookingAt { get; set; }

    /// <summary>Gets the name of the action he is running, or <see langword="null"/>.</summary>
    internal string? RunningActionName => _runningAction;

    /// <summary>Gets the nav graph he walks, or <see langword="null"/>.</summary>
    internal GraphFile? Graph => _graph;

    /// <summary>Gets which graph nodes his side's soldiers have claimed, or <see langword="null"/>.</summary>
    internal AiNodeOccupancy? Occupancy => _occupancy;

    /// <summary>Gets whether a move of the patrol fight's own is under way: lying prone, a one-shot (a grenade, a blow) or a roll.</summary>
    internal bool PatrolMoveUnderWay => _patrolProne || _patrolOneShotChild is not null || _patrolRollChild is not null;

    /// <summary>Gets the humans offered to his eyes this tick, read once a tick on the first ask; the list is refilled each tick.</summary>
    internal IReadOnlyList<AiDetectionCandidate> OfferedHumans
    {
        get
        {
            if (!_offeredByReference)
            {
                return _offeredCandidates;
            }

            if (!_offeredReadThisTick)
            {
                _offeredRead.Clear();
                foreach (Igi1AiTrackedHuman human in _tracked.Values)
                {
                    _offeredRead.Add(human.Candidate);
                }

                _offeredReadThisTick = true;
            }

            return _offeredRead;
        }
    }

    // A new tick's offer: what was read of the last is forgotten.
    private void TakeOffer(bool byReference, IReadOnlyList<AiDetectionCandidate> candidates)
    {
        (_offeredByReference, _offeredCandidates) = (byReference, candidates);
        _offeredReadThisTick = false;
    }

    /// <summary>Gets whether he could see from one point to another with nothing in between: his own line of sight.</summary>
    /// <param name="from">From, in world units.</param>
    /// <param name="to">To, in world units.</param>
    /// <param name="seen">The human looked for, whom the line steps past (his own cover, a gun he mans), or <see langword="null"/>.</param>
    /// <returns>Whether the line is clear; true when he has no way to tell.</returns>
    internal bool CanSeeBetween(Vector3d from, Vector3d to, int? seen = null) => _sight is null || _sight(from, to, seen);

    /// <summary>Fires a burst at a point this tick, as his fight fires at an enemy he can see; nothing without a weapon.</summary>
    /// <param name="point">Where he aims, in world units.</param>
    internal void FireBurstAt(Vector3d point)
    {
        if (_weapon is { } weapon)
        {
            RunSharedSubAction(weapon(), point);
        }
    }

    /// <summary>Runs his own fire at his target this tick: aim, bursts and reloads, as his fight fires; nothing without a weapon.</summary>
    /// <param name="enemy">Where the enemy is, in world units.</param>
    internal void FireAtEnemy(Vector3d enemy)
    {
        if (_weapon is { } weapon)
        {
            RunSharedSubAction(weapon());
        }
    }

    /// <summary>
    /// Applies actions as his script's answer to an event at a point (<c>AIAction_MoveToEvent</c>, <c>AIAction_LookAtEvent</c>
    /// and the like read where the event was). The event's position is his for the actions alone: what it was before is put
    /// back, whatever they do.
    /// </summary>
    /// <param name="eventPosition">Where the event was, in world units.</param>
    /// <param name="actions">The actions, as <see cref="ApplyActions"/> takes them.</param>
    internal void ApplyActionsAt(Vector3d eventPosition, IReadOnlyList<AiProducedAction> actions)
    {
        Vector3d? before = _currentEventPosition;
        _currentEventPosition = eventPosition;
        try
        {
            ApplyActions(actions);
        }
        finally
        {
            _currentEventPosition = before;
        }
    }

    /// <summary>Has him run, or walk, to an event's position from now, as a script's run flag does.</summary>
    /// <param name="run">Whether he runs.</param>
    internal void SetEventGait(bool run) => _scriptedRunGait = run;

    /// <summary>Stands him idle where he is with no animation asked for, until something gives him another.</summary>
    internal void HoldStill()
    {
        Activity = AiSoldierActivity.Idle;
        RequestedAnimation = -1;
    }

    // The longest he is shown getting up from an ordered kneel, in ticks, should the clip of it never end.
    private const int LongestRiseTicks = 60;

    // Whether he was ordered down on a knee and has not yet stood again; and how much longer he is shown getting up.
    private bool _kneelOrdered;
    private int _riseTicks;

    /// <summary>
    /// Has him down on one knee this tick, outside any fight, through the kneel his body already has: ordered every tick he
    /// stays down, and he gets up once the order stops. <b>Not retail.</b>
    /// </summary>
    internal void OrderKneel()
    {
        WriteChannel(AiCombatChannel.Kneel, 1f);
        _kneelOrdered = true;
    }

    /// <summary>
    /// Gets whether his body is down on a knee, or on its way down or up, because he was ordered down (<see cref="OrderKneel"/>):
    /// the clip of the state it is in is then his body's, as it is under a patrol's crouch.
    /// </summary>
    public bool KneelsOnOrder => (_kneelOrdered && IsKneelState(CombatState)) || RisesFromKneel;

    /// <summary>
    /// Gets whether he is getting up from a kneel he was ordered onto. The game's body is on its feet the tick the kneel is let
    /// go; he is shown the way up, the body's own clip of it, until that ends. <b>Not retail.</b>
    /// </summary>
    public bool RisesFromKneel => _riseTicks > 0;

    /// <summary>Ends his getting up from an ordered kneel: the clip of it cannot be played.</summary>
    internal void EndRise() => _riseTicks = 0;

    // What a tick of his body did to a kneel he was ordered into: out of it he is no longer ordered, and straight onto his feet he
    // is shown getting up, until that clip ends or his body does something else.
    private void FollowOrderedKneel(bool wasDown, int state, bool animationDone)
    {
        if (_kneelOrdered && !IsKneelState(state))
        {
            _kneelOrdered = false;
            _riseTicks = wasDown && state == HumanSoldierStates.StandState ? LongestRiseTicks : 0;
        }
        else if (_riseTicks > 0)
        {
            _riseTicks = animationDone || state != HumanSoldierStates.StandState ? 0 : _riseTicks - 1;
        }
    }

    // Whether a body state is the kneel, or the way down to it or up from it.
    private static bool IsKneelState(int state) =>
        state is HumanSoldierStates.CrouchDownState or HumanSoldierStates.KneelingState or HumanSoldierStates.StandUpState;

    /// <summary>Clears what his fight asked of his body this tick, so none of it reaches his body: no channel, no trigger, no turn.</summary>
    internal void ClearFightCommand()
    {
        _channelWrites.Clear();
        Combat = default;
    }

    /// <summary>Steps him along his route at a fight's tense run this tick, as the game's own fight moves him.</summary>
    internal void RunAlongRoute()
    {
        _tenseRunThisTick = true;
        SetGait(walking: false);
        AdvanceInCombat();
    }

    /// <summary>Stops him where he is: his route and his destination dropped, and with them any move of his fight's own along them.</summary>
    internal void StopRoute()
    {
        _route.Clear();
        DestinationNode = -1;
        _movingInCombat = false;
    }

    /// <summary>Pulls his trigger this tick at his target, as a soldier on the move fires: the command is the trigger alone, his aim on the target.</summary>
    /// <param name="hitProbability">The chance each round hits.</param>
    internal void PullTrigger(float hitProbability)
    {
        Combat = new AiCombatCommand { PullTrigger = true };
        Target?.Aim(this, AiAimMode.Aiming);
        HitProbability = hitProbability;
    }

    /// <summary>Sets the chance each round now asked of his gun hits.</summary>
    /// <param name="value">The chance.</param>
    internal void SetHitProbability(float value) => HitProbability = value;

    /// <summary>
    /// Drops the burst under way, and the moves of the game's own fight he had latched (a reposition, a look for the target), so
    /// the next tick's fight starts from him standing ready.
    /// </summary>
    internal void CancelBurst()
    {
        _combat?.CancelChild();
        _repositionLatched = false;
        _lookForTargetLatched = false;
    }

    /// <summary>
    /// Has a patrol throw his grenade, as his fight's own one-shot does: the throw is the tick's only command, and the game's
    /// fight runs it while it lasts (<see cref="PatrolMoveUnderWay"/>).
    /// </summary>
    /// <returns>Whether he will: false for a soldier with no patrol fight or no grenade.</returns>
    internal bool ThrowGrenade()
    {
        if (!CanThrowGrenade)
        {
            return false;
        }

        _channelWrites.Clear();
        _patrolOneShotChild = AiPatrolAction.ThrowGrenade;
        WriteChannel(AiCombatChannel.ThrowGrenade, 1f);
        return true;
    }

    /// <summary>Gets a value indicating whether he could throw a grenade: a patrol's fight, with one to throw.</summary>
    internal bool CanThrowGrenade => _patrol is not null && HasGrenade;

    /// <summary>Drops a grenade throw asked for that has not finished; any other one-shot under way is left alone.</summary>
    internal void ForgetGrenadeThrow()
    {
        if (_patrolOneShotChild == AiPatrolAction.ThrowGrenade)
        {
            _patrolOneShotChild = null;
        }
    }

    /// <summary>
    /// Has him fight a human, as his script's <c>AIAction_Combat</c> does in answer to an event that named that human: the fight
    /// is installed (or, installed, re-armed) with him as its target. A human his eyes do not track keeps his attention where it is.
    /// </summary>
    /// <param name="humanId">The human: a runtime id, or the player's.</param>
    internal void EngageFor(int humanId)
    {
        int subject = _currentEventSubject;
        _currentEventSubject = humanId;
        try
        {
            if (!_combatInstalled)
            {
                ApplyActions([new AiProducedAction(ActionCombat, [(int)AiActionFlagWord.Pushable], PriorityPositionOf(AiEvent.Combat))]);
            }
            else
            {
                EnterCombat();
            }
        }
        finally
        {
            _currentEventSubject = subject;
        }
    }

    /// <summary>Has him walk, or run, to a node of his graph, as his script's <c>AIAction_WalkToNode</c> and <c>AIAction_RunToNode</c> do.</summary>
    /// <param name="node">The node.</param>
    /// <param name="run">Whether he runs.</param>
    /// <remarks>
    /// Not pushable, as the orders below are not: the next order a behaviour gives takes its place rather than suspending it
    /// (<see cref="AiPendingActionList.PopToPushable"/>), so a behaviour's orders never pile up beneath each other.
    /// </remarks>
    internal void OrderMoveTo(int node, bool run) =>
        ApplyActions([new AiProducedAction(run ? "AIAction_RunToNode" : "AIAction_WalkToNode", [node, (int)AiActionFlagWord.None], PriorityPositionOf(AiEvent.Idle))]);

    /// <summary>Has him turn to a point and keep looking at it, as his script's <c>AIAction_LookAtEvent</c> does at an event there.</summary>
    /// <param name="point">The point, in world units.</param>
    /// <param name="seconds">How long he keeps looking once he faces it.</param>
    internal void OrderLookAt(Vector3d point, float seconds) =>
        ApplyActionsAt(point, [new AiProducedAction("AIAction_LookAtEvent", [(int)seconds, (int)AiActionFlagWord.None], PriorityPositionOf(AiEvent.Idle), [seconds, 0f])]);

    /// <summary>Sends him to press his alarm, as his script's <c>AIAction_Activate</c> on his alarm trigger does.</summary>
    /// <param name="run">Whether he runs there.</param>
    /// <returns>Whether he has an alarm to press.</returns>
    internal bool OrderRaiseAlarm(bool run) => AlarmTriggerId >= 0 && OrderActivate(AlarmTriggerId, run);

    /// <summary>Orders him to go and activate a level task -- press a switch -- as <c>AIAction_Activate</c> does.</summary>
    /// <param name="taskId">The task.</param>
    /// <param name="run">Whether he runs.</param>
    /// <returns>Whether the activation is under way.</returns>
    internal bool OrderActivate(int taskId, bool run)
    {
        ApplyActions([new AiProducedAction(ActionActivate, [taskId, run ? 1 : 0, (int)AiActionFlagWord.None], PriorityPositionOf(AiEvent.Alert))]);
        return IsActionActive(ActionActivate);
    }

    /// <summary>
    /// Ends every action he has, each as its own end does -- his fight ended, his claims let go, his route dropped -- so he stands
    /// with nothing to do. The patrol he was walking is remembered, so the next patrol his script gives him on that path takes it
    /// up at the command he had reached, as a save game's does.
    /// </summary>
    internal void ClearActions()
    {
        if (Route is { } route && route.CurrentIndex >= 0)
        {
            _resumePatrol = (route.Path.Id, route.CurrentIndex);
        }

        while (_pendingActions.Actions.Count > 0)
        {
            AiPendingAction head = _pendingActions.Actions[0];
            _pendingActions.Remove(head);
            EndAction(head.Name);
        }

        if (_combatInstalled)
        {
            EndCombat();
        }

        StopRoute();
        LookingAt = null;
        _goToNode = -1;
        Activity = AiSoldierActivity.Idle;
    }

    /// <summary>Gets whether he has reached the node a <see cref="OrderMoveTo"/> sent him to, or was sent nowhere.</summary>
    /// <remarks>
    /// The order is queued as an action that begins on a later tick, so it counts as under way from the moment it is given:
    /// while a walk or a run waits on his stack or names a node, he has not arrived. One that could not begin (no node, no
    /// graph) leaves the stack at once, and he has arrived as far as he will.
    /// </remarks>
    internal bool ArrivedAtOrder
    {
        get
        {
            if (_goToNode >= 0)
            {
                return false;
            }

            foreach (AiPendingAction action in _pendingActions.Actions)
            {
                if (action.Name is "AIAction_WalkToNode" or "AIAction_RunToNode")
                {
                    return false;
                }
            }

            return true;
        }
    }

    /// <summary>Gets the state of the weapon his fight reads, or <see langword="null"/> for a soldier with no combat row.</summary>
    internal AiCombatWeaponState? WeaponReadout => _weapon?.Invoke();

    /// <summary>Gets whether the human he fights stands inside his primary cone this sweep.</summary>
    internal bool TargetInPrimaryCone => TargetSlot.IsInCone;

    /// <summary>Sizes a burst from his own combat row, as the game's fight does at a burst's start.</summary>
    /// <param name="weapon">His weapon.</param>
    /// <param name="distanceInUnits">How far the target is.</param>
    /// <returns>The rounds and the chance each hits; one round at even odds for a soldier with no combat row.</returns>
    internal AiCombatBurst BeginBurst(AiCombatWeaponState weapon, double distanceInUnits) => _combatParameters is { } parameters
        ? AiCombatBurst.Begin(parameters, weapon.Category, weapon.ClipSize, weapon.BurstSize, distanceInUnits, Vision.Primary.Length, _random.NextDouble())
        : new AiCombatBurst(1, 0.5f);

    // The pose channel alone never writes the trigger or assigns a target.
    internal void RaiseWeapon() => WriteChannel(AiCombatChannel.Fire, 1f);

    /// <summary>
    /// Holds his gun up at a point this tick, turning onto it, and pulls the trigger when asked and his facing is within the
    /// tolerance. Only the yaw is judged: the round flies to the point whatever his pitch (<see cref="AiCombatCommand.TurnTo"/>),
    /// so the pitch gate the game's fight holds fire on (and recoil keeps failing) is not asked for. Not retail.
    /// </summary>
    /// <param name="point">Where he aims, in world units.</param>
    /// <param name="pull">Whether he means to fire.</param>
    /// <param name="hitProbability">The chance each round fired hits.</param>
    /// <param name="yawTolerance">How far off the point, in radians, his facing may be for him to fire.</param>
    /// <returns>Whether his facing was within the tolerance.</returns>
    internal bool AimAndFire(Vector3d point, bool pull, float hitProbability, float yawTolerance)
    {
        RaiseWeapon();
        TurnTowards(point, yawTolerance);
        bool settled = Math.Abs(_lastYawError) <= yawTolerance;
        bool firing = pull && settled;
        Combat = new AiCombatCommand { FirePose = true, TurnTo = point, Aimed = settled, PullTrigger = firing };
        if (firing)
        {
            HitProbability = hitProbability;
            BurstHitProbability = hitProbability;
        }

        Target?.Aim(this, AiAimMode.Aiming);
        return settled;
    }

    /// <summary>Reloads his gun this tick, facing a point, as the game's reload sub-action presses it. Not retail.</summary>
    /// <param name="point">Where he keeps facing, in world units.</param>
    internal void ReloadFacing(Vector3d point)
    {
        TurnTowards(point, (float)AiGuardCombat.AimToleranceRadians);
        Combat = new AiCombatCommand { ReleaseTrigger = true, PressReload = true };
        WriteRawInputSlot(8, 1f);
        Target?.Aim(this, AiAimMode.Reloading);
    }

    // Asks the behaviours about a stimulus; null to go on as the game does.
    private bool? Sensed(
        GuardStimulusKind kind,
        ref Vector3d position,
        int source,
        double range = 0.0,
        AiEvent? type = null,
        bool sameSide = false,
        Vector3d? from = null,
        OpenIGI.Game.Ai.Stealth.HeardEvent? sound = null)
    {
        if (_behaviours is not { HasSenses: true } behaviours)
        {
            return null;
        }

        GuardStimulus stimulus = new()
        {
            Kind = kind,
            Position = position,
            Source = source,
            Range = range,
            Event = type,
            SameSide = sameSide,
            From = from,
            Sound = sound,
        };
        bool? answer = behaviours.Stimulus(ref stimulus);
        position = stimulus.Position;
        return answer;
    }
}
