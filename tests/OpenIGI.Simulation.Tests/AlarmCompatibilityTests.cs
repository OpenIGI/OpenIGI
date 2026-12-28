using OpenIGI.Core.Configuration;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Simulation;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Igi1.Saves;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.Replays;
using OpenIGI.Game.Saves;
using OpenIGI.Scripting.Runtime;
using OpenIGI.Simulation.Composition;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Simulation.Tests;

/// <summary>Mission 1 has a live AlarmControl_98 whose timestamp is in every replay fingerprint.</summary>
[Collection(WorldStateSettings.Name)]
public sealed class AlarmCompatibilityTests
{
    [RequiresTitleDataFact("igi1")]
    public void Old_replay_timing_is_confined_to_playback_and_an_old_save_can_still_restore_zero()
    {
        Game.Generated.CVarRegistrations.RegisterAll();
        BoolCVar compatibility = Igi1GameplayCVars.LegacyAlarmControl;
        Assert.False(compatibility.Value);
        Assert.True(compatibility.Flags.HasFlag(CVarOptions.Hidden));
        Assert.False(compatibility.Flags.HasFlag(CVarOptions.Archive));
        ReplayHeader current = new("test", "igi1", 1, 1, "modern", Ruleset.Snapshot(CVarRegistry.Default), "", "", "", 0);
        Assert.Contains((compatibility.Name, "0"), current.Settings);
        ReplayHeader old = current with { Settings = [.. current.Settings.Where(setting => setting.Name != compatibility.Name)] };
        Assert.DoesNotContain(ReplaySettings.ForPlayback(old with { Title = "igi2" }), setting => setting.Name == compatibility.Name);

        using SimulationSession game = new(SimulationCatalog.Igi1, GameDataSource.Igi1.RequireRoot());
        string oldSave;
        ulong oldStart;
        using (ReplaySettingLease lease = new(NullLogger.Instance))
        {
            lease.Apply(old);
            Assert.True(compatibility.Value);
            game.StartMission(1);
            Assert.Equal(0, LastTrigger());
            oldStart = Digest();
            oldSave = SaveScript.WriteState(Alarm().WriteState);
        }

        Assert.False(compatibility.Value);
        Assert.Equal(0, LastTrigger());
        using (ReplaySettingLease lease = new(NullLogger.Instance))
        {
            lease.Apply(current);
            game.StartMission(1);
            Assert.Equal(-10000, LastTrigger());
            ulong fresh = Digest();
            Assert.NotEqual(oldStart, fresh);
            ISavedState alarm = Alarm();
            string newSave = SaveScript.WriteState(alarm.WriteState);
            StateCheckpoint? checkpoint = StateCheckpoint.IsSupported ? StateCheckpoint.Capture([game.World], SimulationBoundary.Level) : null;

            Assert.True(SaveScript.ReadState(oldSave, alarm.ReadState));
            Assert.Equal(0, LastTrigger());
            Assert.NotEqual(fresh, Digest());
            if (checkpoint is not null)
            {
                checkpoint.Restore();
                Assert.Equal(-10000, LastTrigger());
                Assert.Equal(fresh, Digest());
                Assert.True(SaveScript.ReadState(oldSave, alarm.ReadState));
                Assert.Equal(0, LastTrigger());
            }

            Assert.True(SaveScript.ReadState(newSave, alarm.ReadState));
            Assert.Equal(-10000, LastTrigger());
            Assert.Equal(fresh, Digest());
        }

        Assert.False(compatibility.Value);

        int LastTrigger()
        {
            Assert.True(game.Loop.Variables.TryRead("AlarmControl_98.nTriggerLastTick", out QvmValue value));
            return value.ToInt32();
        }

        ISavedState Alarm()
        {
            MissionWorld world = Assert.IsType<MissionWorld>(game.World);
            GameTask task = Assert.IsAssignableFrom<GameTask>(world.LevelRoot!.Tree.FromId(98));
            return Assert.IsAssignableFrom<ISavedState>(new Igi1SaveStates(world).StateOf(task));
        }

        ulong Digest() => PlaythroughDigest.Of(game.Ticks, game.Loop.Variables, game.Gameplay, game.Player);
    }
}
