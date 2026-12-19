using OpenIGI.Core.Numerics;
using OpenIGI.Game.Animation;

namespace OpenIGI.Game.Ai.Stealth;

/// <content>How he carries himself: his gun low or up at his shoulder, the gestures he makes, and his fidgeting on a quiet post.</content>
public sealed partial class GuardMind
{
    // The gesture he is making, when it began, how long it lasts and the side it is made to.
    private GestureKind _gesture;
    private int _gestureTick = -1_000_000;
    private int _gestureTicks;
    private float _gestureSide;

    // How long he has stood at ease, the tick he may next break his stance, and the leg his weight last went to.
    private int _easeTicks;
    private int _breakTick = -1;
    private float _weightSide = 1f;

    /// <summary>
    /// Gets whether he carries his gun up at his shoulder: in a fight, and braced for an enemy -- searching, looking into
    /// something he runs to, or with his base alerted -- once he is near the place he is going. Calm, it hangs low.
    /// </summary>
    public bool GunUp { get; private set; }

    /// <summary>Gets the gesture his body is making at a tick, and how far into it he is.</summary>
    /// <param name="tick">The tick.</param>
    /// <returns>The gesture; none for none.</returns>
    public BodyGesture GestureAt(int tick)
    {
        int since = tick - _gestureTick;
        if (_gesture == GestureKind.None || since < 0 || since >= _gestureTicks || !_agent.Alive)
        {
            return default;
        }

        float amount = BodyGesture.AmountAt(_gesture, (float)since / StealthTuning.TicksPerSecond, (float)_gestureTicks / StealthTuning.TicksPerSecond);
        return new BodyGesture(_gesture, amount, _gestureSide);
    }

    // How he carries himself this tick: his gun, and whatever he does with his hands and his weight meanwhile. A fight takes
    // both hands; anything that has his attention ends his fidgeting.
    private void Carry(int tick)
    {
        CarryGun();
        if (Tier == StealthTier.Combat || (Tier != StealthTier.Unaware && IsFidget(_gesture)))
        {
            LetGo(tick);
        }

        Fidget(tick);
    }

    // His gun comes up as he nears the place he is braced to find someone at -- the place he goes to see, or the one his search
    // has him walk to next -- and goes down a little farther from it; between the places of a search he carries it as he had
    // it. By a body, on his run to the alarm and frozen in surprise it is low.
    private void CarryGun()
    {
        bool braced = Tier is StealthTier.Searching or StealthTier.Combat
            || (Tier == StealthTier.Suspicious && (_errand.Run || _director.Alert != BaseAlert.Calm));
        if (!braced || !_agent.Alive || Step is StealthStep.CheckBody or StealthStep.RaiseAlarm or StealthStep.Surprised)
        {
            GunUp = false;
        }
        else if (Tier == StealthTier.Combat)
        {
            GunUp = true;
        }
        else if (Tier != StealthTier.Searching || HasSearchGoal || Step == StealthStep.Approach)
        {
            double off = Flat(_agent.Feet, HasSearchGoal ? _goal : _focus);
            GunUp = off <= Tuning.GunUpDistance || (GunUp && off <= Tuning.GunDownDistance);
        }
    }

