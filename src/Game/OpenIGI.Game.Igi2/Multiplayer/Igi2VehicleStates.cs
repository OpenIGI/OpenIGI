using OpenIGI.Core.Numerics;
using OpenIGI.Game.Igi2.Player;
using OpenIGI.Game.Igi2.Vehicles;
using OpenIGI.Game.Igi2.Weapons;
using OpenIGI.Game.Multiplayer;
using OpenIGI.Net;

namespace OpenIGI.Game.Igi2.Multiplayer;

/// <summary>
/// The level's vehicles and guns as a co-op server shares them (<see cref="Game.Multiplayer.Snapshot.Vehicles"/>): each car where
/// it stands and its gun's aim, each train how far along its rail, each turret's and each mounted gun's aim -- in the tree's order,
/// which every machine playing the level shares.
/// </summary>
/// <remarks>
/// A client's copies are the server's puppets (<see cref="Igi2CarTask.IsPuppet"/>): they drive, watch, kill, fire and blow up only
/// as the server's do. Their rounds come with what the server's fired (<see cref="Igi2FiredLog"/>), their blasts with its explosions.
/// </remarks>
internal sealed class Igi2VehicleStates
{
    private readonly Igi2CarTask[] _cars;
    private readonly Igi2TrainTask[] _trains;
    private readonly Igi2AiStationaryGunHolderTask[] _turrets;
    private readonly Igi2StationaryGunTask[] _mounted;
    private readonly BitWriter _writer = new(512);

    // Every car of every train, the locomotives' order and each rake's: the platforms a player rides, by (train, place in its rake).
    private readonly (int Train, int Car)[] _rideable;

    // The server's trains' distances along their rails, by the snapshot that carried them, oldest first.
    private readonly List<(long Tick, float[] Distances)> _served = [];
    private const int ServedKept = 64;

    /// <summary>The platform index of a level's first train car: lifts come first (<see cref="ReplicatedLift.MaxPerSnapshot"/>).</summary>
    public const int FirstCarPlatform = ReplicatedLift.MaxPerSnapshot;

    /// <summary>Initializes a new instance of the <see cref="Igi2VehicleStates"/> class over a level's vehicles and guns.</summary>
    /// <param name="level">The level.</param>
    public Igi2VehicleStates(Igi2TitlePlayer level)
    {
        ArgumentNullException.ThrowIfNull(level);
        Engine.Tasks.GameTask[] tasks = [.. level.LevelTasks()];
        _cars = [.. tasks.OfType<Igi2CarTask>()];
        _trains = [.. tasks.OfType<Igi2TrainTask>().Where(static t => !t.IsCarriage)];
        _turrets = [.. tasks.OfType<Igi2AiStationaryGunHolderTask>()];
        _mounted = [.. tasks.OfType<Igi2StationaryGunTask>()];
        _rideable = [.. _trains.SelectMany(static (train, t) => train.Rake.Select((_, c) => (t, c)))
            .Take(byte.MaxValue - FirstCarPlatform)];
    }

    /// <summary>The platform a player standing on a collider rides, when it is a train car's.</summary>
    /// <param name="ground">What the player stands on.</param>
    /// <returns>The car's platform index (<see cref="FirstCarPlatform"/> on), or <see langword="null"/>.</returns>
    /// <remarks>
    /// A rider's prediction is weighed on its car, as a lift's is: the server runs a client's commands a tick or two earlier or later
    /// in the train's run than the client did, and at a train's speed every tick of it in the world was a correction many times
    /// what one allows, which put the rider sideways through the car's wall and off it.
    /// </remarks>
    public int? PlatformOf(OpenIGI.Game.Physics.IWorldCollider? ground)
    {
        if (ground is null)
        {
            return null;
        }

        for (int i = 0; i < _rideable.Length; i++)
        {
            if (Car(i).Carries(ground))
            {
                return FirstCarPlatform + i;
            }
        }

        return null;
    }

    /// <summary>Where this machine's copy of a train car stands now.</summary>
    /// <param name="platform">The car's platform index.</param>
    /// <returns>Its origin, or <see langword="null"/> for no car of this level.</returns>
    public Vector3d? CarNow(int platform) => RideableIndex(platform) is { } i ? Car(i).CurrentPosition : null;

