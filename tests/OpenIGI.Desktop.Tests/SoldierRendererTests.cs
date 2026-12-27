using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Level;
using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Tasks;
using OpenIGI.Engine.Time;
using OpenIGI.Engine.Vfs;
using OpenIGI.Formats.Ai;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using OpenIGI.Presentation.Igi1;
using OpenIGI.Rendering;
using OpenIGI.TestSupport;
using Xunit;
using OpenIGI.Rendering.Headless;

namespace OpenIGI.Desktop.Tests;

public sealed class SoldierRendererTests
{
    [RequiresGameDataTheory]
    [InlineData("009_01_1", "009_09_1_argb8888", true)]
    [InlineData("014_01_1", "009_09_1_argb8888", true)]
    [InlineData("014_02_1", "009_09_1_argb8888", true)]
    [InlineData("015_01_1", "000_11_1_argb8888", false)]
    public void SunglassesDrawOpaqueWhileAnyasHeadsetKeepsItsCutouts(string model, string texture, bool lenses)
    {
        (_, ResourceRegistry resources, LoadedMission mission, LevelTask root) = LoadRetailMission(6);
        using RecordingGraphicsDevice device = new();
        using SoldierRenderer renderer = new(device, resources);
        renderer.Load(mission, root);
        renderer.ShowPreviewBody(mission, model, default, 0f);
        renderer.BeginFrame(1f, smooth: false);
        TextureHandle diffuse = renderer.Textures.Get(texture);
        Assert.True(diffuse.IsValid);

        renderer.DrawPreviewBody(Camera3D.Default, Matrix4f.Identity);

        Assert.Contains(device.MeshDraws, draw => draw.Diffuse == diffuse && draw.Blend == BlendMode.Opaque);
        if (lenses)
        {
            Assert.Equal([0, IGraphicsDevice.DefaultAlphaReference], device.AlphaReferences);
        }
        else
        {
            Assert.DoesNotContain((byte)0, device.AlphaReferences);
        }
    }

    [RequiresGameDataFact]
    public void TowerGlintRespondsToCoverBetweenTwoAiTicks()
    {
        (_, ResourceRegistry resources, LoadedMission mission, LevelTask root) = LoadRetailMission();
        using RecordingGraphicsDevice device = new();
        using SoldierRenderer renderer = new(device, resources);
        Assert.True(renderer.Load(mission, root) > 0);
        bool covered = false;
        WorldTraceRequest last = default;
        bool Trace(in WorldTraceRequest request, out WorldTraceHit hit)
        {
            last = request;
            hit = new WorldTraceHit(default, default, 4096, 0.2, Material: 3, WorldTraceHitKind.StaticObject);
            return covered;
        }

        SoldierSimulation sim = renderer.Simulation;
        Assert.True(sim.Animate(new Dictionary<int, GraphFile>(), Trace, levelRoot: root) > 0);
        var sniper = sim.SoldierViews.Single(view => view.Soldier.Id == 2000);
        Igi1HumanAi brain = sim.BrainOf(sniper)!;
        Vector3d eye = brain.Position + new Vector3d(0, 5 * WorldScene.UnitsPerMetre, Igi1HumanAi.DetectionMarkAboveFeet(false));
        for (int tick = 1; tick <= 60 && !brain.SeesPlayer; tick++)
        {
            brain.Tick(tick, eye, rootMotionThisTick: 0);
        }

        Assert.True(brain.SeesPlayer);
        Vector3d lens = brain.Position + new Vector3d(0, 1800, 6000);
        Assert.True(sim.ScopeGlintStrength(sniper, eye, lens) > 0);
        covered = true;
        Assert.Equal(0f, sim.ScopeGlintStrength(sniper, eye, lens));
        Assert.Equal(eye, last.Origin);
        Assert.Equal(lens, last.End);
        Assert.True(brain.SeesPlayer);
        covered = false;
        Assert.True(sim.ScopeGlintStrength(sniper, eye, lens) > 0);
    }

    [RequiresGameDataFact]
    public void LivingSoldiersRemainQueryTargetsBeforeHealthIsCreated()
    {
        (_, ResourceRegistry resources, LoadedMission mission, LevelTask levelRoot) =
            LoadRetailMission();
        RecordingGraphicsDevice device = new();
        using SoldierRenderer renderer = new(device, resources);

        Assert.True(renderer.Load(mission, levelRoot) > 0);
        Assert.True(renderer.Simulation.Animate(new Dictionary<int, GraphFile>()) > 0);

        IReadOnlyList<Vector3d> contacts = renderer.Simulation.MapContacts();
        Assert.NotEmpty(contacts);

        Vector3d center = contacts[0];
        Assert.True(renderer.Simulation.TryProximity(
            center,
            (float)(HumanHitTest.BodyRadiusInUnits * 2d),
            out HumanProximityTarget proximity));
        Assert.Equal(0d, proximity.Distance, precision: 5);

        Vector3d origin = new(
            center.X - (HumanHitTest.BodyRadiusInUnits * 2d),
            center.Y,
            center.Z + (HumanHitTest.BodyHeightInUnits * 0.5d));
        Vector3d end = new(
            center.X + (HumanHitTest.BodyRadiusInUnits * 2d),
            center.Y,
            center.Z + (HumanHitTest.BodyHeightInUnits * 0.5d));
        Assert.True(renderer.Simulation.TryIntersect(origin, end, out _));
    }

    private static (VirtualFileSystem FileSystem, ResourceRegistry Resources, LoadedMission Mission, LevelTask LevelRoot)
        LoadRetailMission(int missionNumber = 1)
    {
        VirtualFileSystem fileSystem = new();
        fileSystem.RegisterDevice(new LocalFileDevice(GameData.RequireRoot()));
        ResourceRegistry resources = new(fileSystem);
        GameLoop loop = new(new ManualTimeSource());

        PlayerTaskTypes.RegisterAll(loop.Types);
        OpenIGI.Game.Flow.Igi1LevelTaskTypes.Register(loop.Types);
        OpenIGI.Game.Igi1.Igi1TaskTypes.Register(loop.Types);

        LevelTask levelRoot = (LevelTask)loop.Tasks.New(loop.Tasks.Root, loop.Types.Get(EngineTaskTypes.Level));

        MissionRegistry missions = new();
        missions.Register(loop.Natives);
        missions.Scan(fileSystem, resources, loop.Natives);
        LevelLoader level = new(levelRoot, loop.TaskCommands, loop.Natives, resources);
        LoadedMission mission = new MissionLoader(missions, fileSystem, resources, level).Load(missionNumber);
        return (fileSystem, resources, mission, level.LevelRoot);
    }
}
