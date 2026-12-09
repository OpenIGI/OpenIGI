using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace OpenIGI.Game.Modifiers;

/// <summary>
/// The day's challenge: one mission and one set of modifiers for every player on a day, worked out from the date alone, with a
/// board of its own (<c>daily-20261209</c>). Not retail.
/// </summary>
/// <remarks>
/// <para>
/// The date is UTC's, so every player's day turns over together. The set is always a randomizer -- the guards' posts shuffled by
/// the day's seed -- and two more modifiers the game being played reads, drawn from the ones fair to race on: nothing that hands
/// the player more than it takes (infinite ammunition, explosive rounds) and nothing that only changes the picture.
/// </para>
/// <para>
/// A run is the day's when its settings are the Modern rules with exactly the day's modifiers and the day said
/// (<see cref="ModifierCVars.Daily"/>); its rules are worked out again from them wherever it is checked
/// (<see cref="Replays.Ruleset.Of"/>), so the day's set is never taken on the run's word.
/// </para>
/// </remarks>
/// <param name="Date">The day.</param>
/// <param name="MissionIndex">Where the day's mission stands among the game's missions, as a draw to be taken modulo their count.</param>
/// <param name="Modifiers">The day's modifiers and seed.</param>
public sealed record DailyChallenge(DateOnly Date, int MissionIndex, MissionModifiers Modifiers)
{
    /// <summary>The prefix of a day's ruleset id.</summary>
    public const string RulesetPrefix = "daily-";

    /// <summary>Gets the day as <see cref="ModifierCVars.Daily"/> holds it, <c>yyyyMMdd</c>.</summary>
    public int Day => (Date.Year * 10000) + (Date.Month * 100) + Date.Day;

    /// <summary>Gets the day's ruleset id, which its board is kept under.</summary>
    public string RulesetId => RulesetPrefix + Day.ToString("D8", CultureInfo.InvariantCulture);

    /// <summary>Gets the day's name as a page says it, as <c>Daily · 9 Dec 2026</c>.</summary>
    public string Name => "Daily · " + Date.ToString("d MMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>The day's mission among a game's missions.</summary>
    /// <param name="missionIds">The game's missions, by id, in the campaign's order.</param>
    /// <returns>The mission's id, or <see langword="null"/> for a game with none.</returns>
    public int? MissionOf(IReadOnlyList<int> missionIds)
    {
        ArgumentNullException.ThrowIfNull(missionIds);
        return missionIds.Count == 0 ? null : missionIds[MissionIndex % missionIds.Count];
    }

    /// <summary>Puts the day's challenge in force: its modifiers, its seed, and the day.</summary>
    public void Apply()
    {
        Modifiers.Apply();
        ModifierCVars.Daily.Value = Day;
    }

    /// <summary>The challenge of today, by UTC.</summary>
    /// <param name="titleId">The game it is played in, by title id.</param>
    /// <returns>The challenge.</returns>
    public static DailyChallenge Today(string titleId) => For(DateOnly.FromDateTime(DateTime.UtcNow), titleId);

    /// <summary>A day's challenge.</summary>
    /// <param name="date">The day.</param>
    /// <param name="titleId">The game it is played in, by title id: only what it reads is drawn.</param>
    /// <returns>The challenge.</returns>
    public static DailyChallenge For(DateOnly date, string titleId)
    {
        ArgumentException.ThrowIfNullOrEmpty(titleId);
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(string.Create(CultureInfo.InvariantCulture, $"openigi-daily/{titleId}/{date:yyyyMMdd}")));
        uint Draw(int at) => BitConverter.ToUInt32(hash, at * 4);
        int seed = 1 + (int)(Draw(0) % 1_000_000u);
        MissionModifiers set = MissionModifiers.None with { Seed = seed };
        if (ModifierCatalog.Find("guard-posts") is { } posts && posts.IsOfferedIn(titleId))
        {
            set = set with { GuardPosts = true };
        }

        // Two of the fair ones the game reads, by the day's draws, each different.
        List<Func<MissionModifiers, MissionModifiers>> fair = [.. Fair.Where(f => ModifierCatalog.Find(f.Id) is { } m && m.IsOfferedIn(titleId)).Select(static f => f.Turn)];
        for (int pick = 0; pick < 2 && fair.Count > 0; pick++)
        {
            int at = (int)(Draw(2 + pick) % (uint)fair.Count);
            set = fair[at](set);
            fair.RemoveAt(at);
        }

        return new DailyChallenge(date, (int)(Draw(1) % 1024u), set);
    }

    /// <summary>The day a ruleset id names, for a day's.</summary>
    /// <param name="rulesetId">The id.</param>
    /// <param name="date">The day.</param>
    /// <returns>Whether it is a day's.</returns>
    public static bool TryParseRuleset(string? rulesetId, out DateOnly date)
    {
        date = default;
        return rulesetId is not null
            && rulesetId.StartsWith(RulesetPrefix, StringComparison.Ordinal)
            && DateOnly.TryParseExact(rulesetId[RulesetPrefix.Length..], "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    /// <summary>The day <see cref="ModifierCVars.Daily"/> holds.</summary>
    /// <param name="day">Its value.</param>
    /// <param name="date">The day.</param>
    /// <returns>Whether it is one.</returns>
    public static bool TryDay(int day, out DateOnly date)
    {
        date = default;
        return day > 0 && DateOnly.TryParseExact(day.ToString("D8", CultureInfo.InvariantCulture), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    // The modifiers fair to race on, by their catalog ids, and how each turns a set on.
    private static readonly (string Id, Func<MissionModifiers, MissionModifiers> Turn)[] Fair =
    [
        ("guard-weapons", static m => m with { GuardWeapons = true }),
        ("loadout", static m => m with { Loadout = LoadoutRandomizer.Random }),
        ("pickups", static m => m with { Pickups = true }),
        ("one-hit", static m => m with { OneHit = true }),
        ("no-medipacks", static m => m with { NoMedipacks = true }),
        ("ammo", static m => m with { Ammo = AmmoSupply.Scarce }),
        ("fail-on", static m => m with { FailOn = FailRule.Alarm }),
        ("sharp-guards", static m => m with { SharpGuards = true }),
        ("guard-health", static m => m with { GuardHealth = 1.5f }),
        ("speed", static m => m with { Speed = 1.3f }),
        ("gravity", static m => m with { Gravity = 0.75f }),
    ];
}
