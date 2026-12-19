using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Ai.Stealth;

/// <content>
/// How a guard carries himself through a search: the wait before he sets off on it, each by his place in it, and the looks he
/// throws behind him as he walks it. <b>Not retail.</b>
/// </content>
public sealed partial class GuardMind
{
    // The tick he sets off on the search he has been given: till then he stands as he was, only his look gone to the place.
    private int _startTick = int.MinValue;

    // Whether, the place his fight lost its enemy at now checked, he has been told to join the search.
    private bool _joining;

    // Whether he goes at a run to the place he took when the one he was sent to was another's.
    private bool _spreadRun;

    // The stretch of his walk he is on: whether one is begun, where, and whether a look behind has been weighed on it.
    private bool _stretchBegun;
    private Vector3d _stretchFrom;
    private bool _stretchWeighed;

    // The look behind him he holds: the tick it is held to, and how far round, to which side.
    private int _lookBackUntil = int.MinValue;
    private float _lookBackTurn;

    /// <summary>Gets whether, at a tick, he waits to set off on a search: he has it, and stands a moment first.</summary>
    /// <param name="tick">The tick.</param>
    /// <returns>Whether he waits.</returns>
    public bool WaitsToStartAt(int tick) => Tier == StealthTier.Searching && tick < _startTick;

    /// <summary>Gets whether, at a tick, he is throwing a look behind him as he walks his search.</summary>
    /// <param name="tick">The tick.</param>
    /// <returns>Whether he looks back.</returns>
    public bool LooksBackAt(int tick) => Tier == StealthTier.Searching && tick < _lookBackUntil;

    // Has him stand a while before he acts on the search he has just been given: the one who leads it hardly at all, the one he
    // sends a moment, the rest longer, and one told of it by another for a time of his own.
    private void StartAfter(SearchStart part, int tick)
    {
        uint chance = Mixed((uint)_agent.Id, (uint)tick);
        int wait = part switch
        {
            SearchStart.Leader => (int)(chance % (uint)(Math.Max(0, Tuning.SearchLeaderStartMostTicks) + 1)),
            SearchStart.Second => Tuning.SearchSecondStartTicks,
            SearchStart.Other => Tuning.SearchOthersStartTicks,
            _ => Tuning.SearchToldLeastTicks + (int)(chance % (uint)(Math.Max(0, Tuning.SearchToldMostTicks - Tuning.SearchToldLeastTicks) + 1)),
        };
        _startTick = tick + wait;
    }

    // Whether he still stands before setting off. His step begins once the wait is over, so his way there is ordered then.
    private bool WaitsToStart(int tick)
    {
        if (tick >= _startTick)
        {
            return false;
        }

        _stepTick = _startTick;
        return true;
    }

    // Goes on what a friend's call tells him of a fight: a searcher or a fighter already, as ever; else he stands a while first.
    private void SearchWhenTold(Vector3d at, int tick, string why, int subject, bool inform)
    {
        bool fresh = Tier is not (StealthTier.Searching or StealthTier.Combat);
        Search(at, tick, why, subject, CalledSpread, inform);
        if (fresh && Tier == StealthTier.Searching)
        {
            StartAfter(SearchStart.Told, tick);
        }
    }

    // Walking to a place in his search he throws a look behind him now and then. His walk is weighed a stretch at a time: once
    // on each, clear of where the stretch began and with a good way still to go, he may look back over a shoulder for a while,
    // and then ahead again. Near the place he is going to, his eyes are on it.
    private void WatchHisBack(Vector3d goal, int tick)
    {
        Vector3d feet = _agent.Feet;
        if (!_stretchBegun)
        {
            (_stretchBegun, _stretchFrom, _stretchWeighed) = (true, feet, false);
        }

        double left = SearchGraph.Spread(feet, goal);
        if (_agent.Arrived || left <= Tuning.SearchLookBackFromEnd)
        {
            _lookBackUntil = int.MinValue;
            return;
        }

        if (tick < _lookBackUntil)
        {
            return;
        }

        double gone = SearchGraph.Spread(feet, _stretchFrom);
        if (gone >= Tuning.SearchLookBackStretch)
        {
            (_stretchFrom, _stretchWeighed) = (feet, false);
            return;
        }

        if (_stretchWeighed || gone <= Tuning.SearchLookBackFromEnd || left < Tuning.SearchLookBackLeastLeft)
        {
            return;
        }

        _stretchWeighed = true;
        uint chance = Mixed((uint)_agent.Id, (uint)tick);
        if (Within(chance, 0f, 1f) >= Tuning.SearchLookBackChance)
        {
            return;
        }

        chance = Mixed(chance, 1u);
        int hold = Tuning.SearchLookBackLeastTicks
            + (int)(chance % (uint)(Math.Max(0, Tuning.SearchLookBackMostTicks - Tuning.SearchLookBackLeastTicks) + 1));
        _lookBackUntil = tick + hold;
        _lookBackTurn = (Mixed(chance, 2u) & 1u) == 0u ? Tuning.SearchLookBackTurn : -Tuning.SearchLookBackTurn;
    }

    // The place he was sent to is a friend's to go to: he takes a place of his own in the search instead, in the hurry he was sent
    // in; with none worth the walk he stops and looks about from where he is.
    private void LeaveRallyToAnother(OccupancyMap? map, int tick)
    {
        int goal = map is null ? -1 : _director.NextGoal(_agent, map);
        if (goal >= 0)
        {
            (_goalIndex, _goal, _spreadRun) = (goal, map!.Graph.Position(goal), _searchRun);
            SetStep(StealthStep.Sweep, tick);
            return;
        }

        _goalIndex = -1;
        _agent.Halt();
        _agent.LookAt(_focus, (float)Tuning.SearchLookMaxTicks / StealthTuning.TicksPerSecond);
        SetStep(StealthStep.LookAround, tick);
        _stepTicks = Tuning.SearchLookMaxTicks;
        _nextGlanceTick = tick;
    }

    // Lets go of the walk he was on: the next begins a stretch afresh, looking ahead.
    private void EndWalk()
    {
        _stretchBegun = false;
        _lookBackUntil = int.MinValue;
    }
}
