using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using OpenIGI.Formats.Textures;
using OpenIGI.Import.Scene;

namespace OpenIGI.Import.Source;

/// <summary>What a Source material draws with: its picture, its relief, how it shows what is behind it, and what it is made of.</summary>
/// <param name="Name">The material's name, relative to <c>materials/</c>.</param>
/// <param name="BaseTexture">Its picture's name, relative to <c>materials/</c>, or <see langword="null"/>.</param>
/// <param name="BumpMap">Its normal map's name, or <see langword="null"/>.</param>
/// <param name="Blend">How it shows what is behind it.</param>
/// <param name="Surface">What it is made of.</param>
/// <param name="TwoSided">Whether both faces are seen.</param>
/// <param name="IsTool">Whether it is a compile tool (clip, trigger, skybox…), never drawn.</param>
/// <param name="Colour">The colour it is drawn in when it has no picture -- water, its fog colour -- or <see langword="null"/>.</param>
internal sealed record SourceMaterial(string Name, string? BaseTexture, string? BumpMap, MaterialBlend Blend, SurfaceKind Surface, bool TwoSided, bool IsTool, Core.Graphics.Bgra32? Colour = null);

/// <summary>
/// The files a Source map is read with, searched as the engine searches them: the map's own packed files first, then the game
/// folders (<c>cstrike</c>, then <c>hl2</c>) loose and in their packages.
/// </summary>
/// <remarks>Every file read is hashed into the map's fingerprint, by its path, so two machines that read the same files agree.</remarks>
internal sealed class SourceFiles : IDisposable
{
    private static readonly string[] Packages = ["cstrike/cstrike_pak_dir.vpk", "hl2/hl2_textures_dir.vpk", "hl2/hl2_misc_dir.vpk"];
    private static readonly string[] GameFolders = ["cstrike", "hl2"];

    private readonly ZipArchive? _pak;
    private readonly IReadOnlyList<string> _folders;
    private readonly List<Vpk> _vpks = [];
    private readonly List<(string Name, byte[] Hash)> _read = [];
    private readonly Dictionary<string, SourceMaterial?> _materials = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Initializes a new instance of the <see cref="SourceFiles"/> class.</summary>
    /// <param name="pakFile">The map's packed files, a zip archive, or empty.</param>
    /// <param name="root">The game's install folder (holding <c>cstrike</c> and <c>hl2</c>), or <see langword="null"/> for the map's packed files alone.</param>
    /// <param name="downloaded">A downloaded map's own folder, searched after its packed files and before the game's, or <see langword="null"/>.</param>
    public SourceFiles(ReadOnlyMemory<byte> pakFile, string? root, string? downloaded = null)
    {
        if (pakFile.Length > 0)
        {
            try
            {
                _pak = new ZipArchive(new MemoryStream(pakFile.ToArray(), writable: false), ZipArchiveMode.Read);
            }
            catch (InvalidDataException)
            {
                _pak = null;
            }
        }

        List<string> folders = downloaded is not null && Directory.Exists(downloaded) ? [downloaded] : [];
        if (root is not null)
        {
            folders.AddRange(GameFolders.Select(f => Path.Combine(root, f)).Where(Directory.Exists));
            foreach (string package in Packages)
            {
                string path = Path.Combine(root, package);
                if (File.Exists(path) && Vpk.Open(path) is { } vpk)
                {
                    _vpks.Add(vpk);
                }
            }
        }

        _folders = folders;
    }

    /// <summary>Gets the files read so far, by path with their hashes, for the fingerprint.</summary>
    public IReadOnlyList<(string Name, byte[] Hash)> Read => _read;

    /// <summary>Gets the game's install folder for a map file: the folder above <c>cstrike/maps</c>.</summary>
    /// <param name="mapPath">The map.</param>
    /// <returns>The folder, or <see langword="null"/> when the map is not in a game's maps folder.</returns>
    public static string? RootFor(string mapPath)
    {
        string? maps = Path.GetDirectoryName(Path.GetFullPath(mapPath));
        string? game = maps is null ? null : Path.GetDirectoryName(maps);
        return game is not null && Path.GetFileName(maps)!.Equals("maps", StringComparison.OrdinalIgnoreCase) ? Path.GetDirectoryName(game) : null;
    }

