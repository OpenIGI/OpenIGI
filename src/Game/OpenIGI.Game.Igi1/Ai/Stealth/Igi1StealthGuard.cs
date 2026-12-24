using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Animation;
using OpenIGI.Game.Animation.Ik;
using OpenIGI.Game.Player;
using OpenIGI.Game.Weapons;

namespace OpenIGI.Game.Igi1.Ai.Stealth;

/// <summary>
/// One Project I.G.I. guard run by the modern mind: his <see cref="GuardMind"/>, fed what his eyes sweep and what he hears, and
/// driving him through the orders his own script could give him (<see cref="GuardControl"/>). <b>Not retail.</b>
/// </summary>
public sealed class Igi1StealthGuard : IGuardLife, IGuardSenses, IGuardCombat, IGuardMovement, IStealthAgent, IFireBursts
{
    // How much of his accuracy a guard keeps firing on the move; how near facing he turns to where he holds.
    private const float MovingAccuracy = 0.5f;
    private const float HoldTolerance = 0.05f;

    // Where a noise is listened for: a little over the ground it was made on, so the ray does not graze it.
    private const double NoiseHeight = 0.3 * StealthTuning.Metre;

    // How far up a target, from his feet to the mark aimed at, the marks lie that tell how much of him cover hides.
    private static readonly double[] CoverMarks = [0.25, 0.6];

    // Actions the level gives a guard as part of its own business, which nothing short of a fight takes him from.
    private static readonly string[] SetPieces = ["AIAction_PlayAnimation", "AIAction_Activate", "AIAction_FireAtTask", "AIAction_FireAtNode"];

    private readonly GuardControl _control;
    private readonly Igi1Stealth _stealth;
    private readonly HashSet<int> _bodiesSeen = [];
    private readonly FireController _fire;
    private readonly Func<int, int> _random;
    private bool _ownsFight;
    private bool _following;
    private static readonly double StandingMark = Igi1HumanAi.DetectionMarkAboveFeet(crouching: false);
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

    /// <inheritdoc/>
    public int CleanMisses => _fire.CleanMisses;

    /// <inheritdoc/>
    public void ForgetMisses() => _fire.ForgetMisses();

    /// <summary>A round he fired has hit a player: his fire is not missing, and the base knows whom he fights has been hit.</summary>
    public void RoundHit()
    {
        _fire.RoundHit();
        _stealth.Director.ReportHit(Id, _stealth.Director.Tick);
    }

    /// <summary>Gets a value indicating whether he calls out for himself: his mind has him call, so the game's one shout a fight is not made.</summary>
    public bool CallsOutHimself => true;

    /// <summary>
    /// Has him call something out. The game's guards have six shouts, all at an enemy found; both of his calls are one of them.
    /// </summary>
    /// <param name="bark">The call.</param>
    public void Say(Bark bark) => _control.Say(_stealth.NextShout(_random));

    /// <inheritdoc/>
    public void Spray(int ticks) => _fire.Spray(ticks);

    /// <inheritdoc/>
    public bool Spraying => _fire.Spraying(_control.Guard.LastTick);

    /// <inheritdoc/>
    /// <remarks>Read from the humans the game offers his eyes each tick, whether or not he sees them.</remarks>
    public Vector3d? WhereIs(int humanId)
    {
        foreach (AiDetectionCandidate human in _control.OfferedHumans)
        {
            if (human.Id == humanId)
            {
                return human.Feet;
            }
        }

        return null;
    }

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
    public Vector3d Forward => Level(_control.Guard.CurrentEyeOrientation);

    /// <inheritdoc/>
    /// <remarks>His eye before his mind's glance turns it: <see cref="Forward"/> with <see cref="EyeTurn"/> taken back out.</remarks>
    public Vector3d Facing => Level(Igi1HumanAi.TurnedBy(-Mind.HeadTurn, _control.Guard.CurrentEyeOrientation));

