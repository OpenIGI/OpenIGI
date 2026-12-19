using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.CloseCombat.Animation;

namespace OpenIGI.Game.Igi1.Player;

/// <summary>
/// A player's body in a move from behind or dragging a body: the clip the move or the drag names, played on the climbing body and
/// stood at the player's feet. The mission's own player's and a co-op partner's are played the same way.
/// </summary>
/// <remarks>
/// Each clip is cross-faded in rather than cut to: the first of a move from how the body stood, each next one from the last, and
/// the body eases back into walking from the last as it is handed back (<see cref="HandBackSeconds"/>).
/// </remarks>
public sealed class CloseCombatBodyClip
{
    // The clip last started, or -1 while none is.
    private int _clip = -1;

    /// <summary>Gets whether a clip is playing.</summary>
    public bool IsActive => _clip >= 0;

    /// <summary>Gets how long the body eases back into walking from the last clip it played.</summary>
    public float HandBackSeconds { get; private set; }

    /// <summary>Starts, advances and places the clip for this tick.</summary>
    /// <param name="player">The player.</param>
    /// <param name="body">Its climbing body.</param>
    /// <returns>Whether the player is in a move or a drag, and so the clip plays.</returns>
    public bool Tick(PlayerCamera player, ILadderBody body)
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(body);
        int clip = player.IsInCloseCombat ? player.CloseCombatAnimation : player.DragAnimation;
        if (clip < 0)
        {
            _clip = -1;
            return false;
        }

        ClipBlend blend = player.CloseCombatBlend;
        HandBackSeconds = blend.Out;

        float facing = player.IsInCloseCombat ? player.CloseCombatFacing : -player.Body.Yaw;
        if (clip != _clip)
        {
            // Only a stretch that loops is started looping: a hold played once (a blow) holds its last frame rather than starting
            // over if the phase outlasts it by a tick.
            bool loops = player.IsInCloseCombat
                ? player.CloseCombat.Clock is { } clock && clock.Phase == CloseCombatPhase.Hold
                    && CloseCombatChoreography.Segment(clock.Move, clock.Phase).Loops
                : player.Drag.IsHauling;
            // Adjacent sections of the same take already share a pose. Blending the previous
            // section over the next would hold the arm back through the contact frame.
            bool continuous = CloseCombatChoreography.ContinuesTake(_clip, clip);
            body.StartInteractionClip(clip, loops, _clip < 0 ? blend.In : continuous ? 0f : blend.Change);
            _clip = clip;
        }

        if (player.CloseCombat.Clock is { } paired && CloseCombatChoreography.IsPairedTake(paired.Move)
            && clip == CloseCombatChoreography.ClipId(paired.Move, paired.Phase))
        {
            body.SetInteractionProgress(paired.Progress);
        }

        // The clip's own root step is not taken: the move holds the player where it stands, and the drag walks it.
        body.AdvanceLadderClip(facing, out _, out _, out _);
        body.PlaceClimbing(player.Body.Position, facing);
        return true;
    }

    /// <summary>Forgets the clip, as the body is handed back.</summary>
    public void Reset() => _clip = -1;
}
