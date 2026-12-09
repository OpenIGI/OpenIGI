using System.Globalization;
using OpenIGI.Core.Configuration;
using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Game.Hardcore;
using OpenIGI.Frontend;
using OpenIGI.Game.Replays;
using OpenIGI.Releases;
using OpenIGI.Releases.Accounts;

namespace OpenIGI.Host;

/// <content>
/// A hardcore run's turns between missions: a mission of the run cleared hands the kit and health it ended on to the next, and
/// puts the run's page up over it; one failed ends the run. A mission counts as the run's only when it was started as the run's
/// next (<see cref="HardcoreCVars"/>) -- the same mission played from the campaign is not.
/// </content>
public sealed partial class GameHost
{
    private HardcoreRunStore? _hardcoreRuns;

    // What the run's mission just cleared ended carrying, and its played ticks, taken as it was decided.
    private (CarriedKit Kit, int Ticks)? _hardcoreCleared;

    // Where a hardcore run is kept: the user directory, where this build keeps the player's files. I.G.I. only for now: its
    // kit is what the run carries (Igi1PlayerArms).
    private HardcoreRunStore? HardcoreRuns =>
        !_options.SavesUserFiles || _options.SimulationOnly || _titleRuntime.Title.Id != Core.Titles.GameTitle.Igi1.Id
            ? null
            : _hardcoreRuns ??= new HardcoreRunStore(Path.Combine(SettingsPaths.GetUserDirectory(), HardcoreRun.FileName));

    // The preset a run started now is played under: the one the player's settings come nearest, with every modifier off.
    private string HardcorePresetNow()
    {
        (Ruleset rules, _) = Ruleset.Of(Ruleset.Snapshot(CVarRegistry.Default), CVarRegistry.Default, ExperiencePresetRegistry.Default, _titleRuntime.Title.Id);
        return rules.Base.Id;
    }

    // A hardcore mission's start being recorded with the master, by its run's id; and why the last cleared mission's run was
    // off the boards, taken as it was decided.
    private (Task Start, string Run)? _hardcoreStarting;
    private string? _hardcoreClearedOffBoards;

    // The last run taken off the boards while it was played, and why: for its pages, open as it happened.
    private (string Run, string Why)? _hardcoreOffBoards;

    // A hardcore mission begun, at once, whatever the servers say: the run is the player's to play. Its start is recorded with
    // the master beside it, where the run is on the boards, so that a mission lost and played again -- from a copied run file,
    // or with the game killed as the player died -- is never ranked. A start the master never has (offline, signed out,
    // refused) takes the run off the boards, for good: it plays on unranked (CollectHardcoreStart).
    private void StartHardcore(FrameLoopState state, HardcoreRun run)
    {
        if (run.Current is not { } mission)
        {
            return;
        }

        string? signedOut = !ReplayCVars.Submit.Value ? "sending runs to the boards is off"
            : _account is not { State: AccountLinkState.Linked } || PlayerSigner() is null ? "a mission was played signed out"
            : null;
        if (signedOut is not null)
        {
            run = run.OffTheBoards(signedOut);
            _hardcoreOffBoards = (run.Id, run.OffBoards);
        }
        else if (run.IsOnBoards && _hardcoreStarting is null && PlayerSigner() is { } signer)
        {
            string ruleset = Ruleset.Hardcore(Ruleset.FromId(run.Preset).Base).Id;
            _hardcoreStarting = (RunsService.StartHardcoreAsync(signer, run.TitleId, run.Id, run.Index, mission, run.Difficulty, ruleset), run.Id);
        }

        state.ShellHost?.BeginHardcore(run);
    }

    // The master's answer to a mission's start: nothing to do where it recorded it; else the run kept is taken off the boards.
    private void CollectHardcoreStart()
    {
        if (_hardcoreStarting is not { Start.IsCompleted: true } starting)
        {
            return;
        }

        _hardcoreStarting = null;
        if (starting.Start.IsCompletedSuccessfully)
        {
            return;
        }

        Exception? failed = starting.Start.Exception?.InnerException;
        _logger.Warning("Run", $"The hardcore mission's start was not recorded; the run is off the boards: {failed?.Message}");
        string why = failed is AccountRefusedException refused
            ? $"the servers refused a mission's start ({refused.Message.TrimEnd('.')})"
            : "a mission's start could not reach the OpenIGI servers";
        _hardcoreOffBoards ??= (starting.Run, why);
        if (HardcoreRuns is { } store && store.Load(_titleRuntime.Title.Id) is { } run && run.Id == starting.Run && run.IsOnBoards)
        {
            _ = store.Save(run.OffTheBoards(why));
        }

        if (HardcoreCVars.IsOn && HardcoreCVars.Run.Value == starting.Run)
        {
            _hardcoreClearedOffBoards ??= why;
        }
    }

