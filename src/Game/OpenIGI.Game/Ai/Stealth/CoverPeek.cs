using OpenIGI.Game.Animation;

namespace OpenIGI.Game.Ai.Stealth;

/// <summary>Whether a guard in cover is behind it or looking out of it.</summary>
public enum PeekStance : byte
{
    /// <summary>Behind his cover, out of the enemy's sight and his.</summary>
    In,

    /// <summary>Looking out of it: he sees and fires, and can be seen and hit.</summary>
    Out,
}

/// <summary>What a guard in cover knows this tick that decides his peek.</summary>
/// <param name="Tick">The simulation tick.</param>
/// <param name="ClipShare">The share of a full clip left in his gun.</param>
/// <param name="Reloading">Whether he is reloading.</param>
/// <param name="LastShotTick">When he last fired a round, or a negative number for never.</param>
/// <param name="FacingCosine">The cosine of the turn between where he faces and the enemy.</param>
/// <param name="TargetSeen">Whether he has a target to stay out and aim at.</param>
public readonly record struct PeekSituation(int Tick, float ClipShare, bool Reloading, int LastShotTick, float FacingCosine, bool TargetSeen = false);

/// <summary>
/// A guard's fight from cover: behind it a moment, then out to look and fire, and back -- the body showing it (<see cref="Pose"/>,
/// <see cref="PeekPose"/>), his trigger held while he is behind it. <b>Not retail</b>: modelled on a modern stealth game's guards.
/// </summary>
/// <remarks>
/// <para>
/// <b>Behind it</b> he waits <see cref="StealthTuning.PeekWaitTicks"/>, longer -- up to <see cref="StealthTuning.PeekLongestWaitTicks"/>
/// -- for every bit of a turn past <see cref="StealthTuning.PeekTurnCosine"/> he must make to face the enemy. With
/// <see cref="StealthTuning.ReloadWhenUnseenShare"/> of his clip or less he stays behind it to reload; then he looks out.
/// </para>
/// <para>
/// <b>Out</b>, he stays <see cref="StealthTuning.PeekOutTicks"/> at least, and while he sees the target or fired within
/// <see cref="StealthTuning.PeekFiringTicks"/>. He gets back behind cover to reload.
/// </para>
/// <para>
/// A friend can order him in or out for a while (<see cref="Hold"/>), as one pinned down is covered.
/// </para>
/// <para>
/// Fire can put his head down for a while (<see cref="Duck"/>): behind his cover, or, with none, crouched where he stands as
/// he would be behind low cover, and up again once it is over.
/// </para>
/// </remarks>
public sealed class CoverPeek
{
    private readonly StealthTuning _tuning;
    private PeekKind _kind;
    private PeekStance _stance = PeekStance.Out;
    private int _since;
    private float _from = 1f;
    private int _waitUntil;
    private bool _leaving;
    private bool _ducking;
    private int _heldUntil = -1;

