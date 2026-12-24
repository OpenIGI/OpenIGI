using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Diagnostics;

namespace OpenIGI.Rendering;

/// <summary>
/// What each of a level's textures is made of, as far as the renderer is concerned.
/// </summary>
/// <remarks>
/// <para>
/// <b>The obvious design does not work here, and it is worth saying why.</b> The usual way to give an
/// old game surface materials is to match on texture names — <c>snow*</c> is a rough dielectric,
/// <c>metal*</c> is a conductor, and so on. I.G.I.'s textures are not named that way: they are numbered.
/// Level 1 alone draws <c>203_04_1</c>, <c>216_01_1_argb8888</c>, <c>219_02_1</c> and a hundred more
/// like them, and no rule over those strings can know which is glass.
/// </para>
/// <para>
/// So there are two things to match on instead. The first is the one piece of meaning the names do
/// carry: the <c>_argb8888</c> suffix marks the textures the packs store with an alpha channel, which
/// in this game is the glass, the wire fences and the foliage — everything cut out or seen through.
/// The second is the texture's own number, listed explicitly. That is laborious, and it is also the
/// only honest way: deciding that <c>216_03_1</c> is polished metal means looking at it.
/// </para>
/// <para>
/// Data rather than code, and loaded the same way the fog presets are, so a surface can be re-judged
/// by editing a file rather than by rebuilding.
/// </para>
/// </remarks>
public sealed class MaterialLibrary
{
    private const string LogCategory = "Material";

    private readonly Dictionary<string, SurfaceMaterial> _byName = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, TerrainMaterial> _terrain = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _labels = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _housingOn = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<(string Suffix, SurfaceMaterial Material)> _bySuffix = [];
    // The memo of what every texture name resolved to. CONCURRENT because this is read from more than
    // one thread: the world renderer asks for a material per sub-mesh while a mission worker is building
    // the next level's scene, and the surface cache's bake asks from its own tasks. The two above it are
    // filled once at load and only read afterwards, so they stay ordinary dictionaries; this one is
    // written on every miss, and an unsynchronised write against a concurrent read can resize the buckets
    // under the reader and return a wrong entry or loop forever.
    //
    // It surfaced as WorldRendererRotorCullingTests failing perhaps one run in ten, which is exactly what
    // a data race looks like from the outside: no bad input, no bad logic, just an answer that is wrong
    // when two things happen at once.
    private readonly ConcurrentDictionary<string, SurfaceMaterial> _resolved = new(StringComparer.OrdinalIgnoreCase);
    private readonly SurfaceMaterial _default;

    private MaterialLibrary(SurfaceMaterial defaultMaterial) => _default = defaultMaterial;

    /// <summary>Gets a library in which every surface is the default material.</summary>
    public static MaterialLibrary Empty { get; } = new(SurfaceMaterial.Default);

    /// <summary>Gets the material a texture with no rule of its own takes.</summary>
    public SurfaceMaterial Default => _default;

    /// <summary>Gets how many textures are named explicitly.</summary>
    public int NamedCount => _byName.Count;

    /// <summary>Gets how many suffix rules were read.</summary>
    public int SuffixCount => _bySuffix.Count;

