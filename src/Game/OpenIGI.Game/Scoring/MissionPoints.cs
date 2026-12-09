namespace OpenIGI.Game.Scoring;

/// <summary>One part of a mission's points: what it was earned for, and how many.</summary>
/// <param name="Label">What it was earned for, as the card says it.</param>
/// <param name="Points">How many, before the difficulty and the modifiers multiply them.</param>
public readonly record struct MissionPointsLine(string Label, int Points);

/// <summary>
/// A completed mission's points: a figure that weighs everything the rank does and what it does not -- the kills and how they
/// were made, the medipacks left unused -- multiplied by the difficulty and the modifiers played under. Not retail, whose score
/// screen only ranks.
/// </summary>
/// <remarks>
/// Reckoned from the score alone (<see cref="MissionScore"/>), which a replay keeps and its checker comes to again, so a run's
/// points are the same wherever they are worked out.
/// </remarks>
/// <param name="Lines">The parts, in the order the card tallies them.</param>
/// <param name="DifficultyMultiplier">What the difficulty multiplies the parts' sum by.</param>
/// <param name="ModifierMultiplier">What the modifiers played under multiply it by.</param>
public sealed record MissionPoints(IReadOnlyList<MissionPointsLine> Lines, float DifficultyMultiplier, float ModifierMultiplier)
{
    /// <summary>The points for completing the mission at all.</summary>
    public const int Completion = 5000;

    /// <summary>Gets the parts' sum, before it is multiplied.</summary>
    public int Base => Lines.Sum(static line => line.Points);

    /// <summary>Gets the points: the parts' sum, multiplied by the difficulty and the modifiers.</summary>
    public int Total => (int)MathF.Round(Base * DifficultyMultiplier * ModifierMultiplier);

    /// <summary>Works out a completed mission's points.</summary>
    /// <param name="score">How it was played.</param>
    /// <param name="requirements">What its ranks ask: its top rank's time is what the time's points are weighed against.</param>
    /// <param name="rank">The rank it earned, nought the lowest, negative for none.</param>
    /// <param name="modifierMultiplier">What the modifiers played under multiply it by: one for none.</param>
    /// <param name="bounty">What the headshot and silent kill lines are multiplied by: one, or the bounty modifier's.</param>
    /// <returns>The points.</returns>
    public static MissionPoints Of(in MissionScore score, MissionRankRequirements requirements, int rank, float modifierMultiplier = 1f, float bounty = 1f)
    {
        ArgumentNullException.ThrowIfNull(requirements);
        List<MissionPointsLine> lines = [new("Mission complete", Completion)];
        if (rank >= 0)
        {
            lines.Add(new("Rank", (rank + 1) * 1000));
        }

        // Unseen and unheard: a bonus for neither, and less for every sighting.
        lines.Add(new("Stealth", score.TimesSpotted == 0 ? 3000 : Math.Max(0, 1500 - (300 * score.TimesSpotted))));
        if (score.TimesAlarmTriggered == 0)
        {
            lines.Add(new("No alarms", 1500));
        }

        if (score.Kills > 0)
        {
            lines.Add(new("Kills", 100 * score.Kills));
        }

        if (score.Headshots > 0)
        {
            lines.Add(new("Headshots", (int)MathF.Round(150 * score.Headshots * bounty)));
        }

        if (score.SilentKills > 0)
        {
            lines.Add(new("Silent kills", (int)MathF.Round(200 * score.SilentKills * bounty)));
        }

        if (score.Accuracy is { } accuracy)
        {
            lines.Add(new("Accuracy", 20 * accuracy));
        }

        lines.Add(new("Health", 15 * Math.Clamp(score.Health, 0, 100)));
        if (score.MedipacksUsed == 0)
        {
            lines.Add(new("No medipacks", 500));
        }

        // Against the top rank's time: everything under it is worth up to three thousand, nothing over it.
        if (requirements.Weighs(MissionRankItem.Time) && requirements[MissionRankRequirements.RankCount - 1, MissionRankItem.Time] is > 0f and var asked)
        {
            float seconds = score.Ticks / (float)MissionScore.TicksPerSecond;
            int time = (int)MathF.Round(3000f * Math.Clamp((asked - seconds) / asked, 0f, 1f));
            if (time > 0)
            {
                lines.Add(new("Time", time));
            }
        }

        return new MissionPoints(lines, DifficultyMultiplierOf(score.Difficulty), modifierMultiplier <= 0f ? 1f : modifierMultiplier);
    }

    /// <summary>What a difficulty multiplies a mission's points by: one easy, a quarter more normal, a half more hard.</summary>
    /// <param name="difficulty">The difficulty, nought to two.</param>
    /// <returns>The multiplier.</returns>
    public static float DifficultyMultiplierOf(int difficulty) => Math.Clamp(difficulty, 0, 2) switch
    {
        0 => 1f,
        1 => 1.25f,
        _ => 1.5f,
    };
}
