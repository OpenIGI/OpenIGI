using OpenIGI.Import.Scene;
using OpenIGI.Import.Sources;

namespace OpenIGI.Import.GoldSrc;

/// <summary>Counter-Strike 1.6's maps, as the importer lists and reads them.</summary>
public sealed class GoldSrcReader : IMapReader
{
    /// <summary>Gets the one reader.</summary>
    public static GoldSrcReader Instance { get; } = new();

    /// <inheritdoc/>
    public string Game => GoldSrcMapReader.Game;

    /// <inheritdoc/>
    public string DisplayName => "Counter-Strike 1.6";

    /// <inheritdoc/>
    public string Version => GoldSrcMapReader.ReaderVersion;

    /// <inheritdoc/>
    public string SteamMapsFolder => Path.Combine("Half-Life", "cstrike", "maps");

    /// <inheritdoc/>
    public bool CanRead(ReadOnlySpan<byte> head) => GoldSrcMapReader.CanRead(head);

    /// <inheritdoc/>
    public MapSummary? Summarize(string path)
    {
        try
        {
            byte[] bytes = File.ReadAllBytes(path);
            if (!Bsp30.Is(bytes))
            {
                return null;
            }

            IReadOnlyList<MapEntity> entities = MapEntityText.Read(Bsp30.Read(bytes).Entities.Span);
            return MapSources.Summarize(path, Game, entities, "info_player_deathmatch", "info_player_start");
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <inheritdoc/>
    public ImportedScene Read(string path, CancellationToken cancel) => GoldSrcMapReader.Read(path, cancel);
}
