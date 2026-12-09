namespace OpenIGI.Game.Scoring;

/// <summary>A feat a completed mission earned: something done in it worth a badge of its own.</summary>
/// <param name="Id">Its id, which the card and a profile name it by.</param>
/// <param name="Name">Its name, as the badge says it.</param>
/// <param name="Description">What it was earned for.</param>
public sealed record MissionFeat(string Id, string Name, string Description)
{
    /// <summary>Gets the name of its icon in the interface kit's atlas (<c>assets/ui-icons/feat-*.svg</c>).</summary>
    public string Icon => "feat-" + Id;
}

/// <summary>
/// The feats a completed mission can earn, and which a score has. Not retail. Each is read from the score alone, so a replay's
/// feats are the ones its run earned.
/// </summary>
public static class MissionFeats
{
    /// <summary>Never seen, and no alarm raised.</summary>
    public static readonly MissionFeat Ghost = new("ghost", "Ghost", "Never spotted, no alarm raised");

    /// <summary>Every kill made on a soldier with no fight on.</summary>
    public static readonly MissionFeat SilentAssassin = new("silent-assassin", "Silent Assassin", "Every kill taken unaware");

    /// <summary>Nobody killed.</summary>
    public static readonly MissionFeat Pacifist = new("pacifist", "Pacifist", "Not a single kill");

    /// <summary>Half the kills or more, of five or more, by a round to the head.</summary>
    public static readonly MissionFeat Headhunter = new("headhunter", "Headhunter", "Half your kills or more to the head");

    /// <summary>Not a scratch.</summary>
    public static readonly MissionFeat Untouched = new("untouched", "Untouched", "Finished at full health");

    /// <summary>No medipack used.</summary>
    public static readonly MissionFeat NoMedipack = new("no-medipack", "Field Dressing", "No medipack used");

    /// <summary>Three rounds in four, of twenty or more, on target.</summary>
    public static readonly MissionFeat Marksman = new("marksman", "Marksman", "75% accuracy over 20 rounds or more");

    /// <summary>Done inside the top rank's time.</summary>
    public static readonly MissionFeat Speedrunner = new("speedrunner", "Speedrunner", "Inside the top rank's time");

    /// <summary>Gets every feat, in the order a card shows those earned.</summary>
    public static IReadOnlyList<MissionFeat> All { get; } = [Ghost, SilentAssassin, Pacifist, Headhunter, Untouched, NoMedipack, Marksman, Speedrunner];

    /// <summary>The feats a completed mission's score earned.</summary>
    /// <param name="score">How it was played.</param>
    /// <param name="requirements">What its ranks ask.</param>
    /// <returns>The feats, in <see cref="All"/>'s order.</returns>
    public static IReadOnlyList<MissionFeat> Of(in MissionScore score, MissionRankRequirements requirements)
    {
        ArgumentNullException.ThrowIfNull(requirements);
        List<MissionFeat> earned = [];
        if (score.TimesSpotted == 0 && score.TimesAlarmTriggered == 0)
        {
            earned.Add(Ghost);
        }

        if (score.Kills > 0 && score.SilentKills >= score.Kills)
        {
            earned.Add(SilentAssassin);
        }

        if (score.Kills == 0)
        {
            earned.Add(Pacifist);
        }

        if (score.Kills >= 5 && score.Headshots * 2 >= score.Kills)
        {
            earned.Add(Headhunter);
        }

        if (score.Health >= 100)
        {
            earned.Add(Untouched);
        }

        if (score.MedipacksUsed == 0)
        {
            earned.Add(NoMedipack);
        }

        if (score.Shots >= 20 && score.Accuracy >= 75)
        {
            earned.Add(Marksman);
        }

        if (requirements.Weighs(MissionRankItem.Time)
            && requirements[MissionRankRequirements.RankCount - 1, MissionRankItem.Time] is > 0f and var asked
            && score.Ticks <= asked * MissionScore.TicksPerSecond)
        {
            earned.Add(Speedrunner);
        }

        return earned;
    }
}

/// <summary>How a mission was played, in a word and a line: what the card calls the player.</summary>
/// <param name="Name">The word, as <c>Ghost</c>.</param>
/// <param name="Line">The line under it.</param>
public sealed record Playstyle(string Name, string Line)
{
    /// <summary>Gets the name of its icon in the interface kit's atlas (<c>assets/ui-icons/style-*.svg</c>; the pacifist shares
    /// its feat's).</summary>
    public string Icon => Name switch
    {
        "Pacifist" => "feat-pacifist",
        _ => "style-" + Name.ToLowerInvariant(),
    };

    /// <summary>Reads how a completed mission was played from its score. Not retail.</summary>
    /// <param name="score">The score.</param>
    /// <returns>The playstyle.</returns>
    public static Playstyle Of(in MissionScore score)
    {
        int kills = score.Kills;
        if (kills == 0 && score.TimesSpotted == 0)
        {
            return new("Phantom", "In and out, and nobody knew you were there.");
        }

        if (kills == 0)
        {
            return new("Pacifist", "Seen, but you never fired back.");
        }

        if (score.TimesSpotted == 0 && score.SilentKills * 2 >= kills)
        {
            return new("Shadow", "They fell one by one and never saw who did it.");
        }

        if (kills >= 4 && score.Headshots * 2 >= kills && score.Accuracy >= 50)
        {
            return new("Surgeon", "Precise, deliberate, one round where one would do.");
        }

        if (score.TimesAlarmTriggered > 0 && kills >= 15)
        {
            return new("Rambo", "Alarms ringing, the base emptied the hard way.");
        }

        if (score.TimesSpotted > 0 && score.Accuracy is < 30)
        {
            return new("Suppressor", "Lead in the air, and plenty of it.");
        }

        return new("Operative", "A soldier's job, done a soldier's way.");
    }
}
