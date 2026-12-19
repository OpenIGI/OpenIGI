using OpenIGI.Game.CloseCombat.Front;

namespace OpenIGI.Game.CloseCombat;

/// <summary>
/// Where a body a move holds is in the move, packed in 16 bits for a snapshot: what it plays in the top eight, how far through it
/// in the other eight. What it plays is a phase of a move from behind, or a take of a face-to-face fight or a finish. Nought for a
/// body no move holds.
/// </summary>
/// <param name="Move">The move, for a move from behind.</param>
/// <param name="Phase">The phase, for a move from behind: align, hold or release.</param>
/// <param name="Progress">How far through the phase or the take, 0 to 1.</param>
/// <param name="Take">The take played, or <see langword="null"/> for a move from behind.</param>
public readonly record struct CloseCombatShown(CloseCombatMove Move, CloseCombatPhase Phase, float Progress, string? Take = null)
{
    private const int ProgressSteps = 255;

    private const int PhaseTags = 3;

    // The tags past the moves' phases: one a take, the fights' in their order, then the finish's.
    private static readonly string[] Takes =
        [.. FrontTakes.Names, CoupDeGrace.Take];

    private static readonly Dictionary<string, int> TakeTags = Takes.Select((take, index) => (take, index)).ToDictionary(pair => pair.take, pair => pair.index, StringComparer.Ordinal);

    private static int FirstTakeTag => 1 + ((int)Enum.GetValues<CloseCombatMove>().Max() * PhaseTags);

    /// <summary>Gets a moment of a take.</summary>
    /// <param name="take">The take.</param>
    /// <param name="progress">How far through it, 0 to 1.</param>
    /// <returns>The moment.</returns>
    public static CloseCombatShown OfTake(string take, float progress) => new(CloseCombatMove.None, CloseCombatPhase.Align, progress, take);

    /// <summary>Packs the moment.</summary>
    /// <returns>The packed moment, never nought.</returns>
    /// <exception cref="ArgumentException">The take is not one a snapshot can carry.</exception>
    public ushort Pack()
    {
        int tag = Take is { } take
            ? FirstTakeTag + (TakeTags.TryGetValue(take, out int index) ? index : throw new ArgumentException($"No take named {take}.", nameof(Take)))
            : 1 + (((int)Move - 1) * PhaseTags) + Math.Min((int)Phase, 2);
        return (ushort)((tag << 8) | (int)MathF.Round(Math.Clamp(Progress, 0f, 1f) * ProgressSteps));
    }

    /// <summary>Unpacks a moment.</summary>
    /// <param name="packed">The packed moment.</param>
    /// <returns>The moment, or <see langword="null"/> for nought or a tag nothing has.</returns>
    public static CloseCombatShown? Unpack(ushort packed)
    {
        int tag = packed >> 8;
        float progress = (packed & ProgressSteps) / (float)ProgressSteps;
        if (tag >= FirstTakeTag)
        {
            return tag - FirstTakeTag < Takes.Length ? OfTake(Takes[tag - FirstTakeTag], progress) : null;
        }

        CloseCombatMove move = (CloseCombatMove)(((tag - 1) / PhaseTags) + 1);
        return tag < 1 || !Enum.IsDefined(move) ? null : new CloseCombatShown(move, (CloseCombatPhase)((tag - 1) % PhaseTags), progress);
    }
}
