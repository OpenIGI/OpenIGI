using System.Globalization;
using OpenIGI.Core.Configuration;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.Igi1.Player;

namespace OpenIGI.Game.Igi1.World;

/// <summary>Console commands that stage a move from behind or a body drag at once, for a scripted capture to photograph.</summary>
internal static class Igi1CloseCombatCommands
{
    private const string Category = "CloseCombat";

    /// <summary>Registers <c>takedown_test</c> and <c>drag_test</c>.</summary>
    /// <param name="console">The console.</param>
    /// <param name="mission">The mission whose player and soldiers they stage.</param>
    /// <param name="logger">Where each report goes, for a headless run that has no scrollback.</param>
    public static void Register(ConsoleSystem console, MissionWorld mission, IOpenIgiLogger logger)
    {
        console.Commands.Add(
            "garrote_test",
            "Puts the garrote in the player's hands.",
            context =>
            {
                if (mission.Player?.Weapons is not { } weapons || !weapons.HasWeapon(Weapons.Igi1GarroteWeapon.Id))
                {
                    context.Warn("The player carries no garrote.");
                    return;
                }

                weapons.RequestWeapon(Weapons.Igi1GarroteWeapon.Id);
                logger.Information(Category, "garrote_test: the garrote is in hand.");
            });

        console.Commands.Add(
            "takedown_test",
            "Stands the player behind the nearest soldier and starts a move on it: takedown_test [choke|necksnap|knockout|garrote] [heading in degrees].",
            context =>
            {
                if (mission.Player is not { } player || mission.Soldiers is not { } soldiers)
                {
                    context.Warn("takedown_test needs a player and soldiers.");
                    return;
                }

                CloseCombatMove move = CloseCombatMove.Choke;
                if (!string.IsNullOrEmpty(context[0]) &&
                    (!Enum.TryParse(context[0], ignoreCase: true, out move) || !Enum.IsDefined(move) || move == CloseCombatMove.None))
                {
                    context.Warn("Unknown takedown.");
                    return;
                }

                if (Nearest(soldiers.CloseCombatTargets().Where(target => !target.IsDown && !target.IsExempt), player.Body.Position) is not { } victim)
                {
                    context.Warn("No soldier to take.");
                    return;
                }

                // Turned first to the heading asked for, in degrees, so a move can be staged at any heading.
                if (float.TryParse(context[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float degrees))
                {
                    Ai.SoldierSimulation.TurnForTest(victim, degrees * MathF.PI / 180f);
                }

                float heading = victim.Facing;
                double back = WorldUnits.FromMetres(CloseCombatTiming.StagingMetresOf(move));
                Vector3d at = new(
                    victim.Position.X + (SimMath.Sin(heading) * back),
                    victim.Position.Y - (SimMath.Cos(heading) * back),
                    victim.Position.Z);
                player.StandAt(at, -heading);
                player.BeginCloseCombat(new CloseCombatOffer(victim, move, move), lethal: false);
                Report(context, logger, string.Create(
                    CultureInfo.InvariantCulture,
                    $"takedown_test: {move} on soldier {victim.Id} at {Metres(victim.Position)}, facing {victim.Facing:0.###}; player at {Metres(at)}."));
            });

        console.Commands.Add(
            "fight_test",
            "Stands the player in front of the nearest soldier and starts a fight: fight_test [answer|miss|counter|punched] [high|low] [lethal] [heading in degrees].",
            context =>
            {
                if (mission.Player is not { } player || mission.Soldiers is not { } soldiers)
                {
                    context.Warn("fight_test needs a player and soldiers.");
                    return;
                }

                if (Nearest(soldiers.CloseCombatTargets().Where(target => !target.IsDown && !target.IsExempt), player.Body.Position) is not { } foe)
                {
                    context.Warn("No soldier to fight.");
                    return;
                }

                string mode = string.IsNullOrEmpty(context[0]) ? "answer" : context[0].ToLowerInvariant();
                bool low = string.Equals(context[1], "low", StringComparison.OrdinalIgnoreCase);
                bool lethal = string.Equals(context[2], "lethal", StringComparison.OrdinalIgnoreCase);

                // Turned first to a heading, in degrees, given as any later word that is a number: so a fight can be staged clear
                // of the wall a soldier happens to face.
                for (int word = 1; word < 4; word++)
                {
                    if (float.TryParse(context[word], NumberStyles.Float, CultureInfo.InvariantCulture, out float degrees))
                    {
                        Ai.SoldierSimulation.TurnForTest(foe, degrees * MathF.PI / 180f);
                        break;
                    }
                }

                // In front of it, a metre off, facing it.
                double ahead = WorldUnits.FromMetres(1.0);
                Vector3d at = new(foe.Position.X - (SimMath.Sin(foe.Facing) * ahead), foe.Position.Y + (SimMath.Cos(foe.Facing) * ahead), foe.Position.Z);
                player.StandAt(at, -(foe.Facing + MathF.PI));
                player.Front.AnswersItself = mode is "answer" or "counter";
                if (mode is "counter" or "punched")
                {
                    player.DefendFront(foe, OpenIGI.Game.CloseCombat.Front.FrontSide.Front);
                }
                else
                {
                    player.BeginFront(foe, lethal, low);
                }

                Report(context, logger, string.Create(CultureInfo.InvariantCulture, $"fight_test: {mode} {(low ? "low" : "high")}{(lethal ? " lethal" : string.Empty)} on soldier {foe.Id} at {Metres(foe.Position)}; player at {Metres(at)}."));
            });

        console.Commands.Add(
            "drag_test",
            "Takes hold of the nearest body on the ground, as use over it would: drag_test.",
            context =>
            {
                if (mission.Player is not { } player || mission.Soldiers is not { } soldiers)
                {
                    context.Warn("drag_test needs a player and soldiers.");
                    return;
                }

                IDraggableBody? body = soldiers.DraggableBodies()
                    .Where(candidate => candidate.CanBeDragged)
                    .MinBy(candidate => Vector3d.DistanceSquared(candidate.Hips, player.Body.Position));
                if (body is null)
                {
                    context.Warn("No body to drag.");
                    return;
                }

                // Stand past its right wrist, facing along the body, and take the wrist.
                Vector3d wrist = body.GripPoint(BodyGrip.RightHand);
                Vector3d along = body.Hips - wrist;
                float yaw = (float)SimMath.Atan2(along.X, along.Y);
                player.StandAt(wrist - (Flat(along) * WorldUnits.FromMetres(0.4)), yaw);
                player.Drag.Begin(body, BodyGrip.RightHand);
                Report(context, logger, string.Create(CultureInfo.InvariantCulture, $"drag_test: body {body.Id} by the right wrist at {Metres(wrist)}."));
            });

        console.Commands.Add(
            "takedown_state",
            "Reports the player's move under way and its victim, or the body in hand.",
            context =>
            {
                if (mission.Player is not { } player)
                {
                    context.Warn("takedown_state needs a player.");
                    return;
                }

                string move = player.CloseCombat.Clock is { } clock && player.CloseCombat.Victim is { } victim
                    ? string.Create(CultureInfo.InvariantCulture, $"{clock.Move} {clock.Phase} {clock.Progress:0.00}, victim {victim.Id} at {Metres(victim.Position)} down={victim.IsDown}")
                    : "no move";
                string drag = player.Drag.Body is { } body ? string.Create(CultureInfo.InvariantCulture, $"dragging {body.Id} hips {Metres(body.Hips)}") : "no body";
                string corpse = mission.Soldiers?.DraggableBodies().MinBy(b => Vector3d.DistanceSquared(b.Hips, player.Body.Position)) is { } dead
                    ? string.Create(CultureInfo.InvariantCulture, $"nearest body {dead.Id} hips {Metres(dead.Hips)} right ankle {Metres(dead.GripPoint(BodyGrip.RightFoot))} right wrist {Metres(dead.GripPoint(BodyGrip.RightHand))}")
                    : "no body down";
                Report(context, logger, string.Create(CultureInfo.InvariantCulture, $"takedown_state: {move}; {drag}; {corpse}; player at {Metres(player.Body.Position)}."));
            });
    }

    private static ICloseCombatTarget? Nearest(IEnumerable<ICloseCombatTarget> targets, Vector3d from) =>
        targets.MinBy(target => Vector3d.DistanceSquared(target.Position, from));

    private static Vector3d Flat(Vector3d v)
    {
        double length = Math.Sqrt((v.X * v.X) + (v.Y * v.Y));
        return length > 1e-6 ? new Vector3d(v.X / length, v.Y / length, 0.0) : Vector3d.UnitY;
    }

    private static string Metres(Vector3d units) => string.Create(
        CultureInfo.InvariantCulture,
        $"{units.X / WorldUnits.PerMetre:0.##},{units.Y / WorldUnits.PerMetre:0.##},{units.Z / WorldUnits.PerMetre:0.##}");

    private static void Report(ConsoleCommandContext context, IOpenIgiLogger logger, string report)
    {
        context.Print(report);
        logger.Information(Category, report);
    }
}
