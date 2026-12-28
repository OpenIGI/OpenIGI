using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Level;
using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Tasks;
using OpenIGI.Engine.Time;
using OpenIGI.Engine.Vfs;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Game.Igi1.Tests;

public sealed class CabinetSearchTests
{
    [RequiresGameDataFact]
    public void CameraKeepsTheOpeningHeightReferenceAcrossTheSearch()
    {
        BoneAnimationSet set = BoneAnimationSet.Read(File.ReadAllBytes(GameData.Resolve("common/anims/000.iff")));
        SoldierView view = new(new HumanSoldierTask { BoneHierarchy = set.Skeleton.Id }, set);
        SoldierPlayerBody body = new(new SoldierSimulation(NullLogger.Instance)) { View = view };
        body.StartTraversalAnimation(view, 84, false, false, false, false);
        for (int tick = 0; tick < 50; tick++)
        {
            view.Tick();
        }

        double height = body.InteractionCameraFeet(default).Z;
        Assert.InRange(height, 120.0, 121.0);
        body.StartTraversalAnimation(view, 85, true, false, false, false);
        Assert.Equal(height, body.InteractionCameraFeet(default).Z, 2);
        body.StartTraversalAnimation(view, 83, false, false, false, false, blendSeconds: 0.2f);
        Assert.Equal(height, body.InteractionCameraFeet(default).Z, 2);
    }

    private static (WorldInteractionRegistry Interactions, WorldScene Scene) LoadMissionSix()
    {
        VirtualFileSystem files = new();
        files.RegisterDevice(new LocalFileDevice(GameData.RequireRoot()));
        ResourceRegistry resources = new(files);
        GameLoop loop = new(new ManualTimeSource());
        OpenIGI.Game.Flow.Igi1LevelTaskTypes.Register(loop.Types);
        LevelTask root = (LevelTask)loop.Tasks.New(loop.Tasks.Root, loop.Types.Get(EngineTaskTypes.Level));
        MissionRegistry missions = new();
        missions.Register(loop.Natives);
        missions.Scan(files, resources, loop.Natives);
        MagicObjectRegistry magic = new();
        magic.Register(loop.Natives);
        magic.Load(resources, loop.Natives);
        LoadedMission mission = new MissionLoader(missions, files, resources,
            new LevelLoader(root, loop.TaskCommands, loop.Natives, resources)).Load(6);
        new ConditionalContainerGate(loop.Variables).Prepare(root);
        WorldInteractionRegistry interactions = WorldInteractionRegistry.Build(root, mission, DoorRegistry.Build(root), loop.Variables);
        return (interactions, WorldScene.Build(mission, root, magic));
    }

    [RequiresGameDataFact]
    public void MissionSixSearchPlaysAllThreeClipsAndMovesOnlyTheDrawer()
    {
        (WorldInteractionRegistry interactions, WorldScene scene) = LoadMissionSix();
        WorldInteraction cabinet = interactions.Items.Single(i => i.Task.Id == 1500);
        WorldPlacement[] parts = [.. scene.Placements.Where(p => p.Owner == cabinet.Task)];
        WorldPlacement drawer = Assert.Single(parts, p => p.MagicTaskTypeName == "TASKTYPE_DRAWER");
        Igi1PlacementObjects objects = new(new MissionWorld { Interactions = interactions });
        Assert.True(objects.Claims(drawer));
        Assert.False(objects.Claims(Assert.Single(parts, p => !p.IsAttached)));

        double DrawnTravel(float blend = 1f)
        {
            Assert.True(objects.TryGetDrawTransform(drawer, blend, smooth: true, out Vector3d at, out _, out _, out _));
            Vector3d delta = drawer.Orientation.Transform((at - drawer.Position) * WorldScene.UnitsPerMetre);
            Assert.Equal(0.0, delta.X, 2);
            Assert.Equal(0.0, delta.Z, 2);
            return delta.Y;
        }

        BoneAnimationSet set = BoneAnimationSet.Read(File.ReadAllBytes(GameData.Resolve("common/anims/000.iff")));
        PlayerCamera player = new();
        player.UseInteractions(interactions);
        player.UseAnimations(set);
        Vector3d feet = cabinet.BodyPose(cabinet.Anchor).Position;
        void FaceDrawer()
        {
            player.Body.Position = feet;
            Vector3d aim = cabinet.Anchor - player.Body.Eye;
            player.Body.Yaw = (float)Math.Atan2(aim.X, aim.Y);
            player.Body.Pitch = (float)Math.Atan2(aim.Z, Math.Sqrt(aim.X * aim.X + aim.Y * aim.Y));
        }

        SimulatedLadderBody body = new(set);
        InteractionMotion motion = new();
        void HoldUse()
        {
            player.Tick(PlayerAction.Activate, terrain: null);
            Assert.Equal(31, player.InteractionLocomotionState);
            motion.Tick(player, body);
        }

        // Death during opening stops input. The drawer must reset without another player tick.
        FaceDrawer();
        for (int tick = 0; tick < 15; tick++)
        {
            HoldUse();
        }

        Assert.True(DrawnTravel() > 0.0);
        player.StopWeaponsForDeath();
        Assert.False(player.IsInWorldInteraction);
        Assert.False(cabinet.IsSearched);
        Assert.Equal(0.0, DrawnTravel(), 2);
        motion.Reset();
        player.ReviveWeapons();
        player.Tick(default(PlayerAction), terrain: null);

        // Release during the search loop. Both interpolation samples must snap shut on cancellation.
        FaceDrawer();
        for (int tick = 0; tick <= 50; tick++)
        {
            HoldUse();
        }

        Assert.Equal(85, body.Animation);
        Assert.Equal(1843.2, DrawnTravel(), 2);
        player.Tick(default(PlayerAction), terrain: null);
        motion.Reset();
        Assert.False(cabinet.IsSearched);
        Assert.Equal(0.0, DrawnTravel(0.5f), 2);

        // Tick zero mounts and advances the clip. State 31 compares the pre-increment counter
        // strictly against duration - 65, so the first closing sample is on duration - 63.
        FaceDrawer();
        int closeAt = cabinet.DurationTicks - 63;
        for (int tick = 0; tick < cabinet.DurationTicks; tick++)
        {
            HoldUse();
            int expected = tick < 50 ? 84 : tick < closeAt ? 85 : 83;
            Assert.Equal(expected, body.Animation);
            Assert.Equal(expected == 85, player.InteractionAnimationLoops);
            Assert.Equal(feet.Z, player.InteractionFeet.Z, 3);
            if (tick == 19)
            {
                Assert.Equal(506.61, (player.InteractionFeet - feet).Length, 2);
            }

            // Event 0 at frame 10 and event 1 at frame 31 take effect on the next cabinet update.
            double opening = Math.Clamp((tick - 9) * 153.6, 0, 1843.2);
            double closing = Math.Max(0, tick - closeAt - 30) * 102.4;
            Assert.Equal(Math.Max(0, opening - closing), DrawnTravel(), 2);
            if (tick == 10)
            {
                Assert.Equal(76.8, DrawnTravel(0.5f), 2);
            }
        }

        player.Tick(PlayerAction.Activate, terrain: null);
        Assert.False(player.IsInWorldInteraction);
        Assert.True(cabinet.IsSearched);
        Assert.Equal(0.0, DrawnTravel(), 2);
    }
}
