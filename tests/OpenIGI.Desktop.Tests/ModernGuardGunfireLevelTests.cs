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
/// Mission 1 under the modern mind, for a guard's ears after gunfire: footsteps right behind him are lost on him for a second and
/// a half after a shot he heard, and heard again once it has passed.
/// </summary>
[Collection(AiScenarioSupport.CollectionName)]
public sealed class ModernGuardGunfireLevelTests : IDisposable
{
    private const double Metre = 4096.0;

    private readonly AiScenarioSupport _support = new();
    private readonly AiModel _model = GameplayCVars.AiModel.Value;

    /// <summary>Initializes a new instance of the <see cref="ModernGuardGunfireLevelTests"/> class, on the modern mind.</summary>
    public ModernGuardGunfireLevelTests() => GameplayCVars.AiModel.Value = AiModel.Modern;

    /// <inheritdoc/>
    public void Dispose()
    {
        GameplayCVars.AiModel.Value = _model;
        _support.Dispose();
    }

    /// <summary>
    /// A guard hears a shot and goes to search for it; steps close behind him a second later change nothing, and the same steps
    /// once the gunfire is a second and a half gone turn his search onto them.
    /// </summary>
    [RequiresGameDataFact]
    public void Footsteps_are_lost_on_a_guard_for_a_moment_after_a_shot_and_heard_again_after()
    {
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = ModernGuardScenario.StartMissionOne(_support, device, saves: false);
        PlayerCamera player = host.Player() ?? throw new InvalidOperationException("no player");
        StealthTuning tuning = stealth.Director.Tuning;
        Vector3d start = player.Body.Position;
        Vector3d gone = new(start.X, start.Y, start.Z + (1000 * Metre));

        int begin = soldiers.TickCount, last = begin, shotTick = -1;
        (SoldierView View, Igi1HumanAi Brain, GuardMind Mind)? hearer = null;
        Vector3d shot = default, steps = default;
        bool lost = false, heardAgain = false, keptToTheShot = false;
        for (int step = 0; step < 200000 && soldiers.TickCount - begin < 300 && !heardAgain; step++)
        {
            player.Body.Position = gone;
            player.Body.Health.Reset();
            Assert.True(host.Step());
            if (soldiers.TickCount == last)
            {
                continue;
            }

            last = soldiers.TickCount;
            if (hearer is null && last - begin >= 30)
            {
                foreach ((SoldierView View, Igi1HumanAi Brain, GuardMind Mind) g in ModernGuardScenario.ActiveGuards(soldiers, stealth))
                {
                    if (g.Mind.Tier == StealthTier.Unaware && g.Mind.Agent.CanBeTakenOver && ModernGuardScenario.SpotInSightOf(g.Brain, 20.0) is { } spot)
                    {
                        (hearer, shot, shotTick) = (g, spot, last);
                        Vector3d ahead = g.Mind.Agent.Forward, feet = g.Brain.Position;
                        steps = new Vector3d(feet.X - (ahead.X * 3 * Metre), feet.Y - (ahead.Y * 3 * Metre), feet.Z);
                        Assert.True(g.Mind.Hear(new StealthStimulus(StealthStimulusKind.Gunshot, shot, AiDetectionCandidate.PlayerId), last));
                        break;
                    }
                }

                Assert.True(hearer is not null, "no guard had twenty clear metres in front of him");
                continue;
            }

            if (hearer is not { } heard)
            {
                continue;
            }

            StealthStimulus behind = new(StealthStimulusKind.Noise, steps, AiDetectionCandidate.PlayerId, What: HeardEvent.FootstepClose, Far: 0.3f);
            if (last - shotTick == 30)
            {
                lost = !heard.Mind.Hear(behind, last);
                keptToTheShot = heard.Mind.Tier == StealthTier.Searching && AiScenarioSupport.Horizontal(heard.Mind.Focus, shot) < 0.1 * Metre;
            }
            else if (last - shotTick == tuning.Events.Of(HeardEvent.Footstep).DeafTicks + 15)
            {
                heardAgain = heard.Mind.Hear(behind, last) && AiScenarioSupport.Horizontal(heard.Mind.Focus, steps) < 0.1 * Metre;
            }
        }

        Assert.True(lost && keptToTheShot, "steps a second after the shot took him from it");
        Assert.True(heardAgain, "steps two seconds after the shot were lost on him too");
    }
}
