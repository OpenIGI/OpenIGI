using System.Globalization;
using OpenIGI.Core.Configuration;
using OpenIGI.Engine.Events;
using OpenIGI.Game.Events;
using OpenIGI.Game.World;
using OpenIGI.Host;
using OpenIGI.Platform.Headless;
using OpenIGI.Rendering;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Desktop.Tests;

[Collection(AiScenarioSupport.CollectionName)]
public sealed class MissionPreviewPromotionTests
{
    [RequiresGameDataFact]
    public void Repeated_hosts_restore_the_players_overrides_when_stopped_in_the_menu_or_during_entry()
    {
        using AiScenarioSupport support = new();
        Action restoreLite = Restore(FrameCVars.MenuBackdropLite);
        Action restoreLighting = Restore(LightingCVars.Lighting);
        Action restoreShadows = Restore(ShadowCVars.Shadows);
        Action restoreBlur = Restore(PostCVars.MotionBlur);
        try
        {
            FrameCVars.MenuBackdropLite.Override(true);
            LightingCVars.Lighting.Override(LightingModel.Dynamic);
            ShadowCVars.Shadows.ClearOverride();
            PostCVars.MotionBlur.Override(0.13f);

            Run(enter: false);
            CheckSettings();
            Run(enter: true);
            CheckSettings();
        }
        finally
        {
            restoreBlur();
            restoreShadows();
            restoreLighting();
            restoreLite();
        }

        void Run(bool enter)
        {
            using RecordingGraphicsDevice device = new() { IsRecording = false };
            using HeadlessGameWindow window = new();
            using GameHost host = support.Host(device, window, "-entrycam", "1", "-lockstep", "-frames", "5000");
            host.PromotesBackdropUnderLockstep = true;
            host.EntryCamNotBeforeFrame = long.MaxValue;
            host.Start();
            for (int tick = 0; tick < 1000 && host.SceneForTesting is null; tick++)
            {
                Assert.True(host.Step());
            }

            Assert.NotNull(host.SceneForTesting);
            Assert.Equal(LightingModel.Baked, LightingCVars.Lighting.Value);
            Assert.True(ShadowCVars.Shadows.IsOverridden);
            if (!enter)
            {
                host.Stop();
                CheckSettings();
                return;
            }

            host.EntryCamNotBeforeFrame = 0;
            for (int tick = 0; tick < 2000 && host.MissionForTesting.LevelRoot is null; tick++)
            {
                Assert.True(host.Step());
            }

            Assert.NotNull(host.MissionForTesting.LevelRoot);
            CheckSettings();
        }

        static void CheckSettings()
        {
            Assert.True(LightingCVars.Lighting.IsOverridden);
            Assert.Equal(LightingModel.Dynamic, LightingCVars.Lighting.Value);
            Assert.False(ShadowCVars.Shadows.IsOverridden);
            Assert.True(PostCVars.MotionBlur.IsOverridden);
            Assert.Equal(0.13f, PostCVars.MotionBlur.Value);
        }

        static Action Restore<T>(CVar<T> setting)
        {
            T value = setting.Value;
            return setting.IsOverridden ? () => setting.Override(value) : setting.ClearOverride;
        }
    }

    [RequiresGameDataTheory]
    [InlineData(1)]
    [InlineData(14)]
    public void The_menu_holds_a_private_world_until_play_adopts_it_exactly_once(int mission)
    {
        using AiScenarioSupport support = new();
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        using HeadlessGameWindow window = new();
        using GameHost host = support.Host(device, window,
            "-entrycam", mission.ToString(CultureInfo.InvariantCulture), "-lockstep", "-frames", "5000");
        host.PromotesBackdropUnderLockstep = true;
        host.EntryCamNotBeforeFrame = long.MaxValue;
        List<MissionStarted> starts = [];
        List<MissionUnloading> unloads = [];
        host.Start();
        try
        {
            GameEvents events = Assert.IsType<GameEvents>(host.EventsForTesting);
            events.Subscribe((in MissionStarted started) => starts.Add(started));
            events.Subscribe((in MissionUnloading unloading) => unloads.Add(unloading));

            for (int tick = 0; tick < 1000 && host.SceneForTesting is null; tick++)
            {
                Assert.True(host.Step());
            }

            WorldScene preview = Assert.IsType<WorldScene>(host.SceneForTesting);
            var menuLoop = host.LoopForTesting;
            Assert.Empty(starts);
            Assert.Empty(unloads);
            Assert.Null(host.MissionForTesting.LevelRoot);
            Assert.Null(host.MissionForTesting.Geometry);

            host.EntryCamNotBeforeFrame = 0;
            for (int tick = 0; tick < 2000 && starts.Count == 0; tick++)
            {
                Assert.True(host.Step());
            }

            Assert.Equal(mission, Assert.Single(starts).MissionId);
            Assert.Empty(unloads);
            Assert.NotSame(menuLoop, host.LoopForTesting);
            Assert.Same(preview, host.SceneForTesting);
            Assert.NotNull(host.MissionForTesting.LevelRoot);
            Assert.NotNull(host.MissionForTesting.Geometry);
            Assert.Equal(mission == 14, host.MissionForTesting.Terrain is null);
        }
        finally
        {
            host.Stop();
        }

        Assert.Equal(Assert.Single(starts).PlaythroughId, Assert.Single(unloads).PlaythroughId);
    }
}
