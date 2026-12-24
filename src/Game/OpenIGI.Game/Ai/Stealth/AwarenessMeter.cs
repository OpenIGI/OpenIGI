using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Ai.Stealth;

/// <summary>
/// How sure one guard is of one human, nought to one: the meter a stealth game fills while he is watched, and empties once he
/// is gone. <b>Not retail</b>: Project I.G.I.'s guards see a human or do not.
/// </summary>
/// <remarks>
/// <para>
/// Filled at each sweep of the guard's eyes over the human (<see cref="Observe"/>) by the time passed over the time he takes
/// to be sure of someone there (<see cref="SecondsToDetect"/>): short right by him and long at the edge of how far he can be
/// made out, by where in his view the human is, how the human stands or moves, and the guard's frame of mind
/// (<see cref="DetectionTimes"/>). The light shortens how far he can be made out at all.
/// </para>
/// <para>
/// Emptied each tick (<see cref="Fade"/>) once he has been out of sight for <see cref="StealthTuning.HoldTicks"/>.
/// </para>
/// </remarks>
public sealed class AwarenessMeter
{
    // Ticks between sweeps when there was no sweep before, and the most a gap between two may count for.
    private const int FirstSweepTicks = 4;
    private const int LongestSweepTicks = 8;

    /// <summary>Initializes a new instance of the <see cref="AwarenessMeter"/> class.</summary>
    /// <param name="humanId">Whom it measures.</param>
    public AwarenessMeter(int humanId) => HumanId = humanId;

    /// <summary>Gets whom it measures: a runtime id, or the player's.</summary>
    public int HumanId { get; }

    /// <summary>Gets how sure he is, nought to one.</summary>
    public float Value { get; private set; }

    /// <summary>Gets where the human's feet were when last seen, in world units.</summary>
    public Vector3d LastSeenAt { get; private set; }

    /// <summary>Gets the tick the human was last seen on, or -1.</summary>
    public int LastSeenTick { get; private set; } = -1;

    /// <summary>Gets a value indicating whether the latest sweep saw him.</summary>
    public bool SeenNow { get; private set; }

    /// <summary>Gets a value indicating whether the human was alive when last seen.</summary>
    public bool Alive { get; private set; } = true;

    /// <summary>Gets a value indicating whether the meter is full.</summary>
    public bool Full => Value >= 1f;

    /// <summary>Gets the tick a sweep of his eyes last saw the human on, or -1: not moved by what he only hears or feels.</summary>
    public int SightedTick { get; private set; } = -1;

    /// <summary>Gets when the guard should be ready for the present close sighting, including recognition time.</summary>
    public int? ReadyTick { get; private set; }

    // The tick of the last sweep.
    private int _lastSweepTick = -1;
    private bool _beganUnwatched;

    /// <summary>Gets how long a guard takes to be sure of a human he keeps in sight as a sighting has him.</summary>
    /// <param name="sighting">The sighting.</param>
    /// <param name="tuning">The numbers played by.</param>
    /// <param name="state">The frame of mind he watches in.</param>
    /// <param name="baseAlert">Whether the base is on alert, which sharpens every eye.</param>
    /// <returns>The time in seconds, or nought where he cannot be made out at all.</returns>
    public static float SecondsToDetect(in StealthSighting sighting, StealthTuning tuning, SightState state, bool baseAlert)
    {
        ArgumentNullException.ThrowIfNull(tuning);
        if (sighting.Zone == SightZone.None)
        {
            return 0f;
        }

        double reach = sighting.Range * (baseAlert ? tuning.AlertRangeScale : 1f)
            * (tuning.DarkRangeShare + ((1f - tuning.DarkRangeShare) * sighting.Visibility));
        if (reach <= 0.0 || sighting.Distance > reach)
        {
            return 0f;
        }

        DetectionTimes times = tuning.Detection;
        DetectTime zone = sighting.Zone == SightZone.Primary
            ? times.StraightAhead(sighting.Stance, state)
            : times.ToTheSide(sighting.Stance, state, sighting.Bearing);
        float seconds = zone.At((float)(sighting.Distance / reach));
        if (sighting.Distance <= tuning.CloseSenseDistance)
        {
            seconds = Math.Min(seconds, times.CloseBy(sighting.Stance, state).At((float)(sighting.Distance / tuning.CloseSenseDistance)));
        }

        return seconds / ((baseAlert ? tuning.AlertGainScale : 1f) * tuning.DifficultyGainScale);
    }

