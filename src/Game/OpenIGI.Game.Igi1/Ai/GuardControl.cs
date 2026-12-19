using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Ai;
using OpenIGI.Game.Player;

namespace OpenIGI.Game.Igi1.Ai;

/// <summary>
/// What a mod's behaviour may have one guard do, handed to it as it is made (<see cref="SoldierSimulation.AttachGuardBehaviour"/>).
/// Each is something the game's own code already does to him -- his script, his fight, his patrol -- so a behaviour drives him
/// as the game would; and each keeps him whole as it does it. <b>Not retail.</b>
/// </summary>
public sealed class GuardControl
{
    private readonly Igi1HumanAi _guard;

    internal GuardControl(Igi1HumanAi guard) => _guard = guard;

    /// <summary>Gets the guard, to read: where he is, what he knows, what he is doing.</summary>
    public Igi1HumanAi Guard => _guard;

    /// <summary>Gets the route he is walking, waypoint by waypoint.</summary>
    public IReadOnlyList<AiWaypoint> Waypoints => _guard.Waypoints;

    /// <summary>Gets the nav graph he walks, or <see langword="null"/>.</summary>
    public GraphFile? Graph => _guard.Graph;

    /// <summary>Gets which graph nodes his side's soldiers have claimed, or <see langword="null"/>.</summary>
    public AiNodeOccupancy? Occupancy => _guard.Occupancy;

    /// <summary>Gets the humans offered to his eyes this tick: who he could see, before his sweep.</summary>
    public IReadOnlyList<AiDetectionCandidate> OfferedHumans => _guard.OfferedHumans;

    /// <summary>Gets the name of the action of his script he is running, or <see langword="null"/>.</summary>
    public string? RunningActionName => _guard.RunningActionName;

    /// <summary>Gets whether a move of the patrol fight's own is under way: lying prone, a one-shot (a grenade, a blow) or a roll.</summary>
    public bool PatrolMoveUnderWay => _guard.PatrolMoveUnderWay;

    /// <summary>Gets or sets the point he looks at until he gets there or is told otherwise, or <see langword="null"/> for none.</summary>
    public Vector3d? LookingAt
    {
        get => _guard.LookingAt;
        set => _guard.LookingAt = value;
    }

    /// <summary>Gets whether an action of his script, by its name, is the one running.</summary>
    /// <param name="name">The action's name.</param>
    /// <returns>Whether it runs.</returns>
    public bool IsRunning(string name) => _guard.IsActionActive(name);

    /// <summary>Gets the graph node nearest a point, or -1 with no graph.</summary>
    /// <param name="point">The point, in world units.</param>
    /// <returns>The node.</returns>
    public int NodeNearest(Vector3d point) => _guard.NearestNode(point);

    /// <summary>Draws from his own stream of chance, so a behaviour's choices for him replay as the game's do.</summary>
    /// <param name="bound">One past the largest value wanted.</param>
    /// <returns>A value from nought to one less than <paramref name="bound"/>.</returns>
    public int NextRandom(int bound) => _guard.NextBounded(bound);

    /// <summary>Gets whether he could see from one point to another with nothing in between: his own line of sight.</summary>
    /// <param name="from">From, in world units.</param>
    /// <param name="to">To, in world units.</param>
    /// <param name="seen">The human looked for, whom the line steps past (his own cover, a gun he mans), or <see langword="null"/>.</param>
    /// <returns>Whether the line is clear; true when he has no way to tell.</returns>
    public bool CanSeeBetween(Vector3d from, Vector3d to, int? seen = null) => _guard.CanSeeBetween(from, to, seen);

    /// <summary>Gets whether a point lies in the narrow cone a soldier on the move fires within.</summary>
    /// <param name="point">The point, in world units.</param>
    /// <returns>Whether it does.</returns>
    public bool FacesForMovingFire(Vector3d point) => _guard.FacesForFollowFire(point);

    /// <summary>Applies actions as his script's answer to an event at a point: a behaviour's own reason to go somewhere or look at something.</summary>
    /// <param name="eventPosition">Where the event was, in world units.</param>
    /// <param name="actions">The actions, as his script gives them.</param>
    public void ApplyActionsAt(Vector3d eventPosition, IReadOnlyList<AiProducedAction> actions) => _guard.ApplyActionsAt(eventPosition, actions);

    /// <summary>Has him run, or walk, to an event's position from now, as a script's run flag does.</summary>
    /// <param name="run">Whether he runs.</param>
    public void SetEventGait(bool run) => _guard.SetEventGait(run);

    /// <summary>Stands him idle where he is with no animation asked for: a pause of a behaviour's own.</summary>
    public void HoldStill() => _guard.HoldStill();

