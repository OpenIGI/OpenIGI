using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Animation.Ik;

/// <summary>A turn about an axis through a joint: the unit axis, and the angle about it, right-handed.</summary>
/// <param name="Axis">The axis, of unit length; any when <paramref name="Angle"/> is nought.</param>
/// <param name="Angle">The angle, radians.</param>
public readonly record struct AxisTurn(Vector3f Axis, float Angle)
{
    /// <summary>Gets no turn at all.</summary>
    public static AxisTurn None => new(Vector3f.UnitZ, 0f);

    /// <summary>Gets the shortest turn taking one direction onto another.</summary>
    /// <param name="from">The direction turned.</param>
    /// <param name="to">The direction it ends along.</param>
    /// <returns>The turn; none when either has no length or they already agree.</returns>
    public static AxisTurn Between(Vector3f from, Vector3f to)
    {
        Vector3f axis = Vector3f.Cross(from, to);
        float sine = axis.Length;
        float cosine = Vector3f.Dot(from, to);
        if (sine < 1e-6f * MathF.Max(1f, from.Length * to.Length))
        {
            // Along one line: the same way is no turn; the opposite way is half a turn about any line across.
            return cosine >= 0f || from.LengthSquared < 1e-12f || to.LengthSquared < 1e-12f
                ? None
                : new AxisTurn(Across(from), MathF.PI);
        }

        return new AxisTurn(axis * (1f / sine), SimMathF.Atan2(sine, cosine));
    }

    /// <summary>Turns a direction by this turn (Rodrigues' rotation).</summary>
    /// <param name="v">The direction.</param>
    /// <returns>It turned.</returns>
    public Vector3f Rotate(Vector3f v)
    {
        if (Angle == 0f)
        {
            return v;
        }

        float cos = SimMathF.Cos(Angle);
        float sin = SimMathF.Sin(Angle);
        return (v * cos) + (Vector3f.Cross(Axis, v) * sin) + (Axis * (Vector3f.Dot(Axis, v) * (1f - cos)));
    }

    /// <summary>Gets the same turn about the same axis by a share of its angle.</summary>
    /// <param name="share">The share, nought to one.</param>
    /// <returns>The part turn.</returns>
    public AxisTurn Part(float share) => this with { Angle = Angle * share };

    // A unit direction square to the one given.
    private static Vector3f Across(Vector3f v) =>
        (MathF.Abs(v.X) < 0.9f ? Vector3f.Cross(v, Vector3f.UnitX) : Vector3f.Cross(v, Vector3f.UnitY)).Normalized();
}

/// <summary>What <see cref="TwoBoneIk.Solve"/> found: the turns that bring a limb's end onto its mark.</summary>
/// <param name="Upper">The turn of the upper bone about the limb's root joint, laid first.</param>
/// <param name="Lower">The turn of the lower bone about the middle joint, laid after the upper's.</param>
/// <param name="Middle">Where the middle joint goes.</param>
/// <param name="End">Where the end goes: the mark, or as near it as the limb reaches.</param>
/// <param name="Reached">Whether the end is on the mark.</param>
public readonly record struct TwoBoneSolution(AxisTurn Upper, AxisTurn Lower, Vector3f Middle, Vector3f End, bool Reached);

/// <summary>
/// The one two-bone solver every pose built in code uses -- a peek's planted legs, a close-combat contact's limbs, the feet put on
/// the ground: given a limb's three joints and a mark for its end, the turns of its upper and lower bones that put the end there,
/// bent toward a pole.
/// </summary>
/// <remarks>
/// <para>
/// The distance the end must reach is clamped between the bones'
/// difference and <see cref="IkTuning.ReachShare"/> of their sum -- or the limb's own reach as it was posed, when the clip has it
/// straighter than that, so a limb the animation already holds straight stays so rather than snapping bent; the middle joint's
/// angle is the law of cosines'. The pole sets the plane the limb bends in.
/// </para>
/// <para>
/// A soft reach: from <c>soften</c> of the reach on, the end falls
/// gently behind a mark that runs on, so a leg straightening onto a low step eases straight rather than snapping.
/// </para>
/// </remarks>
public static class TwoBoneIk
{
    /// <summary>Solves a limb onto a mark.</summary>
    /// <param name="root">The limb's root joint: a hip or a shoulder.</param>
    /// <param name="middle">The middle joint: a knee or an elbow.</param>
    /// <param name="end">The end: an ankle or a wrist.</param>
    /// <param name="mark">Where the end should go.</param>
    /// <param name="pole">Which way the middle joint should point, from the line root to mark.</param>
    /// <param name="soften">The share of the reach the softening starts at; one for none.</param>
    /// <returns>The turns, and where the joints go.</returns>
    public static TwoBoneSolution Solve(Vector3f root, Vector3f middle, Vector3f end, Vector3f mark, Vector3f pole, float soften = 1f)
    {
        float upper = (middle - root).Length;
        float lower = (end - middle).Length;
        if (upper <= 0f || lower <= 0f)
        {
            return new TwoBoneSolution(AxisTurn.None, AxisTurn.None, middle, end, false);
        }

        Vector3f toMark = mark - root;
        float wanted = toMark.Length;
        float longest = Math.Min(Math.Max(IkTuning.ReachShare * (upper + lower), (end - root).Length), (upper + lower) * 0.9999f);
        float shortest = Math.Abs(upper - lower) + (1e-4f * (upper + lower));
        float reach = Math.Clamp(Softened(wanted, longest, soften), shortest, longest);

        Vector3f along = toMark.NormalizedOr((end - root).NormalizedOr(-Vector3f.UnitZ));
        Vector3f bend = (pole - (along * Vector3f.Dot(pole, along))).NormalizedOr(((middle - root) - (along * Vector3f.Dot(middle - root, along))).NormalizedOr(Square(along)));
        float cosine = Math.Clamp(((upper * upper) + (reach * reach) - (lower * lower)) / (2f * upper * reach), -1f, 1f);
        float sine = MathF.Sqrt(1f - (cosine * cosine));
        Vector3f placedMiddle = root + (along * (upper * cosine)) + (bend * (upper * sine));
        Vector3f placedEnd = root + (along * reach);

        AxisTurn first = AxisTurn.Between(middle - root, placedMiddle - root);
        Vector3f endAfterFirst = root + first.Rotate(end - root);
        AxisTurn second = AxisTurn.Between(endAfterFirst - placedMiddle, placedEnd - placedMiddle);
        return new TwoBoneSolution(first, second, placedMiddle, placedEnd, MathF.Abs(reach - wanted) <= 1e-3f * (upper + lower));
    }

    // The distance the end goes for one wanted: unchanged up to the soft start, then easing toward the longest reach.
    private static float Softened(float wanted, float longest, float soften)
    {
        float hard = longest * Math.Clamp(soften, 0f, 1f);
        float soft = longest - hard;
        return soft <= 0f || wanted <= hard ? wanted : hard + (soft * (1f - SimMathF.Exp(-(wanted - hard) / soft)));
    }

    private static Vector3f Square(Vector3f v) =>
        (MathF.Abs(v.X) < 0.9f ? Vector3f.Cross(v, Vector3f.UnitX) : Vector3f.Cross(v, Vector3f.UnitY)).Normalized();
}
