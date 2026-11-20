using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Level;
using OpenIGI.Game.MapLogic;
using OpenIGI.Scripting.Expressions;
using Xunit;

namespace OpenIGI.Game.Tests.MapLogic;

/// <summary>Map logic run over small levels: what fires what, when, and what it does to the bodies in it.</summary>
public sealed class MapLogicTests
{
    private const double UnitsPerMetre = 100;

    [Fact]
    public void Outputs_read_and_write_back_the_same()
    {
        const string Text = "OnTrigger > mousetrap.Use; OnPressed > sinkflow.Toggle @ 10; OnBreak > door.Open(fast) @ 0.5 x 2";
        IReadOnlyList<MapOutput> outputs = MapOutput.ParseAll(Text);

        Assert.Equal(3, outputs.Count);
        Assert.Equal(new MapOutput("OnTrigger", "mousetrap", "Use"), outputs[0]);
        Assert.Equal(new MapOutput("OnPressed", "sinkflow", "Toggle", "", 10), outputs[1]);
        Assert.Equal(new MapOutput("OnBreak", "door", "Open", "fast", 0.5, 2), outputs[2]);
        Assert.Equal(Text, MapOutput.FormatAll(outputs));
    }

    [Fact]
    public void Stepping_into_the_trap_snaps_it_shut_over_the_body_which_it_hurts_and_turns_back_from()
    {
        // As the original's doors: a door with a wait that meets a body hurts it by its dmg and turns back.
        Level level = Trap(out MapMoverTask trap);
        level.World.Bodies.Add(new MapBody(7, new Vector3d(0, 0, 0), 180, 20, new Vector3d(0, 0, 170), new Vector3d(1, 0, 0), true, false));
        level.World.Touching.Add((trap, 7));
        level.Ticks(3);
        Assert.Equal([(7, 99f)], level.World.Hurt);

        // Turned back before it got far; shut again within a few ticks.
        level.Ticks(10);
        Assert.Equal(0, trap.Phase);
        Assert.False(trap.IsMoving);
    }

    [Fact]
    public void Stepping_into_the_trap_snaps_it_shut_and_it_opens_again_after_its_wait()
    {
        // de_rats: a floor trigger fires the trap, a door turning 180 degrees about X at 500 a second, back after four seconds.
        Level level = Trap(out MapMoverTask trap);
        level.Ticks(5);
        Assert.Equal(0, trap.Phase);

        level.World.Bodies.Add(new MapBody(7, new Vector3d(0, 0, 0), 180, 20, new Vector3d(0, 0, 170), new Vector3d(1, 0, 0), true, false));
        level.Ticks(1);
        Assert.True(trap.IsMoving);

        level.Ticks(12);
        Assert.Equal(1, trap.Phase);
        Assert.Empty(level.World.Hurt);
        (_, Matrix3f shut) = trap.Pose();
        Assert.True(Vector3d.Distance(shut.Transposed().Transform(new Vector3d(0, 1, 0)), new Vector3d(0, -1, 0)) < 1e-4, "turned half round about X");

        // It waits four seconds open, then swings back.
        level.Ticks(115);
        Assert.Equal(1, trap.Phase);
        level.Ticks(20);
        Assert.Equal(0, trap.Phase);
    }

    [Fact]
    public void A_door_that_begins_open_rests_open_and_opening_sends_it_the_other_way()
    {
        Level level = new();
        MapMoverTask door = (MapMoverTask)level.Add(
            MapLogicTypes.Mover, ("Name", "door"), ("Kind", (int)MapMoverKind.Slide), ("Axis", new Vector3f(0, 0, 1)), ("Distance", 100f), ("Speed", 100f), ("Wait", 1f), ("Start open", true));
        level.Start();
        Assert.Equal(1, door.Phase);

        door.Receive("Use", string.Empty, -1);
        level.Ticks(40);
        Assert.Equal(0, door.Phase);
        level.Ticks(70);
        Assert.Equal(1, door.Phase);
    }

    [Fact]
    public void A_standing_body_facing_a_tall_ladder_mounts_it_without_jumping()
    {
        // A 4 m ladder whose task stands at its middle (2 m, above the eye), as a map's ladder volume does; a body 0.6 m out, eye at 1.6 m.
        const float U = (float)OpenIGI.Game.World.WorldScene.UnitsPerMetre;
        Level level = new();
        MapLadderTask ladder = (MapLadderTask)level.Add(
            MapLogicTypes.Ladder,
            ("Position", new Vector3d(0, 0, 2 * U)),
            ("Foot", new Vector3f(0, 0, -2f * U)),
            ("Head", new Vector3f(0, 0, 2f * U)));

        OpenIGI.Game.World.LadderPlacement placement = ladder.Placement();
        Assert.True(placement.CanActivate(new Vector3d(0, 0.6 * U, 1.6 * U), MathF.PI, out bool atTop));
        Assert.False(atTop);
    }

