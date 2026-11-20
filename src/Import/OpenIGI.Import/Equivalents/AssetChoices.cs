using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using OpenIGI.Import.Scene;

namespace OpenIGI.Import.Equivalents;

/// <summary>The look a whole map is given, before any surface is chosen by hand.</summary>
public enum AssetLook
{
    /// <summary>Every surface as the map's own game drew it.</summary>
    Original,

    /// <summary>Every surface the game's own, where it has one alike.</summary>
    Igi,

    /// <summary>The game's surfaces, but the map's own signs, decals, stencils and cut-outs, which carry what the map means.</summary>
    Mixed,
}

/// <summary>Where a choice came from.</summary>
public enum ChoiceOrigin
{
    /// <summary>The matcher's best guess, or the look's rule.</summary>
    Suggested,

    /// <summary>What the person chose for the same texture on an earlier map.</summary>
    Library,

    /// <summary>The person chose it here.</summary>
    Person,
}

/// <summary>How a stand-in texture is laid on the surface it stands in for.</summary>
/// <param name="Scale">How much larger it is drawn than its natural size (or the source's, with <paramref name="MatchSourceSize"/>).</param>
/// <param name="RotationDegrees">How far it is turned, counter-clockwise.</param>
/// <param name="OffsetU">How far it is slid across, in repeats.</param>
/// <param name="OffsetV">How far it is slid down, in repeats.</param>
/// <param name="Tone">How far its colour is drawn toward the source's, 0 to 1.</param>
/// <param name="MatchSourceSize">Whether it repeats as often as the source did rather than at its own size in the game.</param>
public sealed record TextureFit(
    double Scale = 1,
    double RotationDegrees = 0,
    double OffsetU = 0,
    double OffsetV = 0,
    double Tone = 0,
    bool MatchSourceSize = false)
{
    /// <summary>Gets the fit that changes nothing.</summary>
    public static TextureFit Natural { get; } = new();
}

/// <summary>What one imported texture is drawn as.</summary>
/// <param name="Source">The imported texture's name.</param>
/// <param name="Igi">The game's texture standing in for it, or <see langword="null"/> to keep the source's own.</param>
/// <param name="Fit">How the stand-in is laid.</param>
/// <param name="Origin">Where the choice came from.</param>
public sealed record TextureChoice(string Source, string? Igi, TextureFit Fit, ChoiceOrigin Origin)
{
    /// <summary>Gets whether the source's own texture is kept.</summary>
    [JsonIgnore]
    public bool KeepsSource => Igi is null;
}

/// <summary>
/// What every imported asset of a map is drawn as: kept, or one of the game's own standing in. Kept beside the imported map as
/// <c>substitutions.json</c>, and in a person's library so the same texture on the next map arrives already chosen.
/// </summary>
/// <remarks>
/// Only names and numbers: no picture of either game is stored, so a set can be shared as it is.
/// </remarks>
public sealed partial class AssetChoices
{
    /// <summary>The format this build writes and reads.</summary>
    public const int Format = 1;

    /// <summary>Gets or sets the map's look.</summary>
    public AssetLook Look { get; set; } = AssetLook.Original;

    /// <summary>Gets the choices, by source texture name.</summary>
    public Dictionary<string, TextureChoice> Textures { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets whether a source texture is one the mixed look keeps: a cut-out, or a sign, a decal, a stencil, a number.</summary>
    /// <param name="name">The texture's name.</param>
    /// <param name="signature">What it looks like.</param>
    /// <returns><see langword="true"/> when it carries what the map means.</returns>
    public static bool CarriesMeaning(string name, PictureSignature signature)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(signature);
        return signature.IsCutOut || name.StartsWith('{') || MeaningWords().IsMatch(name);
    }

    /// <summary>Gets what a source texture is drawn as under the map's look, a person's choice first, then the library's.</summary>
    /// <param name="source">The source texture's name.</param>
    /// <param name="signature">What it looks like.</param>
    /// <param name="candidates">The matcher's candidates for it.</param>
    /// <param name="library">A person's earlier choices, or <see langword="null"/>.</param>
    /// <returns>The choice.</returns>
    public TextureChoice Resolve(string source, PictureSignature signature, IReadOnlyList<EquivalentCandidate> candidates, AssetChoices? library)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        if (Textures.TryGetValue(source, out TextureChoice? own) && own.Origin == ChoiceOrigin.Person)
        {
            return own;
        }

        if (Look != AssetLook.Original && library?.Textures.TryGetValue(source, out TextureChoice? remembered) == true)
        {
            return remembered with { Origin = ChoiceOrigin.Library };
        }

        bool keep = Look == AssetLook.Original
            || candidates.Count == 0
            || (Look == AssetLook.Mixed && CarriesMeaning(source, signature));
        return new TextureChoice(source, keep ? null : candidates[0].Entry.Name, TextureFit.Natural, ChoiceOrigin.Suggested);
    }

    /// <summary>Writes the choices.</summary>
    /// <returns>Their text.</returns>
    public string ToJson() =>
        JsonSerializer.Serialize(new Stored(Format, Look, [.. Textures.Values.OrderBy(static c => c.Source, StringComparer.OrdinalIgnoreCase)]), ChoicesJson.Default.Stored);

    /// <summary>Reads choices.</summary>
    /// <param name="json">Their text.</param>
    /// <returns>The choices, or <see langword="null"/> when they are of a newer format or unreadable.</returns>
    public static AssetChoices? FromJson(string json)
    {
        try
        {
            if (JsonSerializer.Deserialize(json, ChoicesJson.Default.Stored) is not { Format: <= Format } stored)
            {
                return null;
            }

            AssetChoices choices = new() { Look = stored.Look };
            foreach (TextureChoice choice in stored.Textures)
            {
                choices.Textures[choice.Source] = choice;
            }

            return choices;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    internal sealed record Stored(int Format, AssetLook Look, TextureChoice[] Textures);

    [GeneratedRegex(@"sign|decal|stencil|poster|logo|arrow|letter|number|num_|_num|graffiti|label|text|banner|flag|exit|warning|danger", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MeaningWords();
}

[JsonSourceGenerationOptions(WriteIndented = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UseStringEnumConverter = true)]
[JsonSerializable(typeof(AssetChoices.Stored))]
internal sealed partial class ChoicesJson : JsonSerializerContext;
