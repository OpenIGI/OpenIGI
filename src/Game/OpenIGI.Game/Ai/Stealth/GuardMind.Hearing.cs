using OpenIGI.Core.Numerics;
using OpenIGI.Game.Animation;

namespace OpenIGI.Game.Ai.Stealth;

/// <content>What a guard does about what he hears and feels: each kind of thing by its row of the event table.</content>
public sealed partial class GuardMind
{
    // How he goes about what he is looking into, and whether, searching, he goes where he is sent at a run.
    private Errand _errand;
    private bool _searchRun = true;

    // The tick he last heard gunfire: footsteps are lost on him a moment after.
    private int _gunfireTick = -1_000_000;

    // How he goes about something nobody has said more of: the usual pause, at a walk, looking about as long as he sees fit.
    private Errand CalmErrand => new(Tuning.NoticeTicks, Run: false, LookAboutTicks: 0, StopDistance: 0.0);

    /// <summary>Weighs something he heard or felt.</summary>
    /// <param name="stimulus">What.</param>
    /// <param name="tick">The tick.</param>
    /// <returns>Whether the mind took it: if not, the game hears it as it always does.</returns>
    public bool Hear(in StealthStimulus stimulus, int tick)
    {
        HeardEvent what = stimulus.What ?? EventTable.EventOf(stimulus.Kind);
        if (what is HeardEvent.Shot or HeardEvent.FriendFiring or HeardEvent.RoundPast or HeardEvent.RoundStrike or HeardEvent.Explosion or HeardEvent.Hit)
        {
            _gunfireTick = tick;
        }

        EventResponse row = Tuning.Events.Of(what);
        if (row.DeafTicks > 0 && tick - _gunfireTick <= row.DeafTicks)
        {
            // His ears still full of the gunfire, it is lost on him.
            return false;
        }

        if (stimulus.Kind == StealthStimulusKind.Damage)
        {
            TakeHit(stimulus, tick);
        }

        React(StartSize(what, row, stimulus.Position), stimulus.Position, tick);
        FeelRounds(stimulus, what, tick);

        // How long he stands before he sets off: longer the farther off it was. A fight waits for nothing.
        int delay = Tier == StealthTier.Combat || row.MostDelayTicks <= row.LeastDelayTicks
            ? row.LeastDelayTicks
            : row.DelayTicks(stimulus.Far, _agent.NextRandom(1024) / 1023f, Tuning.EventDelayDistanceShare);
        StealthTier before = Tier;
        bool taken = Heard(stimulus, what, row, delay, tick);
        if (before < StealthTier.Searching && Tier == StealthTier.Searching)
        {
            // New to the search, he stands that long past his start before he goes.
            _rootedTick = Math.Max(_rootedTick, tick) + delay;
        }

        return taken;
    }

