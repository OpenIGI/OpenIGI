using OpenIGI.Core.Numerics;
using OpenIGI.Game.Animation;

namespace OpenIGI.Game.Ai.Stealth;

/// <content>
/// A guard under fire: he flinches from a round past him or striking by him, and enough of them close together put his head
/// down (<see cref="Suppression"/>). <b>Not retail.</b>
/// </content>
public sealed partial class GuardMind
{
    private readonly Suppression _suppression;

    /// <summary>Gets whether fire keeps him down at a tick: his aim is off, and a friend may cover him.</summary>
    /// <param name="tick">The tick.</param>
    /// <returns>Whether it does.</returns>
    public bool SuppressedAt(int tick) => _suppression.Active(tick);

    /// <summary>Gets the tick he was last hit in his fight, or put down by fire.</summary>
    internal int PressedTick => Math.Max(LastHitTick, _suppression.Since);

    // What rounds do to his body, whatever his mind makes of them. One the game itself put past his head is counted, and enough
    // of them put him down; one that struck by him, or that he only takes for one past him, makes him flinch and no more.
    private void FeelRounds(in StealthStimulus stimulus, HeardEvent what, int tick)
    {
        if (!_agent.Alive)
        {
            return;
        }

        if (stimulus.What == HeardEvent.RoundPast)
        {
            RoundPast(stimulus.Position, tick);
        }
        else if (stimulus.Kind == StealthStimulusKind.NearMiss
            || (what == HeardEvent.RoundStrike && Vector3d.Distance(_agent.Feet, stimulus.Position) <= Tuning.Events.Of(HeardEvent.RoundPast).Range))
        {
            Flinch(ReactionKind.Flinch, stimulus.Position, tick);
        }
    }

    // A round goes past his head. The last of enough of them puts him down: in his fight, standing still, he gets his head down
    // -- behind his cover, or crouched where he stands -- and cowers; already behind it, or on the move, he only flinches.
    private void RoundPast(Vector3d from, int tick)
    {
        if (!_suppression.RoundPast(tick))
        {
            Flinch(ReactionKind.Flinch, from, tick);
            return;
        }

        bool down = Peek.Hidden(tick);
        if (Tier == StealthTier.Combat && !_agent.Moving)
        {
            int spare = Math.Max(0, Tuning.SuppressedMostCrouchTicks - Tuning.SuppressedLeastCrouchTicks);
            Peek.Duck(tick, Tuning.SuppressedLeastCrouchTicks + _agent.NextRandom(spare + 1));
            Reason = "kept down by fire";
        }

        Flinch(down ? ReactionKind.Flinch : ReactionKind.Cower, from, tick);
    }

    // His body flinches from where a round came from -- unless he stands frozen, cowers already, or is in as much of a flinch.
    private void Flinch(ReactionKind kind, Vector3d from, int tick)
    {
        ReactionKind under = ReactionAt(tick).Kind;
        if (under is ReactionKind.Surprise or ReactionKind.Cower || under == kind)
        {
            return;
        }

        Start(kind, from, tick);
    }
}
