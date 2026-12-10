using OpenIGI.Core.Numerics;
using OpenIGI.Game;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Ai.Stealth;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Parity.Tests;

/// <summary>Mission 1 played together under the modern AI: the joiner's display and guards show what the host's mind holds.</summary>
[Collection(ParityGroup.Name)]
public sealed class Igi1CoopStealthTests
{
    [RequiresGameDataFact]
    public void The_joiner_is_shown_what_the_hosts_guards_know_and_their_heads_turn_there_as_here()
    {
        try
        {
            Core.Configuration.CVarRegistry.Default.ResetAll();
            using Igi1CoopPair pair = new();
            Assert.True(
                pair.RunUntil(() => pair.Host?.World.Soldiers?.Stealth is not null && pair.Joiner?.World.Soldiers is { PuppetsOnly: true } && pair.Host.World.NetworkPlayers.Count > 0, 8000) >= 0,
                $"the pair never came up under the modern AI: host level {pair.Host is not null}, its mind {pair.Host?.World.Soldiers?.Stealth is not null}, " +
                $"joiner level {pair.Joiner is not null}, puppets {pair.Joiner?.World.Soldiers?.PuppetsOnly}, " +
                $"partners {pair.Host?.World.NetworkPlayers.Count}, model {GameplayCVars.AiModel.Value}");
            SoldierSimulation host = pair.Host!.World.Soldiers!;
            SoldierSimulation joiner = pair.Joiner!.World.Soldiers!;
            Igi1Stealth stealth = host.Stealth!;
            Assert.Null(joiner.Stealth);

            // The three guards nearest the host's player, free to be taken, hear something beside them.
            Vector3d player = pair.Host.World.Player!.Body.Position;
            List<GuardMind> told = [.. stealth.Director.Minds
                .Where(static m => m.Agent.Alive && m.Agent.CanBeTakenOver)
                .OrderBy(m => Vector3d.Distance(m.Agent.Feet, player))
                .Take(3)];
            Vector3d near = told[0].Agent.Feet + new Vector3d(6 * StealthTuning.Metre, 3 * StealthTuning.Metre, 0);
            Assert.Equal(3, told.Count);
            foreach (GuardMind mind in told)
            {
                mind.Hear(new StealthStimulus(StealthStimulusKind.Noise, near, AiDetectionCandidate.PlayerId), host.TickCount);
            }

            // Every readout the host had, and the alert it read as; then whether the joiner's is ever other than one of them.
            Dictionary<string, PlayerAlertStatus> hosts = [];
            int matched = 0, unmatched = 0, alertsAgreed = 0;
            bool headsTurned = false;
            float hostHeads = 0f, sentHeads = 0f;
            int idsKnown = 0;
            string? stray = null;
            for (int frame = 0; frame < 30 * 4 * 12 && pair.Step(); frame++)
            {
                byte[] had = stealth.Readout.Write();
                foreach (StealthGuardReadout g in stealth.Readout.Guards)
                {
                    hostHeads = Math.Max(hostHeads, Math.Abs(g.HeadTurn));
                }

                foreach (StealthGuardReadout g in joiner.RemoteStealth?.Guards ?? [])
                {
                    sentHeads = Math.Max(sentHeads, Math.Abs(g.HeadTurn));
                    idsKnown += joiner.SoldierByRuntimeId(g.GuardId) is not null ? 1 : 0;
                }

                hosts.TryAdd(Convert.ToBase64String(had), host.AlertStatus());

                byte[] shown = joiner.RemoteStealth?.Write() ?? [];
                if (shown.Length == 0)
                {
                    continue;
                }

                if (hosts.TryGetValue(Convert.ToBase64String(shown), out PlayerAlertStatus alert))
                {
                    matched++;
                    alertsAgreed += alert == joiner.AlertStatus() ? 1 : 0;
                }
                else
                {
                    unmatched++;
                    stray ??= $"frame {frame}: {Describe(joiner.RemoteStealth!)}";
                }

                foreach (SoldierView view in joiner.SoldierViews)
                {
                    headsTurned |= view.HeadTurn != 0f;
                }
            }

            Assert.True(matched > 100, $"the joiner was shown the host's mind {matched} times");
            Assert.True(unmatched == 0, $"the joiner was shown {unmatched} readouts the host never had: {stray}");
            Assert.Equal(matched, alertsAgreed);
            Assert.True(headsTurned, $"no guard of the joiner's turned his head: host's most {hostHeads:F2}, sent {sentHeads:F2}, ids found {idsKnown}; told {string.Join(", ", told.Select(static m => $"{m.Agent.Id} {m.Tier}/{m.Step} {m.HeadTurn:F2}"))}");
        }
        finally
        {
            Core.Configuration.CVarRegistry.Default.ResetAll();
        }
    }

    private static string Describe(StealthReadout readout) =>
        $"{readout.Alert}, last known {readout.HasLastKnown}; " + string.Join(", ", readout.Guards.Select(static g => $"{g.GuardId} {g.Tier} {g.Awareness:F2} {g.HeadTurn:F2}"));
}
