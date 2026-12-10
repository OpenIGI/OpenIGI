using OpenIGI.Game.Multiplayer;

namespace OpenIGI.Game.Igi2.Multiplayer;

/// <content>The rest of the world from each new snapshot: what the others fired, and the doors.</content>
public sealed partial class Igi2ClientWorld
{
    private long _worldTaken = long.MinValue;
    private Interaction.Igi2LiftTask[]? _lifts;

    /// <inheritdoc/>
    public void ApplyWorld(Snapshot snapshot, int? ownEntity, int ticksAhead, PredictionReconciler predictions)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.Tick <= _worldTaken)
        {
            return;
        }

        _worldTaken = snapshot.Tick;
        _dropped.Tick();

        // The hits the server's copy of this client's player took, felt by this one as they are heard of: the flinch, the cry,
        // the shake and the red flash, with no knock, as the original's player feels a damage message (humanplayer.c
        // HumanPlayer_NetworkDamageHandler). The damage comes with the player's health. The next command says the hit's number, and the
        // server's copy, which held its flinch, flinches before running it: the two stagger over the same commands. Felt as
        // they landed, the server's copy had stopped in its stride a round trip before this one, and every hit was corrected.
        Player.Igi2HumanPlayer own = _level.Human;
        foreach (ReplicatedSense sense in snapshot.Senses ?? [])
        {
            if (sense.Entity != ownEntity || sense.Kind != Igi2NetworkHuman.HitSense)
            {
                continue;
            }

            own.FeltHit = unchecked((byte)sense.Ticks);
            if (!own.IsDead && float.IsFinite(sense.A) && Enum.IsDefined((Humans.Igi2DamagePart)(int)sense.A))
            {
                own.FeelHit((Humans.Igi2DamagePart)(int)sense.A, default);
            }
        }

        // What the others fired since the last snapshot, fired again here from this client's copies of them.
        _fired.Replay(snapshot.Fired, ownEntity, _level.Weapons?.Inventory.Tables, ReplicaWeaponOf);
        if (snapshot.Doors is { } doors)
        {
            ApplyDoors(doors);
        }

        // The vehicles and guns, where the server's are.
        if (snapshot.Vehicles is { } vehicles)
        {
            // A car this client's player stands on takes the player with it when it is put back, as Project I.G.I.'s client
            // shifts a lift's rider (Igi1ClientWorld.ApplyLifts): left where it stood, the car's walls came through it.
            int? riding = LocalPlatform?.Index;
            foreach ((int platform, Core.Numerics.Vector3d moved) in _vehicles.Apply(vehicles, ticksAhead, _level.Level?.LevelFlow?.Tick ?? 0, snapshot.Tick))
            {
                if (platform == riding)
                {
                    _level.Human.Shift(moved);
                }
            }
        }

        // The lifts, on the server's travel, each led by as far as this client's own player runs ahead.
        if (snapshot.Lifts is { } lifts)
        {
            Interaction.Igi2LiftTask[] cars = Lifts;
            for (int i = 0; i < lifts.Length && i < cars.Length; i++)
            {
                ReplicatedLift lift = lifts[i];
                cars[i].Follow(new Interaction.Igi2LiftLeg(lift.Floor, lift.Target, lift.Position.ToVector(), lift.Speed / Igi2LevelState.TicksPerSecond), ticksAhead);
            }
        }
    }

    // The level's lifts, in its tree's order, as the snapshots carry them.
    private Interaction.Igi2LiftTask[] Lifts => _lifts ??= [.. _level.LevelTasks().OfType<Interaction.Igi2LiftTask>()];

    /// <inheritdoc/>
    /// <remarks>
    /// The car this client's player stands on, as Project I.G.I.'s client names it: a prediction made in a lift is weighed as a
    /// place in the car, since the server ran the command a tick or two earlier or later in the car's travel. Weighed in the
    /// world, every ride was an error of that many ticks of travel, and the player was put back through the floor again and again.
    /// A train's car is weighed the same (<see cref="Igi2VehicleStates.PlatformOf"/>).
    /// </remarks>
    public PlatformFrame? LocalPlatform
    {
        get
        {
            Player.Igi2HumanPlayer own = _level.Human;
            if (own.IsDead || own.GroundCollider is not { } ground)
            {
                return null;
            }

            Interaction.Igi2LiftTask[] lifts = Lifts;
            for (int i = 0; i < lifts.Length && i < ReplicatedLift.MaxPerSnapshot; i++)
            {
                if (lifts[i].Carries(ground))
                {
                    return new PlatformFrame(i, lifts[i].CurrentPosition);
                }
            }

            return _vehicles.PlatformOf(ground) is { } car && _vehicles.CarNow(car) is { } at ? new PlatformFrame(car, at) : null;
        }
    }

    /// <inheritdoc/>
    public Core.Numerics.Vector3d? PlatformOrigin(int index) =>
        (uint)index < (uint)Lifts.Length ? Lifts[index].CurrentPosition : _vehicles.CarNow(index);

    /// <inheritdoc/>
    /// <remarks>A train's car from the trains' runs the snapshots carried (<see cref="Igi2VehicleStates.ServedCarAt"/>).</remarks>
    public Core.Numerics.Vector3d? ServerPlatformOrigin(Snapshot snapshot, int index) =>
        index < Igi2VehicleStates.FirstCarPlatform ? ReplicatedLift.OriginIn(snapshot, index) : _vehicles.ServedCarAt(index, snapshot.Tick);

    /// <inheritdoc/>
    public Core.Numerics.Vector3d? PlatformOriginThen(int index, double tick) =>
        index < Igi2VehicleStates.FirstCarPlatform ? null : _vehicles.ServedCarAt(index, tick);
}
