using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.CloseCombat.Animation;

/// <summary>How far a warp has carried its correction, axis by axis, 0 to 1.</summary>
/// <param name="Side">Across the attacker's frame (its x).</param>
/// <param name="Forward">Along it (its y).</param>
/// <param name="Up">Up it (its z).</param>
/// <param name="Yaw">Of the turn.</param>
public readonly record struct WarpWeights(float Side, float Forward, float Up, float Yaw)
{
    /// <summary>Gets the weights of a correction carried all the way.</summary>
    public static WarpWeights Full { get; } = new(1f, 1f, 1f, 1f);

    /// <summary>Gets the weights of a correction not begun.</summary>
    public static WarpWeights None { get; } = new(0f, 0f, 0f, 0f);
}

/// <summary>
/// Carries a paired move's attacker onto the spot its take expects him in against the victim, never by a jump: over a stretch of
/// the take the missing offset and turn are added in step with how far the take itself has moved and turned by then, so the
/// correction is hidden in the body's own motion.
/// </summary>
/// <remarks>
/// <para>
/// Each axis is carried as far as the take's root has gone along it, out of all it goes over the stretch: a step forward carries
/// the forward correction with it. A take that moves almost straight along one axis carries both ground axes by the distance it
/// has covered along its path instead, so the small sideways drift of a straight step does not carry the sideways correction in
/// lurches. An axis the take hardly moves along, and a turn of under half a degree, is carried evenly through the stretch.
/// </para>
/// <para>
/// The same weights both games' paired moves are warped by; the root's path comes from the take.
/// </para>
/// </remarks>
public sealed class MotionWarp
{
    // Under this a take does not move along an axis, in metres: the correction along it is carried evenly.
    private const float StillMetres = 0.001f;

    // Under this a take does not turn, in radians (half a degree): the turn is carried evenly.
    private const float StillTurn = 0.0087f;

    // A path within this of one axis is a straight one along it.
    private const float StraightRatio = 0.15f;

    private readonly Vector3f[] _root;
    private readonly float[] _yaw;
    private readonly Vector3f _total;
    private readonly float _planar;
    private readonly float _totalYaw;
    private readonly bool _straight;

    private MotionWarp(Vector3f[] root, float[] yaw)
    {
        _root = root;
        _yaw = yaw;
        _total = root.Length > 0 ? root[^1] - root[0] : Vector3f.Zero;
        _planar = MathF.Sqrt((_total.X * _total.X) + (_total.Y * _total.Y));
        _totalYaw = yaw.Length > 0 ? yaw[^1] - yaw[0] : 0f;
        float x = MathF.Abs(_total.X), y = MathF.Abs(_total.Y);
        _straight = x < StraightRatio * y || y < StraightRatio * x;
    }

    /// <summary>Gets the warp that carries every axis and the turn evenly through its stretch.</summary>
    public static MotionWarp Even { get; } = new([], []);

    /// <summary>Makes the warp of a take's stretch from its root's path over it.</summary>
    /// <param name="root">Where the root is at each evenly spaced moment of the stretch, in metres, in the attacker's frame.</param>
    /// <param name="yaw">How far the root has turned about the up axis at each of those moments, in radians, unwrapped.</param>
    /// <returns>The warp.</returns>
    /// <exception cref="ArgumentException">The two paths are not as long as each other.</exception>
    public static MotionWarp FromPath(IReadOnlyList<Vector3f> root, IReadOnlyList<float> yaw)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(yaw);
        if (root.Count != yaw.Count)
        {
            throw new ArgumentException("The root's place and turn must be sampled at the same moments.", nameof(yaw));
        }

        return root.Count < 2 ? Even : new MotionWarp([.. root], [.. yaw]);
    }

    /// <summary>Gets how far the correction is carried at a moment of the stretch.</summary>
    /// <param name="t">How far through the stretch, 0 to 1.</param>
    /// <returns>The weights.</returns>
    public WarpWeights At(float t)
    {
        if (t <= 0f)
        {
            return WarpWeights.None;
        }

        if (t >= 1f)
        {
            return WarpWeights.Full;
        }

        if (_root.Length < 2)
        {
            return new WarpWeights(t, t, t, t);
        }

        float at = t * (_root.Length - 1);
        int below = Math.Min((int)at, _root.Length - 2);
        float within = at - below;
        Vector3f gone = _root[below] + ((_root[below + 1] - _root[below]) * within) - _root[0];
        float turned = _yaw[below] + ((_yaw[below + 1] - _yaw[below]) * within) - _yaw[0];

        float side, forward;
        if (_straight && _planar >= StillMetres)
        {
            side = forward = Clamp(MathF.Sqrt((gone.X * gone.X) + (gone.Y * gone.Y)) / _planar);
        }
        else
        {
            side = Along(gone.X, _total.X, t);
            forward = Along(gone.Y, _total.Y, t);
        }

        float yaw = MathF.Abs(_totalYaw) > StillTurn ? Clamp(turned / _totalYaw) : t;
        return new WarpWeights(side, forward, Along(gone.Z, _total.Z, t), yaw);
    }

    /// <summary>Gets how much of a correction is carried by some weights, in the attacker's frame.</summary>
    /// <param name="offset">The whole correction: across, along and up the attacker's frame.</param>
    /// <param name="turn">The whole turn, in radians.</param>
    /// <param name="weights">How far it is carried.</param>
    /// <returns>The part carried.</returns>
    public static (Vector3f Offset, float Turn) Carry(Vector3f offset, float turn, in WarpWeights weights) =>
        (new Vector3f(offset.X * weights.Side, offset.Y * weights.Forward, offset.Z * weights.Up), turn * weights.Yaw);

    // How far along an axis the take has gone, out of all it goes; evenly through the stretch where it hardly moves along it.
    private static float Along(float gone, float total, float t) => MathF.Abs(total) < StillMetres ? t : Clamp(gone / total);

    private static float Clamp(float weight) => Math.Clamp(weight, 0f, 1f);
}