    /// <summary>Turns him toward a point by his own turn rate.</summary>
    /// <param name="point">The point, in world units.</param>
    /// <param name="tolerance">How near, in radians, counts as facing it.</param>
    /// <param name="level">Whether he turns about the vertical alone, his view kept level.</param>
    /// <returns>Whether he faces it within the tolerance.</returns>
    public bool TurnToward(Vector3d point, float tolerance, bool level = false) => _guard.TurnTowards(point, tolerance, level);

    /// <summary>Stops him where he is: his route and his destination dropped.</summary>
    public void StopRoute() => _guard.StopRoute();

    /// <summary>Steps him along his route at a fight's tense run this tick, as the game's own fight moves him.</summary>
    public void RunAlongRoute() => _guard.RunAlongRoute();

    /// <summary>Writes one of his combat channels for this tick, as his fight does: a stance, a lean, the trigger.</summary>
    /// <param name="channel">The channel.</param>
    /// <param name="value">Its value.</param>
    public void SetCombatChannel(AiCombatChannel channel, float value) => _guard.WriteChannel(channel, value);

    /// <summary>Has him down on one knee this tick, outside any fight: asked every tick he stays down, and gets up once it stops.</summary>
    public void Kneel() => _guard.OrderKneel();

    /// <summary>Gets a value indicating whether he is down on a knee he was asked onto (<see cref="Kneel"/>), or on his way down or up.</summary>
    public bool Kneeling => _guard.KneelsOnOrder;

    /// <summary>
    /// Gets a value indicating whether he stands at ease: on his feet where he is, in his body's plain stance, playing no clip his
    /// level asked for and manning no gun.
    /// </summary>
    public bool StandsAtEase =>
        _guard.CombatState == HumanSoldierStates.StandState && !_guard.WalksForward && _guard.RequestedAnimation < 0 && !_guard.IsMounted;

    /// <summary>Gets the state his body's machine is in.</summary>
    public int BodyState => _guard.CombatState;

    /// <summary>Holds his posture where it is this tick, as his fight does between moves.</summary>
    public void KeepPosture() => _guard.HoldPosture();

    /// <summary>Clears what his fight asked of his body this tick: no channel, no trigger, no turn.</summary>
    public void ClearFightCommand() => _guard.ClearFightCommand();

    /// <summary>Has him make a sound of the level's with his voice: it stays on him as he moves.</summary>
    /// <param name="sound">The sound's name.</param>
    public void Say(string sound) => _guard.Say(sound);

    /// <summary>Ends his fight, as the game's own does when it gives up on the enemy.</summary>
    public void EndFight() => _guard.EndCombat();

    /// <summary>Fires a burst at a point this tick, as his fight fires at an enemy he can see.</summary>
    /// <param name="point">Where he aims, in world units.</param>
    public void FireBurstAt(Vector3d point) => _guard.FireBurstAt(point);

    /// <summary>Runs his own fire at his target this tick: aim, bursts and reloads, as his fight fires.</summary>
    /// <param name="enemy">Where the enemy is, in world units.</param>
    public void FireAtEnemy(Vector3d enemy) => _guard.FireAtEnemy(enemy);

    /// <summary>Pulls his trigger this tick at his target with the hit chance given, as a soldier on the move fires.</summary>
    /// <param name="hitProbability">The chance each round hits.</param>
    public void PullTrigger(float hitProbability) => _guard.PullTrigger(hitProbability);

    /// <summary>Sets the chance each round now asked of his gun hits.</summary>
    /// <param name="value">The chance.</param>
    public void SetHitProbability(float value) => _guard.SetHitProbability(value);

    /// <summary>Drops the burst under way, and whatever move of the game's own fight he had latched, so he stands ready.</summary>
    public void CancelBurst() => _guard.CancelBurst();

    /// <summary>Has a patrol throw his grenade, as his fight's own one-shot does: the game's fight runs it while it lasts (<see cref="PatrolMoveUnderWay"/>).</summary>
    /// <returns>Whether he will: false for a soldier with no patrol fight or no grenade.</returns>
    public bool ThrowGrenade() => _guard.ThrowGrenade();

    /// <summary>Gets a value indicating whether he could throw a grenade: a patrol's fight, with one to throw.</summary>
    public bool CanThrowGrenade => _guard.CanThrowGrenade;

    /// <summary>Drops a grenade throw asked for that has not finished.</summary>
    public void ForgetGrenadeThrow() => _guard.ForgetGrenadeThrow();

    /// <summary>Has him fight a human, as his script's <c>AIAction_Combat</c> does in answer to an event that named him.</summary>
    /// <param name="humanId">The human: a runtime id, or the player's (<see cref="AiDetectionCandidate.PlayerId"/>).</param>
    public void Engage(int humanId) => _guard.EngageFor(humanId);

