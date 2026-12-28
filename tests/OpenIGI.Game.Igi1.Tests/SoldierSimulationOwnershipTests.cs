using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Level;
using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Tasks;
using OpenIGI.Engine.Time;
using OpenIGI.Engine.Vfs;
using OpenIGI.Formats.Ai;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.Player;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Game.Igi1.Tests;

public sealed class SoldierSimulationOwnershipTests
{
    [RequiresGameDataFact]
    public void ACustomColliderWorksWithoutAPresenterAndFallsBackToTheSimulationOnFailure()
    {
        (LoadedMission level, LevelTask root) = MissionFour();
        MissionWorld world = new();
        world.AdoptRoster(world.PrepareSoldiers(level, root, ground: null, cast: null, NullLogger.Instance));
        SoldierSimulation sim = Assert.IsType<SoldierSimulation>(world.Soldiers);
        Assert.True(sim.Animate(new Dictionary<int, GraphFile>(), levelRoot: root) > 0);
        IShootableBody first = sim.Bodies().First();
        SoldierAgent actor = sim.LoadedGroups.SelectMany(group => group.Roster.Agents)
            .Single(agent => ReferenceEquals(agent.View.Soldier, first.Task));
        Vector3d origin = actor.View.Position + new Vector3d(100_000, 0, 0);
        Vector3d end = origin + new Vector3d(10, 0, 0);
        Assert.False(first.TryMeet(origin, end, out _));
        HumanHit expected = new(end, 10, 1, 0, 0);
        int calls = 0;
        actor.RoundOverride = (Vector3d _, Vector3d _, out HumanHit hit) =>
        {
            calls++;
            hit = expected;
            return true;
        };
        Assert.True(first.TryMeet(origin, end, out HumanHit accepted));
        Assert.Equal(expected, accepted);
        sim.Rewound = true;
        Assert.False(first.TryMeet(origin, end, out _));
        Assert.Equal(1, calls);
        sim.Rewound = false;
        actor.RoundOverride = static (Vector3d _, Vector3d _, out HumanHit _) => throw new InvalidOperationException("Broken collider");
        Assert.False(first.TryMeet(origin, end, out _));
        Assert.Null(actor.RoundOverride);
        world.ReleaseWorld();
    }

    [RequiresGameDataFact]
    public void MissionOwnsTickHistoryAndShotBodiesWithoutAPresenter()
    {
        (LoadedMission level, LevelTask root) = MissionFour();
        MissionWorld world = new();
        world.AdoptRoster(world.PrepareSoldiers(level, root, ground: null, cast: null, NullLogger.Instance));
        SoldierSimulation sim = Assert.IsType<SoldierSimulation>(Assert.Single(world.Bodies.Sources));
        Assert.Same(world.Soldiers, sim);
        Assert.Null(sim.Effects);
        Assert.True(sim.Animate(new Dictionary<int, GraphFile>(), levelRoot: root) > 0);

        int completed = 0;
        sim.TickClosed += () => completed++;
        sim.TickStandalone(default);
        sim.EndTick();
        Assert.Equal(1, completed);
        Assert.Equal(1, sim.TicksRun);
        IShootableBody first = sim.Bodies().First();
        SoldierAgent actor = sim.LoadedGroups.SelectMany(group => group.Roster.Agents)
            .Single(agent => ReferenceEquals(agent.View.Soldier, first.Task));
        SoldierPoseHistory history = actor.History;
        Assert.True(history.HasTick);
        Assert.NotNull(history.Pose);

        // Aiming at the midpoint of a wide stride must work even when no frame was drawn.
        Vector3d current = history.Position;
        history.Capture(current + new Vector3d(8, 0, 0), history.Orientation, history.Pose);
        history.Capture(current, history.Orientation, history.Pose);
        world.ShotViewBlend = 0.5f;
        Vector3d halfway = history.Sample(0.5f).Where * WorldScene.UnitsPerMetre;
        Vector3d span = new(0, 3 * WorldScene.UnitsPerMetre, 0);
        Vector3d point = Enumerable.Range(-12, 25)
            .Select(z => halfway + new Vector3d(0, 0, z * 320))
            .First(at => first.TryMeet(at - span, at + span, out _));
        world.ShotViewBlend = null;
        Assert.False(first.TryMeet(point - span, point + span, out _));

        world.ReleaseWorld();
        Assert.Empty(world.Bodies.Sources);
        Assert.Empty(sim.LoadedGroups);
        Assert.Throws<ObjectDisposedException>(() => sim.BeginTick(static () => default));
    }

