using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Ai.Stealth;

/// <content>
/// What the guards about a guard make of what happens to him: his call that he has found an enemy, a round that hits him --
/// seen by those who look his way -- and his going down, heard by those right by him. <b>Not retail.</b>
/// </content>
public sealed partial class StealthDirector
{
    /// <summary>
    /// A guard's call that he has found an enemy is heard: the guards of his base who see him from within reach of it come to
    /// his fight. Those right by him the game's own call brings.
    /// </summary>
    /// <param name="caller">The guard who called.</param>
    /// <param name="tick">The tick.</param>
    internal void CallHeard(GuardMind caller, int tick)
    {
        Vector3d from = caller.Agent.Feet;
        Vector3d eye = new(0.0, 0.0, Tuning.SearchEyeHeight);
        foreach (GuardMind mind in _minds)
        {
            IStealthAgent agent = mind.Agent;
            if (!ReferenceEquals(mind, caller) && agent.Alive && agent.Base == caller.Agent.Base && mind.Tier != StealthTier.Combat
                && Vector3d.Distance(agent.Feet, from) <= Tuning.CallSeenRange && agent.CanSee(agent.Feet + eye, from + eye))
            {
                mind.Hear(new StealthStimulus(StealthStimulusKind.Alert, from, caller.Agent.Id), tick);
            }
        }
    }

    /// <summary>A round has hit a guard: those who see it happen search for whoever fired it.</summary>
    /// <param name="victim">The guard hit.</param>
    /// <param name="tick">The tick.</param>
    internal void FriendHit(GuardMind victim, int tick)
    {
        Vector3d at = victim.Agent.Feet;
        Vector3d eye = new(0.0, 0.0, Tuning.SearchEyeHeight);

        // Where they search: some of the way from their friend to whoever fired, as far as they can tell where from.
        Vector3d about = Toward(at, victim.HurtFrom);
        foreach (GuardMind mind in _minds)
        {
            IStealthAgent agent = mind.Agent;
            double distance = Vector3d.Distance(agent.Feet, at);
            if (ReferenceEquals(mind, victim) || !agent.Alive || mind.Tier == StealthTier.Combat || distance > Tuning.FriendShotFarRange)
            {
                continue;
            }

            bool near = distance <= Tuning.FriendShotRange;
            if (LooksToward(agent, at, near ? Tuning.FriendShotNearCosine : Tuning.FriendShotFarCosine) && agent.CanSee(agent.Feet + eye, at + eye))
            {
                mind.SawHitOf = victim.Agent.Id;
                HeardEvent what = near ? HeardEvent.FriendShot : HeardEvent.FriendShotFar;
                mind.Hear(new StealthStimulus(StealthStimulusKind.Noise, about, victim.HurtBy, Tuning.FriendShotSpread, what), tick);
            }
        }
    }

    // A guard has gone down. Shot, those who saw the round hit know what became of him, and tell the base; anyone else right by
    // him hears him fall and goes to look. Put down without a shot, only one searching already has his ears open for it -- one
    // at ease misses his friend in his own time, and whoever sees him lying there finds him as he finds any body.
    private void FriendFell(GuardMind fallen, int tick)
    {
        IStealthAgent gone = fallen.Agent;
        bool shot = fallen.HurtWithin(tick, Tuning.FriendShotFreshTicks);
        foreach (GuardMind mind in _minds)
        {
            IStealthAgent agent = mind.Agent;
            if (ReferenceEquals(mind, fallen) || !agent.Alive)
            {
                continue;
            }

            if (shot && mind.SawHitOf == gone.Id)
            {
                mind.SawFriendFall(gone.Id, gone.Feet);
                continue;
            }

            double distance = Vector3d.Distance(agent.Feet, gone.Feet);
            if (distance <= Tuning.BodyFallRange && (shot ? mind.Tier != StealthTier.Combat : mind.Tier == StealthTier.Searching))
            {
                float far = (float)(distance / Tuning.BodyFallRange);
                int by = shot ? fallen.HurtBy : NoIntruder;
                mind.Hear(new StealthStimulus(StealthStimulusKind.Noise, gone.Feet, by, 0.0, HeardEvent.BodyFall, far), tick);
            }
        }
    }

    // A point part of the way from a place to another, and no farther from the first than a guard can tell.
    private Vector3d Toward(Vector3d from, Vector3d to)
    {
        double whole = Vector3d.Distance(from, to);
        double lead = Math.Min(whole * Tuning.FriendShotLeadShare, Tuning.FriendShotLeadMost);
        return whole > 0.0 ? from + ((to - from) * (lead / whole)) : from;
    }

    // Whether a place lies within a turn of the way a guard looks, given as the turn's cosine, on the flat.
    private static bool LooksToward(IStealthAgent agent, Vector3d at, double cosine)
    {
        Vector3d ahead = agent.Forward, feet = agent.Feet;
        double dx = at.X - feet.X, dy = at.Y - feet.Y;
        double length = Math.Sqrt((dx * dx) + (dy * dy));
        double facing = Math.Sqrt((ahead.X * ahead.X) + (ahead.Y * ahead.Y));
        return length <= 0.0 || facing <= 0.0 || ((ahead.X * dx) + (ahead.Y * dy)) / (length * facing) >= cosine;
    }
}