    /// <summary>Where the server's copy of a train car stood at a moment, between the snapshots either side of it.</summary>
    /// <param name="platform">The car's platform index.</param>
    /// <param name="tick">The moment, a fractional snapshot tick; past the newest, the newest is held, as a lift's is.</param>
    /// <returns>Its origin, or <see langword="null"/> before any snapshot carried it.</returns>
    public Vector3d? ServedCarAt(int platform, double tick)
    {
        if (RideableIndex(platform) is not { } i)
        {
            return null;
        }

        (int train, int car) = _rideable[i];
        int after = _served.FindIndex(s => s.Tick > tick);
        int before = (after < 0 ? _served.Count : after) - 1;
        if (before < 0 || train >= _served[before].Distances.Length)
        {
            return null;
        }

        (long fromTick, float[] from) = _served[before];
        double distance = from[train];
        if (after >= 0 && train < _served[after].Distances.Length)
        {
            (long toTick, float[] to) = _served[after];
            distance += (to[train] - from[train]) * ((tick - fromTick) / (toTick - fromTick));
        }

        return _trains[train].CarOriginsAt((float)distance) is { } origins && car < origins.Length ? origins[car] : null;
    }

    private Igi2TrainTask Car(int rideable) => _trains[_rideable[rideable].Train].Rake[_rideable[rideable].Car];

    private int? PlatformOfCar(int train, int car)
    {
        int i = Array.IndexOf(_rideable, (train, car));
        return i < 0 ? null : FirstCarPlatform + i;
    }

    private int? RideableIndex(int platform) =>
        (uint)(platform - FirstCarPlatform) < (uint)_rideable.Length ? platform - FirstCarPlatform : null;

    /// <summary>Gets each car's, turret's and mounted gun's weapon, by the source a launch from it is noted under.</summary>
    /// <returns>Each weapon, with its source.</returns>
    public IEnumerable<(int Source, Igi2WeaponFiring Firing)> Weapons()
    {
        for (int i = 0; i < _cars.Length; i++)
        {
            if (_cars[i].Gun is { } gun)
            {
                yield return (CarSource + i, gun.Firing);
            }
        }

        for (int i = 0; i < _turrets.Length; i++)
        {
            if (_turrets[i].Gun is { } gun)
            {
                yield return (TurretSource + i, gun.Firing);
            }
        }

        for (int i = 0; i < _mounted.Length; i++)
        {
            if (_mounted[i].Firing is { } firing)
            {
                yield return (MountedSource + i, firing);
            }
        }
    }

    /// <summary>The source a car's gun's launches are noted under: its place past this.</summary>
    public const int CarSource = 200000;

    /// <summary>The source a turret's launches are noted under: its place past this.</summary>
    public const int TurretSource = 300000;

    /// <summary>The source a mounted gun's launches are noted under: its place past this.</summary>
    public const int MountedSource = 400000;

    /// <summary>Gets the weapon a launch's source names, on a client, or <see langword="null"/> for one that is no vehicle's or gun's.</summary>
    /// <param name="source">The source.</param>
    /// <returns>The weapon.</returns>
    public Igi2WeaponFiring? WeaponOf(int source) => source switch
    {
        // A gun this client's own player works fired its rounds here as it fired them (Igi2StationaryGunTask.Run): the
        // server's are not fired again over them.
        >= MountedSource when source - MountedSource < _mounted.Length => _mounted[source - MountedSource] is { Operator: null } gun ? gun.Firing : null,
        >= TurretSource and < MountedSource when source - TurretSource < _turrets.Length => _turrets[source - TurretSource].Gun?.Firing,
        >= CarSource and < TurretSource when source - CarSource < _cars.Length => _cars[source - CarSource].Gun?.Firing,
        _ => null,
    };

    /// <summary>Writes the vehicles and guns as they are, on the server.</summary>
    /// <returns>The bytes, or <see langword="null"/> for a level with none.</returns>
    public byte[]? Capture()
    {
        if (_cars.Length + _trains.Length + _turrets.Length + _mounted.Length == 0)
        {
            return null;
        }

        BitWriter w = _writer;
        w.Reset();
        w.WriteVarUInt((uint)_cars.Length);
        foreach (Igi2CarTask car in _cars)
        {
            Igi2CarPose pose = car.Pose();
            w.WriteBool(pose.IsExploded);
            if (pose.IsExploded)
            {
                continue;
            }

            Igi2NetPosition.Write(w, pose.Position);
            (float alpha, float beta, float gamma) = EngineEuler.Angles(pose.Orientation);
            w.WriteSingle(alpha);
            w.WriteSingle(beta);
            w.WriteSingle(gamma);
            w.WriteBool(pose.IsDoorOpen);
            WriteAim(w, pose.Gun);
        }

        w.WriteVarUInt((uint)_trains.Length);
        foreach (Igi2TrainTask train in _trains)
        {
            Igi2TrainLeg leg = train.Leg();
            w.WriteSingle(leg.Distance);
            w.WriteSingle(leg.Speed);
            w.WriteSingle(leg.Thrust);
        }

        w.WriteVarUInt((uint)_turrets.Length);
        foreach (Igi2AiStationaryGunHolderTask turret in _turrets)
        {
            WriteAim(w, turret.Gun?.Aim());
        }

        w.WriteVarUInt((uint)_mounted.Length);
        foreach (Igi2StationaryGunTask gun in _mounted)
        {
            WriteAim(w, gun.Aim());
        }

        return w.AsSpan().ToArray();
    }