    private static Level Trap(out MapMoverTask trap)
    {
        Level level = new();
        level.Add(MapLogicTypes.Trigger, ("Name", "plate"), ("Outputs", "OnTrigger > mousetrap.Use"), ("Volume", "-50 -50 0 50 50 20"), ("Wait", 6f));
        trap = (MapMoverTask)level.Add(
            MapLogicTypes.Mover,
            ("Name", "mousetrap"),
            ("Kind", (int)MapMoverKind.Swing),
            ("Axis", new Vector3f(1, 0, 0)),
            ("Distance", 180f),
            ("Speed", 500f),
            ("Wait", 4f),
            ("Crush damage", 99f));
        level.Start();
        return level;
    }

    [Fact]
    public void A_relay_switches_the_blade_and_the_drain_on_now_and_off_ten_seconds_later()
    {
        // de_rats: the disposal button fires relays that start the blade and the drain's push, and stop both ten seconds on.
        Level level = new();
        MapButtonTask button = (MapButtonTask)level.Add(
            MapLogicTypes.Button,
            ("Name", "disposal_button"),
            ("Outputs", "OnPressed > trigger_disposal.Use"),
            ("Volume", "-10 -10 -10 10 10 10"),
            ("Pressed by", (int)MapPress.Touch),
            ("Wait", 11f));
        level.Add(MapLogicTypes.Relay, ("Name", "trigger_disposal"), ("Outputs", "OnTrigger > garbage_disposal.Use; OnTrigger > sinkflow.Use @ 1; OnTrigger > garbage_disposal.Use @ 10; OnTrigger > sinkflow.Use @ 10"));
        MapMoverTask blade = (MapMoverTask)level.Add(MapLogicTypes.Mover, ("Name", "garbage_disposal"), ("Kind", (int)MapMoverKind.Spin), ("Speed", 900f), ("Spin-up time", 0.5f));
        MapPushTask drain = (MapPushTask)level.Add(MapLogicTypes.Push, ("Name", "sinkflow"), ("Enabled", false), ("Volume", "-500 -500 -500 500 500 500"), ("Velocity", new Vector3f(0, 0, -400)));
        level.Start();

        level.World.Bodies.Add(new MapBody(1, Vector3d.Zero, 180, 20, new Vector3d(0, 0, 170), new Vector3d(1, 0, 0), true, false));
        // Pressed this tick; the relay's word reaches the blade at the tick's end, and it turns from the next.
        level.Ticks(2);
        Assert.True(button.IsIn);
        Assert.True(blade.IsMoving);
        Assert.False(drain.IsEnabled);

        level.Ticks(30);
        Assert.True(drain.IsEnabled);
        level.Ticks(1);
        Assert.NotEmpty(level.World.Pushes);

        level.Ticks(299);
        Assert.False(drain.IsEnabled);
        level.Ticks(20);
        Assert.False(blade.IsMoving);
    }

    [Fact]
    public void A_hurt_volume_takes_its_rate_a_second_from_every_body_in_it_while_it_is_on()
    {
        Level level = new();
        MapHurtTask cold = (MapHurtTask)level.Add(MapLogicTypes.Hurt, ("Name", "freezer"), ("Volume", "0 0 0 100 100 100"), ("Damage per second", 6f), ("Kind", (int)MapDamageKind.Freeze));
        level.Start();
        level.World.Bodies.Add(new MapBody(3, new Vector3d(50, 50, 0), 180, 20, default, new Vector3d(1, 0, 0), true, false));
        level.World.Bodies.Add(new MapBody(4, new Vector3d(500, 50, 0), 180, 20, default, new Vector3d(1, 0, 0), true, false));

        level.Ticks(31);
        Assert.All(level.World.Hurt, d => Assert.Equal(3, d.Body));
        // Thirty-one ticks are thirty of 33 ms after the first: 0.99 s.
        Assert.InRange(level.World.Hurt.Sum(static d => d.Amount), 5.9f, 6.0f);

        cold.Receive("Use", string.Empty, -1);
        int before = level.World.Hurt.Count;
        level.Ticks(10);
        Assert.Equal(before, level.World.Hurt.Count);
    }

