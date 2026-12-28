using OpenIGI.Game.Igi1.Completion;
using OpenIGI.Game.Player;
using OpenIGI.Host;
using OpenIGI.Platform.Headless;
using OpenIGI.Rendering.Headless;
using OpenIGI.Scripting.Runtime;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Desktop.Tests.Completion;

[Collection(AiScenarioSupport.CollectionName)]
public sealed class TerminalActivationTests
{
    [RequiresGameDataFact]
    public void Mission_three_accepts_the_held_use_command_for_the_full_terminal_duration()
    {
        using AiScenarioSupport support = new();
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        GameHost host = support.Host(device, new HeadlessGameWindow(), "-mission", "3", "-lockstep", "-frames", "10000");
        host.Start();
        try
        {
            MissionSolver solver = SolverHosting.Over(host);
            var terminal = host.Mission().Interactions!.Items.Single(item => item.Task.Id == 333);
            var actor = host.Player()!;
            int useTicks = 0;
            bool sawIntro = false;
            for (int tick = 0; tick < 3000 && !terminal.IsCompleted && solver.Outcome is null; tick++)
            {
                bool cinematic = host.Mission().Cutscenes?.IsPlaying == true;
                solver.Advance();
                if (cinematic)
                {
                    sawIntro = true;
                    Assert.Empty(solver.Log);
                }

                Assert.True(host.Step());
                if (actor.IsInWorldInteraction || terminal.IsCompleted)
                {
                    Assert.True(actor.LastFrame[(int)PlayerInputSlot.Activate] > 0);
                    Assert.True(host.Mission().PlayerTicked, solver.Log);
                    useTicks++;
                }
            }

            Assert.True(sawIntro);
            Assert.True(terminal.IsCompleted, solver.Log);
            Assert.Equal(terminal.DurationTicks + 1, useTicks);
            Assert.False(actor.IsInWorldInteraction);
            Assert.Equal(1, TerminalVariable("isHacked"));
            Assert.Equal(1, TerminalVariable("isHackedThisTick"));

            solver.Idle(3);
            Assert.Equal(0f, actor.LastFrame[(int)PlayerInputSlot.Activate]);
            Assert.Equal(0, TerminalVariable("isInUse"));
            Assert.Equal(0, TerminalVariable("isHackedThisTick"));
            Assert.Equal(1, TerminalVariable("isHacked"));

            int TerminalVariable(string name)
            {
                Assert.True(host.Loop().Variables.TryRead($"Terminal_333.{name}", out QvmValue value));
                return value.ToInt32();
            }
        }
        finally
        {
            host.Stop();
        }
    }
}
