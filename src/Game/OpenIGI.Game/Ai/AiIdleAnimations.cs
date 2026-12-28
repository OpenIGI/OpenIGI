using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Ai;

/// <summary>
/// The script's idle animation choices in both games, from <c>AIFunction_GetAnimationToPlay</c> and
/// <c>HumanAI_GetAnimationToPlayCB</c>. A nonempty table consumes exactly one draw. The script host
/// still controls argument evaluation and the timer that decides when to request a choice.
/// </summary>
public static class AiIdleAnimations
{
    /// <summary>Maximum entries a script can add to a soldier's table.</summary>
    public const int Capacity = 5;

    /// <summary>Selects an animation using the host's normal double arithmetic.</summary>
    /// <param name="entries">Animation ids and weights, in script order.</param>
    /// <param name="random">The mission's random stream.</param>
    /// <returns>The chosen id, or -1 for an empty table.</returns>
    public static int Pick(IReadOnlyList<(int Animation, double Weight)> entries, IgiRandom random) =>
        Pick(entries, random, static (a, b) => a + b, static (a, b) => a * b);

    /// <summary>Selects an animation rounding each arithmetic operation at the game's chosen precision.</summary>
    /// <typeparam name="TFpu">The floating point operations used by this game.</typeparam>
    /// <param name="entries">Animation ids and weights, in script order.</param>
    /// <param name="random">The mission's random stream.</param>
    /// <returns>The chosen id, or -1 for an empty table.</returns>
    public static int Pick<TFpu>(IReadOnlyList<(int Animation, double Weight)> entries, IgiRandom random)
        where TFpu : struct, IX87<TFpu> =>
        Pick(entries, random, static (a, b) => ((TFpu)a + b).Value, static (a, b) => ((TFpu)a * b).Value);

    private static int Pick(
        IReadOnlyList<(int Animation, double Weight)> entries,
        IgiRandom random,
        Func<double, double, double> add,
        Func<double, double, double> multiply)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(random);
        if (entries.Count == 0)
        {
            return -1;
        }

        double total = 0.0;
        for (int i = 0; i < entries.Count; i++)
        {
            total = add(total, entries[i].Weight);
        }

        // Uniform picks use the whole draw, weighted picks use the low sixteen bits as a fraction.
        if (total < 0.01)
        {
            return entries[(int)random.NextBounded((uint)entries.Count)].Animation;
        }

        double left = multiply(total, random.NextDouble());
        for (int i = 0; i < entries.Count; i++)
        {
            left = add(left, -entries[i].Weight);
            if (left <= 0.0)
            {
                return entries[i].Animation;
            }
        }

        return entries[^1].Animation;
    }
}
