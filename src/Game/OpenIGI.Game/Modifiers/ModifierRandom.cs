using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Modifiers;

/// <summary>What a modifier's draws are for: each its own stream, so turning one randomizer on moves nothing another draws.</summary>
public enum ModifierDraw : uint
{
    /// <summary>The guards' guns.</summary>
    GuardWeapons = 1,

    /// <summary>The guards' posts.</summary>
    GuardPosts = 2,

    /// <summary>The player's kit.</summary>
    Loadout = 3,

    /// <summary>The level's pickups.</summary>
    Pickups = 4,

    /// <summary>A roguelike run's draws between its missions.</summary>
    Run = 5,
}

/// <summary>The modifiers' random streams: the engine's own generator, seeded from the run's seed, the mission and the use.</summary>
/// <remarks>
/// Never drawn from the game's own streams: their order is part of how the original plays (a guard's aim, a death cry), so a
/// modifier drawing one would change a run with nothing else changed. A stream here is made afresh for each use, so the same
/// seed and mission make the same level however often it is built: a restart, a save read onto it, the checker's replay.
/// </remarks>
public static class ModifierRandom
{
    /// <summary>A stream for one use in one mission.</summary>
    /// <param name="seed">The run's seed.</param>
    /// <param name="missionId">The mission.</param>
    /// <param name="stream">What the draws are for.</param>
    /// <returns>A stream no other use shares.</returns>
    public static IgiRandom For(int seed, int missionId, ModifierDraw stream)
    {
        IgiRandom random = IgiRandom.Seeded();
        random.Mix(unchecked((uint)seed));
        random.Mix(unchecked(((uint)missionId * 0x9E3779B1u) ^ ((uint)stream * 0x85EBCA6Bu)));

        // The words just mixed sit in the first draws; a few spent spread them through all three.
        for (int i = 0; i < 8; i++)
        {
            random.NextRaw();
        }

        return random;
    }

    /// <summary>Shuffles a list in place with a stream (Fisher-Yates).</summary>
    /// <typeparam name="T">What the list holds.</typeparam>
    /// <param name="random">The stream.</param>
    /// <param name="items">The list.</param>
    public static void Shuffle<T>(IgiRandom random, IList<T> items)
    {
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(items);
        for (int i = items.Count - 1; i > 0; i--)
        {
            int j = (int)(random.NextRaw() % (uint)(i + 1));
            (items[i], items[j]) = (items[j], items[i]);
        }
    }

    /// <summary>Picks one of a list with a stream.</summary>
    /// <typeparam name="T">What the list holds.</typeparam>
    /// <param name="random">The stream.</param>
    /// <param name="items">The list, not empty.</param>
    /// <returns>The pick.</returns>
    public static T Pick<T>(IgiRandom random, IReadOnlyList<T> items)
    {
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(items);
        return items[(int)(random.NextRaw() % (uint)items.Count)];
    }

    /// <summary>A fresh seed for the setup page's reroll, from the clock: not part of any run, which records the seed it got.</summary>
    /// <returns>A seed.</returns>
    public static int NewSeed() => System.Security.Cryptography.RandomNumberGenerator.GetInt32(1, 1_000_000);
}
