using OpenIGI.Game.Scoring;

namespace OpenIGI.Presentation;

/// <summary>
/// When each part of the remaster's score card comes in, in seconds from the card going up: the figures one by one, the rank
/// stamped under them, the points counted up, then the feats one by one. The renderer draws by it and the host sounds each
/// beat by it, so the two keep step. Not retail, whose card is up whole at once.
/// </summary>
public static class MissionScoreReveal
{
    /// <summary>The time a part takes to come in once it begins.</summary>
    public const float FadeSeconds = 0.16f;

    /// <summary>The time the points take to count up.</summary>
    public const float CountSeconds = 1.1f;

    private const float FirstLine = 0.35f;
    private const float LineStep = 0.24f;
    private const float RankPause = 0.25f;
    private const float PointsPause = 0.35f;
    private const float FeatPause = 0.2f;
    private const float FeatStep = 0.18f;

    /// <summary>When a figure comes in.</summary>
    /// <param name="line">The figure, by its place on the card.</param>
    /// <returns>The time.</returns>
    public static float LineAt(int line) => FirstLine + (Math.Max(0, line) * LineStep);

    /// <summary>When the rank is stamped.</summary>
    /// <param name="card">The card.</param>
    /// <returns>The time.</returns>
    public static float RankAt(MissionScoreCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        return LineAt(card.Lines.Count) + RankPause;
    }

    /// <summary>When the points begin to count.</summary>
    /// <param name="card">The card.</param>
    /// <returns>The time.</returns>
    public static float PointsAt(MissionScoreCard card) => RankAt(card) + PointsPause;

    /// <summary>When a feat comes in.</summary>
    /// <param name="card">The card.</param>
    /// <param name="feat">The feat, by its place on the card.</param>
    /// <returns>The time.</returns>
    public static float FeatAt(MissionScoreCard card, int feat) => PointsAt(card) + CountSeconds + FeatPause + (Math.Max(0, feat) * FeatStep);

    /// <summary>When the whole card is in.</summary>
    /// <param name="card">The card.</param>
    /// <returns>The time.</returns>
    public static float EndsAt(MissionScoreCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        return card.Flair is { } flair ? FeatAt(card, flair.Feats.Count) + FadeSeconds : RankAt(card) + FadeSeconds;
    }

    /// <summary>How far a part that begins at a time has come in, nought to one.</summary>
    /// <param name="now">The time since the card went up.</param>
    /// <param name="at">When the part begins.</param>
    /// <returns>How far.</returns>
    public static float In(float now, float at) => Math.Clamp((now - at) / FadeSeconds, 0f, 1f);

    /// <summary>The points shown as they count up: eased, so the count slows into its total.</summary>
    /// <param name="now">The time since the card went up.</param>
    /// <param name="card">The card.</param>
    /// <param name="total">The points.</param>
    /// <returns>The points to show.</returns>
    public static int Counted(float now, MissionScoreCard card, int total)
    {
        float t = Math.Clamp((now - PointsAt(card)) / CountSeconds, 0f, 1f);
        float eased = 1f - ((1f - t) * (1f - t) * (1f - t));
        return (int)MathF.Round(total * eased);
    }
}
