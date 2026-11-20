using OpenIGI.Import.Sources;
using Xunit;

namespace OpenIGI.Import.Tests;

/// <summary>The Counter-Strike maps installed on this machine, for tests that read the player's own files and nothing else.</summary>
/// <remarks>
/// Found where Steam put the games, or where <c>OPENIGI_CS16_MAPS</c> says. Nothing read is kept: a test reads a map, checks
/// what it built, and lets it go. A machine without the games skips these tests.
/// </remarks>
internal static class InstalledMaps
{
    private static readonly Lazy<string?> Cs16 = new(static () =>
        Environment.GetEnvironmentVariable("OPENIGI_CS16_MAPS") is { Length: > 0 } set && Directory.Exists(set)
            ? set
            : SteamLibraries.FindGame("Half-Life", SteamLibraries.Find()) is { } game && Path.Combine(game, "cstrike", "maps") is { } maps && Directory.Exists(maps)
                ? maps
                : null);

    /// <summary>Gets the Counter-Strike 1.6 maps folder, or <see langword="null"/>.</summary>
    public static string? Cs16Maps => Cs16.Value;

    /// <summary>Gets the installed Counter-Strike 1.6 maps.</summary>
    public static IReadOnlyList<string> Cs16Files =>
        Cs16Maps is { } folder ? [.. Directory.EnumerateFiles(folder, "*.bsp").Order(StringComparer.OrdinalIgnoreCase)] : [];

    private static readonly Lazy<string?> Css = new(static () =>
        SteamLibraries.FindGame("counter-strike source", SteamLibraries.Find()) is { } game && Path.Combine(game, "cstrike", "maps") is { } maps && Directory.Exists(maps)
            ? maps
            : null);

    /// <summary>Gets the Counter-Strike: Source maps folder, or <see langword="null"/>.</summary>
    public static string? CssMaps => Css.Value;

    /// <summary>Gets the installed Counter-Strike: Source maps.</summary>
    public static IReadOnlyList<string> CssFiles =>
        CssMaps is { } folder ? [.. Directory.EnumerateFiles(folder, "*.bsp").Order(StringComparer.OrdinalIgnoreCase)] : [];
}

/// <summary>A fact that needs Counter-Strike: Source installed.</summary>
internal sealed class RequiresCssFactAttribute : FactAttribute
{
    public RequiresCssFactAttribute()
    {
        if (InstalledMaps.CssMaps is null)
        {
            Skip = "Counter-Strike: Source is not installed here.";
        }
    }
}

/// <summary>A fact that needs Counter-Strike 1.6 installed.</summary>
internal sealed class RequiresCs16FactAttribute : FactAttribute
{
    public RequiresCs16FactAttribute()
    {
        if (InstalledMaps.Cs16Maps is null)
        {
            Skip = "Counter-Strike 1.6 is not installed here (or set OPENIGI_CS16_MAPS).";
        }
    }
}