    // A quiet post: now and again a guard who has stood at ease a while shifts his weight to his other leg, rubs his neck or
    // stretches his back. Walking off, or anything on his mind, ends it.
    private void Fidget(int tick)
    {
        if (Tier != StealthTier.Unaware || !_agent.StandsAtEase)
        {
            _easeTicks = 0;
            _breakTick = -1;
            if (IsFidget(_gesture))
            {
                LetGo(tick);
            }

            return;
        }

        _easeTicks++;
        if (_breakTick < 0)
        {
            _breakTick = tick + Between(Tuning.IdleBreakLeastTicks, Tuning.IdleBreakMostTicks, tick, salt: 1);
        }

        if (tick < _breakTick || _easeTicks < Tuning.IdleBreakEaseTicks || !GestureAt(tick).IsNone || ReactionAt(tick).Kind != ReactionKind.None)
        {
            return;
        }

        _breakTick = tick + Between(Tuning.IdleBreakLeastTicks, Tuning.IdleBreakMostTicks, tick, salt: 2);
        if (Tuning.IdleBreakOneIn > 1 && Drawn(tick, salt: 3) % (uint)Tuning.IdleBreakOneIn != 0)
        {
            return;
        }

        switch (Drawn(tick, salt: 4) % 5)
        {
            case 3:
                Gesture(GestureKind.RubNeck, Tuning.RubNeckTicks, 0f, tick);
                break;

            case 4:
                Gesture(GestureKind.Stretch, Tuning.StretchTicks, 0f, tick);
                break;

            default:
                _weightSide = -_weightSide;
                Gesture(GestureKind.ShiftWeight, Between(Tuning.ShiftWeightLeastTicks, Tuning.ShiftWeightMostTicks, tick, salt: 5), _weightSide, tick);
                break;
        }

        // The wait for the next one runs from this one's end.
        _breakTick += _gestureTicks;
    }

    // He reports in, a hand to his ear, unless his hands are busy with a fight.
    private void ReportIn(int tick)
    {
        if (Tier != StealthTier.Combat)
        {
            Gesture(GestureKind.Radio, Tuning.RadioTicks, 0f, tick);
        }
    }

    // He cocks his head to something he heard, an ear to the side it came from, for as long as he stands making it out and a
    // moment into going to see.
    private void Listen(Vector3d at, int ticks, int tick)
    {
        Vector3d feet = _agent.Feet;
        Vector3d forward = _agent.Forward;
        double dx = at.X - feet.X, dy = at.Y - feet.Y;
        float side = (dx * forward.Y) - (dy * forward.X) < 0.0 ? -1f : 1f;
        Gesture(GestureKind.Listen, Math.Clamp(ticks + Tuning.ListenOnTicks, Tuning.ListenLeastTicks, Tuning.ListenMostTicks), side, tick);
    }

    // Begins a gesture, in place of any he was making.
    private void Gesture(GestureKind kind, int ticks, float side, int tick)
    {
        _gesture = kind;
        _gestureTick = tick;
        _gestureTicks = ticks;
        _gestureSide = side;
    }

    // Ends the gesture he is making from now: it lets go over its own time rather than running its length.
    private void LetGo(int tick)
    {
        int since = tick - _gestureTick;
        int release = (int)MathF.Ceiling(BodyGesture.TimesOf(_gesture).Release * StealthTuning.TicksPerSecond);
        if (_gesture != GestureKind.None && since >= 0 && since < _gestureTicks - release)
        {
            _gestureTicks = since + release;
        }
    }

    // Whether a gesture is one of a quiet post's.
    private static bool IsFidget(GestureKind kind) => kind is GestureKind.ShiftWeight or GestureKind.RubNeck or GestureKind.Stretch;

    // A number between two, drawn for this guard at this tick.
    private int Between(int least, int most, int tick, uint salt) =>
        most <= least ? least : least + (int)(Drawn(tick, salt) % (uint)(most - least + 1));

    // A number drawn from who he is and the tick alone: his fidgeting takes nothing from the draws his fight and his search make,
    // so a quiet post changes nothing of how either goes.
    private uint Drawn(int tick, uint salt)
    {
        uint mixed = unchecked(((uint)_agent.Id * 0x9E3779B1u) ^ ((uint)tick * 0x85EBCA6Bu) ^ (salt * 0xC2B2AE35u));
        mixed ^= mixed >> 15;
        mixed = unchecked(mixed * 0x2C1B3C6Du);
        mixed ^= mixed >> 12;
        mixed = unchecked(mixed * 0x297A2D39u);
        return mixed ^ (mixed >> 15);
    }
}
