using System.Text.RegularExpressions;

namespace OpenIGI.Import.Sources;

/// <summary>Finds the game folders Steam installed on this machine, so a map can be picked rather than browsed for.</summary>
/// <remarks>
/// Steam lists its libraries in <c>steamapps/libraryfolders.vdf</c> under its own folder; each library keeps its games in
/// <c>steamapps/common/&lt;folder&gt;</c>. Only the folders are read, never anything Steam itself owns.
/// </remarks>
public static partial class SteamLibraries
{
    /// <summary>Gets every Steam library on the machine.</summary>
    /// <returns>Each library's folder, Steam's own first; empty when Steam is not installed.</returns>
    public static IReadOnlyList<string> Find()
    {
        List<string> roots = [];
        foreach (string steam in SteamFolders())
        {
            string listing = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
            if (!File.Exists(listing))
            {
                continue;
            }

            roots.Add(steam);
            try
            {
                roots.AddRange(Parse(File.ReadAllText(listing)));
            }
            catch (IOException)
            {
                // A listing being written while it is read: the libraries found so far are still libraries.
            }
        }

        return [.. roots.Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase).Where(Directory.Exists)];
    }

    /// <summary>Gets a game's folder in whichever library holds it.</summary>
    /// <param name="folder">The game's folder under <c>steamapps/common</c>, as <c>Half-Life</c>.</param>
    /// <param name="libraries">The libraries to look in.</param>
    /// <returns>The folder, or <see langword="null"/> when no library holds it.</returns>
    public static string? FindGame(string folder, IEnumerable<string> libraries)
    {
        ArgumentNullException.ThrowIfNull(libraries);
        return libraries.Select(l => Path.Combine(l, "steamapps", "common", folder)).FirstOrDefault(Directory.Exists);
    }

    /// <summary>Gets an installed game's folder in this machine's Steam libraries.</summary>
    /// <param name="folder">The game's folder under <c>steamapps/common</c>, as <c>Half-Life</c>.</param>
    /// <returns>The folder, or <see langword="null"/> when it is not installed.</returns>
    public static string? Installed(string folder) => FindGame(folder, Find());

    /// <summary>Reads the library paths out of a <c>libraryfolders.vdf</c>.</summary>
    /// <param name="vdf">The file's text.</param>
    /// <returns>Each library's path.</returns>
    public static IReadOnlyList<string> Parse(string vdf)
    {
        ArgumentNullException.ThrowIfNull(vdf);
        return [.. PathEntry().Matches(vdf).Select(static m => m.Groups[1].Value.Replace(@"\\", @"\", StringComparison.Ordinal))];
    }

    private static IEnumerable<string> SteamFolders()
    {
        string? programFiles = Environment.GetEnvironmentVariable("ProgramFiles(x86)");
        if (!string.IsNullOrEmpty(programFiles))
        {
            yield return Path.Combine(programFiles, "Steam");
        }

        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        yield return Path.Combine(home, ".steam", "steam");
        yield return Path.Combine(home, ".local", "share", "Steam");
        yield return Path.Combine(home, "Library", "Application Support", "Steam");
    }

    [GeneratedRegex("\"path\"\\s+\"([^\"]+)\"", RegexOptions.CultureInvariant)]
    private static partial Regex PathEntry();
}