    /// <summary>Stands this client's copies where the server's are.</summary>
    /// <param name="state">The bytes, as <see cref="Capture"/> wrote them.</param>
    /// <param name="leadTicks">The ticks this client's own player runs ahead of the snapshot.</param>
    /// <param name="flowTick">The level's tick.</param>
    /// <param name="snapshotTick">The tick of the snapshot that carried them, by which the trains' runs are kept (<see cref="ServedCarAt"/>).</param>
    /// <returns>Each train car that was put back where the server's leads it, with how far it moved.</returns>
    public IReadOnlyList<(int Platform, Vector3d Moved)> Apply(byte[] state, int leadTicks, int flowTick, long snapshotTick)
    {
        List<(int Platform, Vector3d Moved)> snapped = [];
        ArgumentNullException.ThrowIfNull(state);
        BitReader r = new(state);
        uint cars = r.ReadVarUInt();
        for (int i = 0; i < cars && !r.IsOverflowed; i++)
        {
            Igi2CarPose pose = r.ReadBool()
                ? new Igi2CarPose(default, [], false, true, null)
                : new Igi2CarPose(Igi2NetPosition.Read(ref r), EngineEuler.Rotation(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()), r.ReadBool(), false, ReadAim(ref r));
            if (!r.IsOverflowed && i < _cars.Length)
            {
                _cars[i].Hold(pose);
            }
        }

        uint trains = r.ReadVarUInt();
        float[] distances = new float[trains > (uint)_trains.Length ? _trains.Length : (int)trains];
        for (int i = 0; i < trains && !r.IsOverflowed; i++)
        {
            Igi2TrainLeg leg = new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            if (!r.IsOverflowed && i < _trains.Length)
            {
                distances[i] = leg.Distance;
                Vector3d[] before = [.. _trains[i].Rake.Select(static car => car.CurrentPosition)];
                if (_trains[i].Hold(leg, leadTicks, flowTick))
                {
                    for (int c = 0; c < before.Length; c++)
                    {
                        if (PlatformOfCar(i, c) is { } platform)
                        {
                            snapped.Add((platform, _trains[i].Rake[c].CurrentPosition - before[c]));
                        }
                    }
                }
            }
        }

        if (distances.Length > 0 && !r.IsOverflowed && (_served.Count == 0 || _served[^1].Tick < snapshotTick))
        {
            _served.Add((snapshotTick, distances));
            if (_served.Count > ServedKept)
            {
                _served.RemoveAt(0);
            }
        }

        uint turrets = r.ReadVarUInt();
        for (int i = 0; i < turrets && !r.IsOverflowed; i++)
        {
            Igi2GunAim? aim = ReadAim(ref r);
            if (!r.IsOverflowed && i < _turrets.Length && _turrets[i].Gun is { } gun && aim is { } held)
            {
                gun.IsPuppet = true;
                gun.Hold(held);
            }
        }

        uint mounted = r.ReadVarUInt();
        for (int i = 0; i < mounted && !r.IsOverflowed; i++)
        {
            Igi2GunAim? aim = ReadAim(ref r);
            if (!r.IsOverflowed && i < _mounted.Length && aim is { } held)
            {
                _mounted[i].Hold(held);
            }
        }

        return snapped;
    }

    /// <summary>Makes every vehicle and gun of this client's level the server's puppet, before any snapshot is taken.</summary>
    public void Puppet()
    {
        foreach (Igi2CarTask car in _cars)
        {
            car.IsPuppet = true;
            car.Gun?.IsPuppet = true;
        }

        foreach (Igi2TrainTask train in _trains)
        {
            foreach (Igi2TrainTask car in train.Rake)
            {
                car.IsPuppet = true;
            }
        }

        foreach (Igi2AiStationaryGunHolderTask turret in _turrets)
        {
            turret.Gun?.IsPuppet = true;
        }

        foreach (Igi2StationaryGunTask gun in _mounted)
        {
            gun.IsPuppet = true;
            gun.Firing?.IsReplica = true;
        }
    }

    private static void WriteAim(BitWriter w, Igi2GunAim? aim)
    {
        w.WriteBool(aim is not null);
        if (aim is { } a)
        {
            w.WriteSingle(a.Tilt);
            w.WriteSingle(a.Turn);
            w.WriteBits(a.Shots, 8);
        }
    }

    private static Igi2GunAim? ReadAim(ref BitReader r) =>
        r.ReadBool() ? new Igi2GunAim(r.ReadSingle(), r.ReadSingle(), (byte)r.ReadBits(8)) : null;
}
