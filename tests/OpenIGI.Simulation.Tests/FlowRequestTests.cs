using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Time;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.World;
using OpenIGI.Scripting.Qvm;
using OpenIGI.Scripting.Runtime;
using OpenIGI.Simulation.Composition;
using Xunit;
using static OpenIGI.Scripting.Qvm.QvmExpression;

namespace OpenIGI.Simulation.Tests;

public sealed class FlowRequestTests
{
    [Theory]
    [InlineData("igi1", 5, FlowEvent.RestartGame, FlowEvent.Game)]
    [InlineData("igi1", 7, FlowEvent.Outro, FlowEvent.Outro)]
    [InlineData("igi1", 8, FlowEvent.AttractScreens, FlowEvent.AttractScreens)]
    [InlineData("igi2", 5, FlowEvent.RestartGame, FlowEvent.Game)]
    [InlineData("igi2", 7, FlowEvent.EndGame, FlowEvent.MainMenu)]
    [InlineData("igi2", 8, FlowEvent.Outro, FlowEvent.Outro)]
    [InlineData("igi2", 9, FlowEvent.AttractScreens, FlowEvent.AttractScreens)]
    [InlineData("igi2", 11, FlowEvent.Quit, FlowEvent.Quit)]
    public void Script_events_follow_the_active_game(string title, int raw, FlowEvent pending, FlowEvent current)
    {
        Assert.True(SimulationCatalog.TryResolve(title, out SimulationPackage? package));
        GameLoop loop = package.CreateLoop(new ManualTimeSource(), NullLogger.Instance);
        GameMissionState choice = new();
        choice.Register(loop.Natives);
        QvmProgram script = QvmProgram.Read(BuildProgram(
            Call(GameMissionState.SetMissionNative, Call(FlowScriptCommands.RequestEvent, Int(raw)))));

        Assert.Equal(QvmError.None, new QvmInterpreter(script, loop.Natives).Run());
        Assert.Equal(1, choice.PendingMissionId);
        Assert.Equal(pending, loop.Flow.PendingEvent);
        Assert.Equal(pending == FlowEvent.Quit ? FrameOutcome.Aborted : FrameOutcome.Tick, loop.RunSimulationTick());
        Assert.Equal(current, loop.Flow.CurrentEvent);
        Assert.Equal(FlowEvent.None, loop.Flow.PendingEvent);
    }
}