    // The way an eye looks, level.
    private static Vector3d Level(Matrix3f eye)
    {
        Vector3d ahead = eye.Transposed().Transform(new Vector3d(0.0, 1.0, 0.0));
        double length = Math.Sqrt((ahead.X * ahead.X) + (ahead.Y * ahead.Y));
        return length > 0.0 ? new Vector3d(ahead.X / length, ahead.Y / length, 0.0) : new Vector3d(0.0, 1.0, 0.0);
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
    /// <remarks>He sees the way he faces whether the player has him in view or not: a guard nobody watches still turns to look.</remarks>
    public bool EyeFollowsBody => true;

    /// <inheritdoc/>
    /// <remarks>His look as his mind has it (<see cref="GuardMind.Look"/>): his trunk comes round after his head, and his head tips.</remarks>
    public BodyLook Look => Mind.Look;

    /// <inheritdoc/>
    /// <remarks>His fight from cover (<see cref="GuardMind.Peek"/>): the body crouches behind it or leans round it, and looks out.</remarks>
    public BodyPeek Peek => Mind.Peek.Pose(_stealth.Director.Tick);

    /// <inheritdoc/>
    public BodyReaction Reaction => Mind.ReactionAt(_stealth.Director.Tick);

    /// <inheritdoc/>
    /// <remarks>As his state of mind has him turn (<see cref="StealthTuning.TurnOf"/>): quickest in a fight.</remarks>
    public TurnManner Turn => _stealth.Director.Tuning.TurnOf(Mind.Tier);

    /// <inheritdoc/>
    public BodyGesture Gesture => Mind.GestureAt(_stealth.Director.Tick);

    /// <inheritdoc/>
    /// <remarks>
    /// As his mind carries it (<see cref="GuardMind.GunUp"/>) -- but in a fight on the run it stays as the game's own run has it:
    /// that clip is the fight's.
    /// </remarks>
    public bool GunUp => Mind.GunUp && Alive && (Mind.Tier != StealthTier.Combat || _control.BodyState != HumanSoldierStates.RunState);

    /// <inheritdoc/>
    public bool TorchOn => Mind.TorchOn && Alive;

    /// <inheritdoc/>
    public float LightHere => _stealth.LightByTheHour(_control.Guard.Position);

    /// <inheritdoc/>
    public bool StandsAtEase => Alive && _control.StandsAtEase;

    /// <inheritdoc/>
    public float Health => _stealth.HealthOf(_control.Guard);

    /// <inheritdoc/>
    public bool Moving => _following && _control.HasRoute;

    /// <inheritdoc/>
    public bool BetweenBursts => _fire.BurstsFired > 0 && LastFire.Why == FireHold.Pausing;

    /// <inheritdoc/>
    public bool FireBlocked =>
        (LastFire.Why == FireHold.Friend || Moving) && _lastSeenTick >= 0
        && _stealth.Director.FriendInLine(this, _control.Guard.ViewPosition(), _lastSeenAim);

    /// <inheritdoc/>
    public void StopPath()
    {
        _control.StopRoute();
        _following = false;
    }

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
    public void BeforeIdle()
    {
        int tick = _control.Guard.LastTick;
        if (!_watched && (tick + Id) % WatchEveryTicks == 0)
        {
            _watched = InPlayersView(lineKnownClear: false);
        }

        Mind.Think(tick);

        // Shoulder the gun while identifying a close threat. Only the fight
        // can aim and fire, after checking sight, facing and the line of fire.
        Igi1HumanAi guard = _control.Guard;
        if (Mind.RaiseWeaponBy >= tick && CanBeTakenOver && !guard.WalksForward && !guard.IsMovingInCombat
            && guard.Body is HumanSoldierBodyMachine
            && guard.CombatState is HumanSoldierStates.StandState or HumanSoldierStates.RackState or HumanSoldierStates.ReadyState
            && _control.Weapon is { AmmoInClip: > 0, Category: WeaponCategory.Gun or WeaponCategory.Pistol or WeaponCategory.Shotgun })
        {
            guard.RaiseWeapon();
        }
    }

    // How often a guard the player has never had in view is asked whether he is in it now: twice a second, each guard on his
    // own tick.
    private const int WatchEveryTicks = 15;

    // Whether the player has ever had him in view: a guard never yet in it takes longer to be sure of the player. Not kept
    // in a save: read back, each guard is as one never looked at.
    private bool _watched;

    // Whether he is in the player's own view now: within its angle across the ground, with a clear line between their eyes.
    // Where nothing is known of the player or of the way they look, he counts as in it.
    private bool InPlayersView(bool lineKnownClear)
    {
        if (_stealth.Enemy is not { } player || (player.Alive && player.Look is null))
        {
            return true;
        }

        if (!player.Alive || player.Look is not { } look)
        {
            return false;
        }

        Vector3d eye = _control.Guard.EyePosition();
        double x = eye.X - player.Eye.X, y = eye.Y - player.Eye.Y;
        double away = Math.Sqrt((x * x) + (y * y));
        if (away >= 1.0 && ((x * look.X) + (y * look.Y)) / away < SimMath.Cos(_stealth.Director.Tuning.WatchedHalfAngle))
        {
            return false;
        }

        return lineKnownClear || CanSee(player.Eye, eye);
    }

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
        double azimuth = 0.0;
        if (sighting.Visible)
        {
            (distance, double elevation, azimuth) = sighting.Eye.Locate(human.Mark);
            if (distance <= sighting.Eye.Primary.Length && elevation < sighting.Eye.Primary.Alpha && azimuth < sighting.Eye.Primary.Gamma)
            {
                (zone, range) = (SightZone.Primary, sighting.Eye.Primary.Length);
            }
            else
            {
                (zone, range) = (SightZone.Peripheral, sighting.Eye.Secondary.Length);
            }
        }

        // He sees them, so they could see him: looking his way, they have had him in view.
        if (!_watched && sighting.Visible)
        {
            _watched = InPlayersView(lineKnownClear: true);
        }

        (float visibility, TargetStance stance) = _stealth.VisibilityOf(human, sighting.Tick);
        return Mind.Observe(
            new StealthSighting(human.Id, human.Feet, distance, zone, range, visibility, Alive: true, stance, (float)azimuth, Unwatched: !_watched),
            sighting.Tick);
    }

