using OpenIGI.Game.Config;
using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;
using OpenIGI.Input;

namespace OpenIGI.Game.Igi1.Completion;

/// <summary>What the player does for a goal, through the game's own paths.</summary>
public sealed partial class MissionSolver
{
    private void Act(Goal goal)
    {
        _input.Keyboard.SetKey(DefaultControls.Use, down: false);
        switch (goal.Kind)
        {
            case GoalKind.Stand or GoalKind.Ride:
                StandIn(goal.Task!);
                break;
            case GoalKind.Take:
                if (Find(goal.Task!) is { } at)
                {
                    Move(at);
                }

                break;
            case GoalKind.Use:
                Use(goal.Task!);
                break;
            case GoalKind.Kill:
                Kill(goal.Task!);
                break;
            case GoalKind.Blow:
                Blow(goal.Task!);
                break;
        }
    }

    // Stands the player in the box, its feet at the centre and then its origin, whichever the area counts.
    private void StandIn(GameTask area)
    {
        if (!area.TryGetScriptValue("Position", out Vector3d centre))
        {
            return;
        }

        if (_goalTicks == 0)
        {
            Note($"area {area.Name} at {Fmt(centre)}, dimensions {(area.TryGetScriptValue("Dimensions", out object? d) ? d : "?")}, criteria '{Text(area, "Criteria")}'");
        }

        bool byOrigin = (_goalTicks / 30) % 2 == 1;
        Move(byOrigin ? centre - new Vector3d(0, 0, OriginAboveFeet) : centre);
    }

    private Vector3d? Find(GameTask task)
    {
        if (_mission.GunPickups?.Items.FirstOrDefault(p => ReferenceEquals(p.Task, task)) is { } gun)
        {
            return gun.Position;
        }

        if (_mission.GenericPickups?.Items.FirstOrDefault(p => ReferenceEquals(p.Task, task)) is { } item)
        {
            return item.Position;
        }

        return task.TryGetScriptValue("Position", out Vector3d position) ? position : null;
    }

    // Stands beside the interaction where it can be offered, turns until the scan offers this one, presses the use key on its
    // edge, and stays while it runs.
    private void Use(GameTask task)
    {
        if (_mission.Interactions is not { } interactions || !interactions.TryGet(task, out WorldInteraction? interaction) || interaction is null)
        {
            return;
        }

        Vector3d anchor = interaction.Anchor;
        if (_goalTicks == 0 || _spots.Count == 0)
        {
            _spots.Clear();
            _spot = -1;
            double eyeHeight = _player.Body.Eye.Z - _player.Body.Position.Z;
            List<Vector3d> fallback = [];
            foreach (double reach in new[] { 4096.0, 6144.0, 3072.0, 8192.0 })
            {
                for (int step = 0; step < 16; step++)
                {
                    double angle = step * Math.PI / 8.0;
                    Vector3d feet = new(anchor.X + (SimMath.Cos(angle) * reach), anchor.Y + (SimMath.Sin(angle) * reach), anchor.Z - OriginAboveFeet);
                    (interaction.CanOfferFrom(feet + new Vector3d(0, 0, eyeHeight)) ? _spots : fallback).Add(feet);
                }
            }

            if (interaction.Type == InteractionActivateType.Terminal && interaction.DurationTicks > 0 && _spots.Count > 0)
            {
                ClearTerminalApproach(new Vector3d(0, 0, eyeHeight));
            }

            _spots.AddRange(fallback);
            NextSpot();
        }

        int phase = _goalTicks - _spotSince;
        if (phase == 0)
        {
            Move(_spots[_spot]);
            return;
        }

        if (phase == 4)
        {
            Vector3d eye = _player.Body.Eye;
            for (int yawStep = 0; yawStep < 72 && _useStep == 0; yawStep++)
            {
                for (int pitchStep = -8; pitchStep <= 8 && _useStep == 0; pitchStep++)
                {
                    float yaw = (float)(yawStep * Math.PI / 36.0);
                    float pitch = (float)(pitchStep * Math.PI / 24.0);
                    if (ReferenceEquals(interactions.Resolve(eye, yaw, pitch), interaction))
                    {
                        Look(yaw, pitch);
                        _useStep = 1;
                    }
                }
            }

            if (_useStep == 0)
            {
                Note($"no offer from {Fmt(_player.Body.Position)} (anchor {Fmt(anchor)}, inWorld {interaction.IsInWorld}, available {interaction.IsAvailable}, offerable {interaction.CanOfferFrom(eye)})");
                NextSpot();
            }

            return;
        }

        if (phase == 5 && _useStep == 1)
        {
            _input.Keyboard.SetKey(DefaultControls.Use, down: true);
            _useStep = 2;
            Note($"pressed use at {Fmt(_player.Body.Position)} yaw {_player.Body.Yaw:0.00} pitch {_player.Body.Pitch:0.00}, {interaction.Type}, {interaction.DurationTicks} ticks");
            return;
        }

        // Holds the key while it runs -- a timed state is cancelled the moment Use is released (0x460EE0) -- then lets go
        // and tries again from the next place if nothing came of it.
        if (_useStep == 2 && phase <= 5 + interaction.DurationTicks + 15)
        {
            _input.Keyboard.SetKey(DefaultControls.Use, down: true);
        }

        if (_useStep == 2 && phase > 5 + Math.Max(interaction.DurationTicks, 30) + 90)
        {
            Note($"no result from the press at {Fmt(_spots[_spot])}");
            NextSpot();
        }
    }

