using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;

namespace OpenIGI.Host;

/// <summary>The lying snow built as a surface of its own: kept round the eye and drawn with the level's geometry.</summary>
public sealed partial class GameHost
{
    // The wind at which the dunes are as long across it as they will get, in metres a second.
    private const float SnowDuneWindMetresPerSecond = 10f;

    private SnowLayer? _snowLayer;
    private ShelterHeightField? _snowLayerLevel;
    private ShelterHeightField? _snowLayerTerrain;
    private ShelterHeightField? _snowLayerNearGround;

    /// <summary>Gets whether the snow is being built as a surface, with something built to draw.</summary>
    private bool IsSnowLayerDrawn => _snowLayer is { Tiles: > 0 } && IsSnowLayerWanted;

    // Wanted wherever the cover itself is, on the frame that has a G-buffer to draw it into.
    private bool IsSnowLayerWanted =>
        _blizzard is { Enabled: true }
        && WeatherCVars.SnowCover.Value
        && WeatherCVars.SnowLayer.Value
        && FrameCVars.OffscreenScene.Value
        && LightingCVars.Deferred.Value
        && _snowCover.DepthMetres > 0.01f;

    /// <summary>Keeps the snow's surface built round the eye for the snow lying now.</summary>
    /// <param name="eye">The camera.</param>
    private void UpdateSnowLayer(Camera3D eye)
    {
        if (!IsSnowLayerWanted)
        {
            _snowLayer?.Clear();
            return;
        }

        if (_snowLayer is null)
        {
            _snowLayer = new SnowLayer(_device, _logger);
            _snowLayer.Ground.Near = _snowLayerNearGround;
        }

        SnowGround ground = _snowLayer.Ground;
        if (!ReferenceEquals(_snowLayerLevel, _shelterField) || !ReferenceEquals(_snowLayerTerrain, _terrainRaster))
        {
            _snowLayerLevel = _shelterField;
            _snowLayerTerrain = _terrainRaster;
            ground.Level = _shelterField;
            ground.Terrain = _terrainRaster;
            _snowLayer.GroundChanged();
        }

        if (!ground.IsPresent)
        {
            return;
        }

        // The dunes lie across the wind's mean, as the cover leans into it: what has drifted was laid over minutes.
        Vector3f wind = _blizzard!.Wind;
        float speed = MathF.Sqrt((wind.X * wind.X) + (wind.Y * wind.Y));
        float mean = _blizzard.Settings.WindNow().MeanMetresPerSecond;
        float scale = speed > 1e-3f ? Math.Min(mean / SnowDuneWindMetresPerSecond, 1f) / speed : 0f;

        _snowLayer.Update(
            eye.Position,
            _snowCover.DepthMetres,
            wind.X * scale,
            wind.Y * scale,
            _snowPrints is { IsActive: true } prints ? prints.Field : null);
    }

    /// <summary>Draws the snow's surface into the scene's geometry.</summary>
    /// <param name="eye">The camera.</param>
    /// <param name="projection">The scene's projection.</param>
    private void DrawSnowLayer(Camera3D eye, in Matrix4f projection)
    {
        if (!IsSnowLayerDrawn)
        {
            return;
        }

        _device.SetProjection(projection);
        _snowLayer!.Draw(eye);
    }

    /// <summary>Hands the snow's surface the fine map of the ground round the eye, when one has been drawn.</summary>
    /// <param name="ground">The map: the level's solids and its ground together.</param>
    private void GiveSnowLayerNearGround(ShelterHeightField? ground)
    {
        _snowLayerNearGround = ground;
        if (_snowLayer is null)
        {
            return;
        }

        _snowLayer.Ground.Near = ground;
        _snowLayer.NearGroundChanged();
    }

    /// <summary>Drops the snow's surface and the maps it stands on, as leaving a level does.</summary>
    private void ReleaseSnowLayer()
    {
        _snowLayer?.Clear();
        if (_snowLayer is not null)
        {
            _snowLayer.Ground.Near = null;
            _snowLayer.Ground.Level = null;
            _snowLayer.Ground.Terrain = null;
        }

        _snowLayerLevel = null;
        _snowLayerTerrain = null;
        _snowLayerNearGround = null;
    }
}
