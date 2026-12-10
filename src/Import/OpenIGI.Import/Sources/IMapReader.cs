using System.Globalization;
using OpenIGI.Import.Scene;

namespace OpenIGI.Import.Sources;

/// <summary>What a map is for, as its starts and zones say.</summary>
public enum MapKind
{
    /// <summary>Bomb defusal: it has bomb sites.</summary>
    BombDefusal,

    /// <summary>Hostage rescue: it has hostages.</summary>
    HostageRescue,

    /// <summary>Anything else: deathmatch arenas, training, assassination.</summary>
    Other,
}

/// <summary>A map in a folder, at a glance: enough to choose it from a list without importing it.</summary>
/// <param name="Path">The file.</param>
/// <param name="Name">Its name.</param>
/// <param name="Game">The game it is for, as <c>cs16</c>.</param>
/// <param name="Bytes">Its size.</param>
/// <param name="Attackers">How many starts the attacking side has.</param>
/// <param name="Defenders">How many the defending side has.</param>
/// <param name="Sites">How many bomb sites.</param>
/// <param name="Hostages">How many hostages.</param>
public sealed record MapSummary(string Path, string Name, string Game, long Bytes, int Attackers, int Defenders, int Sites, int Hostages)
{
    /// <summary>Gets what the map is for.</summary>
    public MapKind Kind => Sites > 0 ? MapKind.BombDefusal : Hostages > 0 ? MapKind.HostageRescue : MapKind.Other;

    /// <summary>Gets a line for a list: what it is for and how many play it.</summary>
    public string Description => Kind switch
    {
        MapKind.BombDefusal => string.Create(CultureInfo.InvariantCulture, $"Bomb defusal · {Sites} site{(Sites == 1 ? string.Empty : "s")} · {Attackers} + {Defenders} starts"),
        MapKind.HostageRescue => string.Create(CultureInfo.InvariantCulture, $"Hostage rescue · {Hostages} hostage{(Hostages == 1 ? string.Empty : "s")} · {Attackers} + {Defenders} starts"),
        _ => string.Create(CultureInfo.InvariantCulture, $"{Attackers} + {Defenders} starts"),
    };

    /// <summary>Gets whether every multiplayer mode can be played on it: both sides start somewhere.</summary>
    public bool IsPlayable => Attackers > 0 && Defenders > 0;
}

/// <summary>A game's maps installed on this machine.</summary>
/// <param name="Reader">What reads them.</param>
/// <param name="MapsFolder">Where they are.</param>
/// <param name="Maps">How many there are.</param>
public sealed record MapInstall(IMapReader Reader, string MapsFolder, int Maps);

/// <summary>Reads one game's maps into the neutral scene: one implementation a source game.</summary>
public interface IMapReader
{
    /// <summary>Gets the game, as a map key names it (<c>cs16</c>).</summary>
    string Game { get; }

    /// <summary>Gets the game's name, as a person knows it.</summary>
    string DisplayName { get; }

    /// <summary>Gets the reader's version, which a map's fingerprint includes.</summary>
    string Version { get; }

    /// <summary>Gets where Steam installs the game's maps, relative to a library's <c>steamapps/common</c>.</summary>
    string SteamMapsFolder { get; }

    /// <summary>Gets whether this reads a file.</summary>
    /// <param name="head">Its first bytes (at least eight).</param>
    /// <returns><see langword="true"/> when it does.</returns>
    bool CanRead(ReadOnlySpan<byte> head);

    /// <summary>Summarises a map from its entities alone.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The summary, or <see langword="null"/> when it is not a map this reads.</returns>
    MapSummary? Summarize(string path);

    /// <summary>Reads a map, finding its files in the game folders around it.</summary>
    /// <param name="path">The file.</param>
    /// <param name="cancel">Stops it.</param>
    /// <returns>The scene.</returns>
    ImportedScene Read(string path, CancellationToken cancel);
}

/// <summary>Finds the maps the given readers read: installed by Steam, or in any folder.</summary>
public static class MapSources
{
    /// <summary>Gets every game whose maps are installed here.</summary>
    /// <param name="readers">The readers.</param>
    /// <returns>Each installed game's maps.</returns>
    public static IReadOnlyList<MapInstall> Installed(IEnumerable<IMapReader> readers)
    {
        ArgumentNullException.ThrowIfNull(readers);
        IReadOnlyList<string> libraries = SteamLibraries.Find();
        List<MapInstall> found = [];
        foreach (IMapReader reader in readers)
        {
            string? folder = libraries.Select(l => Path.Combine(l, "steamapps", "common", reader.SteamMapsFolder)).FirstOrDefault(Directory.Exists);
            if (folder is not null && Directory.EnumerateFiles(folder, "*.bsp").Count() is int count and > 0)
            {
                found.Add(new MapInstall(reader, folder, count));
            }
        }

        return found;
    }

    /// <summary>Gets the reader for a file.</summary>
    /// <param name="path">The file.</param>
    /// <param name="readers">The readers.</param>
    /// <returns>The reader, or <see langword="null"/> when none reads it.</returns>
    public static IMapReader? ReaderFor(string path, IEnumerable<IMapReader> readers)
    {
        ArgumentNullException.ThrowIfNull(readers);
        Span<byte> head = stackalloc byte[16];
        try
        {
            using FileStream stream = File.OpenRead(path);
            int read = stream.ReadAtLeast(head, head.Length, throwOnEndOfStream: false);
            byte[] start = head[..read].ToArray();
            return readers.FirstOrDefault(r => r.CanRead(start));
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Summarises every map in a folder that one of the readers reads.</summary>
    /// <param name="folder">The folder.</param>
    /// <param name="readers">The readers.</param>
    /// <returns>The maps, by name.</returns>
    public static IReadOnlyList<MapSummary> List(string folder, IEnumerable<IMapReader> readers)
    {
        ArgumentNullException.ThrowIfNull(readers);
        IMapReader[] all = [.. readers];
        if (!Directory.Exists(folder))
        {
            return [];
        }

        return [.. Directory.EnumerateFiles(folder, "*.bsp")
            .Select(p => ReaderFor(p, all)?.Summarize(p))
            .OfType<MapSummary>()
            .OrderBy(static m => m.Name, StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>Counts a map's starts, sites and hostages from its entities, as each game names them.</summary>
    /// <param name="path">The file.</param>
    /// <param name="game">The game.</param>
    /// <param name="entities">Its entities.</param>
    /// <param name="attackerStart">The class of an attacking side's start.</param>
    /// <param name="defenderStart">The class of a defending side's start.</param>
    /// <returns>The summary.</returns>
    public static MapSummary Summarize(string path, string game, IReadOnlyList<MapEntity> entities, string attackerStart, string defenderStart)
    {
        ArgumentNullException.ThrowIfNull(entities);
        int Count(params string[] classes) => entities.Count(e => classes.Contains(e.ClassName, StringComparer.OrdinalIgnoreCase));
        return new MapSummary(
            path,
            System.IO.Path.GetFileNameWithoutExtension(path),
            game,
            new FileInfo(path).Length,
            Count(attackerStart),
            Count(defenderStart),
            Count("func_bomb_target", "info_bomb_target"),
            Count("hostage_entity"));
    }
}
