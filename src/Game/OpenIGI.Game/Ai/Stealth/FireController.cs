using OpenIGI.Core.Numerics;
using OpenIGI.Game.Weapons;

namespace OpenIGI.Game.Ai.Stealth;

/// <summary>What a guard's gun does this tick.</summary>
public enum FireAction
{
    /// <summary>Nothing to fire at: the fight is not his to run this tick.</summary>
    Hold,

    /// <summary>Gun up on the point, trigger released.</summary>
    Aim,

    /// <summary>Gun up on the point, trigger pulled once his facing settles.</summary>
    Fire,

    /// <summary>Reloading.</summary>
    Reload,
}

/// <summary>Why a guard's trigger is not pulled this tick, for the debug overlay and the tests.</summary>
public enum FireHold
{
    /// <summary>It is pulled.</summary>
    None,

    /// <summary>He has only just seen his target.</summary>
    Reacting,

    /// <summary>A friend stands in his line of fire.</summary>
    Friend,

    /// <summary>Between bursts.</summary>
    Pausing,

    /// <summary>His clip is being refilled.</summary>
    Reloading,

    /// <summary>He neither sees his target nor saw him recently enough to fire where he was.</summary>
    NoTarget,
}

/// <summary>How a gun is fired between bursts.</summary>
public enum FireCadence
{
    /// <summary>Bursts from an automatic: short pauses.</summary>
    Automatic,

    /// <summary>Aimed shots from a pistol.</summary>
    SemiAutomatic,

    /// <summary>A shotgun: a slower shot than a pistol's.</summary>
    Shotgun,

    /// <summary>A single-shot rifle: long, deliberate pauses.</summary>
    Sniper,
}

/// <summary>The state of a guard's gun as his fire reads it.</summary>
/// <param name="AmmoInClip">Rounds left in the clip.</param>
/// <param name="ClipSize">Rounds a full clip holds.</param>
/// <param name="BurstSize">The most rounds the gun fires in one burst.</param>
/// <param name="Category">What sort of weapon it is.</param>
public readonly record struct FireWeapon(int AmmoInClip, int ClipSize, int BurstSize, WeaponCategory Category)
{
    /// <summary>Gets whether a guard's fire can run this weapon at all: a gun, a pistol or a shotgun.</summary>
    public bool IsFirearm => Category is WeaponCategory.Gun or WeaponCategory.Pistol or WeaponCategory.Shotgun;

    /// <summary>Gets how the weapon is fired between bursts.</summary>
    public FireCadence Cadence => Category switch
    {
        WeaponCategory.Pistol => FireCadence.SemiAutomatic,
        WeaponCategory.Shotgun => FireCadence.Shotgun,
        _ when BurstSize <= 1 && ClipSize <= 10 => FireCadence.Sniper,
        _ => FireCadence.Automatic,
    };
}

/// <summary>A burst as the level's combat rows size it.</summary>
/// <param name="Rounds">How many rounds.</param>
/// <param name="HitProbability">The chance each round hits, before the fire's own modifiers.</param>
public readonly record struct FireBurst(int Rounds, float HitProbability);

/// <summary>Sizes a burst: the title's own combat rows.</summary>
public interface IFireBursts
{
    /// <summary>Sizes a burst at a distance.</summary>
    /// <param name="weapon">The gun.</param>
    /// <param name="distance">How far the target is, in world units.</param>
    /// <returns>The burst.</returns>
    FireBurst Begin(in FireWeapon weapon, double distance);
}

/// <summary>What a guard knows this tick that decides his fire.</summary>
/// <param name="Tick">The simulation tick.</param>
/// <param name="TargetSeen">Whether he sees his target now.</param>
/// <param name="Point">Where he aims: the target while seen, where he was last seen otherwise.</param>
/// <param name="Distance">How far the point is, in world units.</param>
/// <param name="Peripheral">Whether the target is out of the corner of his eye rather than in front of him.</param>
/// <param name="LastSeenTick">When the target was last seen, or a negative number for never.</param>
/// <param name="Weapon">His gun.</param>
/// <param name="FriendInLine">Whether a friend stands in his line of fire.</param>
/// <param name="AccurateSlot">Whether he is one of the few allowed to fire accurately at this target.</param>
/// <param name="AccuracyScale">His accuracy for how he and the target move and how well the target is lit: 1 for none.</param>
/// <param name="Exposure">How the target is exposed to him, for the wait before his rounds can hit; the default for standing in the open, fought by him alone.</param>
/// <param name="BehindCover">Whether he is behind cover and can top up even if the last sweep still sees the target.</param>
/// <param name="ReactByTick">When the guard expects to be ready for a close threat, including recognition.</param>
public readonly record struct FireSituation(
    int Tick,
    bool TargetSeen,
    Vector3d Point,
    double Distance,
    bool Peripheral,
    int LastSeenTick,
    FireWeapon Weapon,
    bool FriendInLine,
    bool AccurateSlot,
    float AccuracyScale,
    TargetExposure Exposure = default,
    bool BehindCover = false,
    int? ReactByTick = null);

