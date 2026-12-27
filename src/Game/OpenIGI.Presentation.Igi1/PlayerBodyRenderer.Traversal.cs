using OpenIGI.Game.CloseCombat.Animation;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Player;

namespace OpenIGI.Presentation.Igi1;

/// <content>
/// The traversal clips started on the body: a ladder's, which is a cut onto the rungs, and a world interaction's or a move's, which
/// eases in from the body on screen where it is given a blend.
/// </content>
internal sealed partial class PlayerBodyRenderer
{
    /// <inheritdoc cref="ISoldierPresenter.StartPlayerLadderAnimation"/>
    public void StartLadderAnimation(
        int animation,
        bool loops,
        bool backwards = false,
        bool paused = false)
    {
        ObjectDisposedException.ThrowIf(_owner.IsDisposed, _owner);
        if (_state.View is not { } view)
        {
            return;
        }

        _state.StartTraversalAnimation(
            view, animation, loops, backwards, paused, suppressRootHeight: true);

        // Mounting is a cut: the body appears on the rungs, so neither the interpolation pair nor the
        // temporal history may bridge from wherever it stood before.
        ResetTraversalHistory();
    }

    /// <inheritdoc cref="ISoldierPresenter.StartPlayerInteractionAnimation"/>
    /// <remarks>
    /// <para>
    /// The exact-motion clips -- the fence's 171 and the wires' 172 and 173 -- are drawn like a ladder's: their task
    /// position IS the Human's origin, which the root motion carries step by step (Z included), so the root height is
    /// already in the position. Drawing it again put the vault 0.96 m in the air, and hung a level wire's rider with
    /// both wrists a metre over the cable. Without it, the posed wrists of 172 under the 2150.4 hang and of 173 under
    /// the 3686.4 one both sit within 0.08 m of the cable.
    /// </para>
    /// <para>
    /// The computer, cabinet, door and charge clips are the walk's kind: the task position is the feet, and the root
    /// height lifts the body onto them.
    /// </para>
    /// </remarks>
    public void StartInteractionAnimation(int animation, bool loops, float blendSeconds = 0f)
    {
        ObjectDisposedException.ThrowIf(_owner.IsDisposed, _owner);
        if (_state.View is not { } view)
        {
            return;
        }

        // Eased in only from a body on screen and posed this tick or the last: one that was not has nothing true to ease from.
        bool eased = blendSeconds > 0f && (_state.Following || _state.Climbing) && _skinTick >= _sim.TickCount - 1;
        // A continuous take changes clip IDs at the phase boundaries. Keep the two
        // interpolation samples even though no cross-fade is needed there.
        bool continuous = _state.Climbing && (CloseCombatChoreography.ContinuesTake(view.CurrentAnimation, animation)
            || InteractionClips.ContinuesSearch(view.CurrentAnimation, animation));
        _state.StartTraversalAnimation(
            view,
            animation,
            loops,
            backwards: false,
            paused: false,
            suppressRootHeight: !PlayerCamera.KeepsRootHeight(animation),
            blendSeconds: eased ? blendSeconds : 0f);
        if (!eased && !continuous)
        {
            ResetTraversalHistory();
        }
    }


    private void ResetTraversalHistory()
    {
        // Mounting is a cut: the body appears on the rungs, so neither the interpolation pair nor the
        // temporal history may bridge from wherever it stood before.
        _hasTickState = false;
        _skinTick = -1;
        if (_member is { } member)
        {
            member.HasFrameState = false;

            // Nor may the joints be swept across the cut: the next tick's pose starts the pair afresh.
            member.SkinnedPose = null;
            member.ArcTicks = 0;
        }
    }
}
