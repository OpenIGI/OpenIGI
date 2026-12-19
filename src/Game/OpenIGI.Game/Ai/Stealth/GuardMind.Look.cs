using OpenIGI.Core.Numerics;
using OpenIGI.Game.Animation;

namespace OpenIGI.Game.Ai.Stealth;

/// <content>Where a guard looks: his head and trunk turned off the way he faces, layer by layer.</content>
public sealed partial class GuardMind
{
    private readonly LookLayers _look = new();

    // The glance of his own he holds now, which frame of mind picked it, and the tick he holds it to.
    private float _glanceTurn;
    private float _glanceNod;
    private LookMode _glanceOf;
    private int _glanceUntil = int.MinValue;

    // The place his head has gone round to ahead of his body, the tick his body follows it, and the tick the look is let go.
    private Vector3d _leadTo;
    private int _leadTick = int.MinValue;
    private int _leadUntil = int.MinValue;

    // The tick he began to shake his head over a place he found nothing at.
    private int _shakeTick = int.MinValue;

    // Which way he faced last tick, and the tick he last saw whom he fights.
    private double _facedYaw;
    private bool _faced;
    private int _unseenTick = int.MinValue;

    // What his look is on.
    private enum Looking
    {
        // Nothing: straight along the way he faces.
        Ahead,

        // What his attention is on.
        AtFocus,

        // Glances of his own, here and there.
        About,
    }

    /// <summary>
    /// Gets how far his look is turned from where he faces, radians, the way his eye is turned (<c>IGuardSenses.EyeTurn</c>): in
    /// glances of his own while nothing is on his mind, toward what he heard or glimpsed while he goes to see, here and there
    /// while he looks about, and straight at whom he fights.
    /// </summary>
    public float HeadTurn => _look.Turn;

    /// <summary>Gets his look as his body shows it: the turn, how much of it his trunk carries, and the tip of his head.</summary>
    public BodyLook Look => _look.Look;

    // Turns his look toward where it should be, each layer of it no faster than it turns.
    private void TurnHead(int tick)
    {
        const float Seconds = 1f / StealthTuning.TicksPerSecond;
        CarryRound();
        if (!_agent.Alive)
        {
            _look.Straighten(Tuning.FightLook, Seconds);
            return;
        }

        (LookMode mode, Looking how) = LookNow(tick);
        if (_aboutToSee is { } nearlySeen)
        {
            // About to be sure of someone, his head turns onto them.
            _look.Step(TurnTo(nearlySeen), 0f, Tuning.InvestigateLook, Tuning.TrunkLookLimit, Seconds);
        }
        else if (_shakeTick != int.MinValue)
        {
            // Nothing there: his head goes to one side, the other, back again, and straight.
            int swing = (tick - _shakeTick) / Math.Max(1, Tuning.DismissSwingTicks);
            bool last = tick - _shakeTick >= Tuning.DismissTicks - Tuning.DismissSwingTicks;
            _look.Step(last ? 0f : (swing & 1) == 0 ? Tuning.DismissTurn : -Tuning.DismissTurn, 0f, Tuning.InvestigateLook, Tuning.TrunkLookLimit, Seconds);
        }
        else if (tick < _lookBackUntil)
        {
            // Walking his search, he looks back over his shoulder.
            _look.Step(_lookBackTurn, 0f, Tuning.SearchLook, Tuning.TrunkLookLimit, Seconds);
        }
        else if (tick < _leadUntil)
        {
            // His head goes round first to where his body is about to turn.
            _look.Step(TurnTo(_leadTo), 0f, mode, Tuning.TrunkLookLimit, Seconds);
        }
        else if (how == Looking.AtFocus)
        {
            // Down by a body, his head is tipped down to it.
            float nod = Step == StealthStep.CheckBody && _bodyThere ? Tuning.BodyCheckNod : 0f;
            _look.Step(TurnTo(_focus), nod, mode, Tuning.TrunkLookLimit, Seconds);
        }
        else if (how == Looking.About)
        {
            GlanceAbout(mode, tick);
            _look.Step(_glanceTurn, _glanceNod, mode, Tuning.TrunkLookLimit, Seconds);
        }
        else
        {
            _look.Straighten(mode, Seconds);
        }
    }

    // How he looks about now, and at what.
    private (LookMode Mode, Looking How) LookNow(int tick)
    {
        if (Tier != StealthTier.Combat || Step == StealthStep.Engage)
        {
            _unseenTick = int.MinValue;
        }
        else if (_unseenTick == int.MinValue)
        {
            _unseenTick = tick;
        }

        switch (Tier)
        {
            case StealthTier.Unaware:
                // A guard about the level's own business keeps his head as the level has it.
                return (Tuning.CalmLook, _agent.CanBeTakenOver ? Looking.About : Looking.Ahead);

            case StealthTier.Suspicious:
                return (Tuning.InvestigateLook, Step is StealthStep.LookAround or StealthStep.StandDown ? Looking.About : Looking.AtFocus);

            case StealthTier.Searching:
                return Step switch
                {
                    // Standing to look about a place his whole body turns, his head leading it (LookAbout).
                    StealthStep.LookAround => (Tuning.SearchLook, Looking.Ahead),
                    StealthStep.Sweep => (Tuning.SearchLook, Looking.About),
                    StealthStep.StandDown => (Tuning.InvestigateLook, Looking.About),
                    _ => (Tuning.SearchLook, Looking.AtFocus),
                };

            default:
                // Once he has stopped firing at where he saw them, he looks about the place.
                return _unseenTick != int.MinValue && tick - _unseenTick >= StealthTuning.TicksPerSecond
                    ? (Tuning.LastKnownLook, Looking.About)
                    : (Tuning.FightLook, Looking.Ahead);
        }
    }

