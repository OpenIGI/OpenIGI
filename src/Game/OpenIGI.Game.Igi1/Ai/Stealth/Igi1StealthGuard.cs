using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai.Stealth;

namespace OpenIGI.Game.Igi1.Ai.Stealth;

/// <summary>
/// One Project I.G.I. guard run by the modern mind: his <see cref="GuardMind"/>, fed what his eyes sweep and what he hears, and
/// driving him through the orders his own script could give him (<see cref="GuardControl"/>). <b>Not retail.</b>
/// </summary>
public sealed class Igi1StealthGuard : IGuardLife, IGuardSenses, IGuardCombat, IStealthAgent, IFireBursts
{
    // How much of his accuracy a guard keeps firing on the move; how near facing he turns to where he holds.
    private const float MovingAccuracy = 0.5f;
    private const float HoldTolerance = 0.05f;

    // Where a noise is listened for: a little over the ground it was made on, so the ray does not graze it.
    private const double NoiseHeight = 0.3 * StealthTuning.Metre;

    // Actions the level gives a guard as part of its own business, which nothing short of a fight takes him from.
    private static readonly string[] SetPieces = ["AIAction_PlayAnimation", "AIAction_Activate", "AIAction_FireAtTask", "AIAction_FireAtNode"];

    private readonly GuardControl _control;
    private readonly Igi1Stealth _stealth;
    private readonly HashSet<int> _bodiesSeen = [];
    private readonly FireController _fire;
    private readonly Func<int, int> _random;
    private bool _ownsFight;
    private bool _following;
    private Vector3d _lastSeenAim;
    private int _lastSeenTick = -1;

    /// <summary>Initializes a new instance of the <see cref="Igi1StealthGuard"/> class.</summary>
    /// <param name="control">What the guard may be told to do.</param>
    /// <param name="stealth">The level's modern mind.</param>
    public Igi1StealthGuard(GuardControl control, Igi1Stealth stealth)
    {
        _control = control ?? throw new ArgumentNullException(nameof(control));
        _stealth = stealth ?? throw new ArgumentNullException(nameof(stealth));
        Mind = stealth.Director.Enlist(this);
        _random = control.NextRandom;
        _fire = new FireController(stealth.Director.Tuning, this, _random);
    }

    /// <summary>Gets his mind.</summary>
    public GuardMind Mind { get; }

    /// <summary>Gets the level's modern mind he belongs to.</summary>
    public Igi1Stealth Stealth => _stealth;

    /// <inheritdoc/>
    public int Id => _control.Guard.RuntimeId;

    /// <inheritdoc/>
    public Vector3d Feet => _control.Guard.Position;

    /// <inheritdoc/>
    public bool CanBeTakenOver
    {
        get
        {
            Igi1HumanAi guard = _control.Guard;
            if (guard.IsMounted || guard.Activity is AiSoldierActivity.Dead or AiSoldierActivity.Stunned or AiSoldierActivity.FallenFlat)
            {
                return false;
            }

            return guard.RunningActionName is not { } running || Array.IndexOf(SetPieces, running) < 0;
        }
    }

    /// <inheritdoc/>
    public Vector3d Forward
    {
        get
        {
            Vector3d ahead = _control.Guard.CurrentEyeOrientation.Transposed().Transform(new Vector3d(0.0, 1.0, 0.0));
            double length = Math.Sqrt((ahead.X * ahead.X) + (ahead.Y * ahead.Y));
            return length > 0.0 ? new Vector3d(ahead.X / length, ahead.Y / length, 0.0) : new Vector3d(0.0, 1.0, 0.0);
        }
    }

    /// <inheritdoc/>
    public SearchGraph? SearchGraph => _control.Graph is { } graph ? _stealth.SearchGraphOf(graph) : null;

    /// <inheritdoc/>
    public bool CanSee(Vector3d eye, Vector3d target) => _control.CanSeeBetween(eye, target);

    /// <inheritdoc/>
    public bool Alive => _control.Guard.Activity is not (AiSoldierActivity.Dead or AiSoldierActivity.Stunned);

    /// <inheritdoc/>
    /// <remarks>The alarm control his script names (<c>AIFunction_SetAlarmControlID</c>), or -1 for the guards who name none.</remarks>
    public int Base => _control.Guard.AlarmControlId;