    /// <inheritdoc/>
    public bool? Stimulus(ref GuardStimulus stimulus)
    {
        int tick = _control.Guard.LastTick;
        if (stimulus.Kind == GuardStimulusKind.FallenFriend)
        {
            NoteFallenFriend(stimulus, tick);
            return true;
        }

        // A friend's round that hits him is no intruder's: nothing for his mind to go on, nor for his script to turn on the friend.
        if (stimulus.Kind == GuardStimulusKind.Damage && _stealth.SameSide(_control.Guard, stimulus.Source))
        {
            return true;
        }

        return Classify(stimulus) is { } known ? Perceive(stimulus, known, tick) : null;
    }

    // A body hidden away is not found, and one he, or another, is seeing to is not yet known: either is looked for again each
    // sweep. One the base knows of is done with.
    private void NoteFallenFriend(in GuardStimulus stimulus, int tick)
    {
        if (_bodiesSeen.Contains(stimulus.Source))
        {
            return;
        }

        int fallen = _stealth.RuntimeIdOf(stimulus.Source);
        Mind.FoundBody(fallen, stimulus.Position, tick);
        if (_stealth.Director.Bodies.TryGetValue(fallen, out StealthBody? body) && (body.Handling & StealthBodyHandling.Reported) != 0)
        {
            _bodiesSeen.Add(stimulus.Source);
        }
    }

    // What a stimulus of the game's is to his mind, or null for one it has no word for.
    private static StealthStimulusKind? Classify(in GuardStimulus stimulus) => stimulus.Kind switch
    {
        GuardStimulusKind.Gunshot when stimulus.SameSide => StealthStimulusKind.FriendFiring,
        GuardStimulusKind.Gunshot => HearingModel.IsQuietShot(stimulus.Range) ? StealthStimulusKind.Noise : StealthStimulusKind.Gunshot,
        GuardStimulusKind.Noise => StealthStimulusKind.Noise,
        GuardStimulusKind.RoundMissed or GuardStimulusKind.RoundPassed => StealthStimulusKind.NearMiss,
        GuardStimulusKind.Damage => StealthStimulusKind.Damage,
        GuardStimulusKind.Alert => StealthStimulusKind.Alert,
        GuardStimulusKind.Grenade when stimulus.Event == AiEvent.GrenadeLand => StealthStimulusKind.Grenade,
        GuardStimulusKind.Explosion or GuardStimulusKind.Grenade or GuardStimulusKind.Flashbang => StealthStimulusKind.Explosion,
        _ => null,
    };

