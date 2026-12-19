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

/// <summary>Mission one played with the modern mind: what its guards shout, and how they keep from shouting over one another.</summary>
[Collection(AiScenarioSupport.CollectionName)]
public sealed class ModernGuardVoiceLevelTests : IDisposable
{
    private const double Metre = 4096.0;

    private readonly AiScenarioSupport _support = new();
    private readonly AiModel _model = GameplayCVars.AiModel.Value;

    public ModernGuardVoiceLevelTests() => GameplayCVars.AiModel.Value = AiModel.Modern;

    public void Dispose()
    {
        GameplayCVars.AiModel.Value = _model;
        _support.Dispose();
    }

    /// <summary>
    /// The player stands in front of a guard for five seconds, is gone for two, and is back in front of one of those who fought him,
    /// as that guard has turned since. The first guard to fight him in sight shouts that he is found, with one of the game's six
    /// shouts, on himself; nobody shouts over him, and the game's own shout for a fight is never made. A guard who has him in sight
    /// again shouts it.
    /// </summary>
    [RequiresGameDataFact]
    public void Guards_who_find_the_player_shout_one_at_a_time_and_one_who_sees_him_again_shouts_it()
    {
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = ModernGuardScenario.StartMissionOne(_support, device, saves: false);
        PlayerCamera player = host.Player() ?? throw new InvalidOperationException("no player");
        (_, Igi1HumanAi guard, GuardMind mind) = ModernGuardScenario.ActiveGuards(soldiers, stealth)[0];
        Vector3d place = ModernGuardScenario.SpotSeenBy(guard, 12.0);
        Vector3d gone = ModernGuardScenario.SpotNobodySees(ModernGuardScenario.ActiveGuards(soldiers, stealth), place);

        List<(int Tick, string Name, bool Attached)> shouts = [];
        soldiers.SetScriptSound((name, _, follow) =>
        {
            if (name.StartsWith("detected_", StringComparison.Ordinal))
            {
                shouts.Add((soldiers.TickCount, name, follow is not null));
            }
        });

        // Back, in front of one of those fighting him as that guard then stands, he stays until one of them has called him seen
        // again, and for ten seconds at most.
        const int There = 150, Away = 60, Back = 300;
        bool again = false;
        Vector3d? back = null;
        List<(int Tick, Bark Bark)> barks = [];
        Dictionary<GuardMind, int> heard = [];
        int start = soldiers.TickCount, last = start;
        for (int step = 0; step < 8 * (There + Away + Back) && soldiers.TickCount - start < There + Away + Back && !again; step++)
        {
            int into = soldiers.TickCount - start;
            back ??= into >= There + Away ? BackInSight(soldiers, stealth, place) : null;
            Vector3d stands = back ?? (into >= There ? gone : place);
            player.Body.Position = stands;
            player.Body.Yaw = (float)Math.Atan2(guard.Position.X - stands.X, guard.Position.Y - stands.Y);
            player.Body.Health.Reset();
            Assert.True(host.Step());
            if (soldiers.TickCount == last)
            {
                continue;
            }

            last = soldiers.TickCount;
            foreach ((_, _, GuardMind speaker) in ModernGuardScenario.ActiveGuards(soldiers, stealth))
            {
                if (speaker.LastBark is { } bark && speaker.LastBarkTick != heard.GetValueOrDefault(speaker, -1))
                {
                    heard[speaker] = speaker.LastBarkTick;
                    barks.Add((speaker.LastBarkTick, bark));
                    again |= bark == Bark.SeenAgain && speaker.LastBarkTick - start >= There + Away;
                }
            }
        }

        barks.Sort((a, b) => a.Tick.CompareTo(b.Tick));
        string told = $"{mind.Tier} {mind.Step} ({mind.Reason}); calls {string.Join(", ", barks.Select(b => $"{b.Bark}@{b.Tick - start}"))}; "
            + $"shouts {string.Join(", ", shouts.Select(s => $"{s.Name}@{s.Tick - start}"))}";
        Assert.True(barks.Count > 0, $"nobody called anything: {told}");
        Assert.Equal(Bark.Detected, barks[0].Bark);
        Assert.InRange(barks[0].Tick - start, 1, There);

        // Every call was a shout of the game's on the guard who made it, and there was no other shout.
        Assert.True(shouts.Count == barks.Count, $"calls and shouts differ: {told}");
        for (int i = 0; i < shouts.Count; i++)
        {
            Assert.Matches("^detected_0[1-6]$", shouts[i].Name);
            Assert.True(shouts[i].Attached);
            Assert.InRange(shouts[i].Tick - barks[i].Tick, 0, 1);
            Assert.True(i == 0 || shouts[i].Name != shouts[i - 1].Name, $"the same shout twice running: {told}");
        }

        Assert.Equal(-1, soldiers.LastDetectionShoutTick);

        // One voice at a time, and each kind its own gap.
        StealthTuning tuning = stealth.Director.Tuning;
        for (int i = 1; i < barks.Count; i++)
        {
            Assert.True(barks[i].Tick - barks[i - 1].Tick >= tuning.BarkLeastGapTicks, $"two calls inside a second: {told}");
        }

        foreach (Bark kind in Enum.GetValues<Bark>())
        {
            int[] at = [.. barks.Where(b => b.Bark == kind).Select(b => b.Tick)];
            for (int i = 1; i < at.Length; i++)
            {
                Assert.True(at[i] - at[i - 1] >= stealth.Director.Barks.GapTicks(kind), $"two {kind} calls too close: {told}");
            }
        }

        Assert.True(again, $"nobody called him seen again: {told}");
    }

    // Where the player comes back to: in clear sight of one of the guards fighting him, as that guard stands now -- a guard sees
    // the way he has turned -- or, with none of them looking at open ground, where he stood before.
    private static Vector3d BackInSight(SoldierSimulation soldiers, Igi1Stealth stealth, Vector3d before)
    {
        foreach ((_, Igi1HumanAi brain, GuardMind fighter) in ModernGuardScenario.ActiveGuards(soldiers, stealth))
        {
            if (fighter.Tier == StealthTier.Combat && ModernGuardScenario.SpotInSightOf(brain, 12.0) is { } seen)
            {
                return seen;
            }
        }

        return before;
    }
}