/// <summary>What a guard's gun does this tick.</summary>
/// <param name="Action">Hold, aim, fire or reload.</param>
/// <param name="Point">Where he aims, in world units.</param>
/// <param name="HitProbability">The chance each round fired hits.</param>
/// <param name="YawTolerance">How far off the point his facing may be for him to fire, in radians.</param>
/// <param name="Why">Why the trigger is not pulled, or <see cref="FireHold.None"/>.</param>
public readonly record struct FireOrder(FireAction Action, Vector3d Point, float HitProbability, float YawTolerance, FireHold Why);

/// <summary>
/// One guard's trigger: how soon he fires on a target he has just seen, how long his bursts are, how long he pauses
/// between them, how well he shoots, when he fires where the target was, and when he reloads. <b>Not retail.</b>
/// </summary>
/// <remarks>
/// <para>
/// A target who comes into his sight cannot be hit at first (<see cref="HitDelay"/>): he fires, and his rounds go wide, for a
/// wait that goes by how the target is exposed. The wait starts afresh only for a target he has not seen for
/// <see cref="StealthTuning.HitDelayResetTicks"/>, or who reappears more than <see cref="StealthTuning.HitDelayResetDistance"/>
/// from where he was lost -- so breaking his sight and coming out somewhere else buys the wait again, and coming out where he
/// went in does not. A target lost is fired at where he was for <see cref="StealthTuning.HoldFireLeastTicks"/> to
/// <see cref="StealthTuning.HoldFireMostTicks"/>; then the fire is held.
/// </para>
/// <para>
/// The game's own fight holds fire until the guard's yaw <em>and</em> pitch are within two degrees of a tracked aim point,
/// which a moving target, the guard's recoil and the crowding limit keep failing: the guard aims and never fires. This
/// fire is judged on the yaw only, against a tolerance that widens as the target nears, and the trigger is held only by
/// what a player can read: a short reaction when the target is first seen, a friend in the line of fire, the pause
/// between bursts and the reload.
/// </para>
/// <para>
/// It counts its bursts by the clip draining, so time the body spends getting into its firing pose is not counted
/// against the burst. Everything is in ticks and drawn from the guard's own random stream.
/// </para>
/// </remarks>
public sealed class FireController
{
    private readonly StealthTuning _tuning;
    private readonly IFireBursts _bursts;
    private readonly Func<int, int> _random;

    private bool _seenLast;
    private int _lostTick = -1;
    private Vector3d _seenAt;
    private int _hitFrom = -1;
    private int _fireOnTicks;
    private int _readyTick;
    private int _burstLeft;
    private float _burstHitProbability;
    private int _pauseUntil;
    private int _burstsFired;
    private int _lastAmmo = -1;
    private bool _reloading;
    private int _lastShotTick = -1;

    // Of the burst under way: whether a round of it was fired with every chance to hit, and whether one of his has hit; and how
    // many such bursts running have hit nothing.
    private bool _burstMeant;
    private bool _burstHit;
    private int _cleanMisses;

    // His wild fire: how long it is to last from its first round, the tick he was first let to fire it, and the tick it is over.
    private int _sprayFor;
    private int _sprayAsked = -1;
    private int _sprayUntil;

    /// <summary>Initializes a new instance of the <see cref="FireController"/> class.</summary>
    /// <param name="tuning">The tuning.</param>
    /// <param name="bursts">The title's burst sizing.</param>
    /// <param name="random">The guard's random stream: a number from zero up to, not including, the bound.</param>
    public FireController(StealthTuning tuning, IFireBursts bursts, Func<int, int> random)
    {
        _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
        _bursts = bursts ?? throw new ArgumentNullException(nameof(bursts));
        _random = random ?? throw new ArgumentNullException(nameof(random));
    }

