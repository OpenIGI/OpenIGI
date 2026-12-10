using System.Security.Cryptography;
using OpenIGI.Formats.Textures;
using OpenIGI.Import.Scene;

namespace OpenIGI.Import.GoldSrc;

/// <summary>
/// The game folders a Half-Life map's files are found in, searched as the engine searches them: the map's own game first
/// (<c>cstrike</c>), its downloads, then the base game (<c>valve</c>).
/// </summary>
/// <remarks>
/// A map names its texture archives by the paths they had on its maker's machine (<c>\sierra\half-life\valve\cs_dust.wad</c>);
/// only the file name means anything here, and it is looked for in each folder in turn. Every file read is hashed into the
/// map's fingerprint, so two machines that built the same map from the same files agree they did.
/// </remarks>
internal sealed class GoldSrcFiles
{
    private static readonly string[] InstalledFolders = ["cstrike", "cstrike_downloads", "valve", "valve_downloads"];

    private readonly IReadOnlyList<string> _folders;
    private readonly List<(string Name, byte[] Hash)> _read = [];
    private readonly Dictionary<string, Wad3?> _wads = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Initializes a new instance of the <see cref="GoldSrcFiles"/> class.</summary>
    /// <param name="folders">The folders, searched in order.</param>
    public GoldSrcFiles(IReadOnlyList<string> folders) => _folders = folders ?? throw new ArgumentNullException(nameof(folders));