    // A path as the game compares them: forward slashes, none doubled or leading, lower case.
    private static string Normal(string path)
    {
        string key = path.Replace('\\', '/');
        while (key.Contains("//", StringComparison.Ordinal))
        {
            key = key.Replace("//", "/", StringComparison.Ordinal);
        }

        return key.TrimStart('/').ToLowerInvariant();
    }

    /// <summary>Reads a file from the first place that holds it.</summary>
    /// <param name="path">The file, relative to a game folder.</param>
    /// <returns>Its bytes, or <see langword="null"/>.</returns>
    public byte[]? Find(string path)
    {
        string key = Normal(path);
        byte[]? bytes = null;
        if (_pak?.Entries.FirstOrDefault(e => e.FullName.Replace('\\', '/').Equals(key, StringComparison.OrdinalIgnoreCase)) is { } packed)
        {
            using Stream stream = packed.Open();
            using MemoryStream copy = new();
            stream.CopyTo(copy);
            bytes = copy.ToArray();
        }

        bytes ??= _folders.Select(f => Path.Combine(f, key)).Where(File.Exists).Select(File.ReadAllBytes).FirstOrDefault();
        bytes ??= _vpks.Select(v => v.Read(key)).FirstOrDefault(static b => b is not null);
        if (bytes is not null)
        {
            _read.Add((key, SHA256.HashData(bytes)));
        }

        return bytes;
    }

    /// <summary>Reads a material.</summary>
    /// <param name="name">Its name, relative to <c>materials/</c>, without <c>.vmt</c>.</param>
    /// <returns>It, or <see langword="null"/> when no file holds it.</returns>
    public SourceMaterial? Material(string name)
    {
        string key = Normal(name);
        if (_materials.TryGetValue(key, out SourceMaterial? known))
        {
            return known;
        }

        SourceMaterial? material = null;
        if (Find($"materials/{key}.vmt") is { } bytes)
        {
            (string shader, Dictionary<string, string> keys) = KeyValues.Read(Encoding.UTF8.GetString(bytes));

            // A patch material is another with some keys replaced or added.
            if (shader == "patch" && keys.TryGetValue("include", out string? include))
            {
                string included = include.Replace('\\', '/').ToLowerInvariant();
                included = included.StartsWith("materials/", StringComparison.Ordinal) ? included["materials/".Length..] : included;
                included = included.EndsWith(".vmt", StringComparison.Ordinal) ? included[..^4] : included;
                if (Find($"materials/{included}.vmt") is { } inner)
                {
                    (string innerShader, Dictionary<string, string> innerKeys) = KeyValues.Read(Encoding.UTF8.GetString(inner));
                    foreach ((string k, string v) in keys.Where(static e => e.Key != "include"))
                    {
                        innerKeys[k] = v;
                    }

                    (shader, keys) = (innerShader, innerKeys);
                }
            }

            bool Flag(string flag) => keys.TryGetValue(flag, out string? v) && v.Trim() is "1" or "true";

            // Water draws no picture of its own: a translucent sheet in its fog colour, seen from above and below.
            if (shader == "water")
            {
                material = new SourceMaterial(key, null, null, MaterialBlend.Translucent, SurfaceKind.Water, TwoSided: true, IsTool: false, Colour: FogColour(keys.GetValueOrDefault("$fogcolor")));
                _materials[key] = material;
                return material;
            }
            MaterialBlend blend = Flag("$additive") ? MaterialBlend.Additive
                : Flag("$translucent") ? MaterialBlend.Translucent
                : Flag("$alphatest") ? MaterialBlend.CutOut
                : MaterialBlend.Opaque;
            material = new SourceMaterial(
                key,
                keys.GetValueOrDefault("$basetexture"),
                keys.GetValueOrDefault("$bumpmap") ?? keys.GetValueOrDefault("$normalmap"),
                blend,
                Surfaces.Of(keys.GetValueOrDefault("$surfaceprop"), key),
                Flag("$nocull"),
                key.StartsWith("tools/", StringComparison.Ordinal) || shader is "toolsnodraw");
        }

        _materials[key] = material;
        return material;
    }

