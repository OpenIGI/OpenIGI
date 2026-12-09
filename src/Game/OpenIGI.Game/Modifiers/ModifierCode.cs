using System.Buffers.Binary;
using System.Text;

namespace OpenIGI.Game.Modifiers;

/// <summary>
/// A set of modifiers and its seed as a short code a player can read out or paste: <c>IGI-XXXX-XXXX-...</c>.
/// </summary>
/// <remarks>
/// <para>
/// Fourteen bytes -- a version, the switches packed into bits, the three scales in the steps the setup page offers, the seed,
/// the stepped modifiers two bits apiece, and a check byte -- written in Crockford's base 32, which reads the same whatever
/// the case and takes no 0/O or 1/I confusion. A scale between the page's steps is written to the nearest one. A version 1
/// code, eleven bytes and none of the stepped modifiers, still reads.
/// </para>
/// </remarks>
public static class ModifierCode
{
    private const string Prefix = "IGI";
    private const byte Version = 2;
    private const int Length = 14;
    private const int LengthV1 = 11;
    private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

    /// <summary>Writes a set as a code.</summary>
    /// <param name="modifiers">The set.</param>
    /// <returns>The code.</returns>
    public static string Encode(MissionModifiers modifiers)
    {
        ArgumentNullException.ThrowIfNull(modifiers);
        Span<byte> bytes = stackalloc byte[Length];
        bytes[0] = Version;
        bytes[1] = Bits(
            modifiers.GuardWeapons, modifiers.GuardPosts, modifiers.Pickups, modifiers.OneHit,
            modifiers.NoMedipacks, modifiers.SharpGuards, modifiers.InfiniteAmmo, modifiers.ExplosiveRounds);
        bytes[2] = (byte)(Bits(modifiers.NoHud, modifiers.HeadshotSlowMotion, modifiers.TimeLimit, false, false, false, false, false)
            | (((int)modifiers.Loadout & 3) << 3)
            | (((int)modifiers.FailOn & 3) << 5));
        bytes[3] = (byte)Math.Clamp((int)MathF.Round(modifiers.GuardHealth * 20f), 5, 80);
        bytes[4] = (byte)Math.Clamp((int)MathF.Round(modifiers.Gravity * 4f), 1, 4);
        bytes[5] = (byte)Math.Clamp((int)MathF.Round(modifiers.Speed * 10f), 10, 20);
        BinaryPrimitives.WriteInt32LittleEndian(bytes[6..10], modifiers.Seed);
        bytes[10] = (byte)(Steps(modifiers.Frailty) | (Steps(modifiers.DamageTaken) << 2) | (Steps(modifiers.GuardHearing) << 4) | (Steps(modifiers.Waves) << 6));
        bytes[11] = (byte)(Steps(modifiers.Regeneration) | (Steps(modifiers.SteadyAim) << 2) | (Steps(modifiers.Bounty) << 4) | (((int)modifiers.Ammo & 3) << 6));
        bytes[12] = (byte)((int)modifiers.Drops & 7);
        bytes[13] = Check(bytes[..13]);

        string text = ToBase32(bytes);
        StringBuilder code = new(Prefix);
        for (int i = 0; i < text.Length; i += 4)
        {
            code.Append('-').Append(text, i, Math.Min(4, text.Length - i));
        }

        return code.ToString();
    }

    /// <summary>Reads a code back into a set.</summary>
    /// <param name="code">The code, with or without its dashes, prefix and case.</param>
    /// <param name="modifiers">Receives the set when the code reads.</param>
    /// <returns>Whether it read: <see langword="false"/> for a mistyped code, whose check byte disagrees.</returns>
    public static bool TryDecode(string? code, out MissionModifiers modifiers)
    {
        modifiers = MissionModifiers.None;
        if (string.IsNullOrWhiteSpace(code))
        {
            return false;
        }

        string text = code.Trim().ToUpperInvariant().Replace("-", string.Empty, StringComparison.Ordinal)
            .Replace(" ", string.Empty, StringComparison.Ordinal);
        if (text.StartsWith(Prefix, StringComparison.Ordinal))
        {
            text = text[Prefix.Length..];
        }

        Span<byte> bytes = stackalloc byte[Length];
        if (TryFromBase32(text, bytes) && bytes[0] == Version && Check(bytes[..13]) == bytes[13])
        {
            modifiers = Common(bytes) with
            {
                TimeLimit = Bit(bytes[2], 2),
                Loadout = Choice<LoadoutRandomizer>((bytes[2] >> 3) & 3),
                FailOn = Choice<FailRule>((bytes[2] >> 5) & 3),
                GuardHealth = Math.Clamp(bytes[3], (byte)5, (byte)80) / 20f,
                Frailty = Choice<RuleStep>(bytes[10] & 3),
                DamageTaken = Choice<RuleStep>((bytes[10] >> 2) & 3),
                GuardHearing = Choice<RuleStep>((bytes[10] >> 4) & 3),
                Waves = Choice<RuleStep>((bytes[10] >> 6) & 3),
                Regeneration = Choice<RuleStep>(bytes[11] & 3),
                SteadyAim = Choice<RuleStep>((bytes[11] >> 2) & 3),
                Bounty = Choice<RuleStep>((bytes[11] >> 4) & 3),
                Ammo = Choice<AmmoSupply>((bytes[11] >> 6) & 3),
                Drops = Choice<DropSupply>(bytes[12] & 7),
            };
            return true;
        }

        // A version 1 code: its ammunition read by the names it had then, scarce one and starved two.
        Span<byte> old = stackalloc byte[LengthV1];
        if (!TryFromBase32(text, old) || old[0] != 1 || Check(old[..10]) != old[10])
        {
            return false;
        }

        modifiers = Common(old) with
        {
            Loadout = Choice<LoadoutRandomizer>((old[2] >> 2) & 3),
            Ammo = ((old[2] >> 4) & 3) switch { 1 => AmmoSupply.Scarce, 2 => AmmoSupply.Starved, _ => AmmoSupply.Normal },
            FailOn = Choice<FailRule>((old[2] >> 6) & 3),
            GuardHealth = Math.Clamp(old[3], (byte)1, (byte)16) / 4f,
        };
        return true;
    }

