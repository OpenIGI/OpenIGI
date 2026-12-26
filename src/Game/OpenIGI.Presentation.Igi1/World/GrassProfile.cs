using System.Text.Json;
using System.Text.Json.Serialization;

namespace OpenIGI.Presentation.Igi1.World;

/// <summary>Grass is vertex coloured. Its material inputs are terrain coverage and blade lengths in metres.</summary>
internal sealed record GrassProfile(float Short, float Tall, IReadOnlyDictionary<string, float> Density)
{
    internal const string Path = "Vegetation/grass.json";
    internal static GrassProfile Default { get; } = new(0.15f, 0.57f, new Dictionary<string, float>
    {
        ["Grass A"] = 1, ["Grass B"] = 1, ["Grass C"] = 1, ["Grass D"] = 1,
        ["Patchy grass"] = 0.88f, ["Grass edge"] = 0.74f, ["Grass path"] = 0.56f, ["Mossy gravel"] = 0.14f,
    });

    internal float Weight(string? label) => label is null ? 0 : Density.GetValueOrDefault(label);

    internal static GrassProfile Read(ReadOnlyMemory<byte> bytes)
    {
        var profile = JsonSerializer.Deserialize(bytes.Span, GrassJson.Default.GrassProfile);
        if (profile is not { Short: > 0, Tall: <= 1, Density.Count: > 0 } || profile.Short > profile.Tall
            || profile.Density.Any(pair => !Default.Density.ContainsKey(pair.Key) || pair.Value is < 0 or > 1))
        {
            throw new InvalidDataException("Invalid grass profile.");
        }

        return profile;
    }
}

[JsonSerializable(typeof(GrassProfile))]
internal sealed partial class GrassJson : JsonSerializerContext;
