using OpenIGI.Game;
using OpenIGI.Game.Igi2.Player;
using OpenIGI.Game.Player;
using OpenIGI.Host;
using OpenIGI.Input;
using OpenIGI.Rendering;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Desktop.Tests;

/// <summary>Checks the mouse command that the desktop actually delivers at a simulation tick.</summary>
[Collection(AiScenarioSupport.CollectionName)]
public sealed class TitleInputBindingTests
{
    [RequiresTitleDataFact("igi2")]
    public void The_igi2_command_carries_the_input_choice_across_changes_to_smooth_motion()
    {
        using AiScenarioSupport support = new();
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        Igi2MovementCompare movement = Igi2GameplayCVars.MovementCompare.StoredValue;
        Igi2MouseFilter filter = Igi2MouseSettings.Filter.StoredValue;
        bool smooth = FrameCVars.SmoothPresentation.StoredValue;
        try
        {
            using GameHost host = support.Host(GameDataSource.Igi2, device,
                "-mission", "11", "-skipcutscene", "-frames", "100000", "+g_igi2_movement_compare", "igi2");
            InputState input = new();
            host.ScriptedViewInput = input;
            host.Start();

            AssertCommand(host, input, Igi2MouseFilter.Retail, smooth: true, raw: false);
            AssertCommand(host, input, Igi2MouseFilter.Retail, smooth: false, raw: false);
            AssertCommand(host, input, Igi2MouseFilter.Raw, smooth: false, raw: true);
            AssertCommand(host, input, Igi2MouseFilter.Raw, smooth: true, raw: true);
            AssertCommand(host, input, Igi2MouseFilter.Auto, smooth: true, raw: true);
            AssertCommand(host, input, Igi2MouseFilter.Auto, smooth: false, raw: false);
            host.Stop();
        }
        finally
        {
            Igi2GameplayCVars.MovementCompare.Value = movement;
            Igi2MouseSettings.Filter.Value = filter;
            FrameCVars.SmoothPresentation.Value = smooth;
        }
    }

    private static void AssertCommand(GameHost host, InputState input, Igi2MouseFilter filter, bool smooth, bool raw)
    {
        Igi2MouseSettings.Filter.Value = filter;
        FrameCVars.SmoothPresentation.Value = smooth;
        TitlePlayerInput? command = null;
        host.TickDigested = (_, _) =>
        {
            if (host.LastCommandForTesting.MouseX > 0)
            {
                command = host.LastCommandForTesting;
            }
        };
        for (int frame = 0; frame < 5_000 && command is null; frame++)
        {
            input.BeginFrame();
            input.Mouse.AddMotion(1f, 0f);
            Assert.True(host.Step());
        }

        Assert.Equal(Igi2PlayerMovement.Igi2, Igi2MovementChoice.Current.Movement);
        Assert.NotNull(command);
        Assert.Equal(raw, command.Value.UnfilteredMouse);
    }
}
