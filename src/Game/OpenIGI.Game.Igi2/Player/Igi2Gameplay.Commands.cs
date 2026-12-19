using System.Globalization;
using OpenIGI.Core.Configuration;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.Igi2.Soldiers;

namespace OpenIGI.Game.Igi2.Player;

/// <content>The sequel's test commands: a move from behind staged at once, for a scripted capture to photograph.</content>
public sealed partial class Igi2Gameplay
{
    // The player the last mission brought up: what the commands stage things around.
    private Igi2TitlePlayer? _lastPlayer;

    /// <inheritdoc/>
    public void Register(ConsoleSystem console, IOpenIgiLogger logger)
    {
        ArgumentNullException.ThrowIfNull(console);
        ArgumentNullException.ThrowIfNull(logger);
        console.Commands.Add(
            "takedown_test",
            "Stands the player behind the nearest soldier and starts a move on it: takedown_test [choke|knockout|garrote].",
            context =>
            {
                if (_lastPlayer is not { Soldiers: { } soldiers } player)
                {
                    context.Warn("takedown_test needs a player and soldiers.");
                    logger.Warning("CloseCombat", $"takedown_test: no player ({_lastPlayer is not null}) or no soldiers.");
                    return;
                }

                CloseCombatMove move = CloseCombatMove.Choke;
                if (!string.IsNullOrEmpty(context[0]) &&
                    (!Enum.TryParse(context[0], ignoreCase: true, out move) || !Enum.IsDefined(move) || move == CloseCombatMove.None))
                {
                    context.Warn("Unknown takedown.");
                    return;
                }

                Igi2HumanPlayer human = player.Human;
                Igi2HumanSoldier? victim = soldiers.Bodies
                    .Where(soldier => !soldier.IsDead)
                    .MinBy(soldier => Vector3d.DistanceSquared(soldier.Position, human.Position));
                if (victim is null)
                {
                    context.Warn("No soldier to take.");
                    logger.Warning("CloseCombat", $"takedown_test: no soldier to take among {soldiers.Bodies.Count}.");
                    return;
                }

                human.StageCloseCombat(victim, move);
                string report = string.Create(CultureInfo.InvariantCulture, $"takedown_test: {move} on soldier at {victim.Position / 4096.0}.");
                context.Print(report);
                logger.Information("CloseCombat", report);
            });

        console.Commands.Add(
            "fight_test",
            "Stands the player in front of the nearest soldier and starts a fight: fight_test [answer|miss|counter|punched] [lethal].",
            context =>
            {
                if (_lastPlayer is not { Soldiers: { } soldiers } player)
                {
                    context.Warn("fight_test needs a player and soldiers.");
                    return;
                }

                Igi2HumanPlayer human = player.Human;
                if (soldiers.Bodies.Where(soldier => !soldier.IsDead).MinBy(soldier => Vector3d.DistanceSquared(soldier.Position, human.Position)) is not { } foe)
                {
                    context.Warn("No soldier to fight.");
                    return;
                }

                string mode = string.IsNullOrEmpty(context[0]) ? "answer" : context[0].ToLowerInvariant();
                bool lethal = string.Equals(context[1], "lethal", StringComparison.OrdinalIgnoreCase);
                human.Front.AnswersItself = mode is "answer" or "counter";
                human.StageFront(foe, lethal, mode is "counter" or "punched" ? OpenIGI.Game.CloseCombat.Front.FrontSide.Front : null);
                string report = string.Create(CultureInfo.InvariantCulture, $"fight_test: {mode}{(lethal ? " lethal" : string.Empty)} on soldier at {foe.Position / 4096.0}.");
                context.Print(report);
                logger.Information("CloseCombat", report);
            });
    }
}
