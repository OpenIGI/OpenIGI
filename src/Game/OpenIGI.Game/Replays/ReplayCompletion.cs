using OpenIGI.Game.Hardcore;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Player;
using OpenIGI.Game.Scoring;

namespace OpenIGI.Game.Replays;

/// <summary>What the playing level reported at completion, independently of the recording's claims.</summary>
public readonly record struct ReplayCompletion(int Tick, MissionScore? Score, int Rank, string EndKit)
{
    /// <summary>Reads the score and carried kit before the next tick can change them.</summary>
    public static ReplayCompletion Capture(int tick, int missionId, IHostedMission gameplay, ITitlePlayer? player)
    {
        ArgumentNullException.ThrowIfNull(gameplay);
        MissionScoreSheet? sheet = player?.ScoreSheet(missionId);
        int rank = sheet is null ? -1 : sheet.Requirements.GetRank(sheet.Score);
        string kit = HardcoreCVars.IsOn && gameplay.CaptureKit() is { } carried ? carried.ToCode() : string.Empty;
        return new ReplayCompletion(tick, sheet?.Score, rank, kit);
    }
}