    /// <summary>Reads a material file.</summary>
    /// <param name="path">The file to read.</param>
    /// <param name="logger">Where to report a file that could not be read.</param>
    /// <returns>The library, or <see cref="Empty"/> when the file is missing or malformed.</returns>
    /// <remarks>
    /// A broken file never stops the game: every surface falls back to the default, which is the
    /// behaviour from before this file existed.
    /// </remarks>
    public static MaterialLibrary Load(string path, IOpenIgiLogger? logger = null)
    {
        IOpenIgiLogger log = logger ?? NullLogger.Instance;

        // Its OWN library rather than the shared empty one, even with nothing to put in it: the level
        // that follows will hand its detected emitters to whatever Load returned, and writing those onto
        // a singleton every other renderer holds a reference to would carry one mission's lamps into the
        // next -- and into the menu.
        if (!File.Exists(path))
        {
            return new MaterialLibrary(SurfaceMaterial.Default);
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(
                File.ReadAllBytes(path),
                new JsonDocumentOptions
                {
                    CommentHandling = JsonCommentHandling.Skip,
                    AllowTrailingCommas = true,
                });

            JsonElement root = document.RootElement;
            MaterialLibrary library = new(
                root.TryGetProperty("default", out JsonElement fallback)
                    ? ReadMaterial(fallback, SurfaceMaterial.Default)
                    : SurfaceMaterial.Default);

            if (root.TryGetProperty("textures", out JsonElement textures)
                && textures.ValueKind == JsonValueKind.Object)
            {
                foreach (JsonProperty entry in textures.EnumerateObject())
                {
                    // A dollar-prefixed key is a note to the reader rather than a texture. The file
                    // already uses $comment inside an entry; this lets a run of entries be introduced by
                    // one, instead of hanging the explanation for a whole family off whichever member of
                    // it happens to come first. Without the skip such a key would be registered as a
                    // material named "$comment" -- harmless, because nothing is called that, and wrong
                    // in the count the loader reports.
                    if (entry.Name.StartsWith('$'))
                    {
                        continue;
                    }

                    if (entry.Name.StartsWith('*'))
                    {
                        library._bySuffix.Add(
                            (entry.Name[1..], ReadMaterial(entry.Value, library._default)));
                    }
                    else
                    {
                        library._byName[entry.Name] = ReadMaterial(entry.Value, library._default);
                        if (entry.Value.ValueKind == JsonValueKind.Object &&
                            entry.Value.TryGetProperty("housingOn", out var model) && model.ValueKind == JsonValueKind.String)
                        {
                            library._housingOn[entry.Name] = model.GetString()!;
                        }

                        if (entry.Value.ValueKind == JsonValueKind.Object &&
                            entry.Value.TryGetProperty("label", out var label) && label.ValueKind == JsonValueKind.String)
                        {
                            library._labels[entry.Name] = label.GetString()!;
                        }
                    }
                }
            }

            if (root.TryGetProperty("terrain", out JsonElement terrain) && terrain.ValueKind == JsonValueKind.Object)
            {
                foreach (JsonProperty entry in terrain.EnumerateObject())
                {
                    if (entry.Value.ValueKind == JsonValueKind.Object &&
                        entry.Value.TryGetProperty("label", out var label) && label.ValueKind == JsonValueKind.String)
                    {
                        byte knee = entry.Value.TryGetProperty("highlightKnee", out var value) &&
                            value.ValueKind == JsonValueKind.Number && value.TryGetByte(out byte channel) ? channel : (byte)0;
                        library._terrain[entry.Name] = new TerrainMaterial(label.GetString(), knee);
                    }
                }
            }

            log.Information(
                LogCategory,
                $"Materials: {library._byName.Count} texture(s), {library._bySuffix.Count} suffix rule(s).");

            return library;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            log.Warning(LogCategory, $"Could not read {path}: {ex.Message}. Every surface takes the default.");
            return new MaterialLibrary(SurfaceMaterial.Default);
        }
    }

    /// <summary>Gets the material a texture is made of.</summary>
    /// <param name="textureName">The texture's name, as the pack records it.</param>
    /// <returns>Its material, or the default when nothing matches.</returns>
    /// <remarks>
    /// Cached per name, because this is asked once per sub-mesh per frame and a level draws several
    /// hundred of them — and the answer, unlike almost everything else in a frame, never changes.
    /// </remarks>
    public SurfaceMaterial For(string? textureName)
    {
        if (string.IsNullOrEmpty(textureName))
        {
            return _default;
        }

        // GetOrAdd rather than a lock: Resolve is a pure function of the name and the load-time tables,
        // so two threads racing on the same name compute the same answer and one of them is simply
        // discarded. That is cheaper than serialising every lookup in the frame to make a rare miss tidy.
        return _resolved.GetOrAdd(textureName, static (name, self) => self.Resolve(name), this);
    }

    /// <summary>Checks whether this texture is the non-luminous casing of a particular fitting.</summary>
    /// <param name="textureName">The texture page, which may be luminous on other fittings.</param>
    /// <param name="model">The model using the page.</param>
    /// <returns>Whether this pairing should suppress inferred lamp emission.</returns>
    public bool IsHousing(string textureName, string model) =>
        _housingOn.TryGetValue(textureName, out string? housing)
        && string.Equals(housing, model, StringComparison.OrdinalIgnoreCase);

    /// <summary>Show the authored material label or matching rule in the developer overlay.</summary>
    public string LabelFor(string? textureName)
    {
        if (string.IsNullOrEmpty(textureName))
        {
            return "default";
        }

        if (_byName.ContainsKey(textureName))
        {
            return _labels.GetValueOrDefault(textureName, "override");
        }

        return SuffixFor(textureName) is { } match ? "*" + match.Suffix : "default";
    }

