using OpenIGI.Engine.Tasks;

namespace OpenIGI.Game.MapLogic;

/// <summary>
/// The map-logic task types -- triggers, hurt and push volumes, buttons, relays, timers, movers, breakables, ladders and path
/// points -- and the one list of parameters each declares.
/// </summary>
/// <remarks>
/// <para>
/// A level declares a type's parameters before it spawns any (<c>Task_DeclareParameters</c>), so these lists are what a
/// mission writes and what each task reads, by name. They are kept here once: the importer declares a type from its list, and
/// the task's class names its parameters by the constants beside it.
/// </para>
/// <para>
/// Positions and volumes are in level units; a volume's boxes are relative to its task's position, so moving the task moves
/// them. Times are in seconds, speeds of things that slide in level units a second, of things that turn in degrees a second.
/// </para>
/// </remarks>
public static class MapLogicTypes
{
    /// <summary>A volume that fires its outputs when bodies enter it.</summary>
    public const string Trigger = "MapTrigger";

    /// <summary>A volume that hurts the bodies in it.</summary>
    public const string Hurt = "MapHurt";

    /// <summary>A volume that pushes the bodies in it.</summary>
    public const string Push = "MapPush";

    /// <summary>Something a body presses, by the use key or by touch.</summary>
    public const string Button = "MapButton";

    /// <summary>Passes what it is sent on to its outputs, each after its own delay.</summary>
    public const string Relay = "MapRelay";

    /// <summary>Fires its outputs again and again, at an interval.</summary>
    public const string Timer = "MapTimer";

    /// <summary>A model that slides, swings, spins or follows a path.</summary>
    public const string Mover = "MapMover";

    /// <summary>A model that breaks when hurt enough.</summary>
    public const string Breakable = "MapBreakable";

    /// <summary>A climb line bodies go up and down.</summary>
    public const string Ladder = "MapLadder";

    /// <summary>A point of a mover's path.</summary>
    public const string PathPoint = "MapPathPoint";

    /// <summary>The type that says the level is open to the sky, and lit by its sun though it has no ground of its own.</summary>
    public const string Sky = "MapSky";

    /// <summary>Where the task stands, in level units.</summary>
    public const string PositionParameter = "Position";

    /// <summary>How it is turned: three angles, as an object's.</summary>
    public const string OrientationParameter = "Orientation";

    /// <summary>The name other tasks' outputs send to.</summary>
    public const string NameParameter = "Name";

    /// <summary>What it sends, and when (<see cref="MapOutput"/>).</summary>
    public const string OutputsParameter = "Outputs";

    /// <summary>Whether it starts working.</summary>
    public const string EnabledParameter = "Enabled";

    /// <summary>Its boxes (<see cref="MapVolume"/>).</summary>
    public const string VolumeParameter = "Volume";

    /// <summary>The model it places.</summary>
    public const string ModelParameter = "Model";

    private static readonly TaskParameter[] Common =
    [
        new(PositionParameter, ScriptParamType.ObjectPos),
        new(OrientationParameter, ScriptParamType.Real32x3),
        new(NameParameter, ScriptParamType.VarString),
        new(OutputsParameter, ScriptParamType.VarString),
    ];

    /// <summary>Gets every type's parameters, by type name.</summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<TaskParameter>> Parameters { get; } = new Dictionary<string, IReadOnlyList<TaskParameter>>(StringComparer.Ordinal)
    {
        [Trigger] = With(Volume, Enabled, new("Wait", ScriptParamType.Real32), new("Activators", ScriptParamType.Int32)),
        [Hurt] = With(Volume, Enabled, new("Damage per second", ScriptParamType.Real32), new("Kind", ScriptParamType.Int32)),
        [Push] = With(Volume, Enabled, new("Velocity", ScriptParamType.Real32x3), new("Once", ScriptParamType.Bool8)),
        [Button] = With(
            Model,
            Volume,
            new("Wait", ScriptParamType.Real32),
            new("Toggle", ScriptParamType.Bool8),
            new("Pressed by", ScriptParamType.Int32),
            new("Locked", ScriptParamType.Bool8),
            new("Travel", ScriptParamType.Real32x3),
            new("Travel speed", ScriptParamType.Real32)),
        [Relay] = With(Enabled, new("Once", ScriptParamType.Bool8)),
        [Timer] = With(Enabled, new("Interval", ScriptParamType.Real32)),
        [Mover] = With(
            Model,
            new("Kind", ScriptParamType.Int32),
            new("Axis", ScriptParamType.Real32x3),
            new("Distance", ScriptParamType.Real32),
            new("Speed", ScriptParamType.Real32),
            new("Spin-up time", ScriptParamType.Real32),
            new("Wait", ScriptParamType.Real32),
            new("Start open", ScriptParamType.Bool8),
            new("Toggle", ScriptParamType.Bool8),
            new("Crush damage", ScriptParamType.Real32),
            new("Path", ScriptParamType.VarString)),
        [Breakable] = With(
            Model,
            new("Health", ScriptParamType.Real32),
            new("Material", ScriptParamType.Int32),
            new("Breaks at a blow", ScriptParamType.Bool8),
            new("Shard models", ScriptParamType.VarString),
            new("Shard kind", ScriptParamType.Int32),
            new("Directed", ScriptParamType.Bool8),
            new("Size", ScriptParamType.Real32x3),
            new("Middle", ScriptParamType.Real32x3),
            new("Break sounds", ScriptParamType.VarString),
            new("Landing sounds", ScriptParamType.VarString)),
        [Ladder] = With(new("Foot", ScriptParamType.Real32x3), new("Head", ScriptParamType.Real32x3), new("Width", ScriptParamType.Real32)),
        [PathPoint] = With(new("Next", ScriptParamType.VarString), new("Speed", ScriptParamType.Real32), new("Wait", ScriptParamType.Real32)),
        [Sky] = With(),
    };

    private static TaskParameter Volume => new(VolumeParameter, ScriptParamType.VarString);

    private static TaskParameter Enabled => new(EnabledParameter, ScriptParamType.Bool8);

    private static TaskParameter Model => new(ModelParameter, ScriptParamType.VarString);

    /// <summary>Registers the classes that make the types, keeping the parameters a level declares.</summary>
    /// <param name="types">The registry a level's tasks are made from.</param>
    public static void Register(TaskTypeRegistry types)
    {
        ArgumentNullException.ThrowIfNull(types);
        Add<MapTriggerTask>(types, Trigger);
        Add<MapHurtTask>(types, Hurt);
        Add<MapPushTask>(types, Push);
        Add<MapButtonTask>(types, Button);
        Add<MapRelayTask>(types, Relay);
        Add<MapTimerTask>(types, Timer);
        Add<MapMoverTask>(types, Mover);
        Add<MapBreakableTask>(types, Breakable);
        Add<MapLadderTask>(types, Ladder);
        Add<MapPathPointTask>(types, PathPoint);
        Add<MapSkyTask>(types, Sky);
    }

    /// <summary>Gets whether a type is one of these.</summary>
    /// <param name="typeName">The type's name.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    public static bool IsMapLogic(string typeName) => Parameters.ContainsKey(typeName);

    private static void Add<T>(TaskTypeRegistry types, string name)
        where T : MapTask, new()
    {
        if (!types.TryGet(name, out TaskType? existing) || existing.IsDeclarationOnly)
        {
            types.RegisterDeclared<T>(name);
        }
    }

    private static TaskParameter[] With(params TaskParameter[] own) => [.. Common, .. own];
}