    [Fact]
    public void A_button_is_pressed_by_a_body_looking_at_it_within_reach_and_using()
    {
        Level level = new();
        MapButtonTask button = (MapButtonTask)level.Add(
            MapLogicTypes.Button, ("Name", "freezer_button"), ("Position", new Vector3d(200, 0, 150)), ("Volume", "-5 -10 -10 5 10 10"), ("Outputs", "OnPressed > freezer_door.Open"));
        MapMoverTask door = (MapMoverTask)level.Add(MapLogicTypes.Mover, ("Name", "freezer_door"), ("Kind", (int)MapMoverKind.Slide), ("Axis", new Vector3f(0, 0, 1)), ("Distance", 100f), ("Speed", 100f));
        level.Start();

        // Looking at it from too far, then from close by without using, then using.
        level.World.Bodies.Add(new MapBody(1, new Vector3d(-200, 0, 0), 180, 20, new Vector3d(-200, 0, 150), new Vector3d(1, 0, 0), true, true));
        level.Ticks(1);
        Assert.False(button.IsIn);
        level.World.Bodies[0] = level.World.Bodies[0] with { Eye = new Vector3d(100, 0, 150), Feet = new Vector3d(100, 0, 0), IsUsing = false };
        level.Ticks(1);
        Assert.False(button.IsIn);
        level.World.Bodies[0] = level.World.Bodies[0] with { IsUsing = true };
        level.Ticks(1);
        Assert.True(button.IsIn);
        level.Ticks(40);
        Assert.Equal(1, door.Phase);
        Assert.True(Vector3d.Distance(door.Pose().Position, new Vector3d(0, 0, 100)) < 1e-6);
    }

    [Fact]
    public void A_breakable_breaks_at_nought_shatters_as_glass_and_comes_back_when_the_level_starts_again()
    {
        Level level = new();
        MapBreakableTask pane = (MapBreakableTask)level.Add(MapLogicTypes.Breakable, ("Name", "window"), ("Health", 10f), ("Material", (int)MapMaterial.Glass), ("Outputs", "OnBreak > alarm.Use"));
        MapRelayTask alarm = (MapRelayTask)level.Add(MapLogicTypes.Relay, ("Name", "alarm"), ("Outputs", "OnTrigger > nothing.Use"));
        level.Start();

        pane.TakeDamage(4, 1);
        Assert.False(pane.IsBroken);
        pane.TakeDamage(6, 1);
        Assert.True(pane.IsBroken);
        Assert.Equal([(pane, true)], level.World.Removed);
        level.Ticks(1);

        level.Logic.Reset();
        Assert.False(pane.IsBroken);
        Assert.Equal([pane], level.World.Restored);
        Assert.False(alarm.IsKilled);
    }

    [Fact]
    public void A_breakable_takes_rounds_whole_a_knifes_blow_twice_or_outright_when_flagged_and_a_blast_by_its_distance()
    {
        Level level = new();
        MapBreakableTask vent = (MapBreakableTask)level.Add(MapLogicTypes.Breakable, ("Name", "vent"), ("Health", 40f), ("Material", (int)MapMaterial.Metal));
        MapBreakableTask crate = (MapBreakableTask)level.Add(MapLogicTypes.Breakable, ("Name", "crate"), ("Health", 500f), ("Material", (int)MapMaterial.Wood), ("Breaks at a blow", true));
        MapBreakableTask far = (MapBreakableTask)level.Add(MapLogicTypes.Breakable, ("Name", "far"), ("Health", 30f), ("Material", (int)MapMaterial.Wood), ("Position", new Vector3d(1000, 0, 0)));
        MapBreakableTask pane = (MapBreakableTask)level.Add(MapLogicTypes.Breakable, ("Name", "pane"), ("Health", 1f), ("Material", (int)MapMaterial.UnbreakableGlass));
        level.Start();

        vent.TakeDamage(15, 0);
        Assert.Equal(25, vent.HealthLeft, 4);
        vent.TakeDamage(12, 0, MapHit.Blow);
        Assert.Equal(1, vent.HealthLeft, 4);
        vent.TakeDamage(1, 0);
        Assert.True(vent.IsBroken);

        // A guard's knife is a blow like any other; only a body's knife breaks the flagged crate outright.
        crate.TakeDamage(10, -1, MapHit.Blow);
        Assert.Equal(480, crate.HealthLeft, 4);
        crate.TakeDamage(10, 0, MapHit.Blow);
        Assert.True(crate.IsBroken);

        // Beyond a blast's reach nothing arrives; at its heart all of it does.
        far.ExplosionHit(new Weapons.ExplosionHit(Vector3d.Zero, -1, 1f, 100f, 100f, null, null));
        Assert.Equal(30, far.HealthLeft, 4);
        far.ExplosionHit(new Weapons.ExplosionHit(far.Position, -1, 1f, 100f, 100f, null, null));
        Assert.True(far.IsBroken);

        pane.TakeDamage(100, 0);
        Assert.False(pane.IsBroken);
    }