    // A round the game put past his head is named for one: enough of them put his head down.
    private bool PastHisHead(StealthStimulusKind known, Vector3d position) =>
        known == StealthStimulusKind.NearMiss
        && Vector3d.Distance(_control.Guard.EyePosition(), position) <= _stealth.Director.Tuning.SuppressedRadius;

    // Hands a stimulus his mind has a word for to it, as far as he hears it: true once his mind has taken it, or it was too
    // muffled to reach him; null to leave it to his script.
    private bool? Perceive(in GuardStimulus stimulus, StealthStimulusKind known, int tick)
    {
        // A round's own point is where it passed; where it came from is where he looks for the shooter.
        Vector3d at = known == StealthStimulusKind.NearMiss && stimulus.From is { } from ? from : stimulus.Position;
        double spread = 0.0;
        double heard = Vector3d.Distance(_control.Guard.Position, stimulus.Position);
        HeardEvent? what = PastHisHead(known, stimulus.Position) ? HeardEvent.RoundPast : null;
        double reach = stimulus.Range;
        if (stimulus.Kind is GuardStimulusKind.Gunshot or GuardStimulusKind.Noise)
        {
            if (!Hears(ref at, stimulus.Range, out spread, out heard))
            {
                // Muffled past its reach: he heard nothing, and nor does his script.
                return true;
            }

            (known, what, reach) = Told(stimulus, known, heard);
        }

        // A shot's source is the shooter's task id; his mind names a friend by runtime id.
        int source = known == StealthStimulusKind.FriendFiring ? _stealth.RuntimeIdOf(stimulus.Source) : stimulus.Source;
        float far = reach > 0.0 ? (float)Math.Clamp(heard / reach, 0.0, 1.0) : 0f;
        return Mind.Hear(new StealthStimulus(known, at, source, spread, what, far), tick) ? true : null;
    }

    // What a noise or a shot heard from so far off is to him, and how far a thing of that kind carries: a quiet shot right by
    // him he knows for a shot; a round striking right by him is as good as one past his head, short of a fight, which reads
    // its own; footsteps are someone a way off or someone close by.
    private (StealthStimulusKind Kind, HeardEvent? What, double Reach) Told(in GuardStimulus stimulus, StealthStimulusKind known, double heard)
    {
        if (known != StealthStimulusKind.Noise)
        {
            return (known, null, stimulus.Range);
        }

        if (stimulus.Kind == GuardStimulusKind.Gunshot)
        {
            return heard <= HearingModel.QuietShotKnownWithin
                ? (StealthStimulusKind.Gunshot, null, stimulus.Range)
                : (known, null, stimulus.Range);
        }

        double byHim = _stealth.Director.Tuning.Events.Of(HeardEvent.RoundPast).Range;
        return stimulus.Sound switch
        {
            HeardEvent.Footstep => (known, HearingModel.FootstepAt(heard, stimulus.Range), stimulus.Range),
            HeardEvent.RoundStrike when heard <= byHim && Mind.Tier != StealthTier.Combat => (StealthStimulusKind.NearMiss, (HeardEvent?)null, byHim),
            _ => (known, stimulus.Sound, stimulus.Range),
        };
    }

