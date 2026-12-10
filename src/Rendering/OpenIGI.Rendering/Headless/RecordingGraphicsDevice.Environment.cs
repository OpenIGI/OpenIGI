using OpenIGI.Core.Numerics;

namespace OpenIGI.Rendering.Headless;

public sealed partial class RecordingGraphicsDevice
{
    /// <summary>The cube reflective draws would sample, or the null handle.</summary>
    public TextureHandle EnvironmentCube { get; private set; }

    /// <summary>Every cube handed over or cleared, in order.</summary>
    public List<TextureHandle> EnvironmentCubes { get; } = [];

    /// <inheritdoc/>
    public void SetEnvironmentCube(TextureHandle cube)
    {
        EnvironmentCube = cube;
        Record(EnvironmentCubes, cube);
    }

    /// <summary>The reflection settings each frame was given, in order.</summary>
    public List<ReflectionSettings> Reflections { get; } = [];

    /// <inheritdoc/>
    public void SetReflections(in ReflectionSettings settings) => Record(Reflections, settings);

    /// <summary>The colour tables handed over, in order; a null entry is a clear.</summary>
    public List<ColourLookupTable?> ColourLookups { get; } = [];

    /// <inheritdoc/>
    public void SetColourLookup(ColourLookupTable? table) => Record(ColourLookups, table);

    /// <summary>The debug views asked for, in order.</summary>
    public List<DebugView> DebugViews { get; } = [];

    /// <inheritdoc/>
    public void SetDebugView(DebugView view) => Record(DebugViews, view);

    /// <summary>The fog settings each frame was given, in order.</summary>
    public List<VolumetricFogSettings> Fogs { get; } = [];

    /// <summary>The wetness settings applied, in order, with the shelter count each carried.</summary>
    public List<WetnessSettings> Wetness { get; } = [];

    /// <summary>Every shelter map handed over, newest last.</summary>
    public List<(TextureHandle Map, ShelterMapTransform Transform)> ShelterMaps { get; } = [];

    /// <inheritdoc/>
    public void SetWetness(in WetnessSettings wetness) => Record(Wetness, wetness);

    /// <summary>Gets every snow cover the frame set, in order.</summary>
    public List<SnowCoverSettings> SnowCover { get; } = [];

    /// <inheritdoc/>
    public void SetSnowCover(in SnowCoverSettings snow) => Record(SnowCover, snow);

    /// <summary>Gets every window of tracks the frame set, in order; a frame with none records an empty one.</summary>
    public List<SnowPrintWindow> SnowPrints { get; } = [];

    /// <inheritdoc/>
    public void SetSnowPrints(SnowPrintField? prints)
    {
        Record(SnowPrints, prints?.Window ?? SnowPrintWindow.None);
        prints?.ClearDirty();
    }

    /// <inheritdoc/>
    public void SetShelterMap(TextureHandle map, in ShelterMapTransform transform) =>
        Record(ShelterMaps, (map, transform));

    /// <summary>Every near roof map handed over, newest last.</summary>
    public List<(TextureHandle Map, ShelterMapTransform Transform)> NearShelterMaps { get; } = [];

    /// <inheritdoc/>
    public void SetNearShelterMap(TextureHandle map, in ShelterMapTransform transform) =>
        Record(NearShelterMaps, (map, transform));

    /// <inheritdoc/>
    public void SetVolumetricFog(
        in VolumetricFogSettings fog,
        Vector3f cameraPosition,
        ReadOnlySpan<LocalFogVolume> volumes) => Record(Fogs, fog);
}
