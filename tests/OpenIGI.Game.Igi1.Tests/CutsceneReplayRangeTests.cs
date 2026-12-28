using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;
using Xunit;

namespace OpenIGI.Game.Igi1.Tests;

public sealed class CutsceneReplayRangeTests
{
    private static readonly EditCameraShot Shot = new(
        default, 0, 0, 0, 1, 3, -1, false, -1, false, true, -1, string.Empty, 0, default, 0, default, Matrix3f.Identity);

    [Fact]
    public void TheFirstChangedPositionCanAffectTheTwoPreviousShots()
    {
        CutsceneSceneState scene = new(new CutSceneTask { TimeScale = 0.5f }, [Shot, Shot, Shot, Shot]);
        EditCameraShot moved = Shot with { Position = new Vector3d(4, 5, 6) };

        Assert.Equal(1.5, scene.ReplaceShots([Shot, Shot, Shot, moved]));
        Assert.Equal(moved.Key, scene.Keys[3]);
        Assert.Equal(1.5, scene.ReplaceShots([Shot, Shot, Shot]));
        Assert.Equal(0d, scene.ReplaceShots([Shot, Shot, Shot with { Shake = 1f }]));
    }

    [Fact]
    public void ViewOnlyChannelsRefreshTheCameraWithoutDroppingSimulationCheckpoints()
    {
        CutsceneSceneState scene = new(new CutSceneTask { TimeScale = 1 }, [Shot]);
        EditCameraShot zoom = Shot with { FieldOfView = 0.5f, Filter = "noise" };

        Assert.Equal(double.PositiveInfinity, scene.ReplaceShots([zoom]));
        Assert.Equal(zoom.Key, scene.Keys[0]);
        Assert.Equal(0d, scene.ReplaceShots([zoom with { LinkTaskId = 123 }]));
    }
}
