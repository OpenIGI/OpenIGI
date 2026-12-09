using OpenIGI.Game.Replays;
using OpenIGI.Game.Scoring;
using Xunit;

namespace OpenIGI.Game.Tests.Scoring;

/// <summary>
/// The remaster's score card beside retail's rank: the points weigh how the mission was played and are multiplied by its
/// difficulty and modifiers; the feats and the playstyle are read from the score alone; and the comparison with a best is told
/// the right way round. A replay keeps the counts they are read from, and one written before them reads them as nought.
/// </summary>
public sealed class MissionPointsTests
{
    // Bodyguard, Secret Agent and IGI Operative: time (secs), times spotted, loads, health, accuracy.
    private static readonly MissionRankRequirements Requirements = MissionRankRequirements.FromRows(
        [900f, 5f, 3f, 20f, 10f],
        [600f, 2f, 1f, 50f, 30f],
        [300f, 0f, 0f, 80f, 60f]);

    private static readonly MissionScore Ghostly = new(240 * MissionScore.TicksPerSecond, 0, 100, 40, 36)
    {
        Difficulty = 2,
        MissionId = 3,
        Kills = 6,
        Headshots = 5,
        SilentKills = 6,
    };

    private static readonly MissionScore Loud = new(1200 * MissionScore.TicksPerSecond, 7, 30, 400, 60)
    {
        Difficulty = 0,
        MissionId = 3,
        Kills = 22,
        Headshots = 2,
        TimesAlarmTriggered = 3,
        MedipacksUsed = 4,
    };

    [Fact]
    public void A_clean_run_is_worth_more_than_a_loud_one()
    {
        MissionPoints clean = MissionPoints.Of(Ghostly, Requirements, Requirements.GetRank(Ghostly));
        MissionPoints loud = MissionPoints.Of(Loud, Requirements, Requirements.GetRank(Loud));
        Assert.True(clean.Total > loud.Total);
        Assert.Equal(1.5f, clean.DifficultyMultiplier);
        Assert.Equal(1f, loud.DifficultyMultiplier);
        Assert.Contains(clean.Lines, static l => l.Label == "Time" && l.Points > 0);
        Assert.DoesNotContain(loud.Lines, static l => l.Label == "Time");
        Assert.DoesNotContain(loud.Lines, static l => l.Label == "No alarms");
    }

    [Fact]
    public void The_modifiers_multiply_the_points()
    {
        int rank = Requirements.GetRank(Ghostly);
        MissionPoints plain = MissionPoints.Of(Ghostly, Requirements, rank);
        MissionPoints harder = MissionPoints.Of(Ghostly, Requirements, rank, modifierMultiplier: 1.5f);
        Assert.Equal(plain.Base, harder.Base);
        Assert.Equal((int)MathF.Round(plain.Base * plain.DifficultyMultiplier * 1.5f), harder.Total);
    }

    [Fact]
    public void Feats_and_playstyle_are_read_from_the_score()
    {
        IReadOnlyList<MissionFeat> feats = MissionFeats.Of(Ghostly, Requirements);
        Assert.Contains(MissionFeats.Ghost, feats);
        Assert.Contains(MissionFeats.SilentAssassin, feats);
        Assert.Contains(MissionFeats.Headhunter, feats);
        Assert.Contains(MissionFeats.Untouched, feats);
        Assert.Contains(MissionFeats.Marksman, feats);
        Assert.Contains(MissionFeats.Speedrunner, feats);
        Assert.DoesNotContain(MissionFeats.Pacifist, feats);
        Assert.Equal("Shadow", Playstyle.Of(Ghostly).Name);

        Assert.Empty(MissionFeats.Of(Loud, Requirements));
        Assert.Equal("Rambo", Playstyle.Of(Loud).Name);
        Assert.Equal("Phantom", Playstyle.Of(new MissionScore(100, 0, 100, 0, 0)).Name);
    }

    [Fact]
    public void The_best_is_compared_the_right_way_round()
    {
        var sheet = new MissionScoreSheet(Ghostly, Requirements);
        MissionScore slower = Ghostly with { Ticks = Ghostly.Ticks + (12 * MissionScore.TicksPerSecond), TimesSpotted = 1 };
        MissionScoreFlair flair = MissionScoreFlair.For(sheet, Requirements.GetRank(Ghostly), 1f, [], "Modern", slower);
        Assert.True(flair.IsNewBest);
        Assert.Equal(true, flair.Deltas.Single(static d => d.Label == "Time").Better);
        Assert.StartsWith("-", flair.Deltas.Single(static d => d.Label == "Time").Text, StringComparison.Ordinal);
        Assert.Equal(true, flair.Deltas.Single(static d => d.Label == "Spotted").Better);
        Assert.Null(flair.Deltas.Single(static d => d.Label == "Kills").Better);

        MissionScoreFlair first = MissionScoreFlair.For(sheet, 0, 1f, [], "Modern", best: null);
        Assert.True(first.IsNewBest);
        Assert.Empty(first.Deltas);
    }

    [Fact]
    public void A_replay_keeps_the_cards_counts_and_an_older_one_reads_them_as_nought()
    {
        var result = new ReplayResult(ReplayOutcome.Completed, 1234, Ghostly, string.Empty);
        using var memory = new MemoryStream();
        using (var writer = new BinaryWriter(memory, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            result.Write(writer);
        }

        memory.Position = 0;
        using (var reader = new BinaryReader(memory, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            Assert.Equal(Ghostly, ReplayResult.Read(reader).Score);
        }

        // Format 2 wrote no counts: what it wrote is read, and the counts are nought.
        byte[] all = memory.ToArray();
        byte[] older = all[..^12];
        using var oldMemory = new MemoryStream(older);
        using var oldReader = new BinaryReader(oldMemory);
        MissionScore? read = ReplayResult.Read(oldReader, withCounts: false).Score;
        Assert.Equal(Ghostly with { Headshots = 0, SilentKills = 0, MedipacksUsed = 0 }, read);
    }
}