    // A "{r g b}" or "[r g b]" colour, 0 to 255 or 0 to 1, as water's fog colour is written; a murky green when absent.
    private static Core.Graphics.Bgra32 FogColour(string? text)
    {
        double[] parts = [.. (text ?? string.Empty).Trim('{', '}', '[', ']', ' ').Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(static p => double.TryParse(p, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double v) ? v : 0)];
        if (parts.Length < 3)
        {
            return new Core.Graphics.Bgra32(70, 90, 60, 160);
        }

        double scale = parts.Max() <= 1.0 ? 255 : 1;
        return new Core.Graphics.Bgra32((byte)Math.Clamp(parts[2] * scale, 0, 255), (byte)Math.Clamp(parts[1] * scale, 0, 255), (byte)Math.Clamp(parts[0] * scale, 0, 255), 160);
    }

    /// <summary>Decodes a texture.</summary>
    /// <param name="name">Its name, relative to <c>materials/</c>, without <c>.vtf</c>.</param>
    /// <returns>The picture, or <see langword="null"/>.</returns>
    public TextureImage? Texture(string name)
    {
        string key = Normal(name);
        key = key.EndsWith(".vtf", StringComparison.Ordinal) ? key[..^4] : key;
        return Find($"materials/{key}.vtf") is { } bytes ? Vtf.Decode(bytes) : null;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _pak?.Dispose();
        foreach (Vpk vpk in _vpks)
        {
            vpk.Dispose();
        }
    }
}

/// <summary>Reads the text Source writes materials (and much else) in: a name, then a block of keys and values, blocks nested.</summary>
internal static class KeyValues
{
    /// <summary>Reads the outer block.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The outer name (lower case) and its keys, lower case; a nested block's keys under their own names, flattened.</returns>
    public static (string Name, Dictionary<string, string> Keys) Read(string text)
    {
        List<string> tokens = Tokens(text);
        Dictionary<string, string> keys = new(StringComparer.OrdinalIgnoreCase);
        string name = tokens.Count > 0 ? tokens[0].ToLowerInvariant() : string.Empty;
        int depth = 0;
        for (int i = 1; i < tokens.Count; i++)
        {
            string token = tokens[i];
            if (token == "{")
            {
                depth++;
            }
            else if (token == "}")
            {
                depth--;
            }
            else if (i + 1 < tokens.Count && tokens[i + 1] is not ("{" or "}"))
            {
                // A key and its value. The outer block's own keys win over a nested block's of the same name, but a key only
                // nested (a patch's replacements) still counts.
                if (depth == 1 || !keys.ContainsKey(token))
                {
                    keys[token.ToLowerInvariant()] = tokens[i + 1];
                }

                i++;
            }
        }

        return (name, keys);
    }

    private static List<string> Tokens(string text)
    {
        List<string> tokens = [];
        int i = 0;
        while (i < text.Length)
        {
            char c = text[i];
            if (char.IsWhiteSpace(c))
            {
                i++;
            }
            else if (c == '/' && i + 1 < text.Length && text[i + 1] == '/')
            {
                while (i < text.Length && text[i] != '\n')
                {
                    i++;
                }
            }
            else if (c is '{' or '}')
            {
                tokens.Add(c.ToString());
                i++;
            }
            else if (c == '"')
            {
                int end = text.IndexOf('"', i + 1);
                end = end < 0 ? text.Length : end;
                tokens.Add(text[(i + 1)..end]);
                i = end + 1;
            }
            else
            {
                int start = i;
                while (i < text.Length && !char.IsWhiteSpace(text[i]) && text[i] is not ('{' or '}' or '"'))
                {
                    i++;
                }

                tokens.Add(text[start..i]);
            }
        }

        return tokens;
    }
}