    // At some terminals every usable position is exposed to a sentry. Clear only a hostile
    // guarding the approach, and fire from the previous goal, before moving into blast range.
    private void ClearTerminalApproach(Vector3d eyeOffset)
    {
        if (_mission.Soldiers is not { } soldiers || _mission.Trace is not { } trace)
        {
            return;
        }

        foreach (SoldierView guard in soldiers.SoldierViews)
        {
            if (guard.IsDead || !ConditionalContainerGate.IsTaskActive(guard.Soldier)
                || soldiers.BrainOf(guard) is not { PlayerIsEnemy: true, IsInvulnerable: false } brain
                || !_spots.Any(spot => Vector3d.Distance(guard.Position, spot) <= MissileExplosion.RadiusUnits))
            {
                continue;
            }

            Vector3d aim = guard.Position + new Vector3d(0, 0, 2048);
            if (Vector3d.Distance(_player.Body.Position, aim) > MissileExplosion.RadiusUnits
                && !soldiers.SoldierViews.Any(other => !other.IsDead && !ReferenceEquals(other, guard)
                    && Vector3d.Distance(other.Position, aim) <= MissileExplosion.RadiusUnits)
                && _spots.All(spot => SoldierSightQueries.HasLineOfSight(
                    trace, brain.Eye.Position, spot + eyeOffset, Igi1HumanAi.MinimumSightVisibility)))
            {
                Rocket(aim);
                return;
            }
        }
    }

    private void NextSpot()
    {
        _spot = (_spot + 1) % Math.Max(1, _spots.Count);
        _spotSince = _goalTicks + 1;
        _useStep = 0;
    }

    // The LAW rocket's blast (0x428390): radius 10240, falloff 7168, damage 5, weapon 12.
    private void Kill(GameTask soldier)
    {
        if (_goalTicks % 30 != 0)
        {
            return;
        }

        foreach (SoldierView view in _mission.Soldiers?.SoldierViews ?? [])
        {
            if (ReferenceEquals(view.Soldier, soldier) && !view.IsDead)
            {
                Rocket(view.Position + new Vector3d(0, 0, 2048));
            }
        }
    }

    private void Blow(GameTask target)
    {
        if (_goalTicks % 30 != 0)
        {
            return;
        }

        if (_mission.Destructibles?.Objects.FirstOrDefault(o => ReferenceEquals(o.Owner, target)) is { } item)
        {
            Rocket(item.PositionUnits);
        }
        else if (target is GameTask declared && ReadByParameters(declared) && declared.TryGetScriptValue("Position", out Vector3d at))
        {
            Rocket(at);
        }
    }

    // Every soldier death, as it happens: a mission that fails on one says which.
    private void WatchDeaths()
    {
        foreach (SoldierView view in _mission.Soldiers?.SoldierViews ?? [])
        {
            if (view.IsDead && _dead.Add(view.Soldier))
            {
                Note($"{view.Soldier.Name} died at {Fmt(view.Position)}, player at {Fmt(_player.Body.Position)}");
            }
        }
    }

    private void Rocket(Vector3d at)
    {
        _hosting.Record?.Invoke(FormattableString.Invariant($"{BlastCommand} {at.X:R} {at.Y:R} {at.Z:R}"));
        Blast(_game, at);
    }

    // The solver stands, turns and sets off its blasts outside the player's input, so its run's replay holds each as a command
    // of its own, given again by ApplyRecorded on the tick it came before.
    private const string BodyCommand = "solver-body";
    private const string LookCommand = "solver-look";
    private const string BlastCommand = "solver-blast";

    private void Move(Vector3d at)
    {
        _hosting.Record?.Invoke(FormattableString.Invariant($"{BodyCommand} {at.X:R} {at.Y:R} {at.Z:R}"));
        _player.Body.Position = at;
    }

    private void Look(float yaw, float pitch)
    {
        _hosting.Record?.Invoke(FormattableString.Invariant($"{LookCommand} {yaw:R} {pitch:R}"));
        _player.Body.Yaw = yaw;
        _player.Body.Pitch = pitch;
    }

    private static void Blast(Igi1Gameplay game, Vector3d at) => game.Blasts.Explode(
        at,
        MissileExplosion.RadiusUnits,
        MissileExplosion.FalloffUnits,
        MissileExplosion.DamageFactor,
        WeaponCategory.Grenade,
        sourceWeaponId: DestructibleObjectRegistry.CarDestroyingWeaponId);

    /// <summary>Gives a replay the solver's own move it recorded, on the tick it came before.</summary>
    /// <param name="player">The replay's player, once up.</param>
    /// <param name="game">The replay's gameplay.</param>
    /// <param name="words">The command's words.</param>
    public static void ApplyRecorded(PlayerCamera? player, Igi1Gameplay game, string[] words)
    {
        static double D(string text) => double.Parse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture);
        static float F(string text) => float.Parse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture);
        switch (words)
        {
            case [BodyCommand, string x, string y, string z] when player is not null:
                player.Body.Position = new Vector3d(D(x), D(y), D(z));
                break;
            case [LookCommand, string yaw, string pitch] when player is not null:
                player.Body.Yaw = F(yaw);
                player.Body.Pitch = F(pitch);
                break;
            case [BlastCommand, string x, string y, string z]:
                Blast(game, new Vector3d(D(x), D(y), D(z)));
                break;
        }
    }
}
