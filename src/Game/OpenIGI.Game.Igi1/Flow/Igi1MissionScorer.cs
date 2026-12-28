using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.Player;
using OpenIGI.Game.Scoring;

namespace OpenIGI.Game.Igi1.Flow;

/// <summary>
/// How Project I.G.I.'s player is playing its mission, for the mission's rank. <b>Not retail</b>: the figures I.G.I. 2's player
/// keeps (<c>Human.tMissionScoreData</c>), read from what the first game's mission already counts.
/// </summary>
/// <param name="world">The played mission.</param>
/// <param name="requirements">What the mission's ranks ask (<see cref="Igi1MissionRanks"/>), or <see langword="null"/> where it is not ranked.</param>
public sealed class Igi1MissionScorer(MissionWorld world, MissionRankRequirements? requirements)
{
    private readonly MissionWorld _world = world ?? throw new ArgumentNullException(nameof(world));

    /// <summary>Gets the player's score so far beside the mission's requirements.</summary>
    /// <param name="missionId">The mission being played.</param>
    /// <returns>The sheet, or <see langword="null"/> for an unranked mission or an unplaced local player.</returns>
    /// <remarks>
    /// The time is the ticks the player has run (a save keeps them), the times spotted the squads' first sightings of it, the
    /// health what is left of its maximum in whole per cent, and the shots, hits and kills its guns' rounds and what they did to
    /// the soldiers (<see cref="ShotTally"/>). The difficulty is the one the mission is played at.
    /// </remarks>
    public MissionScoreSheet? Sheet(int missionId)
    {
        if (requirements is null)
        {
            return null;
        }

        // A dedicated session supplies the mission clock and rank table. SquadScore combines
        // them with the individual scores of the players who actually joined.
        if (!_world.IncludesHost)
        {
            return new MissionScoreSheet(LevelScore(_world) with { MissionId = missionId }, requirements);
        }

        if (_world.Player is not { } rig)
        {
            return null;
        }

        MissionScore score = ScoreOf(_world, rig.Shots, _world.PlayerLife.Health) with
        {
            MissionId = missionId,
            MedipacksUsed = rig.Weapons?.MedipacksUsed ?? 0,
        };
        return new MissionScoreSheet(score, requirements);
    }

    /// <summary>
    /// Gets how one of the mission's players -- its own, or a co-op partner on the server -- has played: the mission's clock (its
    /// cutscenes left out, so a scene watched to its end costs no more than one skipped) and
    /// loads, the times its soldiers spotted the squad (Project I.G.I.'s soldiers fight every player as one target, so a sighting is
    /// the squad's), the player's health left in whole per cent, and its guns' rounds and what they did to the soldiers.
    /// </summary>
    /// <param name="world">The played mission.</param>
    /// <param name="shots">The player's tally.</param>
    /// <param name="health">The player's health.</param>
    /// <returns>The score, its mission left for the caller to say.</returns>
    internal static MissionScore ScoreOf(MissionWorld world, ShotTally shots, OpenIGI.Game.Player.HumanHealth health)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(shots);
        ArgumentNullException.ThrowIfNull(health);
        return LevelScore(world) with
        {
            Health = (int)MathF.Floor(Math.Clamp(health.RemainingFraction, 0f, 1f) * 100f),
            Shots = (uint)shots.RoundsFired,
            Hits = (uint)shots.SoldierHits,
            Kills = shots.SoldierKills,
            Headshots = shots.SoldierHeadshots,
            SilentKills = shots.SoldierSilentKills,
        };
    }

    private static MissionScore LevelScore(MissionWorld world) =>
        new((uint)Math.Clamp(world.PlayerTicks - world.SceneClock.Held, 0L, uint.MaxValue),
            world.PlayerTask?.TimesSpotted ?? 0, Health: 100, Shots: 0, Hits: 0)
        {
            Difficulty = world.PlayerDifficulty,
            GameLoads = world.GameLoads,
        };
}
