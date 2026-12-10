using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Level;
using OpenIGI.Game.World;

namespace OpenIGI.Game.MapLogic;

/// <summary>
/// A level's map logic: its tasks by name, what they have sent and not yet delivered, and where its movers stand. One a level,
/// handed to every map-logic task as the level comes up.
/// </summary>
/// <remarks>
/// <para>
/// Each task does its own part as the level's walk reaches it -- a trigger looks for bodies, a mover moves -- and what it sends
/// is queued with the time it is due. At the end of each tick the queue delivers what is due, in the order it was sent, to
/// every task of the name; an input with no delay sent this tick lands this tick.
/// </para>
/// <para>
/// Nothing here runs on a client of a session: the host runs the logic and the client is told where things stand.
/// </para>
/// </remarks>
public sealed class MapLogicLevel : IPlacementMotion
{
    // How far off a landing piece is still heard, in inches: the engine plays it at attenuation one, silent at a thousand.
    private const double LandingSilentInches = 1000;

    private readonly Dictionary<string, List<MapTask>> _byName = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<MapTask> _tasks = [];
    private readonly List<Pending> _queue = [];
    private readonly Dictionary<GameTask, Pose> _poses = new(ReferenceEqualityComparer.Instance);
    private int _tick = int.MinValue;
    private long _sent;
    private LevelRun? _hooked;

    /// <summary>Initializes a new instance of the <see cref="MapLogicLevel"/> class.</summary>
    /// <param name="world">The title's side of it.</param>
    public MapLogicLevel(IMapWorld world) => World = world ?? throw new ArgumentNullException(nameof(world));

    /// <summary>Gets the title's side of it.</summary>
    public IMapWorld World { get; }

    /// <summary>Gets the pieces the level's breakables have thrown.</summary>
    public MapShards Shards { get; } = new();

    /// <summary>Gets or sets where what the logic sends is told, for a level's log; <see langword="null"/> for nowhere.</summary>
    public Action<string>? Trace { get; set; }

    /// <summary>Gets the tasks, in the level's order.</summary>
    public IReadOnlyList<MapTask> Tasks => _tasks;

    /// <summary>Gets the time now, in milliseconds since the level began.</summary>
    public long Now { get; private set; }

    /// <summary>Gets how long the tick now running lasts, in seconds.</summary>
    public double DeltaSeconds { get; private set; }

    /// <summary>Finds every map-logic task under a task and joins them to a new level of map logic.</summary>
    /// <param name="root">The level's tree.</param>
    /// <param name="world">The title's side.</param>
    /// <returns>The level, or <see langword="null"/> when the tree has no map-logic task.</returns>
    public static MapLogicLevel? Build(GameTask root, IMapWorld world)
    {
        ArgumentNullException.ThrowIfNull(root);
        List<MapTask> found = [];
        Collect(root, found);
        if (found.Count == 0)
        {
            return null;
        }

        MapLogicLevel level = new(world);
        foreach (MapTask task in found)
        {
            level.Join(task);
        }

        return level;
    }

    /// <summary>Joins a task to this level.</summary>
    /// <param name="task">The task.</param>
    public void Join(MapTask task)
    {
        ArgumentNullException.ThrowIfNull(task);
        task.Logic = this;
        _tasks.Add(task);
        if (task.TargetName.Length > 0)
        {
            if (!_byName.TryGetValue(task.TargetName, out List<MapTask>? named))
            {
                _byName[task.TargetName] = named = [];
            }

            named.Add(task);
        }

        task.Start();
    }

    /// <summary>Gets the tasks of a name.</summary>
    /// <param name="name">The name.</param>
    /// <returns>They, in the level's order; none for a name no task has.</returns>
    public IReadOnlyList<MapTask> Named(string name) => _byName.TryGetValue(name, out List<MapTask>? named) ? named : [];