    /// <summary>Gets the tick from which he may fire on the target he sees.</summary>
    public int ReadyTick => _readyTick;

    /// <summary>Gets how many rounds of the burst under way are left.</summary>
    public int BurstLeft => _burstLeft;

    /// <summary>Gets the tick his clip last lost a round, or a negative number for none since <see cref="Reset"/>.</summary>
    public int LastShotTick => _lastShotTick;

    /// <summary>Gets how many bursts he has fired at this target without losing him.</summary>
    public int BurstsFired => _burstsFired;

    /// <summary>
    /// Gets how many bursts running he has fired with every chance to hit -- his target in sight, the wait over, one of the few
    /// allowed to shoot accurately -- without a round of his hitting.
    /// </summary>
    public int CleanMisses => _cleanMisses;

    /// <summary>Tells him a round of his has hit: his bursts are not missing.</summary>
    public void RoundHit()
    {
        _burstHit = true;
        _cleanMisses = 0;
    }

    /// <summary>Forgets the bursts that missed: he has done something about them.</summary>
    public void ForgetMisses() => _cleanMisses = 0;

    /// <summary>Gets the tick the wait before his rounds can hit last started, or a negative number before it ever has.</summary>
    public int HitDelayFrom => _hitFrom;

    /// <summary>Gets whether how the target is exposed still matters to his fire at a tick: he has yet to see him, or the wait may still be running.</summary>
    /// <param name="tick">The tick.</param>
    /// <returns>Whether it does.</returns>
    public bool WeighsExposure(int tick) => !_seenLast || _hitFrom < 0 || tick - _hitFrom <= _tuning.HitDelays.MostTicks;

    /// <summary>Gets the narrowest yaw a guard must settle within to fire at a distance.</summary>
    /// <param name="tuning">The tuning.</param>
    /// <param name="distance">How far the target is, in world units.</param>
    /// <returns>The tolerance, in radians: three degrees, or the angle 0.6 m at the target makes, whichever is wider.</returns>
    public static float YawToleranceAt(StealthTuning tuning, double distance)
    {
        ArgumentNullException.ThrowIfNull(tuning);
        float width = (float)SimMath.Atan2(tuning.FireSettleWidth, Math.Max(distance, 1.0));
        return Math.Max(tuning.MinimumFireYaw, width);
    }

    /// <summary>Gets how many ticks a guard takes to fire on a target he has just seen.</summary>
    /// <param name="tuning">The tuning.</param>
    /// <param name="distance">How far the target is, in world units.</param>
    /// <param name="peripheral">Whether the target was caught out of the corner of his eye.</param>
    /// <returns>The reaction, in ticks.</returns>
    public static int ReactionTicksFor(StealthTuning tuning, double distance, bool peripheral)
    {
        ArgumentNullException.ThrowIfNull(tuning);
        double metres = Math.Max(0.0, distance) / StealthTuning.Metre;
        int ticks = tuning.ReactionTicks + (int)(metres * tuning.ReactionTicksPerMetre);
        return peripheral ? ticks + tuning.PeripheralReactionTicks : ticks;
    }

    /// <summary>Gets how much of a guard's accuracy is left against a target for how the target moves and how dim he is.</summary>
    /// <param name="gait">How the target moves.</param>
    /// <param name="light">The light the target stands in, from 0 (dark) to 1.</param>
    /// <returns>The share: 0.7 against a runner, 0.85 against a walker, and four fifths of that in the dark.</returns>
    public static float AccuracyScaleFor(StealthGait gait, float light)
    {
        float scale = gait switch
        {
            StealthGait.Running => 0.7f,
            StealthGait.Walking => 0.85f,
            _ => 1f,
        };
        return light < 0.25f ? scale * 0.8f : scale;
    }

    /// <summary>
    /// Has him fire wild for a while: at once, with none of the wait a target new to his sight is given, his rounds going wide,
    /// and facing his target only roughly. Only a gun that fires in bursts is fired so. It lasts from its first round, so the
    /// time his body takes to bring the gun up is not taken out of it; with no round out within
    /// <see cref="StealthTuning.SprayWaitTicks"/>, it is let go.
    /// </summary>
    /// <param name="ticks">How long, in ticks.</param>
    public void Spray(int ticks) => (_sprayFor, _sprayAsked) = (ticks, -1);

