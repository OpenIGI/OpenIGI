namespace OpenIGI.Rendering.Pipeline;

/// <summary>The weather on the ground: how wet the world is, where water stands, and what keeps it off.</summary>
public sealed partial class GraphicsDevice
{
    private WetnessSettings _wetness = WetnessSettings.Dry;
    private SnowCoverSettings _snowCover = SnowCoverSettings.Bare;

    /// <inheritdoc/>
    /// <remarks>Held, as the wetness is: two vectors in the shading's block.</remarks>
    public void SetSnowCover(in SnowCoverSettings snow)
    {
        ThrowIfDisposed();
        _snowCover = snow;
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Held: it is two vectors in the shading's own block and a few in the reflection's, so it arrives with
    /// the frame's parameters and costs no binding and no pass.
    /// </remarks>
    public void SetWetness(in WetnessSettings wetness)
    {
        ThrowIfDisposed();
        _wetness = wetness;
    }

    /// <summary>Whether the level's roofs are known, so water does not stand under one.</summary>
    private bool HasShelterMap() => _shelterTransform.IsPresent && ViewOf(_shelterMap) is not null;

    private TextureHandle _nearShelterMap = TextureHandle.None;
    private ShelterMapTransform _nearShelterTransform = ShelterMapTransform.None;

    /// <inheritdoc/>
    /// <remarks>Held: the texture is the host's, and the shading reads it as it reads the level's map.</remarks>
    public void SetNearShelterMap(TextureHandle map, in ShelterMapTransform transform)
    {
        ThrowIfDisposed();
        _nearShelterMap = map;
        _nearShelterTransform = transform;
    }

    /// <summary>Whether the roofs round the eye are known more finely than the level's map holds them.</summary>
    private bool HasNearShelterMap() =>
        HasShelterMap() && _nearShelterTransform.IsPresent && ViewOf(_nearShelterMap) is not null;

    /// <summary>What the shading is told about the water and the roofs this frame.</summary>
    private DeferredLightingState WithWetness(in DeferredLightingState state)
    {
        bool roofs = HasShelterMap();

        return state with
        {
            Wetness = _wetness,
            SnowCover = _snowCover,
            SnowPrints = _snowPrintWindow,
            HasShelterMap = roofs,
            Shelter = roofs ? _shelterTransform : ShelterMapTransform.None,
            NearShelter = HasNearShelterMap() ? _nearShelterTransform : ShelterMapTransform.None,
        };
    }

    /// <summary>Points the shading at the roofs, or at a stand-in where the level has none.</summary>
    private void BindShelterMap()
    {
        _shading?.BindShelterMap(HasShelterMap() ? ViewOf(_shelterMap) : null);
        _shading?.BindNearShelterMap(HasNearShelterMap() ? ViewOf(_nearShelterMap) : null);
    }
}