    /// <summary>
    /// Gets the folders a map is read with: the map's own folder, its game, its game's downloads, the base game; then the
    /// installed game's, so a map downloaded anywhere reads as one dropped into <c>cstrike</c> would.
    /// </summary>
    /// <param name="mapPath">The map file.</param>
    /// <param name="installed">The installed Half-Life folder (holding <c>cstrike</c> and <c>valve</c>), or <see langword="null"/> for none.</param>
    /// <returns>The folders that exist, in search order.</returns>
    public static IReadOnlyList<string> FoldersFor(string mapPath, string? installed)
    {
        string mapFolder = Path.GetDirectoryName(Path.GetFullPath(mapPath)) ?? ".";
        List<string> folders = [mapFolder];
        if (string.Equals(Path.GetFileName(mapFolder), "maps", StringComparison.OrdinalIgnoreCase)
            && Path.GetDirectoryName(mapFolder) is { } game && Path.GetDirectoryName(game) is { } root)
        {
            string name = Path.GetFileName(game);
            folders.AddRange([game, Path.Combine(root, name + "_downloads"), Path.Combine(root, "valve"), Path.Combine(root, "valve_downloads")]);
            if (!name.Equals("cstrike", StringComparison.OrdinalIgnoreCase))
            {
                folders.Add(Path.Combine(root, "cstrike"));
            }
        }

        if (installed is not null)
        {
            folders.AddRange(InstalledFolders.Select(f => Path.Combine(installed, f)));
        }

        return [.. folders.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>Gets the files read so far, each by name with its hash, for the map's fingerprint.</summary>
    public IReadOnlyList<(string Name, byte[] Hash)> Read => _read;

    /// <summary>Reads a file from the first folder that has it.</summary>
    /// <param name="relativePath">The file, relative to a game folder.</param>
    /// <returns>Its bytes, or <see langword="null"/> when no folder has it.</returns>
    public byte[]? Find(string relativePath)
    {
        foreach (string folder in _folders)
        {
            string path = Path.Combine(folder, relativePath);
            if (File.Exists(path))
            {
                byte[] bytes = File.ReadAllBytes(path);
                _read.Add((relativePath.Replace('\\', '/').ToLowerInvariant(), SHA256.HashData(bytes)));
                return bytes;
            }
        }

        return null;
    }

    /// <summary>Opens the texture archives a map's <c>wad</c> key names, in its order, the ones found.</summary>
    /// <param name="wadKey">The key's value: archive paths separated by semicolons.</param>
    /// <returns>The archives found.</returns>
    public IReadOnlyList<Wad3> Archives(string? wadKey)
    {
        List<Wad3> archives = [];
        foreach (string entry in (wadKey ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string name = entry.Replace('\\', '/').Split('/')[^1];
            if (!_wads.TryGetValue(name, out Wad3? wad))
            {
                wad = Find(name) is { } bytes ? Wad3.Read(bytes) : null;
                _wads.Add(name, wad);
            }

            if (wad is not null)
            {
                archives.Add(wad);
            }
        }

        return archives;
    }

    /// <summary>Reads the footstep types the game files give its textures (<c>sound/materials.txt</c>).</summary>
    /// <returns>The types, by name.</returns>
    public GoldSrcMaterialTypes MaterialTypes() =>
        GoldSrcMaterialTypes.Parse(Find("sound/materials.txt") is { } bytes ? System.Text.Encoding.Latin1.GetString(bytes) : string.Empty);

    /// <summary>Decodes a picture: the map's own copy, else the first archive holding it.</summary>
    /// <param name="texture">The map's entry for it.</param>
    /// <param name="archives">The archives, in the map's order.</param>
    /// <returns>The picture, or <see langword="null"/> when nothing holds it.</returns>
    public static TextureImage? Picture(BspTexture texture, IReadOnlyList<Wad3> archives)
    {
        if (!texture.Embedded.IsEmpty && MipTexture.Decode(texture.Embedded.Span) is { } own)
        {
            return own;
        }

        foreach (Wad3 wad in archives)
        {
            if (wad.TryGet(texture.Name, out ReadOnlyMemory<byte> record) && MipTexture.Decode(record.Span) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}

/// <summary>The footstep type a Half-Life game gives each texture, read from its <c>sound/materials.txt</c>.</summary>
/// <remarks>
/// Each line is a type letter and a texture name: <c>C</c> concrete, <c>M</c> metal, <c>D</c> dirt, <c>V</c> vent, <c>G</c>
/// grate, <c>T</c> tile, <c>S</c> slosh (water), <c>W</c> wood, <c>P</c> computer, <c>Y</c> glass, <c>N</c> snow, <c>F</c>
/// flesh. The engine compares the first twelve letters of a name, past any animation or random-tiling prefix
/// (<c>+0</c>, <c>-1</c>) and the cut-out and water marks (<c>{</c>, <c>!</c>); a texture it does not list is concrete.
/// </remarks>
internal sealed class GoldSrcMaterialTypes
{
    private const int Compared = 12;
    private readonly Dictionary<string, char> _types;

    private GoldSrcMaterialTypes(Dictionary<string, char> types) => _types = types;

    /// <summary>Reads the list.</summary>
    /// <param name="text">The file's text.</param>
    /// <returns>The types.</returns>
    public static GoldSrcMaterialTypes Parse(string text)
    {
        Dictionary<string, char> types = new(StringComparer.OrdinalIgnoreCase);
        foreach (string raw in text.Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length < 3 || line.StartsWith("//", StringComparison.Ordinal) || !char.IsLetter(line[0]) || !char.IsWhiteSpace(line[1]))
            {
                continue;
            }

            string name = Key(line[2..].Trim());
            if (name.Length > 0)
            {
                types.TryAdd(name, char.ToUpperInvariant(line[0]));
            }
        }

        return new GoldSrcMaterialTypes(types);
    }

    /// <summary>Gets what a texture is made of.</summary>
    /// <param name="texture">The texture's name.</param>
    /// <returns>Its surface.</returns>
    public SurfaceKind Of(string texture)
    {
        if (texture.StartsWith('!') || texture.StartsWith("water", StringComparison.OrdinalIgnoreCase))
        {
            return SurfaceKind.Water;
        }

        return _types.TryGetValue(Key(texture), out char type) ? type switch
        {
            'C' => SurfaceKind.Concrete,
            'M' => SurfaceKind.Metal,
            'D' => SurfaceKind.Dirt,
            'V' => SurfaceKind.MetalSheet,
            'G' => SurfaceKind.MetalGrate,
            'T' => SurfaceKind.Tile,
            'S' => SurfaceKind.Water,
            'W' => SurfaceKind.Wood,
            'P' => SurfaceKind.Plastic,
            'Y' => SurfaceKind.Glass,
            'N' => SurfaceKind.Snow,
            _ => SurfaceKind.Default,
        } : SurfaceKind.Concrete;
    }

    private static string Key(string name)
    {
        string trimmed = name;
        if (trimmed.Length >= 2 && trimmed[0] is '+' or '-')
        {
            trimmed = trimmed[2..];
        }

        trimmed = trimmed.TrimStart('{', '!', '~');
        return trimmed.Length > Compared ? trimmed[..Compared] : trimmed;
    }
}