    /// <inheritdoc/>
    public bool Unconscious => _control.Guard.Activity == AiSoldierActivity.Stunned;

    /// <inheritdoc/>
    public bool CanRaiseAlarm => AlarmSwitch(out _) >= 0;

    /// <inheritdoc/>
    public bool AlarmSounding => _control.Guard.GetAlarmControlStatus();

    /// <inheritdoc/>
    public double AlarmDistance => AlarmSwitch(out double distance) >= 0 ? distance : double.MaxValue;

    /// <inheritdoc/>
    public bool RaisingAlarm => _control.IsRunning("AIAction_Activate");

    /// <inheritdoc/>
    /// <remarks>
    /// The level's own run to the alarm (<c>AIAction_Activate</c>): on his alarm trigger, as his script's would, or on the nearest
    /// switch his base's alarm is set off by, for a guard whose script names none.
    /// </remarks>
    public bool RaiseAlarm(bool run)
    {
        int alarm = AlarmSwitch(out _);
        return alarm >= 0 && (alarm == _control.Guard.AlarmTriggerId ? _control.RaiseAlarm(run) : _control.Activate(alarm, run));
    }

    // The task he would set his base's alarm off by: the trigger his script names, or else the nearest of the switches his alarm
    // control's trigger names; -1 for none. And how far it is.
    private int AlarmSwitch(out double distance)
    {
        Igi1HumanAi guard = _control.Guard;
        distance = double.MaxValue;
        if (guard.AlarmTriggerId >= 0)
        {
            distance = guard.GetAlarmTriggerDistance();
            return distance >= 0.0 ? guard.AlarmTriggerId : -1;
        }

        int nearest = -1;
        if (guard.AlarmControlId >= 0)
        {
            foreach (int button in _stealth.AlarmSwitchesOf(guard.AlarmControlId))
            {
                double away = _control.DistanceTo(button);
                if (away >= 0.0 && away < distance)
                {
                    (nearest, distance) = (button, away);
                }
            }
        }

        return nearest;
    }

    /// <summary>Gets his trigger.</summary>
    public FireController Fire => _fire;

    /// <inheritdoc/>
    public bool Fighting => _control.Guard.HasCombatRecord;

    /// <inheritdoc/>
    public bool Arrived => _control.Arrived;

    /// <inheritdoc/>
    public bool HoldsScript => Mind.HoldsScript;

    /// <inheritdoc/>
    /// <remarks>His head's glance about (<see cref="GuardMind.HeadTurn"/>): the body shows it on the neck, and he sees along it.</remarks>
    public float EyeTurn => Mind.HeadTurn;

    /// <inheritdoc/>
    public float Health => _stealth.HealthOf(_control.Guard);

    /// <inheritdoc/>
    public bool Moving => _following && _control.HasRoute;

    /// <inheritdoc/>
    public bool FollowPath(ReadOnlySpan<int> nodeIds)
    {
        _following = _control.FollowNodes(nodeIds);
        return _following;
    }

    /// <inheritdoc/>
    public bool CanThrowGrenade => _control.CanThrowGrenade;

    /// <inheritdoc/>
    /// <remarks>His patrol fight's own throw (<c>AIAction_Combat</c>'s grenade), which the game's fight then runs until it is thrown.</remarks>
    public bool ThrowGrenade() => _control.ThrowGrenade();

    /// <inheritdoc/>
    // The modern mind finds bodies; the game takes away one nobody saw fall.
    public bool KeepsUnseenBody => true;

    /// <inheritdoc/>
    public void TickStarted(int tick)
    {
        if (_stealth.Director.Tick != tick)
        {
            _stealth.Director.BeginTick(tick);
        }
    }

    /// <inheritdoc/>
    public void BeforeIdle() => Mind.Think(_control.Guard.LastTick);

