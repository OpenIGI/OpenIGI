using OpenIGI.Core.Numerics;
using OpenIGI.Game.Animation;

namespace OpenIGI.Game.Ai.Stealth;

/// <summary>
/// What takes a guard aback: the start his body gives at it, how long it roots him, and the moment he stands frozen when he finds
/// an enemy right by him. His flinch from a round is shown the same way, and is no start: it roots him nowhere.
/// </summary>
public sealed partial class GuardMind
{
    // The start he is in, when it began and the side it came from.
    private ReactionKind _reaction;
    private int _reactionTick = -1_000_000;
    private float _reactionSide;

    // The tick a start stops rooting him to the spot; and whom he was caught off his guard by.
    private int _rootedTick;
    private int _surprisedBy = -1;

    /// <summary>
    /// Gets how his body shows what took him aback, at a tick: drawn up at something noticed, ducked at something that made him
    /// jump, recoiled from an enemy found right by him, flinched or cowered from fire (<see cref="ReactionPose"/>).
    /// </summary>
    /// <param name="tick">The tick.</param>
    /// <returns>How far into which start he is; none once it is over.</returns>
    public BodyReaction ReactionAt(int tick)
    {
        int length = _reaction switch
        {
            ReactionKind.Small => Tuning.SmallReactionTicks,
            ReactionKind.Big => Tuning.BigReactionTicks,
            ReactionKind.Surprise => Tuning.SurprisePoseTicks,
            ReactionKind.Flinch => Tuning.FlinchTicks,
            ReactionKind.Cower => Tuning.CowerTicks,
            _ => 0,
        };
        int since = tick - _reactionTick;
        if (since < 0 || since >= length || !_agent.Alive)
        {
            return default;
        }

        float amount = BodyReaction.AmountAt(_reaction, (float)since / StealthTuning.TicksPerSecond, (float)length / StealthTuning.TicksPerSecond);
        return new BodyReaction(_reaction, amount, _reactionSide);
    }

    // How many sizes less a thing starts him for being far off.
    private int Farther(Vector3d at)
    {
        double distance = Vector3d.Distance(_agent.Feet, at);
        return distance > Tuning.ReactionFarDistance ? 2 : distance > Tuning.ReactionNearDistance ? 1 : 0;
    }

    // Something takes him aback: his body starts at it, unless he fights, is about the level's own business, is braced for it --
    // a searcher starts only at the worst -- or has only just started at as much. One that makes him jump roots him a moment.
    private void React(ReactionKind kind, Vector3d at, int tick)
    {
        if (kind == ReactionKind.None || !_agent.Alive || Tier == StealthTier.Combat
            || (Tier == StealthTier.Unaware && !_agent.CanBeTakenOver)
            || (Tier == StealthTier.Searching && kind < ReactionKind.Surprise)
            || (tick - _reactionTick < Tuning.ReactionRestTicks && kind <= _reaction))
        {
            return;
        }

        Start(kind, at, tick);
        if (kind >= ReactionKind.Big && Tier != StealthTier.Searching)
        {
            _rootedTick = tick + Tuning.ReactionRootTicks;
        }
    }

    // Begins a start at a thing, from the side it lies on.
    private void Start(ReactionKind kind, Vector3d at, int tick)
    {
        _reaction = kind;
        _reactionTick = tick;

        // Which side of him it is: the sine of its bearing off where he faces, positive to his right.
        Vector3d feet = _agent.Feet;
        Vector3d forward = _agent.Forward;
        double dx = at.X - feet.X, dy = at.Y - feet.Y;
        double far = Math.Sqrt((dx * dx) + (dy * dy));
        _reactionSide = far < 1.0 ? 0f : (float)(((dx * forward.Y) - (dy * forward.X)) / far);
    }

    // Whether a start still roots a searcher to the spot. His step begins once it lets him go, so his way there is ordered then.
    private bool Rooted(int tick)
    {
        if (tick >= _rootedTick)
        {
            return false;
        }

        _stepTick = _rootedTick;
        return true;
    }

    // Sure of an enemy: he fights -- or, finding them right by him with no alarm up, is caught off his guard and stands frozen a
    // moment first, the base none the wiser till he comes to.
    private void Detect(AwarenessMeter seen, int tick, string why)
    {
        if (Tier != StealthTier.Unaware || !RightBy(seen))
        {
            Fight(seen.HumanId, seen.LastSeenAt, tick, why);
            return;
        }

        _surprisedBy = seen.HumanId;
        Enter(StealthTier.Suspicious, StealthStep.Surprised, seen.LastSeenAt, tick, "caught off his guard");
        Start(ReactionKind.Surprise, seen.LastSeenAt, tick);
        _agent.LookAt(_focus, (float)Tuning.SurpriseTicks / StealthTuning.TicksPerSecond);
    }

    // Whether someone he sees is near enough to catch him off his guard, no alarm up. Someone that near he does not search for:
    // he is about to make them out.
    private bool RightBy(AwarenessMeter seen) =>
        _director.Alert != BaseAlert.Alarm && Vector3d.Distance(_agent.Feet, seen.LastSeenAt) <= Tuning.SurpriseDistance;

    // Frozen: his eyes stay on whoever it was, and once he comes to he fights them.
    private void StaySurprised(AwarenessMeter? top, int tick)
    {
        if (top is { SeenNow: true } && top.HumanId == _surprisedBy)
        {
            _focus = top.LastSeenAt;
        }

        if (tick - _stepTick >= Tuning.SurpriseTicks)
        {
            Fight(_surprisedBy, _focus, tick, "came to");
        }
    }
}