    // Whether a noise reaches him through whatever stands between, and if so where he takes it to have been, and how far off
    // that guess may be.
    private bool Hears(ref Vector3d at, double radius, out double spread, out double heard)
    {
        Vector3d eye = _control.Guard.EyePosition();
        double straight = Vector3d.Distance(eye, at);
        bool clear = _control.CanSeeBetween(eye, new Vector3d(at.X, at.Y, at.Z + NoiseHeight));
        heard = HearingModel.HeardDistance(straight, clear);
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
    public void Halt()
    {
        _control.ClearActions();
        StopPath();
    }

    /// <inheritdoc/>
    /// <remarks>The game's own kneel, held as its patrols hold a crouch: the body gets down and up again with the game's clips.</remarks>
    public void Kneel() => _control.Kneel();

    /// <inheritdoc/>
    public bool Kneeling => _control.Kneeling;

    /// <summary>Gets that a change of gait in mid stride, as one sent on at a walk makes, leaves him going as he went: no jump.</summary>
    public bool KeepsPaceOnGaitChange => true;

    /// <inheritdoc/>
    public void LookAt(Vector3d point, float seconds) => _control.LookAt(point, seconds);

    /// <inheritdoc/>
    public void Engage(int humanId) => _control.Engage(humanId);

    /// <inheritdoc/>
    public int NextRandom(int bound) => _control.NextRandom(bound);
    /// <summary>
    /// Runs his fight's gun in place of the game's: he stands, turns onto the target and fires once he has reacted, in
    /// bursts, at whoever he sees or where he saw them a moment ago. From cover he fires only looked out of it, and reloads behind
    /// it (<see cref="CoverPeek"/>). Without a shot he watches the last report or the approach he was sent to cover.
    /// </summary>
    /// <param name="enemy">Where the fight believes the enemy is, in world units.</param>
    /// <returns>Whether this tick's fight was his.</returns>
    public bool Fight(Vector3d enemy)
    {
        // A grenade his patrol fight throws, or any move of its own under way, runs on the game's fight until it is done.
        if (_control.PatrolMoveUnderWay || _control.Weapon is not { } held)
        {
            return Release();
        }

        FireWeapon weapon = new(held.AmmoInClip, held.ClipSize, held.BurstSize, held.Category);
        if (!weapon.IsFirearm)
        {
            return Release();
        }

        int tick = _control.Guard.LastTick;
        bool seen = _control.SeesTarget;
        UpdateAim(enemy, tick, seen);
        FireOrder order = _fire.Update(Situation(weapon, tick, seen));
        LastFire = order;
        CoverPeek peek = Mind.Peek;
        float clip = weapon.ClipSize > 0 ? weapon.AmmoInClip / (float)weapon.ClipSize : 1f;
        peek.Update(new PeekSituation(tick, clip, order.Action == FireAction.Reload, _fire.LastShotTick, FacingCosine(_lastSeenAim), seen));

        if (_following && _control.HasRoute)
        {
            RunSquadRoute(order, seen);
            return true;
        }

        _following = false;
        return Carry(order, peek, tick);
    }

    // Where he aims: where he sees the target, else where the base last knew them, else where his own mind has them.
    private void UpdateAim(Vector3d enemy, int tick, bool seen)
    {
        if (seen)
        {
            // Only a target he sees tells him where to aim; the true position of one he does not is not his to know.
            _lastSeenAim = _control.TargetAimPoint;
            _lastSeenTick = tick;
        }
        else if (!Mind.KeepsItToHimself && _stealth.Director.TryLastKnown(_control.TargetId, out Vector3d known, out int when) && when > _lastSeenTick)
        {
            // Out of his sight, the base knows better where they are -- a friend sees them, or their shot gave them away: he
            // turns there, at the height he last aimed, or a standing body's where he has not seen them in this fight.
            _lastSeenAim = new Vector3d(known.X, known.Y, _lastSeenTick < 0 ? known.Z + StandingMark : _lastSeenAim.Z);
        }
        else if (_lastSeenTick < 0)
        {
            // Not seen by him in this fight, and the base no wiser: where his own mind has them, if it is his mind's fight.
            Vector3d focus = Mind.Focus;
            _lastSeenAim = Mind.Tier == StealthTier.Combat ? new Vector3d(focus.X, focus.Y, focus.Z + StandingMark) : enemy;
        }
    }

    // What his gun has to go on this tick, aimed where he last saw the target.
    private FireSituation Situation(in FireWeapon weapon, int tick, bool seen)
    {
        Igi1HumanAi guard = _control.Guard;
        int target = _control.TargetId;
        Vector3d eye = guard.EyePosition();
        return new FireSituation(
            tick,
            seen,
            _lastSeenAim,
            Vector3d.Distance(eye, _lastSeenAim),
            Peripheral: seen && !_control.TargetInPrimaryCone,
            _lastSeenTick,
            weapon,
            // From where his rounds leave -- his body's line at the view's height, not the eye bone ahead of it.
            _stealth.Director.FriendInLine(this, guard.ViewPosition(), _lastSeenAim),
            // Kept down by fire, his aim is off: he is none of the few who shoot straight.
            AccurateSlot: seen && !Mind.SuppressedAt(tick) && _stealth.Director.ClaimAccurate(Id, target, tick),
            _stealth.AccuracyAgainst(target),
            seen && _fire.WeighsExposure(tick) ? ExposureOf(target, eye, _lastSeenAim) : default,
            BehindCover: Mind.Peek.InCover && Mind.Peek.Stance == PeekStance.In,
            ReactByTick: seen ? Mind.Find(target)?.ReadyTick : null);
    }

    // Walking the way his part in the squad gave him: he runs it, and fires as he goes when he faces his target.
    private void RunSquadRoute(in FireOrder order, bool seen)
    {
        Own(keepRoute: true);
        _control.RunAlongRoute();
        if (order.Action == FireAction.Fire && seen && _control.FacesForMovingFire(order.Point))
        {
            _control.PullTrigger(order.HitProbability * MovingAccuracy);
        }
    }

    // Carries out a fire order standing: kept behind cover, held where his part put him, reloading, or aiming and firing.
    private bool Carry(in FireOrder order, CoverPeek peek, int tick)
    {
        if (peek.Hidden(tick) && order.Action != FireAction.Reload)
        {
            // Behind his cover he keeps his gun up on where they were, the trigger held, till he looks out again.
            Own();
            _control.AimAndFire(order.Point, pull: false, 0f, order.YawTolerance);
            return true;
        }

        switch (order.Action)
        {
            case FireAction.Hold when Mind.Tier == StealthTier.Combat:
                // Recognition can precede the next visibility sweep. Keep aiming during that gap so the
                // patrol combat arm cannot start an unrelated chase or roll before the first shot.
                Own(keepRoute: false);
                Vector3d watch = order.Why == FireHold.NoTarget && Mind.FlankWatch is { } approach
                    && Vector3d.Distance(Feet, Mind.MoveGoal) <= 2 * StealthTuning.Metre
                    ? approach : order.Point;
                _control.TurnToward(watch, HoldTolerance, level: true);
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

    /// <summary>
    /// Gets how a target he sees is exposed to him: how fast he moves and whether at him or across him, how much of him below
    /// the mark aimed at is hidden -- two more marks, a quarter and six tenths of the way up him -- and how many fight him.
    /// </summary>
    /// <param name="target">The target.</param>
    /// <param name="eye">The guard's eye, in world units.</param>
    /// <param name="aim">The mark on the target he aims at.</param>
    /// <returns>The exposure.</returns>
    internal TargetExposure ExposureOf(int target, Vector3d eye, Vector3d aim)
    {
        int attackers = _stealth.Director.FightersOf(target);
        if (!_stealth.TryMotion(target, out Vector3d feet, out Vector3d perTick))
        {
            return new TargetExposure(0f, 0f, 0f, attackers);
        }

        double step = Math.Sqrt((perTick.X * perTick.X) + (perTick.Y * perTick.Y));
        Vector3d mine = Feet;
        double toX = mine.X - aim.X, toY = mine.Y - aim.Y;
        double away = Math.Sqrt((toX * toX) + (toY * toY));
        double off = 0.0;
        if (step > 0.0 && away > 0.0)
        {
            double cosine = Math.Clamp(((perTick.X * toX) + (perTick.Y * toY)) / (step * away), -1.0, 1.0);
            off = SimMath.Acos(cosine) * 180.0 / Math.PI;
        }

        int hidden = 0;
        double height = aim.Z - feet.Z;
        if (height > 0.0)
        {
            foreach (double share in CoverMarks)
            {
                hidden += _control.CanSeeBetween(eye, new Vector3d(aim.X, aim.Y, feet.Z + (height * share)), target) ? 0 : 1;
            }
        }

        float speed = (float)(step * StealthTuning.TicksPerSecond / StealthTuning.Metre);
        return new TargetExposure(speed, (float)off, hidden / (float)(CoverMarks.Length + 1), attackers);
    }

    // The cosine of the turn between where he faces and a point.
    private float FacingCosine(Vector3d point)
    {
        Vector3d feet = Feet;
        double dx = point.X - feet.X, dy = point.Y - feet.Y;
        double length = Math.Sqrt((dx * dx) + (dy * dy));
        Vector3d ahead = Forward;
        return length > 0.0 ? (float)(((ahead.X * dx) + (ahead.Y * dy)) / length) : 1f;
    }

    /// <summary>Gets what his trigger did on his last fight tick.</summary>
    public FireOrder LastFire { get; private set; }

    /// <inheritdoc/>
    public void CombatEnded()
    {
        _fire.Reset();
        _following = false;
        LastFire = default;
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