    [RequiresGameDataFact]
    public void PlayerAndPartnerClipsAdvanceAndReleaseWithoutAPresenter()
    {
        (LoadedMission level, LevelTask root) = MissionFour();
        MissionWorld world = new();
        world.AdoptRoster(world.PrepareSoldiers(level, root, ground: null, cast: null, NullLogger.Instance));
        SoldierSimulation sim = Assert.IsType<SoldierSimulation>(world.Soldiers);
        HumanPlayerTask player = root.Descendants().OfType<HumanPlayerTask>().First();
        Assert.True(level.TryGetAnimationSet(0, out BoneAnimationSet? set));
        Assert.NotNull(set);
        Assert.True(world.LoadPlayerBody(level, player.Model, set, player.Position, player.Gamma));
        ILadderBody body = sim.PlayerBodyState;
        body.StartLadderClip(168, loops: true);
        body.AdvanceLadderClip(player.Gamma, out _, out _, out _);
        body.PlaceClimbing(player.Position, player.Gamma);
        Assert.True(sim.IsPlayerBodyClimbing);
        Assert.NotNull(sim.PlayerLadderClipTime);
        Assert.Equal(player.Position, sim.PlayerBodyView!.Position);
        Assert.True(sim.TryCastPlayerBody(player.Position, player.Position + new Vector3d(100, 0, 0), player.Position, 0, out _));

        object key = new();
        PartnerBody partner = new(key, player.Position, player.Gamma, 168, true, default, ClipTime: 0.1f);
        sim.FollowPartnerBodies([partner]);
        SoldierPlayerBody other = Assert.IsType<SoldierPlayerBody>(sim.BodyOf(key));
        Assert.True(other.Climbing);
        Assert.NotSame(sim.PlayerBodyState, other);
        sim.FollowPartnerBodies([partner with { Dead = true }]);
        Assert.True(other.IsActive);
        sim.FollowPartnerBodies([partner]);
        Assert.False(other.IsActive);
        sim.FollowPartnerBodies([]);
        Assert.Null(sim.BodyOf(key));
        Assert.True(sim.IsPlayerBodyClimbing);
        world.ReleaseWorld();
        Assert.Null(sim.PlayerBodyView);
    }

    private static (LoadedMission, LevelTask) MissionFour()
    {
        VirtualFileSystem files = new();
        files.RegisterDevice(new LocalFileDevice(GameData.RequireRoot()));
        ResourceRegistry resources = new(files);
        GameLoop loop = new(new ManualTimeSource());
        PlayerTaskTypes.RegisterAll(loop.Types);
        AiTaskTypes.RegisterAll(loop.Types);
        loop.Types.Register<CutSceneTask>(CutSceneTask.TypeName);
        Game.Flow.Igi1LevelTaskTypes.Register(loop.Types);
        Igi1TaskTypes.Register(loop.Types);
        LevelTask root = (LevelTask)loop.Tasks.New(loop.Tasks.Root, loop.Types.Get(EngineTaskTypes.Level));
        MissionRegistry missions = new();
        missions.Register(loop.Natives);
        missions.Scan(files, resources, loop.Natives);
        LoadedMission level = new MissionLoader(missions, files, resources,
            new LevelLoader(root, loop.TaskCommands, loop.Natives, resources)).Load(4);
        return (level, root);
    }
}
