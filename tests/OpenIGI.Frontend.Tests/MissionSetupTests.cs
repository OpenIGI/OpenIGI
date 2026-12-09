using OpenIGI.Frontend.Screens;
using OpenIGI.Game.Modifiers;
using OpenIGI.Input;
using OpenIGI.UI.Kit.Widgets;
using OpenIGI.UI.Layout;
using OpenIGI.UI.Widgets;
using Xunit;

namespace OpenIGI.Frontend.Tests;

/// <summary>
/// The mission modifiers from the campaign page: its Modifiers row opens the setup page on the mission shown; a friend's share
/// code pasted there and entered puts their set in force; a preset and Clear all do what they say; Play starts the mission;
/// and the daily row starts the day's mission under the day's set. The modifiers are the process's own, so each test puts
/// them back.
/// </summary>
[Collection(ShellTestHarness.CollectionName)]
public sealed class MissionSetupTests : ShellTestHarness, IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "openigi-shell-tests", Guid.NewGuid().ToString("N"));

    public MissionSetupTests() => MissionModifiers.None.Apply();

    public void Dispose()
    {
        MissionModifiers.None.Apply();
        if (Directory.Exists(_dir))
        {
            Directory.Delete(_dir, recursive: true);
        }
    }

    [Fact]
    public void The_campaigns_modifiers_row_opens_the_setup_page()
    {
        Shell shell = OnSetup(out _);
        Assert.IsType<MissionSetupScreen>(shell.Stack.Top);

        // Back is to the campaign, not out of it.
        Back(shell);
        Pump(shell);
        Assert.IsType<CampaignScreen>(shell.Stack.Top);
    }

    [Fact]
    public void A_share_code_entered_puts_its_set_in_force()
    {
        MissionModifiers theirs = MissionModifiers.None with { Seed = 99, GuardPosts = true, OneHit = true, Ammo = AmmoSupply.Starved };
        Shell shell = OnSetup(out _);
        TextBox code = Find<TextBox>(shell.Stack.Top!, static b => b.Placeholder == "SHARE CODE")!;
        code.Text = ModifierCode.Encode(theirs);
        shell.Stack.Top!.Focus!.Focus(code);
        Press(shell, KeyCode.Return);

        Assert.Equal(theirs, MissionModifiers.Current);
    }

    [Fact]
    public void A_preset_and_clear_all_do_what_they_say()
    {
        Shell shell = OnSetup(out _);
        OptionCycler preset = Find<OptionCycler>(shell.Stack.Top!, static c => c.Caption == "Preset")!;
        preset.SelectedIndex = 1;
        Pump(shell, 0.1f);
        Assert.Equal(ModifierPresets.All[0].Modifiers with { Seed = MissionModifiers.Current.Seed }, MissionModifiers.Current);

        Find<Button>(shell.Stack.Top!, static b => b.Text == "CLEAR ALL")!.Activate();
        Pump(shell, 0.1f);
        Assert.False(MissionModifiers.Current.Any);
    }

    [Fact]
    public void Play_starts_the_mission_set_up()
    {
        Shell shell = OnSetup(out FakeHost host);
        Find<PrimaryAction>(shell.Stack.Top!, static p => p.Title.Equals("Play", StringComparison.OrdinalIgnoreCase))!.Activate();
        Assert.Equal(2, host.StartedMission);
    }

    [Fact]
    public void The_daily_row_starts_the_days_mission_under_its_set()
    {
        (Shell shell, FakeHost host) = BuildShell(_dir, activeMission: 2);
        Pump(shell, 0.1f);
        shell.Stack.Reset(new CampaignScreen(shell.Context), animate: false);
        Pump(shell);
        DailyChallenge today = DailyChallenge.Today("igi1");
        int? mission = today.MissionOf([1, 2]);

        // The tile briefs the day first; Enter plays it.
        Find<ModeTile>(shell.Stack.Top!, static r => r.Title == "Daily challenge")!.Activate();
        Pump(shell);
        Assert.IsType<ChallengeBriefingScreen>(shell.Stack.Top);
        Press(shell, KeyCode.Return);
        Assert.Equal(mission, host.StartedMission);
        Assert.Equal(today.Modifiers, MissionModifiers.Current);
        Assert.Equal(today.Day, ModifierCVars.Daily.Value);
    }

    // The setup page, opened from the campaign page's Modifiers row on mission 2.
    private Shell OnSetup(out FakeHost host)
    {
        (Shell shell, FakeHost made) = BuildShell(_dir, activeMission: 2);
        host = made;
        Pump(shell, 0.1f);
        shell.Stack.Reset(new CampaignScreen(shell.Context, 2), animate: false);
        Pump(shell);
        Find<ModeTile>(shell.Stack.Top!, static r => r.Title == "Modifiers")!.Activate();
        Pump(shell);
        Assert.IsType<MissionSetupScreen>(shell.Stack.Top);
        return shell;
    }

    // One frame with a key down, as the shell reads a press.
    private static void Press(Shell shell, KeyCode key)
    {
        var input = new InputState();
        input.BeginFrame();
        input.Keyboard.SetKey(key, true);
        shell.Update(new LayoutContext(1920f, 1080f), input, 1f / 60f);
    }
}
