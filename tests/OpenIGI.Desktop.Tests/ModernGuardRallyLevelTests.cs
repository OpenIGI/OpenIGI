using OpenIGI.Core.Numerics;
using OpenIGI.Game;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Ai.Stealth;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Player;
using OpenIGI.Host;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Desktop.Tests;

/// <summary>
/// Mission 1 under the modern mind, for where its guards go when a whole base hears the same shots: one of them goes to the very
/// place, and the rest spread out over places of their own -- no crowd standing on one spot.
/// </summary>
[Collection(AiScenarioSupport.CollectionName)]
public sealed class ModernGuardRallyLevelTests : IDisposable
{
    private const double Metre = 4096.0;
    private const int ShotEveryTicks = 150;
    private const int Shots = 5;
    private const int WatchTicks = 1500;
    private const int FightWatchTicks = 2400;

    private readonly AiScenarioSupport _support = new();
    private readonly AiModel _model = GameplayCVars.AiModel.Value;

    /// <summary>Initializes a new instance of the <see cref="ModernGuardRallyLevelTests"/> class, on the modern mind.</summary>
    public ModernGuardRallyLevelTests() => GameplayCVars.AiModel.Value = AiModel.Modern;

    /// <inheritdoc/>
    public void Dispose()
    {
        GameplayCVars.AiModel.Value = _model;
        _support.Dispose();
    }

    /// <summary>
    /// Shot after shot from one place, heard by every guard of the base, and nobody found there: one guard at a time is at the
    /// place, and those who stand to look about stand apart.
    /// </summary>
    [RequiresGameDataFact]
    public void A_base_that_hears_shots_from_one_place_sends_one_guard_there_and_spreads_the_rest()
    {
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = ModernGuardScenario.StartMissionOne(_support, device, saves: false);
        PlayerCamera player = host.Player() ?? throw new InvalidOperationException("no player");
        Vector3d start = player.Body.Position;
        Vector3d gone = new(start.X, start.Y, start.Z + (1000 * Metre));

        int begin = soldiers.TickCount, last = begin;
        Vector3d? place = null;
        int heard = 0, mostAtPlace = 0, crowdedTicks = 0, mostSearching = 0, everAtPlace = 0, closePairs = 0;
        double nearestPair = double.MaxValue;
        HashSet<SoldierView> beenThere = [];
        for (int step = 0; step < 200000 && soldiers.TickCount - begin < WatchTicks; step++)
        {
            player.Body.Position = gone;
            player.Body.Health.Reset();
            Assert.True(host.Step());
            if (soldiers.TickCount == last)
            {
                continue;
            }

            last = soldiers.TickCount;
            int since = last - begin;
            List<(SoldierView View, Igi1HumanAi Brain, GuardMind Mind)> guards = ModernGuardScenario.ActiveGuards(soldiers, stealth);
            if (since >= 30 && (since - 30) % ShotEveryTicks == 0 && (since - 30) / ShotEveryTicks < Shots)
            {
                // The shots come from one place in the open, a little in front of a guard.
                Vector3d from = place ?? guards.Select(static g => ModernGuardScenario.SpotInSightOf(g.Brain, 12.0)).First(static spot => spot is not null)
                    ?? throw new InvalidOperationException("no guard had clear ground in front of him");
                place = from;
                foreach ((SoldierView _, Igi1HumanAi _, GuardMind mind) in guards)
                {
                    heard += mind.Hear(new StealthStimulus(StealthStimulusKind.Gunshot, from, AiDetectionCandidate.PlayerId), last) ? 1 : 0;
                }
            }

            if (place is not { } at)
            {
                continue;
            }

            List<Vector3d> standing = [];
            int atPlace = 0, searching = 0;
            foreach ((SoldierView view, Igi1HumanAi brain, GuardMind mind) in guards)
            {
                if (mind.Tier != StealthTier.Searching)
                {
                    continue;
                }

                searching++;
                if (AiScenarioSupport.Horizontal(brain.Position, at) <= 2.5 * Metre)
                {
                    atPlace++;
                    beenThere.Add(view);
                }

                if (!brain.WalksForward)
                {
                    standing.Add(brain.Position);
                }
            }

            for (int i = 0; i < standing.Count; i++)
            {
                for (int j = i + 1; j < standing.Count; j++)
                {
                    double apart = AiScenarioSupport.Horizontal(standing[i], standing[j]) / Metre;
                    nearestPair = Math.Min(nearestPair, apart);
                    closePairs += apart < 1.0 ? 1 : 0;
                }
            }

            (mostAtPlace, mostSearching) = (Math.Max(mostAtPlace, atPlace), Math.Max(mostSearching, searching));
            crowdedTicks += atPlace > 1 ? 1 : 0;
            everAtPlace = beenThere.Count;
        }

        string told = $"heard {heard} times; most searching at once {mostSearching}; most at the place at once {mostAtPlace}, more than one there for {crowdedTicks} ticks, "
            + $"{everAtPlace} guards were there at some time; nearest two standing searchers {nearestPair:F2} m apart, {closePairs} pair-ticks under a metre";
        Assert.True(heard >= 60 && mostSearching >= 10, $"the base did not turn out for the shots: {told}");
        Assert.True(everAtPlace >= 1, $"nobody went to where the shots came from: {told}");
        Assert.True(mostAtPlace <= 1 && crowdedTicks == 0, $"guards crowded onto the place the shots came from: {told}");
        Assert.True(closePairs == 0 && nearestPair >= 1.0, $"two searchers stood on one spot: {told}");
    }