    /// <inheritdoc/>
    public bool Sighting(in GuardSighting sighting)
    {
        AiDetectionCandidate human = sighting.Candidate;
        if (!human.Alive)
        {
            // A body: the game's own sweep finds it, and his mind hears of it as a fallen friend (Stimulus).
            return sighting.Visible;
        }

        SightZone zone = SightZone.None;
        double range = 0.0;
        double distance = 0.0;
        if (sighting.Visible)
        {
            (distance, double elevation, double azimuth) = sighting.Eye.Locate(human.Mark);
            if (distance <= sighting.Eye.Primary.Length && elevation < sighting.Eye.Primary.Alpha && azimuth < sighting.Eye.Primary.Gamma)
            {
                (zone, range) = (SightZone.Primary, sighting.Eye.Primary.Length);
            }
            else
            {
                (zone, range) = (SightZone.Peripheral, sighting.Eye.Secondary.Length);
            }
        }

        float visibility = _stealth.VisibilityOf(human, sighting.Tick);
        return Mind.Observe(new StealthSighting(human.Id, human.Feet, distance, zone, range, visibility, Alive: true), sighting.Tick);
    }

    /// <inheritdoc/>
    public bool? Stimulus(ref GuardStimulus stimulus)
    {
        int tick = _control.Guard.LastTick;
        if (stimulus.Kind == GuardStimulusKind.FallenFriend)
        {
            // A body hidden away is not found, and is looked for again each sweep; one found, or known, is done with.
            if (!_bodiesSeen.Contains(stimulus.Source))
            {
                int fallen = _stealth.RuntimeIdOf(stimulus.Source);
                if (Mind.FoundBody(fallen, stimulus.Position, tick)
                    || (_stealth.Director.Bodies.TryGetValue(fallen, out StealthBody? body) && (body.Handling & StealthBodyHandling.Reported) != 0))
                {
                    _bodiesSeen.Add(stimulus.Source);
                }
            }

            return true;
        }

        StealthStimulusKind? kind = stimulus.Kind switch
        {
            GuardStimulusKind.Gunshot => HearingModel.IsQuietShot(stimulus.Range) ? StealthStimulusKind.Noise : StealthStimulusKind.Gunshot,
            GuardStimulusKind.Noise => StealthStimulusKind.Noise,
            GuardStimulusKind.RoundMissed or GuardStimulusKind.RoundPassed => StealthStimulusKind.NearMiss,
            GuardStimulusKind.Damage => StealthStimulusKind.Damage,
            GuardStimulusKind.Alert => StealthStimulusKind.Alert,
            GuardStimulusKind.Explosion or GuardStimulusKind.Grenade or GuardStimulusKind.Flashbang => StealthStimulusKind.Explosion,
            _ => null,
        };
        if (kind is not { } known)
        {
            return null;
        }

        // A round's own point is where it passed; where it came from is where he looks for the shooter.
        Vector3d at = known == StealthStimulusKind.NearMiss && stimulus.From is { } from ? from : stimulus.Position;
        double spread = 0.0;
        if (stimulus.Kind is GuardStimulusKind.Gunshot or GuardStimulusKind.Noise && !Hears(ref at, stimulus.Range, out spread))
        {
            // Muffled past its reach: he heard nothing, and nor does his script.
            return true;
        }

        return Mind.Hear(new StealthStimulus(known, at, stimulus.Source, spread), tick) ? true : null;
    }

    // Whether a noise reaches him through whatever stands between, and if so where he takes it to have been, and how far off
    // that guess may be.
    private bool Hears(ref Vector3d at, double radius, out double spread)
    {
        Vector3d eye = _control.Guard.EyePosition();
        double straight = Vector3d.Distance(eye, at);
        bool clear = _control.CanSeeBetween(eye, new Vector3d(at.X, at.Y, at.Z + NoiseHeight));
        double heard = HearingModel.HeardDistance(straight, clear);
        spread = HearingModel.Spread(heard, radius);
        if (radius > 0.0 && heard > radius)
        {
            return false;
        }

        at = HearingModel.Perceived(at, heard, radius, _random);
        return true;
    }

    /// <inheritdoc/>
    public void TakeOver() => _control.ClearActions();

    /// <inheritdoc/>
    public void HandBack() => _control.ClearActions();

    /// <inheritdoc/>
    public void MoveTo(Vector3d point, bool run)
    {
        int node = _control.NodeNearest(point);
        if (node >= 0)
        {
            _control.MoveTo(node, run);
        }
    }

    /// <inheritdoc/>
    public void LookAt(Vector3d point, float seconds) => _control.LookAt(point, seconds);

    /// <inheritdoc/>
    public void Engage(int humanId) => _control.Engage(humanId);

