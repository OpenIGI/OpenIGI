using System.Globalization;
using System.Text;

namespace OpenIGI.Game.Hardcore;

/// <summary>A gun a hardcore run carries on, and the rounds in its clip.</summary>
/// <param name="Weapon">The weapon, by the game's weapon id.</param>
/// <param name="Rounds">The rounds in its clip.</param>
public readonly record struct CarriedGun(int Weapon, int Rounds);

/// <summary>A block of loose rounds a hardcore run carries on.</summary>
/// <param name="Ammo">The ammunition, by the game's ammunition id.</param>
/// <param name="Count">How many.</param>
public readonly record struct CarriedAmmo(int Ammo, int Count);

/// <summary>
/// What a hardcore run carries from one mission into the next: the guns in the order they were picked up with the rounds in
/// each, the loose rounds, the gun in hand, and how much health is left. A mission of the run after the first starts with this
/// in place of the kit its level hands out.
/// </summary>
/// <remarks>
/// <para>
/// It travels as a short code (<see cref="ToCode"/>) in a setting a replay records, so the checker plays each mission again from
/// exactly the kit it began with, and the boards chain one mission's end to the next one's start by comparing two codes. The code
/// is canonical -- the loose rounds sorted, every number in one form -- so the same kit always writes the same text.
/// </para>
/// <para>
/// Health is kept in thousandths of the whole, so what one mission ends on and what the next starts with are the same number
/// however it is written.
/// </para>
/// </remarks>
/// <param name="Guns">The guns, first picked up first.</param>
/// <param name="Ammunition">The loose rounds, by ammunition id.</param>
/// <param name="InHand">The weapon in hand, by weapon id; -1 for none.</param>
/// <param name="Health">The health left, in thousandths of the whole.</param>
public sealed record CarriedKit(IReadOnlyList<CarriedGun> Guns, IReadOnlyList<CarriedAmmo> Ammunition, int InHand, int Health)
{
    /// <summary>A whole health, in the thousandths <see cref="Health"/> counts in.</summary>
    public const int FullHealth = 1000;

    // The code's version, its first field: a code of another is not read.
    private const string Version = "1";

    /// <summary>Gets the health left as a fraction, from one down to nought.</summary>
    public float HealthFraction => Health / (float)FullHealth;

    /// <summary>Makes a kit, held to its canonical form: the loose rounds by id, none empty; health within a whole.</summary>
    /// <param name="guns">The guns, first picked up first.</param>
    /// <param name="ammunition">The loose rounds.</param>
    /// <param name="inHand">The weapon in hand; -1 for none.</param>
    /// <param name="healthFraction">The health left, from one down to nought.</param>
    /// <returns>The kit.</returns>
    public static CarriedKit Of(IEnumerable<CarriedGun> guns, IEnumerable<CarriedAmmo> ammunition, int inHand, float healthFraction)
    {
        ArgumentNullException.ThrowIfNull(guns);
        ArgumentNullException.ThrowIfNull(ammunition);
        int health = (int)MathF.Round(Math.Clamp(healthFraction, 0f, 1f) * FullHealth);
        return new CarriedKit(
            [.. guns.Where(static g => g.Weapon >= 0).Select(static g => g with { Rounds = Math.Max(0, g.Rounds) })],
            [.. ammunition.Where(static a => a.Ammo >= 0 && a.Count > 0).GroupBy(static a => a.Ammo).OrderBy(static g => g.Key).Select(static g => new CarriedAmmo(g.Key, g.Sum(static a => a.Count)))],
            inHand < 0 ? -1 : inHand,
            Math.Max(1, health));
    }

    /// <summary>Writes the kit as its code: <c>1.h.guns.ammunition.hand</c>, every number in base 36, a gun as <c>id-rounds</c>
    /// and the entries of a list joined by <c>_</c>.</summary>
    /// <returns>The code.</returns>
    public string ToCode()
    {
        var code = new StringBuilder(Version).Append('.').Append(Base36(Health)).Append('.');
        code.AppendJoin('_', Guns.Select(static g => Base36(g.Weapon) + "-" + Base36(g.Rounds))).Append('.');
        code.AppendJoin('_', Ammunition.Select(static a => Base36(a.Ammo) + "-" + Base36(a.Count))).Append('.');
        code.Append(InHand < 0 ? "x" : Base36(InHand));
        return code.ToString();
    }

    /// <summary>Reads a kit's code.</summary>
    /// <param name="code">The code.</param>
    /// <param name="kit">Receives the kit.</param>
    /// <returns>Whether it is one: of this version, every field well formed.</returns>
    public static bool TryParse(string? code, out CarriedKit kit)
    {
        kit = null!;
        string[] fields = (code ?? string.Empty).Split('.');
        if (fields.Length != 5 || fields[0] != Version || !TryBase36(fields[1], out int health))
        {
            return false;
        }

        if (!TryPairs(fields[2], out List<(int A, int B)> guns) || !TryPairs(fields[3], out List<(int A, int B)> ammo))
        {
            return false;
        }

        int hand = -1;
        if (fields[4] != "x" && !TryBase36(fields[4], out hand))
        {
            return false;
        }

        kit = Of(guns.Select(static p => new CarriedGun(p.A, p.B)), ammo.Select(static p => new CarriedAmmo(p.A, p.B)), hand, health / (float)FullHealth);
        return kit.ToCode() == code;
    }

    /// <inheritdoc/>
    public override string ToString() => ToCode();

    // A list field: empty, or id-count pairs joined by underscores.
    private static bool TryPairs(string field, out List<(int A, int B)> pairs)
    {
        pairs = [];
        if (field.Length == 0)
        {
            return true;
        }

        foreach (string entry in field.Split('_'))
        {
            string[] parts = entry.Split('-');
            if (parts.Length != 2 || !TryBase36(parts[0], out int a) || !TryBase36(parts[1], out int b))
            {
                return false;
            }

            pairs.Add((a, b));
        }

        return true;
    }

    private static string Base36(int value)
    {
        if (value == 0)
        {
            return "0";
        }

        var digits = new StringBuilder();
        for (int rest = value; rest > 0; rest /= 36)
        {
            digits.Insert(0, "0123456789abcdefghijklmnopqrstuvwxyz"[rest % 36]);
        }

        return digits.ToString();
    }

    private static bool TryBase36(string text, out int value)
    {
        value = 0;
        if (text.Length is 0 or > 6)
        {
            return false;
        }

        foreach (char c in text)
        {
            int digit = c is >= '0' and <= '9' ? c - '0' : c is >= 'a' and <= 'z' ? c - 'a' + 10 : -1;
            if (digit < 0)
            {
                return false;
            }

            value = (value * 36) + digit;
        }

        return true;
    }

    /// <summary>The kit as a line for a log.</summary>
    /// <returns>The line.</returns>
    public string Describe() => string.Create(
        CultureInfo.InvariantCulture,
        $"{Guns.Count} guns, {Ammunition.Sum(static a => a.Count)} loose rounds, {HealthFraction:P0} health");
}
