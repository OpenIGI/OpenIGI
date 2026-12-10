using OpenIGI.Core.Numerics;
using OpenIGI.Game.Igi2.Flow;
using OpenIGI.Game.Igi2.Player;
using OpenIGI.Game.Igi2.Vehicles;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Game.Igi2.Tests;

/// <summary>Mission 12's train with the level's player riding it.</summary>
public sealed class RetailIgi2TrainRideTests
{
    /// <summary>
    /// The player dropped onto a car of mission 12's running train lands on it and rides it, keeping its place on the car: the
    /// car's collision is brought to where the car stands before the player steps against it. Brought up only as the tick ended,
    /// it stood a tick's travel behind the car the player was carried with, and pushed the player off the train and out of the map.
    /// </summary>
    [RequiresTitleDataFact("igi2")]
    public void A_player_on_the_running_train_rides_it()
    {
        Igi2TitlePlayer level = RetailIgi2NetworkHumanTests.StandLevel("location1", "level2", 12)
            ?? throw new Xunit.Sdk.XunitException("mission 12 did not stand");
        // Its run expression waits on a mission variable the level's story sets; here the test starts and holds it.
        Igi2AnimTask animation = level.LevelTasks().OfType<Igi2AnimTask>().Single(t => t.Id == 4039);
        Igi2TrainTask train = level.LevelTasks().OfType<Igi2TrainTask>().Single(t => t.Id == animation.TargetId);
        animation.RunExpression = string.Empty;
        animation.InitialRun = false;
        for (int i = 0; i < 30; i++)
        {
            level.Tick(RetailIgi2Mission1.Idle with { BreakCutscene = true });
        }

        // Dropped onto the roof of the second car while the train stands.
        Igi2TrainTask car = train.Rake[Math.Min(1, train.Rake.Count - 1)];
        level.Human.PopPositionDroppingGround(car.CurrentPosition + new Vector3d(0, 0, 20000));
        int landed = -1;
        for (int i = 0; i < 90 && landed < 0; i++)
        {
            level.Tick(RetailIgi2Mission1.Idle with { BreakCutscene = true });
            landed = car.Carries(level.Human.GroundCollider) ? i : -1;
        }

        Assert.True(landed >= 0, $"never landed on the car; stands {level.Human.Position}, car at {car.CurrentPosition}");

        // Then the train sets off with the player on it.
        Vector3d start = car.CurrentPosition;
        Vector3d onCar = level.Human.Position - car.CurrentPosition;
        animation.InitialRun = true;
        double strayed = 0;
        for (int i = 0; i < 240; i++)
        {
            level.Tick(RetailIgi2Mission1.Idle with { BreakCutscene = true });
            Vector3d place = level.Human.Position - car.CurrentPosition;
            Assert.True(
                car.Carries(level.Human.GroundCollider),
                $"tick {i}: off the car; stands {level.Human.Position}, car at {car.CurrentPosition}, place {place} was {onCar}");
            strayed = Math.Max(strayed, Math.Sqrt(((place.X - onCar.X) * (place.X - onCar.X)) + ((place.Y - onCar.Y) * (place.Y - onCar.Y))));
        }

        Assert.True((car.CurrentPosition - start).Length > 10000, $"the train hardly moved: {start} to {car.CurrentPosition}");
        Assert.True(strayed < 512, $"the player slid {strayed:F0} units along the car");
    }
}