    /// <summary>
    /// A fight in the open with the whole base hearing its shots, and then the intruder gone: the guards who come do not end up
    /// standing on one spot, at the place he was lost or anywhere else.
    /// </summary>
    [RequiresGameDataFact]
    public void After_a_fight_loses_its_intruder_the_guards_who_come_do_not_stand_on_one_spot()
    {
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = ModernGuardScenario.StartMissionOne(_support, device, saves: false);
        PlayerCamera player = host.Player() ?? throw new InvalidOperationException("no player");
        (_, Igi1HumanAi guard, GuardMind _) = ModernGuardScenario.ActiveGuards(soldiers, stealth)[0];
        Vector3d place = ModernGuardScenario.SpotSeenBy(guard, 12.0);
        Vector3d gone = new(place.X, place.Y, place.Z + (1000 * Metre));

        int begin = soldiers.TickCount, last = begin;
        int fought = -1, left = -1, mostAtPlace = 0, crowdedTicks = 0, closePairs = 0, mostBusy = 0;
        double nearestPair = double.MaxValue;
        for (int step = 0; step < 200000 && (left < 0 || soldiers.TickCount - left < FightWatchTicks); step++)
        {
            int tick = soldiers.TickCount;
            left = left < 0 && ((fought >= 0 && tick - fought >= 240) || tick - begin >= 1500) ? tick : left;
            player.Body.Position = left >= 0 ? gone : place;
            player.Body.Yaw = (float)Math.Atan2(guard.Position.X - place.X, guard.Position.Y - place.Y);
            player.Body.Health.Reset();
            Assert.True(host.Step());
            if (soldiers.TickCount == last)
            {
                continue;
            }

            last = soldiers.TickCount;
            List<(SoldierView View, Igi1HumanAi Brain, GuardMind Mind)> guards = ModernGuardScenario.ActiveGuards(soldiers, stealth);
            fought = fought < 0 && guards.Any(static g => g.Mind.Tier == StealthTier.Combat) ? last : fought;
            if (left < 0 && fought >= 0 && (last - fought) % 45 == 0)
            {
                // His shots, heard by everyone who is not in the fight already.
                foreach ((SoldierView _, Igi1HumanAi _, GuardMind mind) in guards)
                {
                    mind.Hear(new StealthStimulus(StealthStimulusKind.Gunshot, place, AiDetectionCandidate.PlayerId), last);
                }
            }

            if (left < 0)
            {
                continue;
            }

            List<Vector3d> standing = [];
            int atPlace = 0, busy = 0;
            foreach ((SoldierView view, Igi1HumanAi brain, GuardMind mind) in guards)
            {
                if (mind.Tier is not (StealthTier.Searching or StealthTier.Combat) || view.IsDead)
                {
                    continue;
                }

                busy++;
                atPlace += AiScenarioSupport.Horizontal(brain.Position, place) <= 2.5 * Metre ? 1 : 0;
                if (!brain.WalksForward)
                {
                    standing.Add(brain.Position);
                }
            }

            for (int i = 0; i < standing.Count; i++)
            {
                for (int j = i + 1; j < standing.Count; j++)
                {
                    double apart = AiScenarioSupport.Horizontal(standing[i], standing[j]) / Metre;
                    nearestPair = Math.Min(nearestPair, apart);
                    closePairs += apart < 1.0 ? 1 : 0;
                }
            }

            (mostAtPlace, mostBusy) = (Math.Max(mostAtPlace, atPlace), Math.Max(mostBusy, busy));
            crowdedTicks += atPlace > 1 ? 1 : 0;
        }

        string told = $"fight began at {fought - begin}, he left at {left - begin}; most guards busy at once {mostBusy}; most at the place at once {mostAtPlace}, more than one there for "
            + $"{crowdedTicks} ticks; nearest two standing {nearestPair:F2} m apart, {closePairs} pair-ticks under a metre";
        Assert.True(fought >= 0 && mostBusy >= 10, $"there was no fight for the base to come to: {told}");
        Assert.True(mostAtPlace <= 2 && crowdedTicks <= 30, $"guards crowded onto the place he was lost at: {told}");
        Assert.True(closePairs == 0 && nearestPair >= 1.0, $"two guards stood on one spot: {told}");
    }
}
