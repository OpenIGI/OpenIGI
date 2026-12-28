using OpenIGI.Game.Player;

namespace OpenIGI.Game.Hosting;

/// <summary>Combines the two titles' sources of mission completion at the end of the level walk.</summary>
public static class MissionDecision
{
    /// <summary>Number of ticks reserved for failure feedback before retry or the failure screen.</summary>
    public const int FailureGraceTicks = 151;

    /// <summary>Finishes the level walk and reads the outcome for this tick in every host.</summary>
    /// <remarks>Arena modes decide their own winners. Their level scripts still advance.</remarks>
    public static TitleMissionOutcome Settle(IMissionProgress? progress, ITitlePlayer? player, bool arena)
    {
        progress?.TickAfterLevelState();
        if (arena)
        {
            progress?.Silenced = true;
            return TitleMissionOutcome.Running;
        }

        return Read(progress, player);
    }

    /// <summary>Reads the decision without advancing either source. Completion takes priority on a simultaneous decision.</summary>
    public static TitleMissionOutcome Read(IMissionProgress? progress, ITitlePlayer? player)
    {
        if (progress?.IsComplete == true || player?.Outcome == TitleMissionOutcome.Completed)
        {
            return TitleMissionOutcome.Completed;
        }
        return progress?.IsFailed == true || player?.Outcome == TitleMissionOutcome.Failed
            ? TitleMissionOutcome.Failed
            : TitleMissionOutcome.Running;
    }
}
