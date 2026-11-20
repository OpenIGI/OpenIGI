using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;

namespace OpenIGI.Game.MapLogic;

/// <summary>How a <see cref="MapMoverTask"/> moves.</summary>
public enum MapMoverKind
{
    /// <summary>Slides <c>Distance</c> level units along its axis and back: a sliding door, a lift, a pressed plate.</summary>
    Slide = 0,

    /// <summary>Swings <c>Distance</c> degrees about its axis through its position and back: a door, a trap, a lid.</summary>
    Swing = 1,

    /// <summary>Turns about its axis without end at <c>Speed</c> degrees a second while on: a fan, a blade, a wheel.</summary>
    Spin = 2,

    /// <summary>Travels from path point to path point at <c>Speed</c> level units a second: a train.</summary>
    Path = 3,
}

/// <summary>
/// A model that moves: it slides or swings open and shut, spins, or travels a path, carrying its solids with it and hurting
/// whatever it crushes.
/// </summary>
/// <remarks>
/// <para>
/// Opening and shutting: <c>Use</c> opens it (or, for one that toggles or never closes by itself, opens it if it is shut and
/// shuts it if it is open); <c>Open</c>, <c>Close</c> and <c>Toggle</c> do what they say. Open, it waits <c>Wait</c> seconds and
/// shuts by itself, unless the wait is below nought or it toggles. It sends <c>OnOpen</c> and <c>OnClose</c> as it starts each
/// way, <c>OnFullyOpen</c> and <c>OnFullyClosed</c> as it gets there.
/// </para>
/// <para>
/// Spinning and travelling: <c>Use</c> and <c>Toggle</c> start and stop it, <c>Start</c> and <c>Stop</c> do what they say. A
/// spinner takes <c>Spin-up time</c> seconds to reach its speed and as long to stop.
/// </para>
/// <para>
/// A body in its way as it moves is hurt by <c>Crush damage</c> -- at most every quarter second -- and a door that shuts by
/// itself turns back from it, as the original games' do; a spinner hurts what touches it every tenth of a second. One that
/// begins open rests open, and opening sends it the other way.
/// </para>
/// </remarks>
public sealed class MapMoverTask : MapTask
{
    // A spinner that hurts does so on every touch; a door is blocked at most every quarter second.
    private const long SpinHurtInterval = 100;
    private const long BlockedInterval = 250;

    private readonly Dictionary<int, long> _hurt = [];
    private double _phase;
    private int _heading;
    private double _target;
    private long _closeAt = -1;
    private double _angle;
    private double _rate;
    private bool _running;
    private Vector3d _at;
    private MapPathPointTask? _toward;
    private long _leaveAt = -1;
    private float _pathSpeed;

    /// <summary>Gets how it moves.</summary>
    public MapMoverKind Kind => (MapMoverKind)Whole("Kind");

    /// <summary>Gets the axis it slides along or turns about, unit length.</summary>
    public Vector3d Axis => Triple("Axis") is { LengthSquared: > 0 } axis ? axis.Normalized() : new Vector3d(0, 0, 1);

    /// <summary>Gets how far it opens: level units for a slide, degrees for a swing.</summary>
    public float Distance => Real("Distance");

    /// <summary>Gets how fast it moves: level units a second for a slide or a path, degrees a second for a swing or a spin.</summary>
    public float Speed => Math.Max(0.001f, Real("Speed", 100f));

    /// <summary>Gets how long a spinner takes to reach its speed, in seconds.</summary>
    public float SpinUpTime => Math.Max(0f, Real("Spin-up time"));

    /// <summary>Gets how long it waits open before shutting by itself, in seconds; below nought, it stays open.</summary>
    public float Wait => Real("Wait", 3f);

    /// <summary>Gets a value indicating whether it begins open (or, for a spinner or a train, running).</summary>
    public bool StartsOpen => Flag("Start open");

