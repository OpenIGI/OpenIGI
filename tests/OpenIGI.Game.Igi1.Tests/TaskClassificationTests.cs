using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Audio;
using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Tasks;
using OpenIGI.Engine.Time;
using OpenIGI.Game.Flow;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Igi1.Computer;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using OpenIGI.Scripting.Runtime;
using Xunit;

namespace OpenIGI.Game.Igi1.Tests;

public sealed class TaskClassificationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Computer_preserves_the_authored_walk_and_exact_map_handlers(bool registered)
    {
        TaskTypeRegistry types = new();
        TaskTree tree = new(types);
        LevelTask root = (LevelTask)tree.New(null, types.Register<LevelTask>("Level"));
        var group = (ConditionalContainerTask)tree.New(root, types.Register<ConditionalContainerTask>("ConditionalContainer"));
        Assert.True(tree.TryBindId(90, group));
        if (registered)
        {
            // A mod can supply a replacement for a known type and also register the same class under a new name.
            types.RegisterDeclared<TerminalTask>("Door");
            types.RegisterDeclared<DoorTask>("ModDoor");
            Igi1LevelTaskTypes.RegisterFlow(types);
        }

        GameTask Place(string name, int id)
        {
            TaskType type = types.Declare(name, [new("Position", ScriptParamType.ObjectPos), new("Orientation", ScriptParamType.Real32x9)]);
            GameTask task = tree.New(group, type, new Dictionary<string, object?>
            {
                ["Position"] = new Vector3d(id, 20, 30),
                ["Orientation"] = new Vector3f(0, 0, 1.5f),
            });
            Assert.True(tree.TryBindId(id, task));
            return task;
        }

        GameTask holder = Place("AIStationaryGunHolder", 25);
        Place("Building", 20);
        GameTask door = Place("Door", 8);
        GameTask mod = Place("ModDoor", 9);
        Place("Terminal", 7);
        Place("Switch", 5);
        Place("Cabinet", 3);
        Place("Radio", 6);
        Place("GenericTBA", 15);
        Place("PlaceExplosiveTBA", 17);
        Place("GenericPickup", 22);
        Place("AmmoPickup", 24);
        GameTask second = Place("AIStationaryGunHolder", 2);
        Place("terminal", 40);
        Place("Fence", 41);
        Place("SCameraControl", 42);
        GameTask plane = Place("Plane", 10);
        GameTask car = Place("Car", 11);
        GameTask heli = Place("Heli", 12);
        GameTask train = Place("Train", 13);
        GameTask driver = Place("CarAI", 14);

        ScriptVarRegistry variables = new(new NativeRegistry());
        GenericPickupRegistry pickups = GenericPickupRegistry.Build(root, variables);
        MissionWorld world = new() { LevelRoot = root, GenericPickups = pickups };
        Igi1ComputerWorld computer = new(world, new Igi1MissionAudio(world, new SilentHost())) { Variables = variables };
        Assert.Equal([holder, second], computer.GunHolders().Select(h => h.Task));
        Assert.True(computer.CanFollow(plane));
        Assert.True(computer.CanFollow(car));
        Assert.True(computer.CanFollow(heli));
        Assert.False(computer.CanFollow(train));
        Assert.False(computer.CanFollow(driver));
        Assert.False(computer.CanFollow(holder));
        Assert.True(Igi1TaskTypes.RefusesMine(door));
        Assert.False(Igi1TaskTypes.RefusesMine(mod));

        List<ComputerObject> objects = [];
        computer.FindObjects(group.Id, objects);
        Assert.Equal([25, 20, 8, 7, 5, 3, 6, 15, 17, 22, 2], objects.Select(item => item.Task.Id));
        ComputerObject marker = Assert.Single(objects, item => item.Task == door);
        Assert.Equal(ComputerObjectKind.Terminal, marker.Kind);
        Assert.Equal(1.5f, marker.Yaw);
        Assert.True(pickups.Take(Assert.Single(pickups.Items, item => item.Task.Id == 22)));
        objects.Clear();
        computer.FindObjects(22, objects);
        Assert.Empty(objects);
        group.IsActive = false;
        computer.FindObjects(group.Id, objects);
        Assert.Empty(objects);
    }

    [Fact]
    public void A_raw_hilight_uses_the_script_spelling_and_rechecks_its_condition()
    {
        TaskTypeRegistry types = new();
        TaskTree tree = new(types);
        LevelTask root = (LevelTask)tree.New(null, types.Register<LevelTask>("Level"));
        tree.New(root, types.Declare("ComputerHighlight", []));
        TaskType marker = types.Declare("ComputerHilight", [new("TaskID", ScriptParamType.VarString), new("Hilight", ScriptParamType.VarString)]);
        GameTask task = tree.New(root, marker, new Dictionary<string, object?> { ["TaskID"] = "7-9", ["Hilight"] = "1" });
        MissionWorld world = new() { LevelRoot = root };
        Igi1ComputerWorld computer = new(world, new Igi1MissionAudio(world, new SilentHost())) { Variables = new(new NativeRegistry()) };
        ComputerHilight first = Assert.Single(computer.Hilights());
        Assert.Equal([7, 8, 9], first.Ids);
        Assert.True(first.IsOn);
        Assert.True(task.TrySetScriptValue("Hilight", "0"));
        Assert.False(Assert.Single(computer.Hilights()).IsOn);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Mine_contacts_and_pickup_identity_match_raw_scripts_and_registered_tasks(bool registered)
    {
        TaskTypeRegistry types = new();
        TaskTree tree = new(types);
        if (registered)
        {
            Igi1LevelTaskTypes.RegisterFlow(types);
            Assert.True(types.Get("GunPickup").Id < types.Get("AmmoPickup").Id);
        }

        GameTask Make(string name) => tree.New(tree.Root, types.Declare(name, []));
        foreach (string name in new[] { "Door", "Heli", "Missile", "Train", "Plane", "Car", "KnifeStab" })
        {
            Assert.True(Igi1TaskTypes.RefusesMine(Make(name)), name);
        }

        foreach (string name in new[] { "CarAI", "AIStationaryGunHolder", "door", "Building", "Glass", "ModCar" })
        {
            // Glass is checked separately against the contacted placement.
            Assert.False(Igi1TaskTypes.RefusesMine(Make(name)), name);
        }

        Assert.Equal(["GunPickup", "AmmoPickup"], PickupTask.TypeNames);
        Assert.True(PickupTask.IsAmmunition(Make("AmmoPickup")));
        Assert.False(PickupTask.IsAmmunition(Make("GunPickup")));
        Assert.False(PickupTask.IsAmmunition(Make("GenericPickup")));
        Assert.False(PickupTask.IsAmmunition(Make("ammopickup")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Shelter_checks_each_ancestor_and_only_excludes_the_original_character_and_vehicle_sets(bool registered)
    {
        TaskTypeRegistry types = new();
        TaskTree tree = new(types);
        var group = (ConditionalContainerTask)tree.New(tree.Root, types.Register<ConditionalContainerTask>("ConditionalContainer"));
        if (registered)
        {
            Igi1LevelTaskTypes.RegisterFlow(types);
            PlayerTaskTypes.RegisterAll(types);
            types.Register<CutSceneTask>("CutScene");
            types.RegisterDeclared<CarTask>("ModCar");
        }

        GameTask Make(string name, GameTask parent) =>
            tree.New(parent, types.TryGet(name, out TaskType? known) ? known : types.Declare(name, []));
        static bool Shelters(GameTask task) =>
            ShelterHeightField.IsStaticShelter(new WorldPlacement(default, default, default, null!, null!, task.Name, task));

        foreach (string name in new[] { "Car", "Heli", "Train", "Plane" })
        {
            Assert.True(Shelters(Make(name, tree.Root)), name);
            Assert.False(Shelters(Make("Attachment", Make(name, group))), name);
        }

        foreach (string name in new[] { "HumanPlayer", "HumanSoldier", "HumanSoldierFemale", "CutScene" })
        {
            Assert.False(Shelters(Make("Attachment", Make(name, tree.Root))), name);
        }

        foreach (string name in new[] { "HumanSoldierPistol", "HumanSoldierRPG", "ModCar", "CarAI", "AIStationaryGunHolder", "car" })
        {
            Assert.True(Shelters(Make(name, group)), name);
        }
    }

    private sealed class SilentHost : IMissionSoundHost
    {
        public GameLoop Game { get; } = new(new ManualTimeSource());
        public IOpenIgiLogger Logger => NullLogger.Instance;
        public bool IsRaining => false;
        public SoundSystem? SoundOutput => null;
    }
}
