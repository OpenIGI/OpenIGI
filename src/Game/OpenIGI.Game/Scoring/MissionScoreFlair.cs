using System.Globalization;
using OpenIGI.Game.Modifiers;
using OpenIGI.Game.Saves;

namespace OpenIGI.Game.Scoring;

/// <summary>How one figure compares with the player's best run under the same rules.</summary>
/// <param name="Label">The figure, as the card says it.</param>
/// <param name="Text">The difference, signed, as <c>-0:12</c> or <c>+3</c>.</param>
/// <param name="Better">Whether this run is the better by it; <see langword="null"/> where they are the same.</param>
public readonly record struct MissionScoreDelta(string Label, string Text, bool? Better);

/// <summary>
/// What the remaster's score card shows beside retail's figures: the points and how they were earned, the feats, the playstyle,
/// the modifiers played under, and how the run compares with the player's best under the same rules. Not retail.
/// </summary>
/// <param name="Points">The points.</param>
/// <param name="Feats">The feats earned.</param>
/// <param name="Style">How it was played.</param>
/// <param name="Modifiers">The modifiers played under, each with its setting; empty for none.</param>
/// <param name="Rules">The rules the run is ranked by, by name: <c>Modern</c>, or a custom set's.</param>
/// <param name="BestPoints">The points of the player's best run under the same rules, or <see langword="null"/> for none.</param>
/// <param name="Deltas">Each figure against that best; empty for none.</param>
public sealed record MissionScoreFlair(
    MissionPoints Points,
    IReadOnlyList<MissionFeat> Feats,
    Playstyle Style,
    IReadOnlyList<ModifierInForce> Modifiers,
    string Rules,
    int? BestPoints,
    IReadOnlyList<MissionScoreDelta> Deltas)
{
    /// <summary>Gets whether this run beat the best kept under the same rules on points, or is the first.</summary>
    public bool IsNewBest => BestPoints is not { } best || Points.Total > best;

    /// <summary>Builds the flair for a completed mission.</summary>
    /// <param name="sheet">How it was played, and what it asks.</param>
    /// <param name="rank">The rank it earned.</param>
    /// <param name="modifierMultiplier">What the modifiers played under multiply its points by.</param>
    /// <param name="modifiers">The modifiers played under, each with its setting.</param>
    /// <param name="rules">The rules it is ranked by, by name.</param>
    /// <param name="best">The player's best run's score under the same rules and difficulty, or <see langword="null"/> for none.</param>
    /// <param name="bounty">What the headshot and silent kill lines are multiplied by: one, or the bounty modifier's.</param>
    /// <returns>The flair.</returns>
    public static MissionScoreFlair For(
        MissionScoreSheet sheet,
        int rank,
        float modifierMultiplier,
        IReadOnlyList<ModifierInForce> modifiers,
        string rules,
        MissionScore? best,
        float bounty = 1f)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        MissionPoints points = MissionPoints.Of(sheet.Score, sheet.Requirements, rank, modifierMultiplier, bounty);
        return FromPoints(sheet, points, modifiers, rules, best, bounty);
    }

    /// <summary>Formats the points already awarded by the run, including any previous best for comparison.</summary>
    public static MissionScoreFlair FromPoints(
        MissionScoreSheet sheet,
        MissionPoints points,
        IReadOnlyList<ModifierInForce> modifiers,
        string rules,
        MissionScore? best,
        float bounty = 1f)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        ArgumentNullException.ThrowIfNull(points);
        ArgumentNullException.ThrowIfNull(modifiers);
        MissionScore score = sheet.Score;
        int? bestPoints = null;
        List<MissionScoreDelta> deltas = [];
        if (best is { } previous)
        {
            int previousRank = sheet.Requirements.GetRank(previous);
            bestPoints = MissionPoints.Of(previous, sheet.Requirements, previousRank, points.ModifierMultiplier, bounty).Total;
            deltas.Add(Delta("Points", points.Total - bestPoints.Value, higherIsBetter: true, static d => d.ToString("+#,0;-#,0;0", CultureInfo.InvariantCulture)));
            deltas.Add(Delta("Time", (int)score.Ticks - (int)previous.Ticks, higherIsBetter: false, static d => Signed(d, SaveRules.MissionTime(Math.Abs(d)))));
            deltas.Add(Delta("Spotted", score.TimesSpotted - previous.TimesSpotted, higherIsBetter: false, Plain));
            deltas.Add(Delta("Health", score.Health - previous.Health, higherIsBetter: true, static d => Plain(d) + "%"));
            if (score.Accuracy is { } accuracy && previous.Accuracy is { } before)
            {
                deltas.Add(Delta("Accuracy", accuracy - before, higherIsBetter: true, static d => Plain(d) + "%"));
            }

            deltas.Add(Delta("Kills", score.Kills - previous.Kills, higherIsBetter: true, Plain));
        }

        return new MissionScoreFlair(points, MissionFeats.Of(score, sheet.Requirements), Playstyle.Of(score), modifiers, rules, bestPoints, deltas);
    }

    private static MissionScoreDelta Delta(string label, int difference, bool higherIsBetter, Func<int, string> text) =>
        new(label, text(difference), difference == 0 ? null : (difference > 0) == higherIsBetter);

    private static string Plain(int difference) => difference.ToString("+0;-0;0", CultureInfo.InvariantCulture);

    private static string Signed(int difference, string magnitude) => difference switch
    {
        > 0 => "+" + magnitude,
        < 0 => "-" + magnitude,
        _ => magnitude,
    };
}