    // Picks a new glance of his own once the one he holds is over, or his frame of mind has changed: somewhere within its
    // spread, held for a while within its bounds. Each guard's are his own, and the same every time the game is played the same.
    private void GlanceAbout(in LookMode mode, int tick)
    {
        if (tick < _glanceUntil && mode == _glanceOf)
        {
            return;
        }

        uint chance = Mixed((uint)_agent.Id, (uint)tick);
        float across = Math.Min(mode.Across, Tuning.HeadGlanceLimit);
        _glanceTurn = Within(chance, -across, across);
        chance = Mixed(chance, 1u);
        _glanceNod = Within(chance, mode.Down, mode.Up);
        chance = Mixed(chance, 2u);
        _glanceUntil = tick + mode.LeastHold + (int)(chance % (uint)(Math.Max(0, mode.MostHold - mode.LeastHold) + 1));
        _glanceOf = mode;
    }

    // Shakes his head over a place he found nothing at: begun the first time it is asked, and over a moment later.
    private bool ShakesHead(int tick)
    {
        if (_shakeTick == int.MinValue)
        {
            _shakeTick = tick;
        }

        return tick - _shakeTick >= Tuning.DismissTicks;
    }

    // A look somewhere about the place, two to three seconds each: his head goes round first, and his body turns after it.
    private void Glance(int tick)
    {
        if (_leadTick != int.MinValue && tick >= _leadTick)
        {
            if (tick < _leadUntil)
            {
                _agent.LookAt(_leadTo, 1.5f);
            }

            _leadTick = int.MinValue;
        }

        if (tick < _nextGlanceTick)
        {
            return;
        }

        double angle = _agent.NextRandom(360) * (Math.PI / 180.0);
        (double sin, double cos) = SimMath.SinCos(angle);
        Vector3d feet = _agent.Feet;
        const double Reach = 8.0 * StealthTuning.Metre;
        _leadTo = new Vector3d(feet.X + (cos * Reach), feet.Y + (sin * Reach), feet.Z);
        _leadTick = tick + Tuning.LookLeadTicks;
        _leadUntil = _leadTick + Tuning.LookLeadTicks;
        _nextGlanceTick = tick + (2 * StealthTuning.TicksPerSecond) + _agent.NextRandom(StealthTuning.TicksPerSecond);
    }

    // Takes out of his look what his body has turned toward it since the last tick: his eyes stay where they were while his
    // body comes round under them. A sway of the body is not a turn of it.
    private void CarryRound()
    {
        Vector3d facing = _agent.Facing;
        double yaw = SimMath.Atan2(facing.Y, facing.X);
        if (_faced)
        {
            // To his right is clockwise seen from above, against the way a heading is counted.
            float round = (float)-Math.IEEERemainder(yaw - _facedYaw, 2.0 * Math.PI);
            if (MathF.Abs(round) >= Tuning.LookCarryLeast)
            {
                _look.Carry(round);
            }
        }

        _facedYaw = yaw;
        _faced = true;
    }

    // How far, the way his eye turns, a point is off where he faces, no farther than he looks without turning his body.
    // Positive is to his right: the eye turns clockwise seen from above.
    private float TurnTo(Vector3d at)
    {
        Vector3d feet = _agent.Feet;
        Vector3d forward = _agent.Facing;
        double dx = at.X - feet.X, dy = at.Y - feet.Y;
        if ((dx * dx) + (dy * dy) < 1.0)
        {
            return 0f;
        }

        double ahead = (dx * forward.X) + (dy * forward.Y);
        double right = (dx * forward.Y) - (dy * forward.X);
        return Math.Clamp((float)SimMath.Atan2(right, ahead), -Tuning.HeadGlanceLimit, Tuning.HeadGlanceLimit);
    }

    // Two numbers stirred into one, every bit of it depending on every bit of both.
    private static uint Mixed(uint a, uint b)
    {
        unchecked
        {
            uint x = (a * 0x9E3779B1u) ^ (b * 0x85EBCA6Bu) ^ 0xC2B2AE35u;
            x ^= x >> 16;
            x *= 0x7FEB352Du;
            x ^= x >> 15;
            x *= 0x846CA68Bu;
            x ^= x >> 16;
            return x;
        }
    }

    // A number stirred by Mixed, laid evenly between two bounds.
    private static float Within(uint chance, float least, float most) => least + ((most - least) * ((chance >> 8) * (1f / 16777216f)));
}