    /// <summary>Has him walk, or run, to a node of his graph, as his script's <c>AIAction_WalkToNode</c> or <c>AIAction_RunToNode</c> does.</summary>
    /// <param name="node">The node.</param>
    /// <param name="run">Whether he runs.</param>
    public void MoveTo(int node, bool run) => _guard.OrderMoveTo(node, run);

    /// <summary>Gets whether he has reached the node <see cref="MoveTo"/> last sent him to, or was sent nowhere.</summary>
    public bool Arrived => _guard.ArrivedAtOrder;

    /// <summary>Has him turn to a point and keep looking at it, as his script's <c>AIAction_LookAtEvent</c> does.</summary>
    /// <param name="point">The point, in world units.</param>
    /// <param name="seconds">How long he keeps looking once he faces it.</param>
    public void LookAt(Vector3d point, float seconds) => _guard.OrderLookAt(point, seconds);

    /// <summary>Sends him to press his alarm, as his script's <c>AIAction_Activate</c> on his alarm trigger does.</summary>
    /// <param name="run">Whether he runs there.</param>
    /// <returns>Whether he is on his way: false for a guard with no alarm, or one another has already claimed.</returns>
    public bool RaiseAlarm(bool run) => _guard.OrderRaiseAlarm(run);

    /// <summary>
    /// Plans his walk along a chain of linked nodes, for his fight to run him along (<see cref="RunAlongRoute"/>): the way the
    /// modern mind chose, round what an enemy sees, in place of the route table's shortest. <b>Not retail.</b>
    /// </summary>
    /// <param name="nodeIds">The nodes' ids, each linked to the next.</param>
    /// <returns>Whether the walk was planned.</returns>
    public bool FollowNodes(ReadOnlySpan<int> nodeIds) => _guard.PlanAlong(nodeIds, claim: true);

    /// <summary>Gets a value indicating whether he has a walk planned that he has not finished.</summary>
    public bool HasRoute => _guard.HasRoute;

    /// <summary>Sends him to activate a level task -- press a switch -- as his script's <c>AIAction_Activate</c> would.</summary>
    /// <param name="taskId">The task.</param>
    /// <param name="run">Whether he runs.</param>
    /// <returns>Whether he is on his way.</returns>
    public bool Activate(int taskId, bool run) => _guard.OrderActivate(taskId, run);

    /// <summary>Gets how far a level task is from him, in world units, or -1 for one the level cannot place.</summary>
    /// <param name="taskId">The task.</param>
    /// <returns>The distance.</returns>
    public double DistanceTo(int taskId) => _guard.DistanceToTask(taskId);

    /// <summary>
    /// Ends every action he has, each as its own end does, so he stands with nothing to do; the patrol he was on is taken up where
    /// he left it the next time his script puts him on it.
    /// </summary>
    public void ClearActions() => _guard.ClearActions();

    /// <summary>Gets the state of his weapon, or <see langword="null"/> for a soldier with no combat row.</summary>
    public AiCombatWeaponState? Weapon => _guard.WeaponReadout;

    /// <summary>Gets whether he sees the human he fights this sweep.</summary>
    public bool SeesTarget => _guard.SeesTarget;

    /// <summary>Gets whether the human he fights stands in his primary cone this sweep.</summary>
    public bool TargetInPrimaryCone => _guard.TargetInPrimaryCone;

    /// <summary>Gets the point on the human he fights his rounds go for, in world units.</summary>
    public Vector3d TargetAimPoint => _guard.TargetAimPoint;

    /// <summary>Gets the id of the human he fights, or a negative number for nobody.</summary>
    public int TargetId => _guard.TargetId;

    /// <summary>Sizes a burst from his own combat row.</summary>
    /// <param name="weapon">His weapon.</param>
    /// <param name="distanceInUnits">How far the target is, in world units.</param>
    /// <returns>The rounds and the chance each hits.</returns>
    public AiCombatBurst BeginBurst(AiCombatWeaponState weapon, double distanceInUnits) => _guard.BeginBurst(weapon, distanceInUnits);

    /// <summary>Aims at a point this tick and fires when asked and his yaw is within the tolerance (pitch is not judged).</summary>
    /// <param name="point">Where he aims, in world units.</param>
    /// <param name="pull">Whether he means to fire.</param>
    /// <param name="hitProbability">The chance each round hits.</param>
    /// <param name="yawTolerance">The yaw, in radians, within which he fires.</param>
    /// <returns>Whether his facing was within the tolerance.</returns>
    public bool AimAndFire(Vector3d point, bool pull, float hitProbability, float yawTolerance) => _guard.AimAndFire(point, pull, hitProbability, yawTolerance);

    /// <summary>Reloads this tick, facing a point.</summary>
    /// <param name="point">Where he keeps facing, in world units.</param>
    public void Reload(Vector3d point) => _guard.ReloadFacing(point);
}
