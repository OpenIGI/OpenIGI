namespace OpenIGI.Game.Weapons;

/// <summary>
/// A calibre's name for people to read. Ammunition names in the scripts are language keys the game never shows, so the real
/// calibres are named by their own numbers (<see cref="AmmoType.CalibreId"/>), and any other by the weapons that fire it.
/// </summary>
public static class Calibres
{
    /// <summary>Names a calibre.</summary>
    /// <param name="calibre">The calibre's number.</param>
    /// <param name="weapons">The title's weapons, to name a calibre with no name of its own by what fires it; null for none.</param>
    /// <returns>The name.</returns>
    public static string Name(int calibre, WeaponTypeRegistry? weapons) => calibre switch
    {
        12 => "12 gauge",
        44 => ".44 Magnum",
        127 => "12.7 mm",
        357 => ".357 Magnum",
        556 => "5.56 mm",
        762 => "7.62 mm",
        919 => "9 mm",
        _ => FiredBy(calibre, weapons),
    };

    // A calibre named by the weapons that fire it.
    private static string FiredBy(int calibre, WeaponTypeRegistry? weapons)
    {
        string[] names = weapons is null ? [] : [.. weapons.Weapons.Where(w => w.CalibreId == calibre && w.DisplayName.Length > 0).Select(static w => w.DisplayName).Distinct(StringComparer.Ordinal)];
        return names.Length > 0
            ? "For the " + string.Join(" / ", names)
            : string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Calibre {calibre}");
    }
}