    /// <summary>Gets a value indicating whether <c>Use</c> toggles it rather than opening it to shut by itself.</summary>
    public bool Toggles => Flag("Toggle");

    /// <summary>Gets what it does to a body it crushes.</summary>
    public float CrushDamage => Real("Crush damage");

    /// <summary>Gets the name of the path point a train starts toward.</summary>
    public string PathName => DeclaredTaskValues.TextTrimmed(this, "Path");

    /// <summary>Gets how far open it is, nought shut to one open.</summary>
    public double Phase => _phase;

    /// <summary>Gets a value indicating whether it is moving now.</summary>
    public bool IsMoving => Kind switch
    {
        MapMoverKind.Spin => Math.Abs(_rate) > 1e-6,
        MapMoverKind.Path => _running && _toward is not null && _leaveAt < 0,
        _ => _heading != 0,
    };

    /// <inheritdoc/>
    public override void Start()
    {
        base.Start();
        _hurt.Clear();
        _phase = StartsOpen && Kind is MapMoverKind.Slide or MapMoverKind.Swing ? 1 : 0;
        _target = _phase;
        _heading = 0;
        _closeAt = -1;
        _angle = 0;
        _rate = 0;
        _running = StartsOpen;
        _at = Position;
        _toward = null;
        _leaveAt = -1;
        _pathSpeed = Speed;
        Logic?.Place(this, Position, PoseOrientation());
        if (Kind is MapMoverKind.Slide or MapMoverKind.Swing && _phase > 0)
        {
            Publish();
        }
    }

    /// <summary>Gets where it stands and how it is turned now, in level units.</summary>
    /// <returns>Its pose.</returns>
    public (Vector3d Position, Matrix3f Orientation) Pose() => Kind switch
    {
        MapMoverKind.Slide => (Position + (Axis * (Distance * _phase)), Orientation),
        MapMoverKind.Path => (_at, Orientation),
        _ => (Position, PoseOrientation()),
    };

    /// <inheritdoc/>
    protected override void Advance(MapLogicLevel logic)
    {
        double dt = logic.DeltaSeconds;
        switch (Kind)
        {
            case MapMoverKind.Spin:
                StepSpin(dt);
                break;
            case MapMoverKind.Path:
                StepPath(logic, dt);
                break;
            default:
                StepOpening(logic, dt);
                break;
        }

        if (IsMoving)
        {
            Publish();
            Crush(logic);
        }
    }

    /// <inheritdoc/>
    protected override bool OnInput(string input, string parameter, int activator)
    {
        string what = input.ToLowerInvariant();
        if (Kind is MapMoverKind.Spin or MapMoverKind.Path)
        {
            bool? run = what switch
            {
                "use" or "toggle" => !_running,
                "start" or "open" => true,
                "stop" or "close" => false,
                _ => null,
            };

            if (run is not { } on)
            {
                return false;
            }

            _running = on;
            return true;
        }

        double rest = Rest, far = 1 - rest;
        bool openingOrOpen = (_heading != 0 && _target == far) || (_heading == 0 && _phase == far);
        switch (what)
        {
            case "use" when Toggles || Wait < 0:
            case "toggle":
                Head(openingOrOpen ? rest : far, activator);
                return true;
            case "use":
                // One that shuts by itself only opens: told again while open or opening, it carries on.
                if (!openingOrOpen)
                {
                    Head(far, activator);
                }

                return true;
            case "open":
                Head(far, activator);
                return true;
            case "close":
                Head(rest, activator);
                return true;
            default:
                return false;
        }
    }

    // The end it rests at: shut, or, for one that begins open, open -- which it moves away from as others open.
    private double Rest => StartsOpen ? 1 : 0;

