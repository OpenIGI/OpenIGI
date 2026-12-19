using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Ai.Stealth;

/// <content>Guards who stand together: each knows the other is there without looking, and misses him once he has gone quiet.</content>
public sealed partial class StealthDirector
{
    // Each pair of guards within reach of each other: the tick they came within it, and the last look that found them so.
    private readonly Dictionary<long, (int Since, int Seen)> _together = [];
    private readonly List<long> _parted = [];

    // Who is down, and who is yet to miss whom.
    private readonly HashSet<int> _down = [];
    private readonly List<Missed> _missed = [];

    // Once a tick: a guard who has just gone down is missed, a while on, by those who had stood with him long enough; and once a
    // second, who stands with whom is looked at afresh.
    private void WatchNeighbours(int tick)
    {
        foreach (GuardMind mind in _minds)
        {
            if (mind.Agent.Alive)
            {
                _down.Remove(mind.Agent.Id);
            }
            else if (_down.Add(mind.Agent.Id))
            {
                LeaveMissed(mind, tick);
                FriendFell(mind, tick);
            }
        }

        for (int i = _missed.Count - 1; i >= 0; i--)
        {
            Missed missed = _missed[i];
            if (tick < missed.Due)
            {
                continue;
            }

            _missed.RemoveAt(i);

            // One who has come to in the meantime is there again.
            if (_down.Contains(missed.Friend))
            {
                missed.By.MissFriend(missed.Friend, missed.At, tick);
            }
        }

        if (tick % StealthTuning.TicksPerSecond == 0)
        {
            SeeWhoStandsTogether(tick);
        }
    }

    // A guard has gone down: each guard who had stood with him long enough will miss him where he fell.
    private void LeaveMissed(GuardMind fallen, int tick)
    {
        IStealthAgent gone = fallen.Agent;
        foreach (GuardMind mind in _minds)
        {
            if (!ReferenceEquals(mind, fallen)
                && mind.Agent.Alive
                && _together.TryGetValue(PairOf(gone.Id, mind.Agent.Id), out (int Since, int Seen) pair)
                && tick - pair.Since >= Tuning.NeighbourLinkTicks)
            {
                _missed.Add(new Missed(mind, gone.Id, gone.Feet, tick + Tuning.NeighbourMissTicks));
            }
        }
    }

    // Notes each pair of living guards within reach of each other, from when they came within it; a pair no longer so is dropped.
    private void SeeWhoStandsTogether(int tick)
    {
        for (int i = 0; i < _minds.Count; i++)
        {
            IStealthAgent one = _minds[i].Agent;
            if (!one.Alive)
            {
                continue;
            }

            for (int j = i + 1; j < _minds.Count; j++)
            {
                IStealthAgent other = _minds[j].Agent;
                if (other.Alive && Vector3d.Distance(one.Feet, other.Feet) <= Tuning.NeighbourDistance)
                {
                    long pair = PairOf(one.Id, other.Id);
                    _together[pair] = (_together.TryGetValue(pair, out (int Since, int Seen) held) ? held.Since : tick, tick);
                }
            }
        }

        _parted.Clear();
        foreach (KeyValuePair<long, (int Since, int Seen)> pair in _together)
        {
            if (pair.Value.Seen != tick)
            {
                _parted.Add(pair.Key);
            }
        }

        foreach (long pair in _parted)
        {
            _together.Remove(pair);
        }
    }

    // Forgets who stood with whom: the level is begun afresh.
    private void ForgetNeighbours()
    {
        _together.Clear();
        _parted.Clear();
        _down.Clear();
        _missed.Clear();
    }

    // Two guards as one number, whichever way round they are given.
    private static long PairOf(int a, int b) => ((long)Math.Min(a, b) << 32) | (uint)Math.Max(a, b);

    // A guard who will miss a friend: who, whom, where the friend went down, and the tick he misses him.
    private readonly record struct Missed(GuardMind By, int Friend, Vector3d At, int Due);
}
