using System.Collections.Concurrent;
using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.CloseCombat.Animation;

/// <summary>The warp each move from behind carries its attacker into place by over its pull-in, read from the pull-in's take.</summary>
public static class CloseCombatWarps
{
    private static readonly ConcurrentDictionary<CloseCombatMove, MotionWarp> Made = new();

    /// <summary>Gets the warp of a move's pull-in.</summary>
    /// <param name="move">The move.</param>
    /// <returns>The warp, or <see cref="MotionWarp.Even"/> where the player keeps no takes.</returns>
    public static MotionWarp Of(CloseCombatMove move) =>
        MotionLibrary.Current is { } library ? Made.GetOrAdd(move, static (m, l) => Make(l, m), library) : MotionWarp.Even;

    /// <summary>Makes the warp of a move's pull-in from a set of takes.</summary>
    /// <param name="library">The takes.</param>
    /// <param name="move">The move.</param>
    /// <returns>The warp, or <see cref="MotionWarp.Even"/> where the take is not among them.</returns>
    public static MotionWarp Make(MotionLibrary library, CloseCombatMove move)
    {
        ArgumentNullException.ThrowIfNull(library);
        ContactSegment segment = CloseCombatChoreography.Segment(move, CloseCombatPhase.Align);
        if (!library.TryGet(segment.Sheet, out MotionTake? take) || take.Attacker.Length < 2)
        {
            return MotionWarp.Even;
        }

        int last = take.Attacker.Length - 1;
        int first = Math.Clamp((int)MathF.Round(segment.From * last), 0, last);
        int end = Math.Clamp((int)MathF.Round(segment.To * last), first, last);
        if (end - first < 1)
        {
            return MotionWarp.Even;
        }

        Vector3f[] root = new Vector3f[end - first + 1];
        float[] yaw = new float[root.Length];
        Quaternion32 start = take.Attacker[first].Rotation(MotionBone.Pelvis);
        float previous = 0f;
        for (int i = 0; i < root.Length; i++)
        {
            MotionFrame frame = take.Attacker[first + i];
            root[i] = frame.Position(MotionBone.Pelvis);

            // The pelvis's turn since the stretch began, about the up axis: unwrapped, so a turn past half round is not read back.
            Vector3f ahead = (frame.Rotation(MotionBone.Pelvis) * start.Conjugate()).Rotate(new Vector3f(0f, 1f, 0f));
            float angle = SimMathF.Atan2(ahead.X, ahead.Y);
            angle = previous + Wrap(angle - Wrap(previous));
            yaw[i] = angle;
            previous = angle;
        }

        return MotionWarp.FromPath(root, yaw);
    }

    private static float Wrap(float angle) => MathF.IEEERemainder(angle, MathF.Tau);
}