    private bool Heard(in StealthStimulus stimulus, HeardEvent what, in EventResponse row, int delay, int tick)
    {
        switch (stimulus.Kind)
        {
            case StealthStimulusKind.Damage:
            case StealthStimulusKind.NearMiss:
                if (Tier == StealthTier.Combat)
                {
                    // His fight reads its own hits and near misses for when to dodge; hit on the move, he makes for cover.
                    if (stimulus.Kind == StealthStimulusKind.Damage)
                    {
                        HitInFight(stimulus, tick);
                    }

                    return false;
                }

                // He knows roughly where it came from: one more look and he has them.
                MeterOf(stimulus.Source).Raise(Tuning.HalfSeenThreshold, stimulus.Position, tick);
                if (stimulus.Kind == StealthStimulusKind.Damage)
                {
                    Fight(stimulus.Source, stimulus.Position, tick, "hit");
                }
                else
                {
                    Search(stimulus.Position, tick, "round cracked past", stimulus.Source, stimulus.Spread, run: row.Run);
                }

                _director.Raise(BaseAlert.Alert);
                return true;

            case StealthStimulusKind.Gunshot:
            case StealthStimulusKind.Explosion:
                if (stimulus.Kind == StealthStimulusKind.Explosion)
                {
                    BlastHeard(stimulus.Position);
                }

                // Unaware, he searches about it; searching already, he goes to it instead, and the base's belief is laid there.
                Search(
                    stimulus.Position,
                    tick,
                    stimulus.Kind == StealthStimulusKind.Gunshot ? "heard a shot" : "heard an explosion",
                    stimulus.Source,
                    stimulus.Spread,
                    run: row.Run);
                if (_director.Alert == BaseAlert.Calm)
                {
                    // The first to hear it calls it in.
                    ReportIn(tick);
                }

                _director.Raise(BaseAlert.Alert);
                return true;

            case StealthStimulusKind.Grenade:
                SeeGrenade(stimulus, tick);
                return true;

            case StealthStimulusKind.Alert:
                if (_director.MindOf(stimulus.Source) is { KeepsItToHimself: true })
                {
                    // His friend has not called yet: there is nothing to hear.
                    return true;
                }

                // The caller's fight is where the intruder was; the caller himself is only where the call came from.
                JoinFight(_director.LastIntruder, stimulus.Position, tick, "called to help", told: true);
                return true;

            case StealthStimulusKind.FriendFiring:
                HearFriendFiring(stimulus, tick);
                return true;

            default:
                HearNoise(stimulus, what, row, delay, tick);
                return true;
        }
    }

    // A noise: steps close by he knows for someone there, and a round striking a way off for a shooter about, and searches at
    // once; anything else he goes to look into, as its row has it.
    private void HearNoise(in StealthStimulus stimulus, HeardEvent what, in EventResponse row, int delay, int tick)
    {
        switch (what)
        {
            case HeardEvent.FootstepClose:
                Search(stimulus.Position, tick, "heard someone close by", stimulus.Source, stimulus.Spread, run: row.Run);
                break;

            case HeardEvent.RoundStrike:
                Search(stimulus.Position, tick, "a round struck near", stimulus.Source, stimulus.Spread, run: row.Run);
                break;

            case HeardEvent.FriendShot:
            case HeardEvent.FriendShotFar:
                Search(stimulus.Position, tick, "saw a friend shot", stimulus.Source, stimulus.Spread, run: row.Run);
                _director.Raise(BaseAlert.Alert);
                break;

            default:
                string why = what switch
                {
                    HeardEvent.Footstep => "heard footsteps",
                    HeardEvent.ThrownObject => "heard something land",
                    HeardEvent.BodyFall => "heard someone fall",
                    _ => "heard something",
                };
                if (Tier is StealthTier.Unaware or StealthTier.Suspicious)
                {
                    Listen(stimulus.Position, Tuning.ReactionRootTicks + delay, tick);
                }

                Notice(stimulus.Position, tick, why, stimulus.Source, stimulus.Spread, new Errand(Tuning.ReactionRootTicks + delay, row.Run, row.LookAboutTicks, row.StopDistance));
                break;
        }
    }

    // How hard a thing heard takes him aback: as its row has it, and less the farther off it was -- but for a round past him, a
    // grenade at his feet or a friend hit before his eyes, which are never far. A round that hits him has his body's own flinch.
    private ReactionKind StartSize(HeardEvent what, in EventResponse row, Vector3d at)
    {
        bool byHim = what is HeardEvent.RoundPast or HeardEvent.Grenade or HeardEvent.FriendShot or HeardEvent.FriendShotFar;
        int size = byHim ? (int)row.Reaction : (int)row.Reaction - Farther(at);
        return (ReactionKind)Math.Max(size, (int)ReactionKind.None);
    }

    // How a guard goes about something he looks into: how long he stands first, whether he goes at a run, how long he looks
    // about once there -- nought for as long as he sees fit -- and how far short of the place he stops once he sees it.
    private readonly record struct Errand(int NoticeTicks, bool Run, int LookAboutTicks, double StopDistance);
}
