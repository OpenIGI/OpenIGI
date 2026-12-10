using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Level;
using OpenIGI.Game.World;

namespace OpenIGI.Game.MapLogic;

/// <summary>
/// What every map-logic task is: a name others send to, outputs it sends, and its part of the level's tick, done where the
/// level's walk reaches it.
/// </summary>
/// <remarks>
/// <para>
/// Its parameters are the ones its level declares (<see cref="MapLogicTypes.Parameters"/>), read by name. What it is now --
/// enabled, open, fired how often -- is its own, set back by <see cref="Start"/> each time the level begins.
/// </para>
/// <para>
/// Inputs every task takes: <c>Enable</c>, <c>Disable</c>, <c>Toggle</c> (on or off, unless the task makes it mean more) and
/// <c>Kill</c>, which stops it for good. Anything else is the task's own (<see cref="OnInput"/>).
/// </para>
/// </remarks>
public abstract class MapTask : DeclaredLevelTask
{
    private IReadOnlyList<MapOutput>? _outputs;
    private MapVolume? _volume;
    private int[] _turns = [];

    /// <summary>Gets the level's map logic, which this task belongs to; <see langword="null"/> until the level joins it.</summary>
    public MapLogicLevel? Logic { get; internal set; }

    /// <summary>Gets the name other tasks send to.</summary>
    public string TargetName => DeclaredTaskValues.TextTrimmed(this, MapLogicTypes.NameParameter);

    /// <summary>Gets where it stands, in level units.</summary>
    public Vector3d Position => DeclaredTaskValues.Vector(this, MapLogicTypes.PositionParameter);

    /// <summary>Gets how it is turned.</summary>
    public Matrix3f Orientation => Declared(MapLogicTypes.OrientationParameter, default(Vector3f)) is var a
        ? Matrix3f.FromEngineEulerAngles(a.X, a.Y, a.Z)
        : Matrix3f.Identity;

    /// <summary>Gets what it sends.</summary>
    public IReadOnlyList<MapOutput> Outputs => _outputs ??= MapOutput.ParseAll(DeclaredTaskValues.TextOrEmpty(this, MapLogicTypes.OutputsParameter));

    /// <summary>Gets its boxes, relative to <see cref="Position"/>.</summary>
    public MapVolume Volume => _volume ??= MapVolume.Parse(DeclaredTaskValues.TextOrEmpty(this, MapLogicTypes.VolumeParameter));

    /// <summary>Gets a value indicating whether it works now.</summary>
    public bool IsEnabled { get; protected set; }

    /// <summary>Gets a value indicating whether a <c>Kill</c> stopped it for good.</summary>
    public bool IsKilled { get; private set; }

    /// <summary>Gets a value indicating whether it starts enabled, as its level declares; a type with no such parameter always does.</summary>
    protected bool StartsEnabled =>
        !TryGetValue(MapLogicTypes.EnabledParameter, out object? raw) || raw is not bool enabled || enabled;

    /// <inheritdoc/>
    public sealed override void Run(LevelRun level)
    {
        ArgumentNullException.ThrowIfNull(level);
        level.RunChildren(this);
        if (Logic is { } logic && !IsKilled && logic.Enter(level))
        {
            Advance(logic);
        }
    }

    /// <summary>Puts it as it is when the level begins.</summary>
    public virtual void Start()
    {
        IsEnabled = StartsEnabled;
        IsKilled = false;
        _turns = new int[Outputs.Count];
    }

    /// <summary>Takes an input.</summary>
    /// <param name="input">The input.</param>
    /// <param name="parameter">What goes with it.</param>
    /// <param name="activator">The body that set it going, or <c>-1</c>.</param>
    public void Receive(string input, string parameter, int activator)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (IsKilled || OnInput(input, parameter, activator))
        {
            return;
        }

        switch (input.ToLowerInvariant())
        {
            case "enable":
                IsEnabled = true;
                break;
            case "disable":
                IsEnabled = false;
                break;
            case "toggle":
                IsEnabled = !IsEnabled;
                break;
            case "kill":
                IsKilled = true;
                OnKilled();
                break;
        }
    }

    /// <summary>Counts an output as sent, and says whether it may be.</summary>
    /// <param name="index">The output's index.</param>
    /// <param name="times">How many times it may be sent; 0 or less for every time.</param>
    /// <returns><see langword="true"/> when it may be sent.</returns>
    internal bool TakeOutputTurn(int index, int times)
    {
        if (_turns.Length != Outputs.Count)
        {
            _turns = new int[Outputs.Count];
        }

        if (times > 0 && _turns[index] >= times)
        {
            return false;
        }

        _turns[index]++;
        return true;
    }

    /// <summary>Does its part of the tick.</summary>
    /// <param name="logic">The level's map logic.</param>
    protected abstract void Advance(MapLogicLevel logic);

    /// <summary>Takes an input of its own.</summary>
    /// <param name="input">The input.</param>
    /// <param name="parameter">What goes with it.</param>
    /// <param name="activator">The body that set it going, or <c>-1</c>.</param>
    /// <returns><see langword="true"/> when it took it; <see langword="false"/> leaves it to the inputs every task takes.</returns>
    protected virtual bool OnInput(string input, string parameter, int activator) => false;

    /// <summary>Stops for good: what it places goes, if it should.</summary>
    protected virtual void OnKilled()
    {
    }

    /// <summary>Sends what its outputs say for an event.</summary>
    /// <param name="evt">The event.</param>
    /// <param name="activator">The body that made it happen, or <c>-1</c>.</param>
    protected void Fire(string evt, int activator) => Logic?.Fire(this, evt, activator);

    /// <summary>Reads a number it declares.</summary>
    /// <param name="name">The parameter.</param>
    /// <param name="fallback">What it is when not declared.</param>
    /// <returns>The number.</returns>
    protected float Real(string name, float fallback = 0f) => DeclaredTaskValues.RealFromNumber(this, name, fallback);

    /// <summary>Reads a whole number it declares.</summary>
    /// <param name="name">The parameter.</param>
    /// <param name="fallback">What it is when not declared.</param>
    /// <returns>The number.</returns>
    protected int Whole(string name, int fallback = 0) => DeclaredTaskValues.IntStrict(this, name, fallback);

    /// <summary>Reads a flag it declares.</summary>
    /// <param name="name">The parameter.</param>
    /// <returns>The flag; <see langword="false"/> when not declared.</returns>
    protected bool Flag(string name) => DeclaredTaskValues.BoolStrict(this, name);

    /// <summary>Reads three numbers it declares.</summary>
    /// <param name="name">The parameter.</param>
    /// <returns>They; nought when not declared.</returns>
    protected Vector3d Triple(string name) => Declared(name, default(Vector3f)) is var v ? new Vector3d(v.X, v.Y, v.Z) : default;

    /// <summary>Gets the bodies touching its volume now.</summary>
    /// <param name="logic">The level's map logic.</param>
    /// <returns>They, in the title's order.</returns>
    protected IEnumerable<MapBody> BodiesIn(MapLogicLevel logic)
    {
        ArgumentNullException.ThrowIfNull(logic);
        Vector3d origin = Position;
        foreach (MapBody body in logic.World.Bodies)
        {
            if (Volume.Touches(origin, body.Feet, body.Height, body.Radius))
            {
                yield return body;
            }
        }
    }
}
