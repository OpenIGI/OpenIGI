using OpenIGI.Game.CloseCombat.Animation;

namespace OpenIGI.Game.CloseCombat.Front;

/// <summary>How hard a foe is to put down face to face: which chain is fought against them.</summary>
public enum FrontFoe
{
    /// <summary>Someone who does not fight back: a single blow puts them out.</summary>
    Civilian,

    /// <summary>A soldier: one chain, answered in its window, puts them out.</summary>
    Guard,

    /// <summary>A hardened soldier: a longer chain, and a missed answer is shoved back at the attacker.</summary>
    Heavy,
}

/// <summary>Which side of the attacker a blow comes in from.</summary>
public enum FrontSide
{
    /// <summary>In front.</summary>
    Front,

    /// <summary>Behind.</summary>
    Back,

    /// <summary>On the left.</summary>
    Left,

    /// <summary>On the right.</summary>
    Right,
}

/// <summary>A take a face-to-face fight plays: its name, its length, and its marks.</summary>
/// <param name="Name">The take's name, as the motion file and the contact sheets know it.</param>
/// <param name="Seconds">How long it runs.</param>
/// <param name="Marks">Its marks, in order.</param>
public sealed record FrontTake(string Name, float Seconds, IReadOnlyList<MotionEvent> Marks);

/// <summary>
/// The takes of a face-to-face fight, and their marks. With the player's full motion present, a take's length and marks come from
/// it; without, from the measured fallbacks here, so the fight plays the same either way.
/// </summary>
public static class FrontTakes
{
    private const int Knockouts = 5;

    /// <summary>The first clip id the attacker's side of a take is built under, one a take in <see cref="Names"/> order.</summary>
    public const int FirstClipId = 1100;

    /// <summary>The first clip id the foe's side of a take is built under, one a take in <see cref="Names"/> order.</summary>
    public const int FirstVictimClipId = 1200;

    private static readonly FrontTake[] Measured = Build();

    private static readonly Dictionary<string, FrontTake> Fallbacks = Measured.ToDictionary(take => take.Name, StringComparer.Ordinal);

    private static readonly Dictionary<string, int> Indices = Measured.Select((take, index) => (take.Name, index)).ToDictionary(pair => pair.Name, pair => pair.index, StringComparer.Ordinal);

    /// <summary>Gets every take a fight can play, in a fixed order.</summary>
    public static IEnumerable<string> Names => Measured.Select(take => take.Name);

    /// <summary>Gets the clip id the attacker's side of a take is built under.</summary>
    /// <param name="name">The take.</param>
    /// <returns>The id.</returns>
    /// <exception cref="ArgumentException">No such take.</exception>
    public static int ClipId(string name) => FirstClipId + IndexOf(name);

    /// <summary>Gets the clip id the foe's side of a take is built under: what a game that only plays clips shows the foe by.</summary>
    /// <param name="name">The take.</param>
    /// <returns>The id.</returns>
    /// <exception cref="ArgumentException">No such take.</exception>
    public static int VictimClipId(string name) => FirstVictimClipId + IndexOf(name);

    private static int IndexOf(string name) => Indices.TryGetValue(name, out int index)
        ? index
        : throw new ArgumentException($"No face-to-face take named {name}.", nameof(name));

    /// <summary>Gets the opening take of a chain against a foe.</summary>
    /// <param name="foe">The foe.</param>
    /// <param name="low">Whether the chain goes in low rather than high.</param>
    /// <param name="round">Which chain of the fight this is, to vary a civilian's blow.</param>
    /// <returns>The take's name.</returns>
    public static string Attack(FrontFoe foe, bool low, int round) => foe switch
    {
        FrontFoe.Civilian => (Math.Abs(round) % Knockouts) switch
        {
            0 => "cc_knockout_01",
            1 => "cc_knockout_02",
            2 => "cc_knockout_03",
            3 => "cc_knockout_05",
            _ => "cc_knockout_06",
        },
        FrontFoe.Heavy => low ? "cc_heavy_low" : "cc_heavy_high",
        _ => low ? "cc_attack_low" : "cc_attack_high",
    };

    /// <summary>Gets the finish a guard's answered chain goes on to, or <see langword="null"/> where the chain finishes itself.</summary>
    /// <param name="foe">The foe.</param>
    /// <param name="low">Whether the chain went in low.</param>
    /// <param name="lethal">Whether the finish kills.</param>
    /// <returns>The take's name.</returns>
    public static string? Finish(FrontFoe foe, bool low, bool lethal) => foe switch
    {
        FrontFoe.Guard => (low, lethal) switch
        {
            (false, false) => "cc_attack_high_finish",
            (false, true) => "cc_attack_high_finish_02",
            (true, false) => "cc_attack_low_finish",
            (true, true) => "cc_attack_low_finish_02",
        },
        _ => null,
    };

    /// <summary>Gets the take a chain fails to when its window goes unanswered.</summary>
    /// <param name="foe">The foe.</param>
    /// <param name="low">Whether the chain went in low.</param>
    /// <returns>The take's name.</returns>
    public static string Fail(FrontFoe foe, bool low) => foe == FrontFoe.Heavy
        ? (low ? "cc_heavy_low_pushfail" : "cc_heavy_high_pushfail")
        : (low ? "cc_attack_low_finishfail" : "cc_attack_high_finishfail");

    /// <summary>Gets the attacker's answer to a blow coming in from a side.</summary>
    /// <param name="side">The side.</param>
    /// <returns>The take's name.</returns>
    public static string Counter(FrontSide side) => side switch
    {
        FrontSide.Back => "cc_counter_back",
        FrontSide.Left => "cc_counter_left",
        FrontSide.Right => "cc_counter_right",
        _ => "cc_counter_front",
    };