    /// <summary>Brings the tick in for a task the walk reaches: the first to come in a tick starts it.</summary>
    /// <param name="run">The level's run.</param>
    /// <returns><see langword="false"/> on a client, where the logic does not run.</returns>
    public bool Enter(LevelRun run)
    {
        ArgumentNullException.ThrowIfNull(run);
        if (run.IsReplica)
        {
            return false;
        }

        if (run.Ticks != _tick)
        {
            bool first = _tick == int.MinValue;
            _tick = run.Ticks;
            DeltaSeconds = first ? 0 : Math.Max(0, (run.TimeMilliseconds - Now) / 1000.0);
            Now = run.TimeMilliseconds;
            foreach (Pose pose in _poses.Values)
            {
                pose.Settle();
            }

            World.BeginTick();
            Shards.Step(DeltaSeconds, World, (shard, sound, volume, pitch) =>
                World.Sound(sound, shard.Position, volume, pitch, LandingSilentInches * World.UnitsPerMetre * 0.0254));
            if (first)
            {
                Trace?.Invoke(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Running: {World.Bodies.Count} body(ies) on its first tick."));
            }

        }

        // The queue delivers at the end of every tick the level runs: work added to a run stays added.
        if (!ReferenceEquals(_hooked, run))
        {
            _hooked = run;
            run.AddTickEnd(Deliver);
        }

        return true;
    }

    /// <summary>Sends what a task's outputs say for an event.</summary>
    /// <param name="from">The task the event happened to.</param>
    /// <param name="evt">The event.</param>
    /// <param name="activator">The body that made it happen, or <c>-1</c>.</param>
    public void Fire(MapTask from, string evt, int activator)
    {
        ArgumentNullException.ThrowIfNull(from);
        IReadOnlyList<MapOutput> outputs = from.Outputs;
        for (int i = 0; i < outputs.Count; i++)
        {
            MapOutput output = outputs[i];
            if (!output.Event.Equals(evt, StringComparison.OrdinalIgnoreCase) || !from.TakeOutputTurn(i, output.Times))
            {
                continue;
            }

            long due = Now + (long)Math.Round(output.DelaySeconds * 1000.0);
            Trace?.Invoke(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{from.Label} ({from.TargetName}) sends {output} by body {activator} at {Now} ms."));
            _queue.Add(new Pending(due, _sent++, output.Target, output.Input, output.Parameter, activator));
        }
    }

    /// <summary>Sends an input to every task of a name now, as a script asks.</summary>
    /// <param name="target">The name.</param>
    /// <param name="input">The input.</param>
    /// <param name="parameter">What goes with it.</param>
    /// <returns>How many tasks were told.</returns>
    public int Send(string target, string input, string parameter = "")
    {
        IReadOnlyList<MapTask> named = Named(target);
        foreach (MapTask task in named)
        {
            task.Receive(input, parameter, -1);
        }

        return named.Count;
    }

    /// <summary>Puts what a task places where it now stands, drawn and solid.</summary>
    /// <param name="owner">The task.</param>
    /// <param name="position">Where, in level units.</param>
    /// <param name="orientation">How it is turned.</param>
    public void Place(GameTask owner, Vector3d position, Matrix3f orientation)
    {
        ArgumentNullException.ThrowIfNull(owner);
        if (!_poses.TryGetValue(owner, out Pose? pose))
        {
            _poses[owner] = pose = new Pose(position, orientation);
        }

        pose.Set(position, orientation);
        World.Move(owner, position, orientation);
    }

    /// <summary>Gets where what a task places now stands, as the level last placed it.</summary>
    /// <param name="owner">The task.</param>
    /// <param name="position">Where, in level units.</param>
    /// <param name="orientation">How it is turned.</param>
    /// <returns><see langword="false"/> when the level never moved it.</returns>
    public bool TryGetPose(GameTask owner, out Vector3d position, out Matrix3f orientation)
    {
        if (_poses.TryGetValue(owner, out Pose? pose))
        {
            (position, orientation) = (pose.Position, pose.Orientation);
            return true;
        }

        (position, orientation) = (default, Matrix3f.Identity);
        return false;
    }

    /// <inheritdoc/>
    public bool TryGetTransform(WorldPlacement placement, float tickFraction, out Vector3d positionMetres, out Matrix3f orientation)
    {
        ArgumentNullException.ThrowIfNull(placement);
        if (!_poses.TryGetValue(placement.Owner, out Pose? pose))
        {
            positionMetres = default;
            orientation = Matrix3f.Identity;
            return false;
        }

        // The task turned by R from where it began, about its own position; everything it placed turns with it. Matrices here
        // act on columns (a point goes to M·v, which Transform writes as M.Transposed().Transform(v)).
        (Vector3d at, Matrix3f turn) = pose.Between(tickFraction);
        Matrix3f r = turn * pose.StartOrientation.Transposed();
        Vector3d offset = placement.Position - (pose.StartPosition / World.UnitsPerMetre);
        positionMetres = (at / World.UnitsPerMetre) + r.Transposed().Transform(offset);
        orientation = r * placement.Orientation;
        return true;
    }

    /// <summary>Puts every task back as it was when the level began.</summary>
    public void Reset()
    {
        _queue.Clear();
        _sent = 0;
        Shards.Clear();
        foreach (MapTask task in _tasks)
        {
            task.Start();
        }
    }

    private static void Collect(GameTask task, List<MapTask> found)
    {
        if (task is MapTask map)
        {
            found.Add(map);
        }

        foreach (GameTask child in task.Children)
        {
            Collect(child, found);
        }
    }

    // Delivers what is due, oldest first; what a delivery sends with no delay is delivered too, in this same pass.
    private void Deliver()
    {
        for (int guard = 0; guard < 4096; guard++)
        {
            int next = -1;
            for (int i = 0; i < _queue.Count; i++)
            {
                if (_queue[i].Due <= Now && (next < 0 || _queue[i].CompareTo(_queue[next]) < 0))
                {
                    next = i;
                }
            }

            if (next < 0)
            {
                return;
            }

            Pending pending = _queue[next];
            _queue.RemoveAt(next);
            foreach (MapTask task in Named(pending.Target))
            {
                task.Receive(pending.Input, pending.Parameter, pending.Activator);
            }
        }
    }

    private readonly record struct Pending(long Due, long Order, string Target, string Input, string Parameter, int Activator) : IComparable<Pending>
    {
        public int CompareTo(Pending other) => Due != other.Due ? Due.CompareTo(other.Due) : Order.CompareTo(other.Order);
    }

    // A mover's pose this tick and last, for a frame drawn between them.
    private sealed class Pose(Vector3d position, Matrix3f orientation)
    {
        public Vector3d StartPosition { get; } = position;

        public Matrix3f StartOrientation { get; } = orientation;

        public Vector3d Position { get; private set; } = position;

        public Matrix3f Orientation { get; private set; } = orientation;

        private Vector3d Previous { get; set; } = position;

        private Matrix3f PreviousOrientation { get; set; } = orientation;

        public void Settle()
        {
            Previous = Position;
            PreviousOrientation = Orientation;
        }

        public void Set(Vector3d position, Matrix3f orientation)
        {
            Position = position;
            Orientation = orientation;
        }

        public (Vector3d, Matrix3f) Between(float fraction)
        {
            double t = Math.Clamp(fraction, 0f, 1f);
            Vector3d at = Vector3d.Lerp(Previous, Position, t);
            return (at, Interpolation.InterpolateRotation(PreviousOrientation, Orientation, (float)t));
        }
    }
}
