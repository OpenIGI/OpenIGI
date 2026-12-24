using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Ai.Stealth;

/// <content>
/// What a guard knows of an enemy he has just made out is his alone for a moment: he calls it out a while after, and only once
/// the call has been heard do the base and the guards about him know. Put down before he calls, he has told nobody. <b>Not
/// retail.</b>
/// </content>
public sealed partial class GuardMind
{
    // The tick he calls out the enemy he has made out and told nobody of yet; MinValue with nothing kept.
    private int _callTick = int.MinValue;
    private bool _called;

    // Where the enemy was when he took them on, and when: what he tells if he has not seen them since.
    private Vector3d _keptAt;
    private int _keptTick;

    // The round that last hit him: who fired it, from where, and when.
    private int _hurtTick = int.MinValue;

    /// <summary>Gets a value indicating whether he has made out an enemy and not yet told anyone.</summary>
    public bool KeepsItToHimself => _callTick != int.MinValue;

    // Where the one he fights is: the base's word on it, or, while he has yet to give his own, what he has made out himself.
    private Vector3d ThreatAt => !KeepsItToHimself && _director.TryLastKnown(FocusHuman, out Vector3d known, out _) ? known : _focus;

    /// <summary>Gets or sets the friend he last saw hit by a round, by id; MinValue for none.</summary>
    internal int SawHitOf { get; set; } = int.MinValue;

    /// <summary>Gets who fired the round that last hit him.</summary>
    internal int HurtBy { get; private set; } = StealthDirector.NoIntruder;

    /// <summary>Gets where the round that last hit him was fired from, in world units.</summary>
    internal Vector3d HurtFrom { get; private set; }

    /// <summary>Gets whether a round hit him within some ticks of a tick.</summary>
    /// <param name="tick">The tick.</param>
    /// <param name="ticks">How many ticks back.</param>
    /// <returns>Whether one did.</returns>
    internal bool HurtWithin(int tick, int ticks) => _hurtTick != int.MinValue && tick - _hurtTick <= ticks;

    // A round has hit him: those who see it happen are told, no more than once a second.
    private void TakeHit(in StealthStimulus stimulus, int tick)
    {
        bool tell = !HurtWithin(tick, StealthTuning.TicksPerSecond);
        (HurtBy, HurtFrom, _hurtTick) = (stimulus.Source, stimulus.Position, tick);
        Find(stimulus.Source)?.HitBy(tick, Tuning.CloseResponse.Hit);
        if (tell)
        {
            _director.FriendHit(this, tick);
        }
    }

    // He takes an enemy on. With the alarm up, or in a fight already and nothing kept back, the base knows what he knows at
    // once; new to it with no alarm up, he keeps it to himself till he has called it out.
    private void TakeOn(int humanId, Vector3d at, int tick)
    {
        if (KeepsItToHimself)
        {
            return;
        }

        if (Tier != StealthTier.Combat && _director.Alert != BaseAlert.Alarm)
        {
            (_callTick, _called, _keptAt, _keptTick) = (tick + Tuning.DetectionPassTicks, false, at, tick);
            return;
        }

        _director.Raise(BaseAlert.Alarm);
        _director.ReportSighting(humanId, at, tick);
    }

    // Each tick he lives: the call when it falls due, and a moment after it the base and those about him know. The alarm gone
    // up meanwhile, he has no more to keep; his fight over, there is nothing left to call.
    private void PassOn(int tick)
    {
        if (!KeepsItToHimself || !_agent.Alive)
        {
            return;
        }

        if (Tier != StealthTier.Combat)
        {
            _callTick = int.MinValue;
            return;
        }

        // The alarm up meanwhile, he calls it all the same: the base's talk leaves room for it or not.
        bool known = _director.Alert == BaseAlert.Alarm;
        if (!_called && (known || tick >= _callTick))
        {
            _called = true;
            Call(Bark.Detected, tick);
        }

        if (known || tick >= _callTick + Tuning.CallHeardTicks)
        {
            _callTick = int.MinValue;
            _director.Raise(BaseAlert.Alarm);

            // What he tells is where he last had them and when, not where they are as he speaks.
            AwarenessMeter? meter = Find(FocusHuman);
            bool since = meter is not null && meter.LastSeenTick > _keptTick;
            _director.ReportSighting(FocusHuman, since ? meter!.LastSeenAt : _keptAt, since ? meter!.LastSeenTick : _keptTick);
            if (!known)
            {
                _director.CallHeard(this, tick);
            }
        }
    }
}