    /// <summary>Gets the blow taken when an incoming one goes unanswered.</summary>
    /// <param name="side">The side it came in from.</param>
    /// <returns>The take's name.</returns>
    public static string Punched(FrontSide side) => side switch
    {
        FrontSide.Left => "cc_npcpunch_left",
        FrontSide.Right => "cc_npcpunch_right",
        _ => "cc_npcpunch_front",
    };

    /// <summary>Gets a take: from the player's full motion when they keep it, else from the measured fallback.</summary>
    /// <param name="name">The take's name.</param>
    /// <returns>The take.</returns>
    /// <exception cref="ArgumentException">No such take.</exception>
    public static FrontTake Get(string name)
    {
        if (MotionLibrary.Current is { } motion && motion.TryGet(name, out MotionTake? take) && take.Events.Count > 0)
        {
            return new FrontTake(name, take.Duration, take.Events);
        }

        return Fallbacks.TryGetValue(name, out FrontTake? fallback)
            ? fallback
            : throw new ArgumentException($"No face-to-face take named {name}.", nameof(name));
    }

    private static MotionEvent Hit(float at) => new(MotionEventKind.Hit, at, at, MotionWindowSide.None, 0);

    private static MotionEvent Mark(MotionEventKind kind, float at) => new(kind, at, at, MotionWindowSide.None, 0);

    private static MotionEvent Window(float from, float to, MotionWindowSide side) => new(MotionEventKind.Window, from, to, side, 0);

    private static MotionEvent Failing(float at) => new(MotionEventKind.Fail, at, at, MotionWindowSide.None, 0);

    // The takes' lengths and marks as measured off the reference motion, for a game without the player's own motion file.
    private static FrontTake[] Build()
    {
        FrontTake[] takes =
        [
            new("cc_attack_high", 1.28f, [Hit(0.7812f), Mark(MotionEventKind.Commit, 0.7812f), Window(0.7812f, 0.9844f, MotionWindowSide.High), Mark(MotionEventKind.End, 0.9844f), Failing(0.9844f)]),
            new("cc_attack_high_finish", 1.76f, [Hit(0.1591f)]),
            new("cc_attack_high_finish_02", 2.52f, [Hit(0.1111f), Hit(0.4603f)]),
            new("cc_attack_high_finishfail", 2.2f, [Hit(0.3455f), Mark(MotionEventKind.Control, 0.6364f)]),
            new("cc_attack_low", 0.92f, [Hit(0.7391f), Mark(MotionEventKind.Commit, 0.7391f), Window(0.7391f, 0.9783f, MotionWindowSide.Low), Mark(MotionEventKind.End, 0.9783f), Failing(0.9783f)]),
            new("cc_attack_low_finish", 1.92f, [Hit(0.2449f)]),
            new("cc_attack_low_finish_02", 2.92f, [Hit(0.2162f)]),
            new("cc_attack_low_finishfail", 2.36f, [Hit(0.1864f), Mark(MotionEventKind.Control, 0.4237f)]),
            new("cc_heavy_high", 4.08f, [Hit(0.1373f), Window(0.2736f, 0.3235f, MotionWindowSide.High), Hit(0.2843f), Mark(MotionEventKind.Commit, 0.2883f), Failing(0.3272f), Hit(0.7009f)]),
            new("cc_heavy_high_pushfail", 2.6f, [Hit(0.2769f), Mark(MotionEventKind.End, 0.7692f)]),
            new("cc_heavy_low", 4.88f, [Hit(0.1311f), Hit(0.3197f), Mark(MotionEventKind.Commit, 0.3197f), Window(0.3197f, 0.3934f, MotionWindowSide.Low), Failing(0.4016f), Hit(0.625f), Hit(0.6838f)]),
            new("cc_heavy_low_pushfail", 2.28f, [Hit(0.2281f), Mark(MotionEventKind.End, 0.8246f)]),
            new("cc_knockout_01", 0.88f, [Hit(0.5f)]),
            new("cc_knockout_02", 0.88f, [Hit(0.3636f)]),
            new("cc_knockout_03", 1.68f, [Hit(0.2143f), Hit(0.5476f)]),
            new("cc_knockout_05", 1.48f, [Hit(0.2703f), Hit(0.6216f)]),
            new("cc_knockout_06", 0.88f, [Hit(0.5455f)]),
            new("cc_counter_front", 1.84f, [Window(0f, 0.2745f, MotionWindowSide.Counter), Mark(MotionEventKind.Commit, 0.2157f), Hit(0.413f), Mark(MotionEventKind.Control, 0.5f)]),
            new("cc_counter_back", 2.2f, [Window(0f, 0.297f, MotionWindowSide.Counter), Mark(MotionEventKind.Commit, 0.2364f), Hit(0.4727f), Mark(MotionEventKind.Control, 0.5455f)]),
            new("cc_counter_left", 1.96f, [Window(0f, 0.1833f, MotionWindowSide.Counter), Mark(MotionEventKind.Commit, 0.1224f), Hit(0.2245f), Mark(MotionEventKind.Control, 0.3061f)]),
            new("cc_counter_right", 1.6f, [Window(0f, 0.175f, MotionWindowSide.Counter), Mark(MotionEventKind.Commit, 0.1091f), Hit(0.225f), Mark(MotionEventKind.Control, 0.375f)]),
            new("cc_npcpunch_front", 1.24f, [Hit(0.1613f), Mark(MotionEventKind.Control, 0.1613f)]),
            new("cc_npcpunch_left", 1.28f, [Hit(0.1074f), Mark(MotionEventKind.Control, 0.2188f)]),
            new("cc_npcpunch_right", 1.32f, [Hit(0.1028f), Mark(MotionEventKind.Control, 0.2424f)]),
        ];
        return takes;
    }
}