    // What both versions keep alike: the switches, gravity, speed and the seed.
    private static MissionModifiers Common(ReadOnlySpan<byte> bytes) => new()
    {
        GuardWeapons = Bit(bytes[1], 0),
        GuardPosts = Bit(bytes[1], 1),
        Pickups = Bit(bytes[1], 2),
        OneHit = Bit(bytes[1], 3),
        NoMedipacks = Bit(bytes[1], 4),
        SharpGuards = Bit(bytes[1], 5),
        InfiniteAmmo = Bit(bytes[1], 6),
        ExplosiveRounds = Bit(bytes[1], 7),
        NoHud = Bit(bytes[2], 0),
        HeadshotSlowMotion = Bit(bytes[2], 1),
        Gravity = Math.Clamp(bytes[4], (byte)1, (byte)4) / 4f,
        Speed = Math.Clamp(bytes[5], (byte)10, (byte)20) / 10f,
        Seed = Math.Max(0, BinaryPrimitives.ReadInt32LittleEndian(bytes[6..10])),
    };

    private static int Steps(RuleStep step) => (int)step & 3;

    private static byte Bits(bool b0, bool b1, bool b2, bool b3, bool b4, bool b5, bool b6, bool b7) =>
        (byte)((b0 ? 1 : 0) | (b1 ? 2 : 0) | (b2 ? 4 : 0) | (b3 ? 8 : 0) | (b4 ? 16 : 0) | (b5 ? 32 : 0) | (b6 ? 64 : 0) | (b7 ? 128 : 0));

    private static bool Bit(byte value, int bit) => (value & (1 << bit)) != 0;

    private static TEnum Choice<TEnum>(int value)
        where TEnum : struct, Enum =>
        Enum.IsDefined(typeof(TEnum), value) ? (TEnum)(object)value : default;

    // FNV-1a over the bytes, folded to one: a mistyped character changes it in all but one case in 256.
    private static byte Check(ReadOnlySpan<byte> bytes)
    {
        uint hash = 2166136261;
        foreach (byte b in bytes)
        {
            hash = (hash ^ b) * 16777619;
        }

        return (byte)(hash ^ (hash >> 8) ^ (hash >> 16) ^ (hash >> 24));
    }

    private static string ToBase32(ReadOnlySpan<byte> bytes)
    {
        StringBuilder text = new();
        int buffer = 0;
        int bits = 0;
        foreach (byte b in bytes)
        {
            buffer = (buffer << 8) | b;
            bits += 8;
            while (bits >= 5)
            {
                bits -= 5;
                text.Append(Alphabet[(buffer >> bits) & 31]);
            }
        }

        if (bits > 0)
        {
            text.Append(Alphabet[(buffer << (5 - bits)) & 31]);
        }

        return text.ToString();
    }

    private static bool TryFromBase32(string text, Span<byte> bytes)
    {
        if (text.Length != ((bytes.Length * 8) + 4) / 5)
        {
            return false;
        }

        int buffer = 0;
        int bits = 0;
        int written = 0;
        foreach (char raw in text)
        {
            // Crockford reads O as 0 and I or L as 1.
            char c = raw switch { 'O' => '0', 'I' or 'L' => '1', _ => raw };
            int value = Alphabet.IndexOf(c, StringComparison.Ordinal);
            if (value < 0)
            {
                return false;
            }

            buffer = (buffer << 5) | value;
            bits += 5;
            if (bits >= 8)
            {
                bits -= 8;
                if (written < bytes.Length)
                {
                    bytes[written++] = (byte)(buffer >> bits);
                }
            }
        }

        return written == bytes.Length;
    }
}