    /// <summary>Weighs one sweep of the guard's eyes over the human.</summary>
    /// <param name="sighting">What the sweep made of him.</param>
    /// <param name="tick">The tick.</param>
    /// <param name="tuning">The numbers played by.</param>
    /// <param name="state">The frame of mind he watches in.</param>
    /// <param name="baseAlert">Whether the base is on alert.</param>
    /// <param name="timeScale">How many times longer than his eye alone would take he takes, more than nought: one for no longer.</param>
    /// <param name="closeTicks">Total response to a clear frontal threat, or zero to use the ordinary detection curve alone.</param>
    /// <returns>Whether the sweep saw him at all.</returns>
    public bool Observe(in StealthSighting sighting, int tick, StealthTuning tuning, SightState state, bool baseAlert, float timeScale = 1f, int closeTicks = 0)
    {
        ArgumentNullException.ThrowIfNull(tuning);
        int gap = _lastSweepTick < 0 ? FirstSweepTicks : Math.Clamp(tick - _lastSweepTick, 1, LongestSweepTicks);
        _lastSweepTick = tick;
        float seconds = SecondsToDetect(sighting, tuning, state, baseAlert);
        if (seconds <= 0f)
        {
            SeenNow = false;
            ReadyTick = null;
            return false;
        }

        // Keep the ordinary detection curve for a calm guard first seen only
        // by the camera turning around mid-sighting. The turn itself already
        // removes the unwatched penalty. A hit or an alert can still hurry him.
        if (!SeenNow)
        {
            _beganUnwatched = sighting.Unwatched;
        }

        // Bring the weapon up while identifying a close threat. Blend back into
        // the ordinary curve between ten and fifteen metres.
        if (closeTicks > 0 && (!_beganUnwatched || closeTicks != tuning.CloseResponse.Calm)
            && sighting.Zone == SightZone.Primary && sighting.Stance != TargetStance.Crouched
            && sighting.Visibility > 0.30f && sighting.Distance < 15 * StealthTuning.Metre)
        {
            // The eye and sight mark can be at slightly different heights even on level ground.
            double blend = Math.Clamp(((sighting.Distance / StealthTuning.Metre) - 10.1) / 4.9, 0, 1);
            // Ordinary daylight in the first mission measures about 0.42 visibility.
            // Below that, shade gradually restores the longer identification time.
            blend = Math.Max(blend, (0.40 - sighting.Visibility) / 0.10);
            float recognition = Math.Max(FirstSweepTicks, (closeTicks - FirstSweepTicks) / 2f) / StealthTuning.TicksPerSecond;
            if (seconds > recognition)
            {
                seconds = recognition + ((seconds - recognition) * (float)blend);
            }

            // Reserve up to three ticks for the sweep and one for the transition
            // from trigger pull to the first firing callback. Carry this
            // deadline across recognition so entering combat cannot restart it.
            if (!SeenNow || ReadyTick is null)
            {
                // Give an unalerted guard less credit for a single glimpse.
                if (closeTicks == tuning.CloseResponse.Calm)
                {
                    gap = Math.Min(gap, FirstSweepTicks - 1);
                }

                int extra = (int)Math.Round(blend * (tuning.ReactionTicks + (seconds * StealthTuning.TicksPerSecond)));
                ReadyTick = tick + Math.Max(1, closeTicks - FirstSweepTicks) + extra;
            }
        }
        else
        {
            ReadyTick = null;
        }

        seconds *= timeScale;
        Value = Math.Min(1f, Value + (gap / (seconds * StealthTuning.TicksPerSecond)));
        SeenNow = true;
        SightedTick = tick;
        LastSeenTick = tick;
        LastSeenAt = sighting.Feet;
        Alive = sighting.Alive;
        return true;
    }

    // A hit from someone already being identified can speed a response, never
    // supply sight of a hidden shooter or postpone a shot already due.
    internal void HitBy(int tick, int delay)
    {
        if (SeenNow && ReadyTick is { } ready)
        {
            ReadyTick = Math.Min(ready, tick + delay);
        }
    }

    /// <summary>Raises the meter to at least a value, as something heard or felt does: he is that sure without having seen.</summary>
    /// <param name="value">The value.</param>
    /// <param name="at">Where he takes the human to be, in world units.</param>
    /// <param name="tick">The tick.</param>
    public void Raise(float value, Vector3d at, int tick)
    {
        if (value <= Value)
        {
            return;
        }

        Value = Math.Clamp(value, 0f, 1f);
        LastSeenAt = at;
        LastSeenTick = tick;
    }

    /// <summary>Empties the meter by one tick's worth, once the human has been out of sight long enough.</summary>
    /// <param name="tick">The tick.</param>
    /// <param name="tuning">The numbers played by.</param>
    /// <param name="searching">Whether the guard is searching, which lets go more slowly.</param>
    public void Fade(int tick, StealthTuning tuning, bool searching)
    {
        ArgumentNullException.ThrowIfNull(tuning);

        // No sweep has caught him for longer than sweeps come: he is out of sight, whether or not a sweep said so.
        if (SeenNow && tick - LastSeenTick > LongestSweepTicks)
        {
            SeenNow = false;
            ReadyTick = null;
        }

        if (Value <= 0f || (LastSeenTick >= 0 && tick - LastSeenTick <= tuning.HoldTicks))
        {
            return;
        }

        Value = Math.Max(0f, Value - ((searching ? tuning.SearchingDecayPerSecond : tuning.DecayPerSecond) / StealthTuning.TicksPerSecond));
    }

    /// <summary>Puts the meter back as a save had it.</summary>
    /// <param name="value">How sure he was.</param>
    /// <param name="at">Where the human was last seen.</param>
    /// <param name="tick">The tick the human was last seen on.</param>
    public void Restore(float value, Vector3d at, int tick)
    {
        Value = Math.Clamp(value, 0f, 1f);
        LastSeenAt = at;
        LastSeenTick = tick;
        SeenNow = false;
        ReadyTick = null;
    }
}
