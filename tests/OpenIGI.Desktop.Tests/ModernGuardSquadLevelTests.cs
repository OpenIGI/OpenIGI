using OpenIGI.Core.Numerics;
using OpenIGI.Game;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Ai.Stealth;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Host;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Desktop.Tests;

/// <summary>Mission one played with the modern mind: what a group of its guards does about an enemy it has lost.</summary>
[Collection(AiScenarioSupport.CollectionName)]
public sealed class ModernGuardSquadLevelTests : IDisposable
{
    private const double Metre = 4096.0;

    private readonly AiScenarioSupport _support = new();
    private readonly AiModel _model = GameplayCVars.AiModel.Value;

    public ModernGuardSquadLevelTests() => GameplayCVars.AiModel.Value = AiModel.Modern;

    public void Dispose()
    {
        GameplayCVars.AiModel.Value = _model;
        _support.Dispose();
    }

    /// <summary>
    /// The player is fought in sight, then is gone where no guard sees him. For fourteen seconds nobody charges where he was.
    /// Then one guard does, and never two at once: at a run, and slower over the last metres, with no jump where his gait changes.
    /// </summary>
    [RequiresGameDataFact]
    public void A_fight_that_loses_the_player_holds_and_then_one_guard_charges_where_he_was()
    {
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = ModernGuardScenario.StartMissionOne(_support, device, saves: false);
        PlayerCamera player = host.Player() ?? throw new InvalidOperationException("no player");
        (_, Igi1HumanAi guard, GuardMind mind) = ModernGuardScenario.ActiveGuards(soldiers, stealth)[0];
        Vector3d place = ModernGuardScenario.SpotSeenBy(guard, 12.0);
        Vector3d gone = ModernGuardScenario.SpotNobodySees(ModernGuardScenario.ActiveGuards(soldiers, stealth), place);

        int start = soldiers.TickCount, last = start;
        int fought = -1, left = -1, charged = -1, most = 0;
        GuardMind? charger = null;
        Igi1HumanAi? body = null;
        Vector3d before = default;
        List<double> far = [], near = [];
        double longest = 0.0;
        for (int step = 0; step < 16000 && soldiers.TickCount - start < 1800; step++)
        {
            int tick = soldiers.TickCount;
            left = left < 0 && fought >= 0 && tick - fought >= 60 ? tick : left;
            player.Body.Position = left >= 0 ? gone : place;
            player.Body.Yaw = (float)Math.Atan2(guard.Position.X - place.X, guard.Position.Y - place.Y);
            player.Body.Health.Reset();
            Assert.True(host.Step());
            if (soldiers.TickCount == last)
            {
                continue;
            }

            last = soldiers.TickCount;
            int charging = 0;
            foreach ((_, Igi1HumanAi brain, GuardMind other) in ModernGuardScenario.ActiveGuards(soldiers, stealth))
            {
                fought = fought < 0 && other.Tier == StealthTier.Combat && brain.SeesTarget ? last : fought;
                if (other.Charging)
                {
                    charging++;
                    if (charger is null)
                    {
                        (charger, body, charged, before) = (other, brain, last, brain.Position);
                    }
                }
            }

            most = Math.Max(most, charging);
            if (charger is null || body is null)
            {
                continue;
            }

            if (!charger.Charging)
            {
                break;
            }

            // How fast he goes, by how far he has to go.
            double moved = AiScenarioSupport.Horizontal(body.Position, before);
            double off = AiScenarioSupport.Horizontal(body.Position, charger.Focus);
            before = body.Position;
            longest = Math.Max(longest, moved);
            if (off > 7 * Metre)
            {
                far.Add(moved);
            }
            else if (off < 4 * Metre && off > 1 * Metre)
            {
                near.Add(moved);
            }
        }

        string told = $"{mind.Tier} {mind.Step} ({mind.Reason}); fought at {fought - start}, left at {left - start}, charged at {charged - start}, "
            + $"most at once {most}, far {far.Count} near {near.Count}";
        Assert.True(fought >= 0 && left >= 0, $"the player was never fought in sight: {told}");
        Assert.True(charger is not null, $"nobody charged where he was: {told}");
        Assert.True(charged - left >= 14 * 30, $"he was charged too soon: {told}");
        Assert.Equal(1, most);
        Assert.True(far.Count >= 10 && near.Count >= 5, $"he was not watched running and walking: {told}");
        double ran = far.Average(), walked = near.Average();
        Assert.True(walked < ran * 0.75, $"he came no slower over the last metres ({walked / Metre:F3} m a tick) than before ({ran / Metre:F3}): {told}");
        Assert.True(longest < 0.5 * Metre, $"he jumped {longest / Metre:F2} m in a tick, going from a run to a walk: {told}");
    }
}