    /// <summary>Gets whether his fire is wild at a tick (<see cref="Spray"/>).</summary>
    /// <param name="tick">The tick.</param>
    /// <returns>Whether it is.</returns>
    public bool Spraying(int tick) => _sprayFor > 0 || tick < _sprayUntil;

    /// <summary>Forgets the fight: the next target seen is a new one, reacted to afresh.</summary>
    public void Reset()
    {
        _seenLast = false;
        _lostTick = -1;
        _seenAt = default;
        _hitFrom = -1;
        _fireOnTicks = 0;
        _readyTick = 0;
        _burstLeft = 0;
        _burstHitProbability = 0f;
        _pauseUntil = 0;
        _burstsFired = 0;
        _lastAmmo = -1;
        _reloading = false;
        _lastShotTick = -1;
        _burstMeant = false;
        _burstHit = false;
        _cleanMisses = 0;
        _sprayFor = 0;
        _sprayAsked = -1;
        _sprayUntil = 0;
    }

    /// <summary>Decides this tick's fire.</summary>
    /// <param name="situation">What he knows.</param>
    /// <returns>What his gun does.</returns>
    public FireOrder Update(in FireSituation situation)
    {
        int tick = situation.Tick;
        FireWeapon weapon = situation.Weapon;
        float yawTolerance = YawToleranceAt(_tuning, situation.Distance);

        CountRounds(weapon, tick);
        TrackSight(situation);
        if (situation.TargetSeen && situation.ReactByTick is { } ready)
        {
            _readyTick = Math.Min(_readyTick, ready);
        }
        if (_sprayFor > 0)
        {
            _sprayAsked = _sprayAsked < 0 ? tick : _sprayAsked;
            _sprayFor = tick - _sprayAsked > _tuning.SprayWaitTicks ? 0 : _sprayFor;
        }

        bool recent = situation.LastSeenTick >= 0 && tick - situation.LastSeenTick <= Math.Max(_fireOnTicks, _tuning.HoldFireLeastTicks);
        if (!situation.TargetSeen && !recent && !_reloading && !NeedsReload(weapon, seen: false))
        {
            return new FireOrder(FireAction.Hold, situation.Point, 0f, yawTolerance, FireHold.NoTarget);
        }

        if (_reloading || NeedsReload(weapon, situation.TargetSeen && !situation.BehindCover))
        {
            _reloading = weapon.AmmoInClip < weapon.ClipSize;
            if (_reloading)
            {
                _burstLeft = 0;
                _burstMeant = false;
                _burstHit = false;
                return new FireOrder(FireAction.Reload, situation.Point, 0f, yawTolerance, FireHold.Reloading);
            }
        }

        bool wild = Spraying(tick) && weapon.Cadence == FireCadence.Automatic;
        if (tick < _readyTick && !wild)
        {
            return new FireOrder(FireAction.Aim, situation.Point, 0f, yawTolerance, FireHold.Reacting);
        }

        if (situation.FriendInLine)
        {
            return new FireOrder(FireAction.Aim, situation.Point, 0f, yawTolerance, FireHold.Friend);
        }

        if (wild)
        {
            // Letting fly: one burst after another with no pause between, none of it aimed.
            if (_burstLeft <= 0)
            {
                _burstLeft = Math.Max(1, _bursts.Begin(weapon, situation.Distance).Rounds);
                _burstHitProbability = 0f;
            }

            return new FireOrder(FireAction.Fire, situation.Point, 0f, Math.Max(yawTolerance, _tuning.SprayYawTolerance), FireHold.None);
        }

        if (_burstLeft <= 0)
        {
            if (tick < _pauseUntil)
            {
                return new FireOrder(FireAction.Aim, situation.Point, 0f, yawTolerance, FireHold.Pausing);
            }

            FireBurst burst = _bursts.Begin(weapon, situation.Distance);
            _burstLeft = Math.Max(1, burst.Rounds);
            _burstHitProbability = burst.HitProbability;
        }

        float hit = situation.TargetSeen ? Accuracy(situation) : Math.Min(_tuning.SuppressHitProbability, _tuning.MaximumHitProbability);
        _burstMeant |= situation.TargetSeen && situation.AccurateSlot && hit > 0f;
        return new FireOrder(FireAction.Fire, situation.Point, hit, yawTolerance, FireHold.None);
    }