/// <summary>What a Source surface property (<c>$surfaceprop</c>) is made of.</summary>
internal static class Surfaces
{
    /// <summary>Gets a surface from its property, else from words in its material's name.</summary>
    /// <param name="property">The surface property, or <see langword="null"/>.</param>
    /// <param name="material">The material's name.</param>
    /// <returns>The surface.</returns>
    public static SurfaceKind Of(string? property, string material)
    {
        string p = (property ?? string.Empty).ToLowerInvariant();
        string m = material.ToLowerInvariant();
        return Match(p) ?? Match(m) ?? SurfaceKind.Concrete;
    }

    private static SurfaceKind? Match(string word) => word switch
    {
        "" => null,
        _ when word.Contains("chainlink", StringComparison.Ordinal) || word.Contains("grate", StringComparison.Ordinal) || word.Contains("fence", StringComparison.Ordinal) => SurfaceKind.MetalGrate,
        _ when word.Contains("vent", StringComparison.Ordinal) || word.Contains("metalpanel", StringComparison.Ordinal) || word.Contains("sheet", StringComparison.Ordinal) => SurfaceKind.MetalSheet,
        _ when word.Contains("metal", StringComparison.Ordinal) || word.Contains("canister", StringComparison.Ordinal) || word.Contains("pipe", StringComparison.Ordinal) => SurfaceKind.Metal,
        _ when word.Contains("glass", StringComparison.Ordinal) || word.Contains("window", StringComparison.Ordinal) => SurfaceKind.Glass,
        _ when word.Contains("water", StringComparison.Ordinal) || word.Contains("slime", StringComparison.Ordinal) => SurfaceKind.Water,
        _ when word.Contains("wood", StringComparison.Ordinal) || word.Contains("crate", StringComparison.Ordinal) || word.Contains("plank", StringComparison.Ordinal) => SurfaceKind.Wood,
        _ when word.Contains("sand", StringComparison.Ordinal) => SurfaceKind.Sand,
        _ when word.Contains("gravel", StringComparison.Ordinal) || word.Contains("rubble", StringComparison.Ordinal) => SurfaceKind.Gravel,
        _ when word.Contains("dirt", StringComparison.Ordinal) || word.Contains("grass", StringComparison.Ordinal) || word.Contains("mud", StringComparison.Ordinal) || word.Contains("ground", StringComparison.Ordinal) => SurfaceKind.Dirt,
        _ when word.Contains("snow", StringComparison.Ordinal) || word.Contains("ice", StringComparison.Ordinal) => SurfaceKind.Snow,
        _ when word.Contains("tile", StringComparison.Ordinal) || word.Contains("porcelain", StringComparison.Ordinal) || word.Contains("ceramic", StringComparison.Ordinal) => SurfaceKind.Tile,
        _ when word.Contains("carpet", StringComparison.Ordinal) => SurfaceKind.Carpet,
        _ when word.Contains("cloth", StringComparison.Ordinal) || word.Contains("fabric", StringComparison.Ordinal) || word.Contains("sandbag", StringComparison.Ordinal) => SurfaceKind.Fabric,
        _ when word.Contains("cardboard", StringComparison.Ordinal) || word.Contains("paper", StringComparison.Ordinal) => SurfaceKind.Cardboard,
        _ when word.Contains("plastic", StringComparison.Ordinal) || word.Contains("computer", StringComparison.Ordinal) => SurfaceKind.Plastic,
        _ when word.Contains("rubber", StringComparison.Ordinal) || word.Contains("tire", StringComparison.Ordinal) => SurfaceKind.Rubber,
        _ when word.Contains("ladder", StringComparison.Ordinal) => SurfaceKind.Ladder,
        _ when word.Contains("concrete", StringComparison.Ordinal) || word.Contains("brick", StringComparison.Ordinal) || word.Contains("rock", StringComparison.Ordinal) || word.Contains("stone", StringComparison.Ordinal) || word.Contains("plaster", StringComparison.Ordinal) => SurfaceKind.Concrete,
        _ => null,
    };
}
