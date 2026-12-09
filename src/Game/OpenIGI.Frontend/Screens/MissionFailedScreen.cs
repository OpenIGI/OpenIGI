using OpenIGI.Input;
using OpenIGI.UI;
using OpenIGI.UI.Focus;
using OpenIGI.UI.Kit.Widgets;
using OpenIGI.UI.Layout;
using OpenIGI.UI.Widgets;

namespace OpenIGI.Frontend.Screens;

/// <summary>
/// The page the shell opens when the player dies or the mission is lost: the same shape as the pause menu,
/// but there is nothing to resume, so the primary action is a restart and Back leaves the mission.
/// </summary>
public sealed class MissionFailedScreen : ShellScreen
{
    /// <summary>Initializes a new instance of the <see cref="MissionFailedScreen"/> class.</summary>
    /// <param name="context">The shared shell context.</param>
    /// <param name="reason">Why a rule of the run's own failed it, said above the title, or <see langword="null"/>.</param>
    public MissionFailedScreen(ShellContext context, string? reason = null)
        : base(context)
    {
        _reason = reason;
    }

    private readonly string? _reason;

    /// <inheritdoc/>
    protected override ShellTab Tab => ShellTab.Home;

    // A co-op client's mission is its host's: the host restarts it, and this game follows.
    private bool FollowsHost => Context.Host.Coop?.Status is { Phase: CoopPhase.Playing, Hosting: false };

    /// <inheritdoc/>
    protected override IReadOnlyList<KeyHint> Hints =>
        FollowsHost ? [new("Esc", "Leave room")] : _hardcore ? [new("Esc", "Campaign")] : [new("Enter", "Restart"), new("Esc", "Abandon")];

    // A hardcore run's mission failed: the run is over, and nothing is retried.
    private readonly bool _hardcore = HardcoreLine.InRun;

    /// <inheritdoc/>
    protected override UiElement? BuildContent(LayoutContext context) =>
        FollowsHost
            ? MissionActions.Build(
                Context.Theme,
                "Waiting for the host to restart",
                "Mission failed",
                Context.Theme.Danger,
                ("Leave room", () => Context.Host.AbandonMission()),
                [])
            : _hardcore
                ? MissionActions.Build(
                    Context.Theme,
                    _reason ?? "Hardcore run",
                    "Run over",
                    Context.Theme.Danger,
                    ("Back to the campaign", () => Context.Host.AbandonMission()),
                    [],
                    "mod-one-hit")
            : Context.Host.Coop is { CanRetryFromCheckpoint: true } coop
                ? MissionActions.Build(
                    Context.Theme,
                    "The whole squad is down",
                    "Mission failed",
                    Context.Theme.Danger,
                    ("Retry from checkpoint", () =>
                    {
                        coop.RetryFromCheckpoint();
                        Context.Host.ResumeMission();
                    }),
                    [
                        ("RESTART MISSION", ButtonAccent.Ghost, () => Context.Host.RestartMission()),
                        ("ABANDON MISSION", ButtonAccent.Destructive, () => Context.Host.AbandonMission()),
                    ])
                : MissionActions.Build(
                    Context.Theme,
                    _reason ?? "Operation",
                    "Mission failed",
                    Context.Theme.Danger,
                    ("Restart", () => Context.Host.RestartMission()),
                    [.. LoadActions(), ("ABANDON MISSION", ButtonAccent.Destructive, () => Context.Host.AbandonMission())],
                    ReasonIcon(_reason),
                    ModifierList.Build(Context.Theme, "Played under", Game.Modifiers.MissionModifiers.Current, Context.ActiveTitleId));

    // The icon beside a reason a rule of the run's own gave: a roguelite run's end, or a modifier's zero tolerance.
    private static string? ReasonIcon(string? reason) => reason switch
    {
        null => null,
        _ when reason.Contains("Run over", StringComparison.OrdinalIgnoreCase) => "roguelite",
        _ => "mod-fail-on",
    };

    // The mission's newest save, when it has one, as I.G.I. 2's menu offers a failed mission its saves beside its restart
    // (Game_GetNewestSaveGameSlot): it is read onto the level that is up, which then plays on.
    private IEnumerable<(string Text, ButtonAccent Accent, Action Activated)> LoadActions()
    {
        if (Context.Host.MissionSaves is not { } saves || !saves.Slots.Any(static slot => slot.IsUsed))
        {
            yield break;
        }

        yield return ("LOAD LAST SAVE", ButtonAccent.Ghost, () =>
        {
            if (saves.QuickLoad() && !saves.LoadRestartsMission)
            {
                Context.Host.ResumeMission();
            }
        });
    }

    /// <inheritdoc/>
    protected override bool HandleInput(UiNavigation nav, InputState input)
    {
        // The same shape as the pause menu's: what ShellScreen hands back is a back press nothing wanted,
        // and here that means leaving the mission — there is nothing to resume.
        if (base.HandleInput(nav, input))
        {
            Context.Host.AbandonMission();
        }

        return false;
    }
}