    // The chance each round fired at a target he sees hits: none while the wait since the target came into his sight runs, as
    // long as the target's exposure makes it now; then the level's own for the burst, worse for how the target moves and how
    // dim he is, and a share of it for a guard who is not one of the few allowed to shoot accurately.
    private float Accuracy(in FireSituation situation)
    {
        if (situation.Tick - _hitFrom < _tuning.HitDelays.Ticks(situation.Distance, situation.Exposure))
        {
            return 0f;
        }

        float hit = _burstHitProbability * Math.Clamp(situation.AccuracyScale, 0f, 1f);
        if (!situation.AccurateSlot)
        {
            hit *= _tuning.CrowdedAccuracyShare;
        }

        return Math.Clamp(hit, 0f, _tuning.MaximumHitProbability);
    }

    private bool NeedsReload(in FireWeapon weapon, bool seen)
    {
        if (weapon.ClipSize <= 0)
        {
            return false;
        }

        return weapon.AmmoInClip <= 0 || (!seen && weapon.AmmoInClip < weapon.ClipSize && weapon.AmmoInClip <= weapon.ClipSize * _tuning.ReloadWhenUnseenShare);
    }

    // The burst is counted off the clip as it drains; when it is spent he pauses for his gun's cadence.
    private void CountRounds(in FireWeapon weapon, int tick)
    {
        if (_lastAmmo >= 0 && weapon.AmmoInClip < _lastAmmo)
        {
            _lastShotTick = tick;
            if (_sprayFor > 0)
            {
                // The first round of his wild fire is out: it lasts its while from here.
                (_sprayUntil, _sprayFor) = (tick + _sprayFor, 0);
            }
        }

        if (_lastAmmo >= 0 && weapon.AmmoInClip < _lastAmmo && _burstLeft > 0)
        {
            _burstLeft -= _lastAmmo - weapon.AmmoInClip;
            if (_burstLeft <= 0)
            {
                _burstLeft = 0;
                _burstsFired++;
                _pauseUntil = tick + PauseTicks(weapon.Cadence);
                _cleanMisses = _burstMeant && !_burstHit ? _cleanMisses + 1 : _cleanMisses;
                _burstMeant = false;
                _burstHit = false;
            }
        }

        _lastAmmo = weapon.AmmoInClip;
    }

    // A target seen afresh is reacted to: half as long if he was lost only a moment ago. The wait before he can be hit starts
    // afresh if he was never seen, was lost long ago, or has come out well away from where he was lost. One lost is fired at
    // where he was for a while drawn then.
    private void TrackSight(in FireSituation situation)
    {
        int tick = situation.Tick;
        if (situation.TargetSeen && !_seenLast)
        {
            bool fresh = _lostTick < 0
                || tick - _lostTick > _tuning.HitDelayResetTicks
                || Vector3d.Distance(situation.Point, _seenAt) > _tuning.HitDelayResetDistance;
            if (fresh)
            {
                _hitFrom = tick;
            }

            int reaction = ReactionTicksFor(_tuning, situation.Distance, situation.Peripheral);
            bool quick = _lostTick >= 0 && tick - _lostTick <= _tuning.QuickReacquireTicks;
            if (quick)
            {
                reaction /= 2;
            }
            else
            {
                _burstsFired = 0;
            }

            // Keep the original deadline when a brief obstruction clears at the same spot.
            if (fresh || !quick || tick - _lostTick >= reaction)
            {
                _readyTick = tick + reaction;
            }
        }
        else if (!situation.TargetSeen && _seenLast)
        {
            // Out of his sight, the bursts that missed him are forgotten: it is not for those he moves.
            _cleanMisses = 0;
            _lostTick = tick;
            _fireOnTicks = _tuning.HoldFireLeastTicks + _random(Math.Max(0, _tuning.HoldFireMostTicks - _tuning.HoldFireLeastTicks) + 1);
        }

        if (situation.TargetSeen)
        {
            _seenAt = situation.Point;
        }

        _seenLast = situation.TargetSeen;
    }

    private int PauseTicks(FireCadence cadence)
    {
        (int least, int most) = cadence switch
        {
            FireCadence.SemiAutomatic => (6, 21),
            FireCadence.Shotgun => (15, 30),
            FireCadence.Sniper => (45, 75),
            _ => (6, 30),
        };
        return least + _random(most - least + 1);
    }
}