    [Fact]
    public void An_output_sent_a_limited_number_of_times_stops_after_them_and_a_once_trigger_fires_once()
    {
        Level level = new();
        level.Add(MapLogicTypes.Trigger, ("Name", "once"), ("Volume", "-50 -50 0 50 50 50"), ("Wait", -1f), ("Outputs", "OnTrigger > counter.Use"));
        level.Add(MapLogicTypes.Trigger, ("Name", "twice"), ("Volume", "-50 -50 0 50 50 50"), ("Wait", 0f), ("Outputs", "OnTrigger > counter.Use x 2"));
        CountingTask counter = (CountingTask)level.Add(CountingTask.TypeName, ("Name", "counter"));
        level.Start();

        level.World.Bodies.Add(new MapBody(1, Vector3d.Zero, 180, 20, default, new Vector3d(1, 0, 0), true, false));
        level.Ticks(20);
        Assert.Equal(3, counter.Uses);
    }

    // A level of map logic over a fake world, ticked as a title's level is.
    private sealed class Level
    {
        private readonly TaskTypeRegistry _types = new();
        private readonly TaskTree _tree;
        private readonly Run _run;

        public Level()
        {
            MapLogicTypes.Register(_types);
            _types.RegisterDeclared<CountingTask>(CountingTask.TypeName);
            _types.Declare(CountingTask.TypeName, MapLogicTypes.Parameters[MapLogicTypes.Relay]);
            foreach ((string type, IReadOnlyList<TaskParameter> parameters) in MapLogicTypes.Parameters)
            {
                _types.Declare(type, parameters);
            }

            _tree = new TaskTree(_types);
            _run = new Run(_tree.Root);
            Logic = new MapLogicLevel(World);
        }

        public FakeWorld World { get; } = new();

        public MapLogicLevel Logic { get; }

        public MapTask Add(string type, params (string Name, object Value)[] values)
        {
            Dictionary<string, object?> named = values.ToDictionary(static v => v.Name, static v => (object?)v.Value);
            named.TryAdd(MapLogicTypes.PositionParameter, Vector3d.Zero);
            MapTask task = (MapTask)_tree.New(_tree.Root, _types.Get(type), named);
            return task;
        }

        public void Start()
        {
            foreach (MapTask task in _tree.Root.Children.OfType<MapTask>().Where(t => t.Logic is null))
            {
                Logic.Join(task);
            }
        }

        public void Ticks(int count)
        {
            for (int i = 0; i < count; i++)
            {
                _run.Tick();
            }
        }
    }

    private sealed class Run(GameTask root) : LevelRun(root)
    {
        public void Tick()
        {
            Run(Root);
            CountTick();
        }

        public override LevelExpression Compile(string? source, GameTask owner) => throw new NotSupportedException();

        public override double Evaluate(LevelExpression expression) => throw new NotSupportedException();

        public override double EvaluateLine(string source) => throw new NotSupportedException();

        protected override void RunUntyped(GameTask task) => RunChildren(task);
    }

    // A task that counts the inputs that reach it.
    private sealed class CountingTask : MapTask
    {
        public const string TypeName = "TestCounter";

        public int Uses { get; private set; }

        protected override void Advance(MapLogicLevel logic)
        {
        }

        protected override bool OnInput(string input, string parameter, int activator)
        {
            Uses++;
            return true;
        }
    }

    private sealed class FakeWorld : IMapWorld
    {
        public double UnitsPerMetre => MapLogicTests.UnitsPerMetre;

        public List<MapBody> Bodies { get; } = [];

        IReadOnlyList<MapBody> IMapWorld.Bodies => Bodies;

        public List<(int Body, float Amount)> Hurt { get; } = [];

        public List<(int Body, Vector3d Velocity)> Pushes { get; } = [];

        public List<(GameTask Owner, int Body)> Touching { get; } = [];

        public List<(GameTask Owner, bool Shatters)> Removed { get; } = [];

        public List<GameTask> Restored { get; } = [];

        public void BeginTick()
        {
        }

        public void Damage(int body, float amount, MapDamageKind kind) => Hurt.Add((body, amount));

        public void Push(int body, Vector3d velocity) => Pushes.Add((body, velocity));

        public bool Touches(GameTask owner, MapBody body) => Touching.Contains((owner, body.Id));

        public void Move(GameTask owner, Vector3d position, Matrix3f orientation)
        {
        }

        public void Remove(GameTask owner, bool shatters) => Removed.Add((owner, shatters));

        public void Restore(GameTask owner) => Restored.Add(owner);
    }
}