    /// <inheritdoc/>
    public int NextRandom(int bound) => _control.NextRandom(bound);
    /// <summary>
    /// Runs his fight's gun in place of the game's: he stands, turns onto the target and fires once he has reacted, in
    /// bursts, at whoever he sees or where he saw them a moment ago. With nothing to fire at, the game's own fight moves him.
    /// </summary>
    /// <param name="enemy">Where the fight believes the enemy is, in world units.</param>
    /// <returns>Whether this tick's fight was his.</returns>
    public bool Fight(Vector3d enemy)
    {
        // A grenade his patrol fight throws, or any move of its own under way, runs on the game's fight until it is done.
        if (_control.PatrolMoveUnderWay)
        {
            return Release();
        }

        if (_control.Weapon is not { } held)
        {
            return Release();
        }

        FireWeapon weapon = new(held.AmmoInClip, held.ClipSize, held.BurstSize, held.Category);
        if (!weapon.IsFirearm)
        {
            return Release();
        }

        Igi1HumanAi guard = _control.Guard;
        int tick = guard.LastTick;
        int target = _control.TargetId;
        bool seen = _control.SeesTarget;
        if (seen)
        {
            // Only a target he sees tells him where to aim; the true position of one he does not is not his to know.
            _lastSeenAim = _control.TargetAimPoint;
            _lastSeenTick = tick;
        }
        else if (_lastSeenTick < 0)
        {
            _lastSeenAim = enemy;
        }

        Vector3d eye = guard.EyePosition();
        FireSituation situation = new(
            tick,
            seen,
            _lastSeenAim,
            Vector3d.Distance(eye, _lastSeenAim),
            Peripheral: seen && !_control.TargetInPrimaryCone,
            _lastSeenTick,
            weapon,
            _stealth.Director.FriendInLine(this, eye, _lastSeenAim),
            AccurateSlot: seen && _stealth.Director.ClaimAccurate(Id, target, tick),
            _stealth.AccuracyAgainst(target));
        FireOrder order = _fire.Update(situation);
        LastFire = order;

        // Walking the way his part in the squad gave him: he runs it, and fires as he goes when he faces his target.
        if (_following && _control.HasRoute)
        {
            Own(keepRoute: true);
            _control.RunAlongRoute();
            if (order.Action == FireAction.Fire && seen && _control.FacesForMovingFire(order.Point))
            {
                _control.PullTrigger(order.HitProbability * MovingAccuracy);
            }

            return true;
        }

        _following = false;
        switch (order.Action)
        {
            case FireAction.Hold when Mind.Role != SquadRole.None:
                // Where his part put him he stays, facing where he last saw them, not where the game's fight would take him.
                Own(keepRoute: false);
                _control.TurnToward(order.Point, HoldTolerance, level: true);
                _control.KeepPosture();
                return true;
            case FireAction.Hold:
                return Release();
            case FireAction.Reload:
                Own();
                _control.Reload(order.Point);
                return true;
            default:
                Own();
                _control.AimAndFire(order.Point, order.Action == FireAction.Fire, order.HitProbability, order.YawTolerance);
                return true;
        }
    }

    /// <summary>Gets what his trigger did on his last fight tick.</summary>
    public FireOrder LastFire { get; private set; }

    /// <inheritdoc/>
    public void CombatEnded()
    {
        _fire.Reset();
        _ownsFight = false;
        _lastSeenTick = -1;
    }

    /// <inheritdoc/>
    FireBurst IFireBursts.Begin(in FireWeapon weapon, double distance)
    {
        AiCombatBurst burst = _control.BeginBurst(new AiCombatWeaponState(weapon.AmmoInClip, weapon.ClipSize, weapon.BurstSize, weapon.Category), distance);
        return new FireBurst(burst.Rounds, burst.HitProbability);
    }

    // He takes the fight: whatever move the game's fight had him on is dropped, and its burst with it -- unless the move is the
    // squad's own.
    private void Own(bool keepRoute = false)
    {
        if (!_ownsFight)
        {
            if (!keepRoute)
            {
                _control.StopRoute();
            }

            _control.CancelBurst();
            _ownsFight = true;
        }
    }

    // He hands the fight back to the game's, which starts its own burst afresh.
    private bool Release()
    {
        if (_ownsFight)
        {
            _control.CancelBurst();
            _ownsFight = false;
        }

        return false;
    }
}