    /// <summary>Identify the actual replacement image once on upload. Tile numbers vary between atlases.</summary>
    /// <param name="pixels">The decoded top mip, without the rest of the chain.</param>
    /// <returns>The profile for these exact pixels, or an unmodified fallback.</returns>
    public TerrainMaterial TerrainFor(ReadOnlySpan<Bgra32> pixels) =>
        _terrain.Count == 0 ? default : _terrain.GetValueOrDefault(
            Convert.ToHexString(SHA256.HashData(MemoryMarshal.AsBytes(pixels))));

    private SurfaceMaterial Resolve(string textureName) =>
        _byName.TryGetValue(textureName, out SurfaceMaterial named) ? named : SuffixFor(textureName)?.Material ?? _default;

    private (string Suffix, SurfaceMaterial Material)? SuffixFor(string textureName)
    {
        foreach ((string suffix, SurfaceMaterial material) in _bySuffix)
        {
            if (textureName.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                return (suffix, material);
            }
        }

        return null;
    }

    private static SurfaceMaterial ReadMaterial(JsonElement element, in SurfaceMaterial fallback)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return fallback;
        }

        (int Lower, int Upper) bounds = default;
        if (element.TryGetProperty("emissionBounds", out var region)
            && TryReadEmissionBounds(region, out bounds) && Flag(element, "verticalTubes") == true)
        {
            // FixtureEmits recognises a reversed common span. The validated
            // endpoints are distinct, so the orientation needs no extra bits.
            bounds = ((bounds.Lower & ~255) | (bounds.Upper & 255),
                      (bounds.Upper & ~255) | (bounds.Lower & 255));
        }

        return new SurfaceMaterial(
            Number(element, "roughness") ?? fallback.Roughness,
            Number(element, "metallic") ?? fallback.Metallic,
            Number(element, "emissive") ?? fallback.Emissive,
            Flag(element, "castsOcclusion") ?? fallback.CastsOcclusion,

            // Never inherited from the fallback, unlike every other field here. The default material is
            // what an unclassified texture takes, and a file whose "default" block said glass would put
            // every unnamed wall in the level into the translucency pass. Saying a surface is seen
            // through is a statement about that surface and has no sensible blanket value.
            NoHistory: false,
            Glass: Flag(element, "glass") ?? false,
            Matte: Flag(element, "matte") ?? fallback.Matte)
        {
            // Never inherited either, for the same reason: it says what one pane's texture is.
            GlassStains = Flag(element, "glassStains") ?? false,
            EmissionBounds = bounds,
            PorousAlbedoScale = Number(element, "porousAlbedoScale") is float scale ? Math.Clamp(scale, 0.05f, 1f) : null,
        };
    }

    /// <summary>Reads one horizontal span and two vertical spans for a fixture's luminous inserts.</summary>
    /// <param name="region">Six UNORM8 coordinates. A single insert repeats its vertical span.</param>
    /// <param name="bounds">Packed lower and upper coordinates for the raster and tracing passes.</param>
    /// <returns>Whether all three spans are well-formed.</returns>
    public static bool TryReadEmissionBounds(JsonElement region, out (int Lower, int Upper) bounds)
    {
        bounds = default;
        if (region.ValueKind != JsonValueKind.Array || region.GetArrayLength() != 6)
        {
            return false;
        }

        for (int i = 0; i < 3; i++)
        {
            JsonElement lo = region[2 * i];
            JsonElement hi = region[(2 * i) + 1];
            if (lo.ValueKind != JsonValueKind.Number || hi.ValueKind != JsonValueKind.Number
                || !lo.TryGetByte(out byte lower) || !hi.TryGetByte(out byte upper) || lower >= upper)
            {
                bounds = default;
                return false;
            }

            bounds.Lower |= lower << (8 * i);
            bounds.Upper |= upper << (8 * i);
        }

        return true;
    }

    private static bool? Flag(JsonElement element, string name) =>
        element.TryGetProperty(name, out JsonElement value)
        && value.ValueKind is JsonValueKind.True or JsonValueKind.False
            ? value.GetBoolean()
            : null;

    private static float? Number(JsonElement element, string name) =>
        element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.Number
            ? (float)value.GetDouble()
            : null;
}