    private void StepOpening(MapLogicLevel logic, double dt)
    {
        if (_heading == 0)
        {
            if (_closeAt >= 0 && logic.Now >= _closeAt)
            {
                _closeAt = -1;
                Head(Rest, -1);
            }

            return;
        }

        double travel = Math.Abs(Distance) / Speed;
        _phase = travel <= 0 ? _target : Math.Clamp(_phase + (_heading * dt / travel), 0, 1);
        if ((_heading > 0 && _phase < _target) || (_heading < 0 && _phase > _target))
        {
            return;
        }

        _phase = _target;
        _heading = 0;
        Publish();
        if (_target != Rest)
        {
            Fire("OnFullyOpen", -1);
            if (Wait >= 0 && !Toggles)
            {
                _closeAt = logic.Now + (long)Math.Round(Wait * 1000.0);
            }
        }
        else
        {
            Fire("OnFullyClosed", -1);
        }
    }

    private void StepSpin(double dt)
    {
        double target = _running ? Speed : 0;
        double change = SpinUpTime <= 0 ? double.MaxValue : Speed / SpinUpTime * dt;
        _rate = _rate < target ? Math.Min(target, _rate + change) : Math.Max(target, _rate - change);
        _angle = (_angle + (_rate * dt)) % 360.0;
    }

    private void StepPath(MapLogicLevel logic, double dt)
    {
        if (!_running)
        {
            return;
        }

        if (_toward is null)
        {
            _toward = Point(logic, PathName);
            if (_toward is null)
            {
                return;
            }
        }

        if (_leaveAt >= 0)
        {
            if (logic.Now < _leaveAt)
            {
                return;
            }

            _leaveAt = -1;
            _toward = Point(logic, _toward.Next);
            if (_toward is null)
            {
                _running = false;
                return;
            }
        }

        Vector3d to = _toward.Position - _at;
        double step = _pathSpeed * dt;
        if (to.Length > step)
        {
            _at += to.Normalized() * step;
            return;
        }

        _at = _toward.Position;
        Publish();
        _toward.Passed(-1);
        _pathSpeed = _toward.Speed > 0 ? _toward.Speed : _pathSpeed;
        _leaveAt = logic.Now + (long)Math.Round(Math.Max(0, _toward.Wait) * 1000.0);
    }

    private static MapPathPointTask? Point(MapLogicLevel logic, string name) =>
        name.Length == 0 ? null : logic.Named(name).OfType<MapPathPointTask>().FirstOrDefault();

    // Sets it moving toward an end: sending OnOpen as it leaves its rest, OnClose as it heads back.
    private void Head(double target, int activator)
    {
        int heading = Math.Sign(target - _phase);
        if (heading == 0 || (heading == _heading && target == _target))
        {
            return;
        }

        _target = target;
        _heading = heading;
        _closeAt = -1;
        Fire(target != Rest ? "OnOpen" : "OnClose", activator);
    }

    private Matrix3f PoseOrientation()
    {
        double degrees = Kind switch
        {
            MapMoverKind.Swing => Distance * _phase,
            MapMoverKind.Spin => _angle,
            _ => 0,
        };

        return degrees == 0 ? Orientation : Matrix3f.RotationAxis(Axis, (float)(degrees * Math.PI / 180.0)) * Orientation;
    }

    private void Publish()
    {
        (Vector3d position, Matrix3f orientation) = Pose();
        Logic?.Place(this, position, orientation);
    }

    private void Crush(MapLogicLevel logic)
    {
        bool spins = Kind == MapMoverKind.Spin;
        long interval = spins ? SpinHurtInterval : BlockedInterval;
        foreach (MapBody body in logic.World.Bodies)
        {
            if (!logic.World.Touches(this, body)
                || (_hurt.TryGetValue(body.Id, out long last) && logic.Now - last < interval))
            {
                continue;
            }

            _hurt[body.Id] = logic.Now;
            if (CrushDamage > 0)
            {
                logic.World.Damage(body.Id, CrushDamage, MapDamageKind.Generic);
            }

            if (!spins && Kind != MapMoverKind.Path && _heading != 0 && Wait >= 0)
            {
                Head(_target == Rest ? 1 - Rest : Rest, body.Id);
            }
        }
    }
}
