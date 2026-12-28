using System.Globalization;
using OpenIGI.Game.World;
using OpenIGI.Host.Editor;
using OpenIGI.UI.Editor.Widgets;

namespace OpenIGI.Editor;

/// <summary>Periodic autosaves and the prompt to recover a newer copy of a mission's object script.</summary>
internal sealed partial class EditorSession
{
    private double _sinceAutosave;
    private MissionRecovery? _recoveryCheckedFor;

    private void Autosave(float elapsedSeconds)
    {
        if (_workspace.Recovery is not { } recovery || _workspace.Mission is not { } mission)
        {
            _recoveryCheckedFor = null;
            return;
        }

        if (_host.IsWarmingUp)
        {
            return;
        }

        if (!ReferenceEquals(_recoveryCheckedFor, recovery))
        {
            _recoveryCheckedFor = recovery;
            _sinceAutosave = 0;
            OfferRecovery(mission, recovery);
            return;
        }

        double interval = EditorCVars.AutosaveMinutes.Value * 60.0;
        _sinceAutosave += elapsedSeconds;
        if (interval > 0 && _sinceAutosave >= interval && _workspace.History.IsDirty)
        {
            _sinceAutosave = 0;
            recovery.Capture();
        }
    }

    private void OfferRecovery(MissionDescriptor mission, MissionRecovery recovery)
    {
        string saved = _workspace.Project.PathFor(MissionWorkspace.ObjectsGamePath(mission));
        if (recovery.Unsaved(saved) is not { } copy)
        {
            return;
        }

        string when = copy.TakenUtc.ToLocalTime().ToString("d MMM HH:mm", CultureInfo.CurrentCulture);
        Dialog.Ask(
            _root,
            "Recover Unsaved Work",
            $"Work on {_workspace.MissionName} from {when} was never saved.",
            ("Recover", () => Recover(mission, recovery, copy.File)),
            ("Discard", recovery.Clear),
            ("Not Now", static () => { }));
    }

    private void Recover(MissionDescriptor mission, MissionRecovery recovery, string file)
    {
        if (!ReferenceEquals(_workspace.Recovery, recovery) || _workspace.History.IsDirty)
        {
            Notify("The mission changed while recovery was pending. Reopen it to try again.", isError: true);
            return;
        }

        try
        {
            _workspace.WriteToProject(MissionWorkspace.ObjectsGamePath(mission), File.ReadAllBytes(file));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Notify($"The copy could not be recovered: {error.Message}", isError: true);
            return;
        }

        recovery.Clear();
        _workspace.Reload();
        _host.ReloadMission();
        Notify("Recovered the unsaved work: it is saved into the project and the mission reloaded.");
    }
}
