using OpenIGI.Game.Modifiers;
using OpenIGI.Net;

namespace OpenIGI.Game.Multiplayer;

/// <summary>
/// The rules a co-op server hands every player beyond modern aim: the mission modifiers it plays under and their seed, said in
/// its welcome and again as it goes to each map, so a client's level is laid out, kitted and ruled as the server's is. Not
/// retail, which had no modifiers.
/// </summary>
/// <remarks>
/// Only what changes what the level does is handed on (<see cref="ModifierInfo.InMultiplayer"/> and the simulation's own): a
/// player's HUD stays theirs, and the headshot slow motion is a single player's alone.
/// </remarks>
public static class SessionRules
{
    // The most settings a rules block may carry, against a malformed one.
    private const int MaxSettings = 64;

    /// <summary>The server's rules as it plays now.</summary>
    /// <returns>Each setting and its value.</returns>
    public static IReadOnlyList<(string Name, string Value)> Current() =>
        [.. MissionModifiers.Current.Settings().Where(static s => s.Name != ModifierCVars.NoHud.Name && s.Name != ModifierCVars.HeadshotSlowMotion.Name)];

    /// <summary>Writes the server's rules into a message.</summary>
    /// <param name="writer">The message.</param>
    public static void Write(BitWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        IReadOnlyList<(string Name, string Value)> rules = Current();
        writer.WriteVarUInt((uint)rules.Count);
        foreach ((string name, string value) in rules)
        {
            writer.WriteString(name, 32);
            writer.WriteString(value, 16);
        }
    }

    /// <summary>Reads a server's rules from a message.</summary>
    /// <param name="reader">The message.</param>
    /// <returns>The rules, or <see langword="null"/> for a block that is not one.</returns>
    public static IReadOnlyList<(string Name, string Value)>? Read(ref BitReader reader)
    {
        uint count = reader.ReadVarUInt();
        if (count > MaxSettings)
        {
            return null;
        }

        List<(string Name, string Value)> rules = [];
        for (int i = 0; i < count; i++)
        {
            rules.Add((reader.ReadString(32), reader.ReadString(16)));
        }

        return reader.IsOverflowed ? null : rules;
    }

    /// <summary>
    /// The modifiers a client plays under for a server's rules: the server's, with what is the player's own kept -- their HUD --
    /// and the single player's slow motion off.
    /// </summary>
    /// <param name="rules">The server's rules.</param>
    /// <param name="own">The player's own modifiers.</param>
    /// <returns>The modifiers.</returns>
    public static MissionModifiers For(IReadOnlyList<(string Name, string Value)> rules, MissionModifiers own)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(own);
        return MissionModifiers.FromSettings(rules) with { NoHud = own.NoHud, HeadshotSlowMotion = false };
    }
}
