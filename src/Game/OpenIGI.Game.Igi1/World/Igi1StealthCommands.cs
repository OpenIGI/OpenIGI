using OpenIGI.Core.Configuration;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Numerics;
using System.Globalization;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Igi1.Ai;

namespace OpenIGI.Game.Igi1.World;

/// <summary>Console commands that stage what the modern mind knows at once, for a scripted capture to photograph.</summary>
internal static class Igi1StealthCommands
{
    private const string Category = "Stealth";

    /// <summary>Registers <c>lastknown_test</c> and <c>threat_test</c>.</summary>
    /// <param name="console">The console.</param>
    /// <param name="mission">The mission whose player and guards it stages.</param>
    /// <param name="logger">Where each report goes, for a headless run that has no scrollback.</param>
    public static void Register(ConsoleSystem console, MissionWorld mission, IOpenIgiLogger logger)
    {
        console.Commands.Add(
            "threat_test",
            "Turns the nearest soldier to the player and stands the player that far off him, facing him, for his meter to fill: threat_test [metres off].",
            context =>
            {
                if (mission.Player is not { } player || mission.Soldiers is not { } soldiers
                    || soldiers.CloseCombatTargets().Where(target => !target.IsDown).MinBy(target => Vector3d.DistanceSquared(target.Position, player.Body.Position)) is not { } soldier)
                {
                    context.Warn("threat_test needs a player and a standing soldier.");
                    return;
                }

                double off = (double.TryParse(context[0], NumberStyles.Float, CultureInfo.InvariantCulture, out double metres) && metres > 0.0 ? metres : 12.0)
                    * OpenIGI.Game.World.WorldScene.UnitsPerMetre;
                // Along the line from him to where the player stands, he turned to face it and the player to face him.
                double dx = player.Body.Position.X - soldier.Position.X, dy = player.Body.Position.Y - soldier.Position.Y;
                double length = Math.Max(1e-6, Math.Sqrt((dx * dx) + (dy * dy)));
                (dx, dy) = (dx / length, dy / length);
                Vector3d at = new(soldier.Position.X + (dx * off), soldier.Position.Y + (dy * off), player.Body.Position.Z);
                Ai.SoldierSimulation.TurnForTest(soldier, (float)SimMath.Atan2(-dx, dy));
                player.StandAt(at, (float)SimMath.Atan2(-dx, -dy));
                string report = string.Create(CultureInfo.InvariantCulture, $"threat_test: {off / OpenIGI.Game.World.WorldScene.UnitsPerMetre:0.#} m in front of soldier {soldier.Id}.");
                context.Print(report);
                logger.Information(Category, report);
            });

        console.Commands.Add(
            "lastknown_test",
            "Raises the alarm and has the guards see the player where they stand now, so they know of the place from here on: lastknown_test [metres to step back from it].",
            context =>
            {
                if (mission.Player is not { } player || mission.Soldiers?.Stealth?.Director is not { } director)
                {
                    context.Warn("lastknown_test needs a player and the modern AI.");
                    return;
                }

                director.Raise(BaseAlert.Alarm);
                director.ReportSighting(AiDetectionCandidate.PlayerId, player.Body.Position, director.Tick);
                double metre = OpenIGI.Game.World.WorldScene.UnitsPerMetre;
                Vector3d seen = player.Body.Position;
                if (double.TryParse(context[0], NumberStyles.Float, CultureInfo.InvariantCulture, out double back) && back > 0.0)
                {
                    // Stepped back from the place, still facing it, so it is in view.
                    float yaw = player.Yaw;
                    player.StandAt(new Vector3d(seen.X - (SimMath.Sin(yaw) * back * metre), seen.Y - (SimMath.Cos(yaw) * back * metre), seen.Z), yaw);
                }

                string report = string.Create(
                    CultureInfo.InvariantCulture,
                    $"lastknown_test: seen at {seen.X / metre:0.###},{seen.Y / metre:0.###},{seen.Z / metre:0.###} m facing {player.Yaw:0.####} on tick {director.Tick}.");
                context.Print(report);
                logger.Information(Category, report);
            });
    }
}
