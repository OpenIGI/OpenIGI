using OpenIGI.Game.Saves;

namespace OpenIGI.Game.Igi2.Soldiers;

/// <content>Which of the level's soldiers a move put down out cold rather than dead, as a save keeps it.</content>
public sealed partial class Igi2Soldiers
{
    /// <summary>The statement the marks are written under.</summary>
    public const string CloseCombatCall = "SaveCloseCombat";

    /// <summary>Makes the save's statement for which soldiers are out cold, by their place in the level's list.</summary>
    /// <param name="soldiers">Reads the level's soldiers as the save is written or read.</param>
    /// <returns>The statement. A save made before it reads as it did: every soldier down is dead.</returns>
    public static ISaveSection CloseCombatSection(Func<Igi2Soldiers?> soldiers)
    {
        ArgumentNullException.ThrowIfNull(soldiers);
        return new ExchangedSection(CloseCombatCall, exchange =>
        {
            IReadOnlyList<Igi2HumanSoldier> bodies = soldiers()?.Bodies ?? [];
            int[] down = [.. Enumerable.Range(0, bodies.Count).Where(index => bodies[index].IsUnconscious)];
            int[] read = exchange.Run(down, static (e, index) => e.Int(index));
            if (!exchange.IsReading)
            {
                return;
            }

            foreach (Igi2HumanSoldier body in bodies)
            {
                body.IsUnconscious = false;
            }

            foreach (int index in read.Where(index => index >= 0 && index < bodies.Count))
            {
                bodies[index].IsUnconscious = true;
            }
        });
    }
}
