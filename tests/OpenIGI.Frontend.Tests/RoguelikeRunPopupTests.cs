using OpenIGI.Frontend.Screens;
using OpenIGI.Game.Modifiers;
using OpenIGI.UI.Kit.Widgets;
using Xunit;

namespace OpenIGI.Frontend.Tests;

/// <summary>
/// A roguelite run's choice between missions, put up over the mission just cleared: the shell stays over that mission, a card
/// picked starts the next one under the rule added, and Esc leaves the mission for the campaign with the run kept.
/// </summary>
[Collection(ShellTestHarness.CollectionName)]
public sealed class RoguelikeRunPopupTests : ShellTestHarness, IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "openigi-shell-tests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        MissionModifiers.None.Apply();
        if (Directory.Exists(_dir))
        {
            Directory.Delete(_dir, recursive: true);
        }
    }

    [Fact]
    public void The_choice_is_put_up_over_the_mission_rather_than_on_the_menu()
    {
        (Shell shell, _) = BuildShell(_dir);
        shell.OpenRoguelikeRun(Run());
        Pump(shell);

        Assert.IsType<RunPerkScreen>(shell.Stack.Top);
        Assert.True(shell.Context.InGame);
    }

    [Fact]
    public void A_card_picked_starts_the_next_mission_under_its_rule()
    {
        (Shell shell, FakeHost host) = BuildShell(_dir);
        RoguelikeRun run = Run();
        shell.OpenRoguelikeRun(run);
        Pump(shell);

        PickCard card = Find<PickCard>(shell.Stack.Top!, static _ => true)!;
        card.Activate();

        // The pick holds a beat on the chosen card before the mission loads.
        Assert.Equal(-1, host.StartedMission);
        Pump(shell);
        Assert.Equal(run.Current, host.StartedMission);
        RunPick picked = run.Offer().Single(p => p.Title == card.Name);
        Assert.Equal(run.Pick(picked.Id).ModifiersFor(), MissionModifiers.Current);
    }

    [Fact]
    public void Esc_leaves_the_mission_and_keeps_the_run()
    {
        (Shell shell, FakeHost host) = BuildShell(_dir);
        shell.OpenRoguelikeRun(Run());
        Pump(shell);

        Back(shell);
        Pump(shell);

        Assert.Equal(1, host.AbandonCalls);
        Assert.Equal(-1, host.StartedMission);
    }

    // A run two missions in, one rule picked.
    private static RoguelikeRun Run() =>
        RoguelikeRun.Start("igi1", 77, [1, 2, 1, 2], 1).Advance(5000).Pick("one-hit").Advance(6000);
}
