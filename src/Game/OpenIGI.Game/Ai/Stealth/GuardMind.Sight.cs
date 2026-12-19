using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Ai.Stealth;

/// <content>What a guard makes of whom he sees short of being sure: his frame of mind as he watches, and the half-seen.</content>
public sealed partial class GuardMind
{
    // Whether he has fought since he was last his script's: a search after a fight is watched differently.
    private bool _fought;

    // The tick he last went to look into something half seen, and the sighting (its tick) he has already weighed as lost.
    private int _halfSeenTick = -1_000_000;
    private int _weighedSighting = -1;

    // Where the human he is about to be sure of is, while he is: his head turns onto them.
    private Vector3d? _aboutToSee;

    // The frame of mind he watches in.
    private SightState SightNow => Tier switch
    {
        StealthTier.Combat => SightState.Fighting,
        StealthTier.Searching when _fought => SightState.AfterFight,
        _ => SightState.Calm,
    };

    // Takes stock of his fullest meter before he thinks: whether he is about to be sure of them.
    private void WeighSight(AwarenessMeter? top)
    {
        if (Tier == StealthTier.Unaware)
        {
            _fought = false;
        }

        _aboutToSee = Tier != StealthTier.Combat && top is { SeenNow: true, Full: false } && top.Value >= Tuning.AboutToDetect
            ? top.LastSeenAt
            : null;
    }

    // The last he saw of whom he fought was his fight, not something half seen: it does not take him, the fight lost, back to
    // where that was.
    private void WeighFightSighting()
    {
        if (Find(FocusHuman) is { } meter)
        {
            _weighedSighting = meter.SightedTick;
        }
    }

    // Whether the human of his fullest meter has just gone from his sight more than half made out: "something there", which he
    // goes to look into -- no more than once in a while. Less than half made out, nothing comes of it.
    private bool SawSomething(AwarenessMeter? top, int tick)
    {
        if (top is null || top.SeenNow || top.SightedTick < 0 || top.SightedTick == _weighedSighting)
        {
            return false;
        }

        _weighedSighting = top.SightedTick;
        if (top.Value < Tuning.HalfSeenThreshold || tick - _halfSeenTick < Tuning.HalfSeenRestTicks)
        {
            return false;
        }

        _halfSeenTick = tick;
        return true;
    }
}
