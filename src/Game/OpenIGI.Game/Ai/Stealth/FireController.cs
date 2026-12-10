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

    /// <summary>Aimed single shots from a pistol or a shotgun.</summary>
    SemiAutomatic,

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
        WeaponCategory.Pistol or WeaponCategory.Shotgun => FireCadence.SemiAutomatic,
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
    float AccuracyScale);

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
    private int _readyTick;
    private int _burstLeft;
    private float _burstHitProbability;
    private int _pauseUntil;
    private int _burstsFired;
    private int _lastAmmo = -1;
    private bool _reloading;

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

    /// <summary>Gets how many bursts he has fired at this target without losing him.</summary>
    public int BurstsFired => _burstsFired;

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

    /// <summary>Forgets the fight: the next target seen is a new one, reacted to afresh.</summary>
    public void Reset()
    {
        _seenLast = false;
        _lostTick = -1;
        _readyTick = 0;
        _burstLeft = 0;
        _burstHitProbability = 0f;
        _pauseUntil = 0;
        _burstsFired = 0;
        _lastAmmo = -1;
        _reloading = false;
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

        bool recent = situation.LastSeenTick >= 0 && tick - situation.LastSeenTick <= _tuning.SuppressWindowTicks;
        if (!situation.TargetSeen && !recent && !_reloading && !NeedsReload(weapon, seen: false))
        {
            return new FireOrder(FireAction.Hold, situation.Point, 0f, yawTolerance, FireHold.NoTarget);
        }

        if (_reloading || NeedsReload(weapon, situation.TargetSeen))
        {
            _reloading = weapon.AmmoInClip < weapon.ClipSize;
            if (_reloading)
            {
                _burstLeft = 0;
                return new FireOrder(FireAction.Reload, situation.Point, 0f, yawTolerance, FireHold.Reloading);
            }
        }

        if (situation.TargetSeen && tick < _readyTick)
        {
            return new FireOrder(FireAction.Aim, situation.Point, 0f, yawTolerance, FireHold.Reacting);
        }

        if (situation.FriendInLine)
        {
            return new FireOrder(FireAction.Aim, situation.Point, 0f, yawTolerance, FireHold.Friend);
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
        return new FireOrder(FireAction.Fire, situation.Point, hit, yawTolerance, FireHold.None);
    }

    // The chance each round fired at a target he sees hits: the level's own for the burst, halved for the first and settling
    // back to all of it over the next two he keeps on the target, worse for how the target moves and how dim he is, and a share of it for
    // a guard who is not one of the few allowed to shoot accurately.
    private float Accuracy(in FireSituation situation)
    {
        float settled = Math.Min(1f, _tuning.FirstBurstAccuracy + (_tuning.AccuracyGainPerBurst * _burstsFired));
        float hit = _burstHitProbability * settled * Math.Clamp(situation.AccuracyScale, 0f, 1f);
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

        return weapon.AmmoInClip <= 0 || (!seen && weapon.AmmoInClip < weapon.ClipSize * _tuning.ReloadWhenUnseenShare);
    }

    // The burst is counted off the clip as it drains; when it is spent he pauses for his gun's cadence.
    private void CountRounds(in FireWeapon weapon, int tick)
    {
        if (_lastAmmo >= 0 && weapon.AmmoInClip < _lastAmmo && _burstLeft > 0)
        {
            _burstLeft -= _lastAmmo - weapon.AmmoInClip;
            if (_burstLeft <= 0)
            {
                _burstLeft = 0;
                _burstsFired++;
                _pauseUntil = tick + PauseTicks(weapon.Cadence);
            }
        }

        _lastAmmo = weapon.AmmoInClip;
    }

    // A target seen afresh is reacted to: half as long if he was lost only a moment ago, and his accuracy built up on him
    // is forgotten only once he has been lost for longer than that.
    private void TrackSight(in FireSituation situation)
    {
        int tick = situation.Tick;
        if (situation.TargetSeen && !_seenLast)
        {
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

            _readyTick = tick + reaction;
        }
        else if (!situation.TargetSeen && _seenLast)
        {
            _lostTick = tick;
        }

        _seenLast = situation.TargetSeen;
    }

    private int PauseTicks(FireCadence cadence)
    {
        (int least, int most) = cadence switch
        {
            FireCadence.SemiAutomatic => (10, 18),
            FireCadence.Sniper => (45, 75),
            _ => (12, 27),
        };
        return least + _random(most - least + 1);
    }
}
