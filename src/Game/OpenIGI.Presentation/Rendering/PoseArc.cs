using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;

namespace OpenIGI.Presentation.Rendering;

/// <summary>
/// Decides when a skinned body is drawn between its ticks joint by joint, posed by <see cref="BonePose.Blend"/> and skinned
/// for the frame, in place of the straight blend of its two ticks' skinned vertices.
/// </summary>
/// <remarks>
/// <para>
/// The world ticks thirty times a second and each body is skinned once a tick; between ticks the picture blends the two meshes
/// straight across, vertex by vertex. A body turning slowly is drawn as well that way as any. A blow thrown through sixty degrees
/// in a tick is not: the limb takes the chord, a seventh short at the middle, and turns a corner at every tick, so the whole move
/// steps at the tick's rate however fast the screen. Under slow motion a tick spans several frames and the steps show the more.
/// </para>
/// <para>
/// A body samples its pose every frame where the world is stepped every frame. Here the frame's pose is the one between the
/// tick pair, turned joint by joint, and that is skinned for the frame; the cost is paid only by a body moving fast enough to
/// show the chord, for a short while after.
/// </para>
/// </remarks>
public static class PoseArc
{
    /// <summary>The most a bone may turn over a tick and still be drawn by the straight blend, radians: about six degrees, where the chord falls short of the arc by under a fifth of a percent.</summary>
    public const float StraightBlendTurn = 0.1f;

    /// <summary>How many ticks a body that turned faster than that goes on being drawn by arcs, so a move's short holds between blows do not flip it back and forth.</summary>
    public const int TicksAfter = 10;

    /// <summary>Gets how many more ticks a body is drawn by arcs, after a tick that skinned it.</summary>
    /// <param name="ticks">How many it had left before the tick.</param>
    /// <param name="from">The pose of the tick before.</param>
    /// <param name="to">The tick's own pose.</param>
    /// <param name="moved">Whether the tick gave the body a new pose at all; a body that held still has no arc to draw.</param>
    /// <returns>The count, nought for the straight blend.</returns>
    public static int Next(int ticks, BonePose? from, BonePose? to, bool moved)
    {
        if (!moved || from is null || to is null || from.BoneCount != to.BoneCount)
        {
            return 0;
        }

        return MostTurn(from, to) > StraightBlendTurn ? TicksAfter : Math.Max(0, ticks - 1);
    }

    /// <summary>Gets the most any bone turned between two poses of a rig.</summary>
    /// <param name="from">The first pose.</param>
    /// <param name="to">The second, of the same rig.</param>
    /// <returns>The greatest turn, radians.</returns>
    public static float MostTurn(BonePose from, BonePose to)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);

        // cos(angle) = (trace(A^T B) - 1) / 2 for each bone's relative turn; the least cosine is the greatest turn.
        float least = 1f;
        ReadOnlySpan<Matrix3f> a = from.Rotations;
        ReadOnlySpan<Matrix3f> b = to.Rotations;
        int count = Math.Min(a.Length, b.Length);
        for (int bone = 0; bone < count; bone++)
        {
            Matrix3f p = a[bone];
            Matrix3f q = b[bone];
            float trace = (p.M11 * q.M11) + (p.M12 * q.M12) + (p.M13 * q.M13)
                + (p.M21 * q.M21) + (p.M22 * q.M22) + (p.M23 * q.M23)
                + (p.M31 * q.M31) + (p.M32 * q.M32) + (p.M33 * q.M33);
            least = MathF.Min(least, (trace - 1f) * 0.5f);
        }

        return MathF.Acos(Math.Clamp(least, -1f, 1f));
    }
}