    // A weapon's or an ammunition's name, from the registries the running game's level was read with; null before one is.
    // The running game's weapons and ammunition as a carried kit's panel shows them: the mission's types, and each weapon's
    // picture as the kill feed draws it.
    private sealed class KitCatalogue(GameHost host) : IKitCatalogue
    {
        public KitWeapon? Weapon(int id) =>
            host._hosted?.Arsenal() is ({ } weapons, _) && weapons.TryGet(id, out Game.Weapons.WeaponType weapon)
                ? new KitWeapon(
                    string.IsNullOrWhiteSpace(weapon.DisplayName) ? weapon.ScriptId : weapon.DisplayName,
                    weapon.Category,
                    weapon.CalibreId,
                    host.WeaponPictures.Get(host._titleRuntime.Title.Id, weapon.ScriptId))
                : null;

        public KitAmmo? Ammo(int id) =>
            host._hosted?.Arsenal() is ({ } weapons, { } ammo) && ammo.TryGet(id, out Game.Weapons.AmmoType type)
                ? new KitAmmo(Game.Weapons.Calibres.Name(type.CalibreId, weapons), type.CalibreId)
                : null;
    }

    // A hardcore run's one life has no restart, from any key or page.
    private bool HardcoreRefusesRestart()
    {
        if (HardcoreCVars.IsOn)
        {
            _logger.Information("Run", "A hardcore run's mission cannot be restarted.");
        }

        return HardcoreCVars.IsOn;
    }

    // The run the mission just played belongs to, or null.
    private HardcoreRun? HardcoreRunOf(int missionId) =>
        HardcoreCVars.IsOn
        && HardcoreRuns?.Load(_titleRuntime.Title.Id) is { InMission: true } run
        && run.Current == missionId
        && run.Id == HardcoreCVars.Run.Value
        && run.Index == HardcoreCVars.Index.Value
            ? run
            : null;

    // As the mission is decided: what a cleared one of the run ended carrying, before anything after the clear can touch it.
    private void HardcoreMissionDecided(bool completed)
    {
        _hardcoreCleared = null;
        _hardcoreClearedOffBoards = null;
        if (!completed || _session.Mission is not { } mission || HardcoreRunOf(mission.Id) is not { } run || _hosted.CaptureKit() is not { } kit)
        {
            return;
        }

        _hardcoreClearedOffBoards = run.IsOnBoards ? null : run.OffBoards;

        int ticks = (int)(TitlePlayer?.ScoreSheet(mission.Id)?.Score.Ticks ?? 0u);
        _hardcoreCleared = (kit, ticks);
    }

    private bool ContinueHardcoreRun(FrameLoopState state, int missionId)
    {
        if (state.Shell is null || HardcoreRunOf(missionId) is not { } run || HardcoreRuns is not { } store || _hardcoreCleared is not { } cleared)
        {
            return false;
        }

        _hardcoreCleared = null;
        run = run.Advance(cleared.Kit, cleared.Ticks);
        if (!(run.IsFinished ? store.Clear() : store.Save(run)))
        {
            _logger.Warning("Run", $"The hardcore run could not be kept in {store.Path}.");
        }

        _logger.Information("Run", string.Create(
            CultureInfo.InvariantCulture,
            $"Hardcore run: mission {missionId} cleared, {run.Index} of {run.Missions.Count}, carrying {cleared.Kit.Describe()}."));

        // Put up over the mission just cleared, as a roguelite run's choice is: the next mission is started from it.
        OpenOverMission(state.Shell, shell => shell.OpenHardcoreRun(run));
        return true;
    }

    private string? EndHardcoreRun(int missionId)
    {
        if (HardcoreRunOf(missionId) is not { } run || HardcoreRuns is not { } store)
        {
            return null;
        }

        if (!store.Clear())
        {
            _logger.Warning("Run", $"The hardcore run could not be let go from {store.Path}.");
        }

        _logger.Information("Run", string.Create(CultureInfo.InvariantCulture, $"Hardcore run over at mission {missionId}: {run.Index} cleared."));
        return string.Create(CultureInfo.InvariantCulture, $"Hardcore run over: {run.Index} of {run.Missions.Count} missions cleared.");
    }
}
