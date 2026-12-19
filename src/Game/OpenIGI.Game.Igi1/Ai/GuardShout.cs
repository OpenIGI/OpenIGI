using System.Globalization;

namespace OpenIGI.Game.Igi1.Ai;

/// <summary>The shouts a guard makes at an enemy found: the only words the game's guards have.</summary>
internal static class GuardShout
{
    /// <summary>How many there are.</summary>
    public const int Count = 6;

    /// <summary>Gets the name of one of them, as the level's sounds define it.</summary>
    /// <param name="number">Which, from one to <see cref="Count"/>.</param>
    /// <returns>The sound's name.</returns>
    public static string Name(int number) => string.Create(CultureInfo.InvariantCulture, $"detected_{number:00}");
}
