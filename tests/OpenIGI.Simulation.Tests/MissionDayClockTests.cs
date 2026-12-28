using OpenIGI.Core.Simulation;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.World;
using OpenIGI.Simulation.Composition;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Simulation.Tests;

/// <summary>Isolates the process-wide gameplay settings changed in clock tests.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class MissionTimeSettings
{
    public const string Name = "mission time";
}

[Collection(MissionTimeSettings.Name)]
public sealed class MissionDayClockTests
{
    [Theory]
    [InlineData(30, 2400, 20)]
    [InlineData(60, 2400, 40)]
    [InlineData(30, 3600, 30)]
    [InlineData(60, 1800, 30)]
    public void Whole_slices_do_not_wait_an_extra_tick_or_drift_at_midnight(int rate, int secondsPerDay, int ticksPerSlice)
    {
        MissionDayClock clock = new(MissionSun.Bind(null, night: false), 0f, rate);
        for (int tick = 1; tick < ticksPerSlice; tick++)
        {
            clock.Advance(secondsPerDay);
            Assert.Equal(0f, clock.Current.ElapsedHours);
        }

        clock.Advance(secondsPerDay);
        Assert.Equal(24f / DayProgress.StepsPerDay, clock.Current.ElapsedHours, 6);
        for (int tick = ticksPerSlice; tick < rate * secondsPerDay; tick++)
        {
            clock.Advance(secondsPerDay);
        }

        Assert.Equal(0f, clock.Current.ElapsedHours, 5);
        Assert.Equal(0f, clock.Current.TimeHours, 5);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    public void The_fixed_clock_wraps_at_midnight_and_ignores_stopped_intervals(int rate)
    {
        MissionDayClock clock = new(MissionSun.Bind(null, night: false), 12f, rate);
        Assert.Equal(0f, clock.Current.Nightfall);
        for (int tick = 0; tick < rate * 15; tick++)
        {
            clock.Advance(30f);
        }

        MissionDaylight midnight = clock.Current;
        Assert.Equal(0f, midnight.TimeHours, 3);
        Assert.Equal(1f, midnight.Nightfall);
        clock.Advance(0f);
        Assert.Equal(midnight, clock.Current);
        clock.Advance(30f);
        Assert.Equal(24f / (30f * rate), clock.Current.TimeHours, 4);
    }

    [RequiresTitleDataFact("igi1")]
    public void Guard_visibility_follows_the_playthrough_clock_without_any_render_pass()
    {
        GameplayCVars.AiModel.Override(AiModel.Modern);
        GameplayCVars.TimeOfDay.Override(18f);
        GameplayCVars.DayNightCycle.Override(true);
        GameplayCVars.DayLength.Override(0.5f);
        try
        {
            using SimulationSession game = new(SimulationCatalog.Igi1, GameDataSource.Igi1.RequireRoot());
            game.StartMission(1);
            MissionWorld world = Assert.IsType<Igi1Gameplay>(game.Gameplay).World;
            var stealth = world.Soldiers!.Stealth;
            Assert.NotNull(stealth);
            Assert.False(stealth.Night);
            MissionDaylight initial = game.Daylight!.Value;
            Assert.Equal(18f, initial.TimeHours);
            LevelTask level = Assert.IsType<LevelTask>(world.LevelRoot);
            level.IsPaused = true;
            game.Step();
            Assert.Equal(initial, game.Daylight);
            level.IsPaused = false;
            StateCheckpoint? checkpoint = StateCheckpoint.IsSupported ? StateCheckpoint.Capture([world], SimulationBoundary.Level) : null;
            for (int tick = 0; tick < 90; tick++)
            {
                game.Step();
            }

            Assert.Equal(20.4f, game.Daylight!.Value.TimeHours, 3);
            Assert.True(stealth.Night);
            Assert.Equal(0, game.Loop.Clock.FrameCount);
            if (checkpoint is not null)
            {
                checkpoint.Restore();
                Assert.Equal(initial, game.Daylight);
                Assert.False(stealth.Night);
            }

            game.StartMission(1);
            Assert.Equal(initial, game.Daylight);
            Assert.False(world.Soldiers!.Stealth!.Night);
            game.ReleaseMission();
            Assert.Null(game.Daylight);
        }
        finally
        {
            GameplayCVars.DayLength.ClearOverride();
            GameplayCVars.DayNightCycle.ClearOverride();
            GameplayCVars.TimeOfDay.ClearOverride();
            GameplayCVars.AiModel.ClearOverride();
        }
    }
}
