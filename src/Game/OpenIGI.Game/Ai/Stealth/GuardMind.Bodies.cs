using OpenIGI.Core.Numerics;
using OpenIGI.Game.Animation;

namespace OpenIGI.Game.Ai.Stealth;

/// <content>
/// What a guard does about a friend who is down: the body he sees, which he runs to and gets down by before the base hears of
/// it, and the friend who stood by him and has gone quiet, whom he goes to look for.
/// </content>
public sealed partial class GuardMind
{
    // Whose body he has seen and is seeing to, or -1; and whether, come to it, he found it lying where he saw it.
    private int _checking = -1;
    private bool _bodyThere;

    // How long the search he is on lasts, in ticks; nought for as long as any.
    private int _searchTicks;

    /// <summary>Gets whose body he is on his way to, or down by, the base not yet told: a guard's id, or -1.</summary>
    public int Checking => _checking;

    // How long his search lasts before he gives it up.
    private int SearchLength => _director.Alert == BaseAlert.Alarm ? Tuning.AlarmSearchTicks : _searchTicks > 0 ? _searchTicks : Tuning.SearchTicks;

    /// <summary>
    /// Weighs a body of his own side he sees. One the base already knows of, one hidden away, or one another guard is seeing to
    /// is nothing to him. A new one he runs to and gets down by; then the base goes on alert, and he runs to his alarm if he has
    /// one, or searches about the place. In a fight, or on his run to the alarm, the base hears of it at once.
    /// </summary>
    /// <param name="guardId">Whose body.</param>
    /// <param name="at">Where it lies, in world units.</param>
    /// <param name="tick">The tick.</param>
    /// <returns>Whether he made anything of it.</returns>
    public bool FoundBody(int guardId, Vector3d at, int tick)
    {
        if (!_agent.Alive || !_director.BodyIsNews(guardId, at))
        {
            return false;
        }

        if (Tier == StealthTier.Combat || Step == StealthStep.RaiseAlarm)
        {
            TellOfBody(guardId, at);
            if (Tier == StealthTier.Searching && _agent.CanRaiseAlarm)
            {
                _director.CallAlarm(this, at, tick, himself: true);
            }

            return true;
        }

        _director.ClaimBody(guardId, this);
        React(ReactionKind.Big, at, tick);
        if (Tier == StealthTier.Searching)
        {
            _focus = at;
            _goalIndex = -1;
            Reason = "saw a body";
            SetStep(StealthStep.Approach, tick);
        }
        else
        {
            Enter(StealthTier.Searching, StealthStep.Approach, at, tick, "saw a body");
        }

        _searchSubject = _director.LastIntruder;
        _checking = guardId;
        return true;
    }

    /// <summary>
    /// A friend who stood by him has gone quiet: he goes to where the man was, to see. With more than that on his mind already, or
    /// the base knowing of it, he does not.
    /// </summary>
    /// <param name="friendId">Whose friend.</param>
    /// <param name="at">Where the friend was, in world units.</param>
    /// <param name="tick">The tick.</param>
    internal void MissFriend(int friendId, Vector3d at, int tick)
    {
        if (!_agent.Alive
            || Tier >= StealthTier.Searching
            || (Tier == StealthTier.Unaware && !_agent.CanBeTakenOver)
            || _director.BodyKnown(friendId))
        {
            return;
        }

        // Nothing was heard, so there is no distance to wait by: he stands a moment, by chance alone.
        const string Why = "his friend has gone quiet";
        EventResponse row = Tuning.Events.Of(HeardEvent.FriendGone);
        React(row.Reaction, at, tick);
        int delay = row.DelayTicks(0f, _agent.NextRandom(1024) / 1023f, 0f);
        Errand errand = new(Tuning.ReactionRootTicks + delay, row.Run, row.LookAboutTicks, row.StopDistance);
        if (Tier != StealthTier.Unaware)
        {
            Notice(at, tick, Why, _director.LastIntruder, spread: 0.0, errand);
        }
        else if (_director.LookingInto(at, this) is { } gone)
        {
            // Another who missed him has gone to see: he goes with him.
            Assist(gone, tick);
        }
        else
        {
            // It is he who misses the man, so it is he who goes: the base sends nobody nearer in his place.
            LookInto(at, tick, Why, errand);
        }
    }

    // On his way to a body he saw, at a run; just short of it he stops, turns to it and gets down by it a while, and gets up
    // again. Then the base hears of it. A body gone from where he saw it, or one he could not get to, he does not get down for,
    // and tells of all the same.
    private void SeeToBody(int tick)
    {
        Vector3d lies = _director.Bodies.TryGetValue(_checking, out StealthBody? body) ? body.At : _focus;
        if (Step == StealthStep.CheckBody)
        {
            // Down by it a while; then he gets up, and only on his feet does he do anything about it.
            bool looking = _bodyThere && tick - _stepTick < Tuning.BodyCheckTicks;
            if (looking)
            {
                _agent.Kneel();
            }
            else if (!_agent.Kneeling || tick - _stepTick >= Tuning.BodyCheckTicks + Tuning.BodyRiseTicks)
            {
                int found = _checking;
                _checking = -1;
                TellOfBody(found, _bodyThere ? lies : _focus);
                Search(_focus, tick, "found a body", _director.LastIntruder, BodySpread);
                _searchTicks = Tuning.BodySearchTicks;
                _tierTick = tick;
                if (_agent.CanRaiseAlarm)
                {
                    _director.CallAlarm(this, _focus, tick, himself: true);
                }
            }

            return;
        }

        GoToFocus(run: true, tick);
        // He is there once he is as near as he goes to the body, or to where he saw it lie.
        bool by = tick > _stepTick && Math.Min(Flat(_agent.Feet, lies), Flat(_agent.Feet, _focus)) <= Tuning.BodyStopDistance;
        if (by || (_agent.Arrived && tick > _stepTick) || tick - _stepTick > Tuning.ApproachTimeoutTicks)
        {
            _agent.Halt();
            _bodyThere = body is not null
                && (body.Handling & (StealthBodyHandling.Hidden | StealthBodyHandling.Carried)) == 0
                && Flat(lies, _focus) <= Tuning.BodyGoneDistance
                && Flat(_agent.Feet, lies) <= Tuning.BodyGoneDistance;
            SetStep(StealthStep.CheckBody, tick);
            if (_bodyThere)
            {
                _focus = lies;
                _agent.LookAt(lies, (float)Tuning.BodyCheckTicks / StealthTuning.TicksPerSecond);
            }
        }
    }

    // The base hears of a body from him, and goes on alert.
    /// <summary>He saw the round hit a friend who has now gone down: the base hears of the body from him, and nobody need find it.</summary>
    /// <param name="guardId">Whose body.</param>
    /// <param name="at">Where it lies, in world units.</param>
    internal void SawFriendFall(int guardId, Vector3d at) => TellOfBody(guardId, at);

    private void TellOfBody(int guardId, Vector3d at)
    {
        ReportIn(_director.Tick);
        _director.ReportBody(guardId, at, seen: true);
        _director.Raise(BaseAlert.Alert);
    }

    // How far apart two places are across the ground.
    private static double Flat(Vector3d a, Vector3d b)
    {
        double dx = a.X - b.X, dy = a.Y - b.Y;
        return Math.Sqrt((dx * dx) + (dy * dy));
    }
}
