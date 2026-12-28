using OpenIGI.Game.Config;
using System.Globalization;
using OpenIGI.Core.Configuration;
using OpenIGI.Game.Modifiers;
using OpenIGI.Game.Player.Aim;
using OpenIGI.Game.Replays;
using OpenIGI.Host;
using OpenIGI.Input;
using OpenIGI.Platform.Headless;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Desktop.Tests.Completion;

/// <summary>
/// A run played at a difficulty of its own, under a roguelite run's modifiers, played again from its file as the boards' checker
/// plays it: on a game whose own difficulty is not the run's.
/// </summary>
/// <remarks>
/// The level's scripts and the player's health read the difficulty from the player's profile, not the run's: the checker played
/// every run at its own machine's difficulty, and a run of any other parted from its recording at 1.0 s and was refused.
/// </remarks>
[Collection(AiScenarioSupport.CollectionName)]
public sealed class ModifierReplayTests : IDisposable
{
    private readonly AiScenarioSupport _support = new();
    private readonly string _scratch = Path.Combine(Path.GetTempPath(), $"openigi-modreplay-{Guid.NewGuid():N}");

    public ModifierReplayTests() => Directory.CreateDirectory(_scratch);

    public void Dispose()
    {
        _support.Dispose();
        try
        {
            Directory.Delete(_scratch, recursive: true);
        }
        catch (IOException)
        {
            // Nothing to undo.
        }
    }

    [RequiresGameDataTheory]
    [InlineData(1, false, false)]
    [InlineData(2, false, false)]
    [InlineData(1, true, false)]
    [InlineData(1, false, true)]
    public void A_run_of_its_own_difficulty_under_modifiers_plays_back_as_it_was_played(int mission, bool fromMenu, bool restarted)
    {
        ReplayFile run = Recorded(mission, fromMenu, restarted);
        Assert.Equal(1, run.Header.Difficulty);
        Assert.Contains(run.Header.Settings, static s => s.Name == ModifierCVars.GuardPosts.Name);

        string file = Path.Combine(_scratch, "run" + ReplayFile.Extension);
        File.WriteAllBytes(file, run.ToBytes());
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        using GameHost host = _support.Host(device, new HeadlessGameWindow(), simulationOnly: true, "-playreplay", file, "-lockstep", "-frames", "100000000");
        host.Start();
        for (int step = 0; step < 400_000 && !host.ReplayFinished && host.ReplayDivergedAt is null && host.Step(); step++)
        {
        }

        host.Stop();
        Assert.True(
            host.ReplayDivergedAt is null,
            $"parted from its recording at tick {host.ReplayDivergedAt} of {run.Tape.Length}, {host.ReplayFingerprintsMatched} fingerprints matched");
    }

    // The mission played for a while at normal difficulty, under the modifiers a roguelite run gave a player and with modern aim on
    // -- moving, turning, firing, aiming -- and left: begun straight, from the menu, or after a restart.
    private ReplayFile Recorded(int mission, bool fromMenu, bool restarted)
    {
        ICVar[] set =
        [
            ModifierCVars.Seed, ModifierCVars.GuardWeapons, ModifierCVars.GuardPosts, ModifierCVars.Pickups, ModifierCVars.GuardHearing,
            ModifierCVars.ExplosiveRounds, ModifierCVars.Waves, ModernAimCVars.Enabled,
        ];
        ModifierCVars.Seed.Value = 982164;
        ModifierCVars.GuardWeapons.Value = true;
        ModifierCVars.GuardPosts.Value = true;
        ModifierCVars.Pickups.Value = true;
        ModifierCVars.GuardHearing.Value = RuleStep.One;
        ModifierCVars.ExplosiveRounds.Value = true;
        ModifierCVars.Waves.Value = RuleStep.One;
        ModernAimCVars.Enabled.Value = true;
        try
        {
            using RecordingGraphicsDevice device = new() { IsRecording = false };
            using GameHost host = _support.Host(
                device,
                new HeadlessGameWindow(),
                fromMenu ? "-entrycam" : "-mission",
                mission.ToString(CultureInfo.InvariantCulture),
                "-difficulty",
                "normal",
                "-lockstep",
                "-frames",
                "100000000");
            host.EntryCamNotBeforeFrame = fromMenu ? 20 * 30 : 0;
            host.PromotesBackdropUnderLockstep = fromMenu;
            ReplayFile? made = null;
            host.ReplayMade = replay => made ??= replay;
            host.Start();
            if (restarted)
            {
                for (int step = 0; host.TickOfLevel < 200 && step < 400_000 && host.Step(); step++)
                {
                }

                host.RestartMissionForTesting();
                made = null;
                host.ReplayMade = replay => made = replay;
            }

            InputState input = new();
            host.ScriptedViewInput = input;
            for (int step = 0; (fromMenu ? step < (20 * 30) + 900 : host.TickOfLevel < 450) && step < 400_000 && host.Step(); step++)
            {
                input.BeginFrame();
                input.Keyboard.SetKey(DefaultControls.KeyFor("MoveUp"), true);
                input.Mouse.SetButton(MouseButton.Left, step % 40 < 4);
                input.Mouse.SetButton(MouseButton.Right, step % 90 is > 20 and < 60);
                input.Mouse.AddMotion(2f, step % 50 < 25 ? 1f : -1f);
            }

            host.Stop();
            return made ?? throw new Xunit.Sdk.XunitException("no replay was made");
        }
        finally
        {
            foreach (ICVar cvar in set)
            {
                cvar.Reset();
            }
        }
    }
}
