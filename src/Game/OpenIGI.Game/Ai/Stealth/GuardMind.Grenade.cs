using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Ai.Stealth;

/// <content>
/// A live grenade by him: he stands startled a moment, then runs to the nearest place, by the way there, clear of its blast, and
/// waits there till it has gone off -- whatever else he was about, his fight included, which he takes up again after. <b>Not
/// retail.</b>
/// </content>
public sealed partial class GuardMind
{
    // The grenade he runs from: where it lies, when he first saw it live (-1: none), whether his run is ordered and under which
    // rung it was -- a fight runs its own way, the rest walk the game's.
    private Vector3d _grenade;
    private int _grenadeTick = -1;
    private bool _escapeOrdered;
    private bool _escapeLooked;
    private StealthTier _escapeTier;

    /// <summary>Gets a value indicating whether he is getting clear of a live grenade.</summary>
    public bool Escaping => _grenadeTick >= 0;

    /// <summary>Gets where the live grenade he runs from lies, in world units, while <see cref="Escaping"/>.</summary>
    public Vector3d Grenade => _grenade;

    // A live grenade come down at a place: within its blast, he gets clear of it -- on a bounce, from where it lies now; nearer
    // than that or not, someone threw it, and he searches for them once it has gone off.
    private void SeeGrenade(in StealthStimulus stimulus, int tick)
    {
        _director.Raise(BaseAlert.Alert);
        if (Vector3d.Distance(_agent.Feet, stimulus.Position) <= Tuning.GrenadeBlastRadius)
        {
            if (_grenadeTick < 0)
            {
                _grenadeTick = tick;
                _escapeLooked = false;
            }

            _grenade = stimulus.Position;
            _escapeOrdered = false;
        }

        if (Tier < StealthTier.Searching)
        {
            Search(stimulus.Position, tick, "a grenade", stimulus.Source, stimulus.Spread);
        }
    }

    // An explosion heard: the grenade he runs from, if it was that, is gone.
    private void BlastHeard(Vector3d at)
    {
        if (_grenadeTick >= 0 && Vector3d.Distance(at, _grenade) <= Tuning.GrenadeBlastRadius)
        {
            EndEscape();
        }
    }

    // Gets him clear of the grenade, if he is running from one: a moment's start, then the run, till it goes off or its fuse
    // could not have lasted longer. Whether it has him this tick.
    private bool Escape(int tick)
    {
        if (_grenadeTick < 0)
        {
            return false;
        }

        if (tick - _grenadeTick > Tuning.GrenadeFuseTicks)
        {
            EndEscape();
            return false;
        }

        if (tick - _grenadeTick < Tuning.GrenadeHoldTicks)
        {
            if (!_escapeLooked)
            {
                _escapeLooked = true;
                _agent.LookAt(_grenade, (float)Tuning.GrenadeHoldTicks / StealthTuning.TicksPerSecond);
            }

            return true;
        }

        if (!_escapeOrdered || _escapeTier != Tier)
        {
            _escapeOrdered = true;
            _escapeTier = Tier;
            RunClear(tick);
        }

        return true;
    }

    // Runs to the nearest place clear of the grenade: in a fight along the way his fight runs, else by the game's own walk -- his
    // run to the alarm dropped, to be taken up again after; with no graph to find one on, straight away from it.
    private void RunClear(int tick)
    {
        Reason = "getting clear of a grenade";
        if (Tier != StealthTier.Combat)
        {
            _agent.TakeOver();
        }

        int count = _director.EscapeRoute(this, _grenade, _path);
        if (count > 0 && _agent.SearchGraph is { } graph)
        {
            Vector3d clear = graph.Position(graph.IndexOf(_path[count - 1]));
            if (Tier == StealthTier.Combat && _agent.FollowPath(_path.AsSpan(0, count)))
            {
                HasMoveGoal = true;
                MoveGoal = clear;
                _movedTick = tick;
            }
            else
            {
                _agent.MoveTo(clear, run: true);
            }

            return;
        }

        Vector3d feet = _agent.Feet;
        Vector3d away = feet - _grenade;
        double length = Math.Sqrt((away.X * away.X) + (away.Y * away.Y));
        Vector3d direction = length > 1e-6 ? new Vector3d(away.X / length, away.Y / length, 0.0) : _agent.Forward * -1.0;
        double run = Math.Max(StealthTuning.Metre, Tuning.GrenadeBlastRadius + StealthTuning.Metre - length);
        _agent.MoveTo(new Vector3d(feet.X + (direction.X * run), feet.Y + (direction.Y * run), feet.Z), run: true);
    }

    // The grenade is gone: whatever his rung has him do, he is told afresh.
    private void EndEscape()
    {
        _grenadeTick = -1;
        _ordered = false;
        HasMoveGoal = false;
    }
}
