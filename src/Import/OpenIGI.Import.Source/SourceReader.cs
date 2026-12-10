using OpenIGI.Import.Scene;
using OpenIGI.Import.Sources;

namespace OpenIGI.Import.Source;

/// <summary>Counter-Strike: Source's maps, as the importer lists and reads them.</summary>
public sealed class SourceReader : IMapReader
{
    /// <summary>Gets the one reader.</summary>
    public static SourceReader Instance { get; } = new();

    /// <inheritdoc/>
    public string Game => SourceMapReader.Game;

    /// <inheritdoc/>
    public string DisplayName => "Counter-Strike: Source";

    /// <inheritdoc/>
    public string Version => SourceMapReader.ReaderVersion;

    /// <inheritdoc/>
    public string SteamMapsFolder => Path.Combine("counter-strike source", "cstrike", "maps");

    /// <inheritdoc/>
    public bool CanRead(ReadOnlySpan<byte> head) => SourceMapReader.CanRead(head);

    /// <inheritdoc/>
    public MapSummary? Summarize(string path)
    {
        try
        {
            byte[] bytes = File.ReadAllBytes(path);
            if (!Vbsp.Is(bytes))
            {
                return null;
            }

            IReadOnlyList<MapEntity> entities = MapEntityText.Read(Vbsp.Read(bytes).Entities.Span);
            return MapSources.Summarize(path, Game, entities, "info_player_terrorist", "info_player_counterterrorist");
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <inheritdoc/>
    public ImportedScene Read(string path, CancellationToken cancel) => SourceMapReader.Read(path, cancel);
}
