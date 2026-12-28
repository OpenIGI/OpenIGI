using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Tasks;
using OpenIGI.Engine.Vfs;
using OpenIGI.Formats;
using OpenIGI.Formats.Ilff;
using OpenIGI.Formats.World;
using OpenIGI.Game.Physics;
using OpenIGI.Game.Saves;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;
using OpenIGI.Presentation.Igi1.World;
using OpenIGI.Rendering.Headless;
using Xunit;

namespace OpenIGI.Game.Tests;

[Collection(ExperienceSettings.Name)]
public sealed class GunPickupModelTests
{
    private readonly ResourceRegistry _resources;
    private readonly GunPickupRegistry _drops = GunPickupRegistry.Empty(new AmmoTypeRegistry());
    private int _lookups;
    private readonly MagicObjectRegistry _magic = new();
    private readonly LoadedMission _mission;
    private readonly WeaponType _weapon = new() { WeaponId = 5, Index = 4, GunModel = "rifle" };
    private readonly Vector3d _start = new(100, 200, 8200);
    private readonly Vector3d _speed = new(45, 70, 130);

    public GunPickupModelTests()
    {
        VirtualFileSystem files = new();
        files.RegisterDevice(new MemoryFileDevice());
        _resources = new ResourceRegistry(files);
        Vector3f[] points = [new(-800, -70, -100), new(700, -60, -100), new(0, 90, -100), new(0, 0, 200)];
        byte[] model = MefWriter.Write(new MefModelSource
        {
            Format = MefMeshFormat.Diffuse,
            Vertices = [.. points.Select(static p => new MefVertex(p, Vector3f.UnitZ, 0, 0, 0, 0))],
            Runs = [new MefDrawRun(0, 0, 4, new ushort[] { 0, 2, 1, 0, 1, 3, 1, 2, 3, 2, 0, 3 })],
        });
        _resources.Register("LOCAL:level/level.mtp", MtpWriter.Write(MtpContents.ForModels([("rifle", [0])], ["metal"])));
        _resources.Register("LOCAL:level/models/level.res", IresWriter.Write([new("LOCAL:models/rifle.mef", IresEntryKind.Body, model)]));
        LoadedPack pack = LoadedPack.Open("LOCAL:level/", "level", _resources, profile: AssetFormatProfile.Igi1);
        MissionDescriptor level = new(1, "level", "", "", 0, "level", "level", "level", "level", "level", "");
        _mission = new LoadedMission(level, pack, pack, []);
        _drops.UseWeaponModels((string name, out MefModel? model) =>
        {
            _lookups++;
            return _mission.TryGetModel(name, out model);
        }, _magic);
    }

    [Fact]
    public void Drops_have_a_shape_before_publication_and_keep_their_flight_when_views_are_replaced()
    {
        bool previous = Igi1GameplayCVars.RealisticDrops.Value;
        Igi1GameplayCVars.RealisticDrops.Value = true;
        try
        {
            _drops.Spawned += _ => Assert.True(_lookups > 0);
            GunPickup unseen = _drops.Spawn(_start, Matrix3f.Identity, _weapon, _speed);
            int first = _lookups;
            GunPickup early = _drops.Spawn(_start, Matrix3f.Identity, _weapon, _speed);
            GunPickup late = _drops.Throw(_start, Matrix3f.Identity, _weapon, _speed, rounds: 3);
            Assert.Equal(first, _lookups);

            using RecordingGraphicsDevice device = new();
            using (GunPickupRenderer view = new(device, _resources, _magic))
            {
                view.Add(_mission, early);
                Step(view);
                Step(view);
            }

            Assert.NotEqual(Matrix3f.Identity, unseen.Orientation);
            using GunPickupRenderer replacement = new(device, _resources, _magic);
            replacement.Load(_mission, [late, early]);
            Step(replacement);
            replacement.Remove(early);
            replacement.Add(_mission, early);
            Step(replacement);

            void Step(GunPickupRenderer view)
            {
                view.BeginFrame(0.8f, smooth: true);
                view.BeginFrame(0.1f, smooth: true);
                _drops.Tick(RagdollWorld.Empty);
                Assert.Equal(unseen.Position, early.Position);
                Assert.Equal(unseen.Position, late.Position);
                Assert.Equal(unseen.Orientation, early.Orientation);
                Assert.Equal(unseen.Orientation, late.Orientation);
            }
        }
        finally
        {
            Igi1GameplayCVars.RealisticDrops.Value = previous;
        }
    }

    [Fact]
    public void Vanilla_drops_skip_the_model_but_throws_keep_their_hull_across_save_and_load()
    {
        bool previous = Igi1GameplayCVars.RealisticDrops.Value;
        Igi1GameplayCVars.RealisticDrops.Value = false;
        try
        {
            TaskTree tree = new(new TaskTypeRegistry());
            GunPickup fallen = _drops.Spawn(_start, Matrix3f.Identity, _weapon, _speed);
            Assert.Equal(0, _lookups);
            fallen.IsCollected = true;
            int gathers = 0;
            RagdollWorld world = new() { Triangles = (_, _, _) => gathers++ };
            GunPickup thrown = _drops.Throw(_start, Matrix3f.Identity, _weapon, _speed, rounds: 7);
            _drops.Tick(world);
            Assert.True(gathers > 0);
            Assert.True(thrown.IsMoving);

            SaveContext save = new() { Version = 1, Sections = [_drops.SaveSection(i => i == _weapon.Index ? _weapon : null)] };
            string script = Assert.IsType<string>(SaveScript.Create(tree.Root, save.Info(1, 1), save));
            Assert.True(SaveScript.Load(script, tree.Root, save).IsValid);
            GunPickup restored = Assert.Single(_drops.Items);
            Assert.False(restored.IsDynamic);
            Assert.Equal(7, restored.Rounds);
            Assert.InRange(Vector3d.Distance(thrown.Position, restored.Position), 0, 0.01);
            int before = gathers;
            _drops.Tick(world);
            Assert.Equal(before, gathers);
            _drops.Throw(_start, Matrix3f.Identity, _weapon, _speed, rounds: 5);
            _drops.Tick(world);
            Assert.True(gathers > before);
        }
        finally
        {
            Igi1GameplayCVars.RealisticDrops.Value = previous;
        }
    }
}