    /// <summary>Initializes a new instance of the <see cref="CoverPeek"/> class.</summary>
    /// <param name="tuning">The tuning.</param>
    public CoverPeek(StealthTuning tuning) => _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));

    /// <summary>Gets the way he peeks from the cover he fights from; <see cref="PeekKind.None"/> out of cover.</summary>
    public PeekKind Kind => _leaving ? PeekKind.None : _kind;

    /// <summary>Gets whether he fights from cover: crouched in the open with his head down is not.</summary>
    public bool InCover => Kind != PeekKind.None && !_ducking;

    /// <summary>Gets whether he is crouched where he stands, out of cover, his head down (<see cref="Duck"/>).</summary>
    public bool Ducking => _ducking;

    /// <summary>Gets whether he is behind his cover or looking out of it.</summary>
    public PeekStance Stance => _stance;

    /// <summary>Gets the tick he went behind his cover or out of it.</summary>
    public int StanceTick => _since;

    /// <summary>Gets whether he holds a stance a friend ordered him to, till <see cref="HeldUntil"/>.</summary>
    /// <param name="tick">The tick.</param>
    /// <returns>Whether he does.</returns>
    public bool Held(int tick) => tick < _heldUntil;

    /// <summary>Gets the tick his ordered stance ends.</summary>
    public int HeldUntil => _heldUntil;

    /// <summary>Gets how far out of his cover the body is at a tick, nought (behind it) to one (out).</summary>
    /// <param name="tick">The tick.</param>
    /// <returns>The amount.</returns>
    public float AmountAt(int tick)
    {
        float moved = Math.Max(0, tick - _since) / (float)Math.Max(1, _tuning.PeekMoveTicks);
        return _stance == PeekStance.Out ? Math.Min(1f, _from + moved) : Math.Max(0f, _from - moved);
    }

    /// <summary>Gets the body's peek at a tick, for it to be drawn: none once he has left his cover and stands up out of it.</summary>
    /// <param name="tick">The tick.</param>
    /// <returns>The peek.</returns>
    public BodyPeek Pose(int tick)
    {
        float amount = AmountAt(tick);
        return _kind == PeekKind.None || (_leaving && amount >= 1f) ? default : new BodyPeek(_kind, amount);
    }

    /// <summary>Gets whether he is behind his cover, or not yet all the way out of it: his trigger is held.</summary>
    /// <param name="tick">The tick.</param>
    /// <returns>Whether it is.</returns>
    public bool Hidden(int tick) => Kind != PeekKind.None && (_stance == PeekStance.In || AmountAt(tick) < 1f);

    /// <summary>Starts his fight from cover he has reached.</summary>
    /// <param name="kind">How he peeks from it; <see cref="PeekKind.None"/> to leave it.</param>
    /// <param name="tick">The tick.</param>
    /// <param name="keepAim">Whether to stay out for a shot he already has.</param>
    public void Take(PeekKind kind, int tick, bool keepAim = false)
    {
        if (kind == PeekKind.None)
        {
            Leave(tick);
            return;
        }

        if (kind == _kind && !_leaving)
        {
            // Cover found where he crouched with his head down is his to fight from.
            _ducking = false;
            return;
        }

        _kind = kind;
        _leaving = false;
        _ducking = false;
        _heldUntil = -1;
        if (keepAim)
        {
            Set(PeekStance.Out, tick);
        }
        else
        {
            GoIn(tick, _tuning.PeekWaitTicks);
        }
    }

    /// <summary>Leaves his cover: he stands up, or straightens, out of it.</summary>
    /// <param name="tick">The tick.</param>
    public void Leave(int tick)
    {
        if (_kind == PeekKind.None || _leaving)
        {
            return;
        }

        _leaving = true;
        _ducking = false;
        _heldUntil = -1;
        Set(PeekStance.Out, tick);
    }

    /// <summary>
    /// Puts his head down for a while: behind his cover if he fights from one; if not, crouched where he stands, till
    /// <see cref="Leave"/> has him up.
    /// </summary>
    /// <param name="tick">The tick.</param>
    /// <param name="ticks">For how long.</param>
    public void Duck(int tick, int ticks)
    {
        if (InCover)
        {
            Hold(PeekStance.In, tick, ticks);
            return;
        }

        if (!_ducking && (_kind != PeekKind.Over || !_leaving))
        {
            // Standing in the open, or straightening from a wall's edge: he goes down from upright.
            _kind = PeekKind.Over;
            _stance = PeekStance.Out;
            _from = 1f;
            _since = tick;
        }

        _leaving = false;
        _ducking = true;
        if (_stance != PeekStance.In)
        {
            Set(PeekStance.In, tick);
        }

        _heldUntil = tick + ticks;
    }

    /// <summary>Orders him in or out of his cover for a while, whatever he would do: one pinned down kept in, a friend out to cover him.</summary>
    /// <param name="stance">In or out.</param>
    /// <param name="tick">The tick.</param>
    /// <param name="ticks">For how long; nought to set the stance now and let him go on from it.</param>
    public void Hold(PeekStance stance, int tick, int ticks)
    {
        if (!InCover)
        {
            return;
        }

        if (stance == PeekStance.In)
        {
            GoIn(tick, _tuning.PeekWaitTicks);
        }
        else
        {
            Set(PeekStance.Out, tick);
        }

        _heldUntil = ticks > 0 ? tick + ticks : -1;
    }

    /// <summary>Ticks his fight from cover.</summary>
    /// <param name="situation">What he knows.</param>
    public void Update(in PeekSituation situation)
    {
        int tick = situation.Tick;
        if (Kind == PeekKind.None || Held(tick))
        {
            return;
        }

        if (_ducking)
        {
            // His head has been down long enough: up he gets.
            Leave(tick);
            return;
        }

        if (_stance == PeekStance.In)
        {
            // Behind it he waits his moment out, and reloads if his clip is low.
            if (tick >= _waitUntil && !situation.Reloading && situation.ClipShare > _tuning.ReloadWhenUnseenShare)
            {
                Set(PeekStance.Out, tick);
            }

            return;
        }

        bool fired = situation.LastShotTick >= 0 && tick - situation.LastShotTick <= _tuning.PeekFiringTicks;
        if (situation.Reloading || (!situation.TargetSeen && tick - _since > _tuning.PeekOutTicks && !fired))
        {
            GoIn(tick, WaitFor(situation.FacingCosine));
        }
    }

    // How long he waits behind cover: the least, or longer for a turn to make.
    private int WaitFor(float facingCosine)
    {
        int wait = _tuning.PeekWaitTicks;
        if (facingCosine < _tuning.PeekTurnCosine)
        {
            int turn = (int)MathF.Round(_tuning.PeekTurnWaitSeconds * (1f - facingCosine) * StealthTuning.TicksPerSecond);
            wait = Math.Max(wait, Math.Min(turn, _tuning.PeekLongestWaitTicks));
        }

        return wait;
    }

    private void GoIn(int tick, int wait)
    {
        Set(PeekStance.In, tick);
        _waitUntil = tick + wait;
    }

    private void Set(PeekStance stance, int tick)
    {
        _from = AmountAt(tick);
        _stance = stance;
        _since = tick;
    }
}
