using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Formats.World;
using OpenIGI.Game.World;
using OpenIGI.Rendering;

namespace OpenIGI.Host;

/// <summary>
/// A finer map of the roofs over the ground round the eye, for the snow cover's edges: drawn afresh, off the
/// frame's thread, whenever the eye has walked far enough from where the last one was centred.
/// </summary>
/// <remarks>
/// The level's own roof map is half a metre a cell. Rain does not care, but snow lying white against dark
/// ground shows every cell where the edge of a roof, a ladder or a ledge clips one: bare smudges at the foot
/// of every wall. The shading reads this one wherever it reaches and the level's beyond it.
/// </remarks>
public sealed partial class GameHost
{
    // An eighth of a metre a cell over 64 metres: a roof's edge lands within a hand of where it is, and the far
    // edge of the map is far enough off that the level's map takes over a few pixels wide.
    private const int NearShelterCells = 512;
    private const double NearShelterCellMetres = 0.125;

    // How far the eye may walk from the middle of the map before another is drawn.
    private const double NearShelterSlackMetres = 12.0;

    private ShelterTriangles _shelterTriangles = ShelterTriangles.Empty;
    private TextureHandle _nearShelterMap = TextureHandle.None;
    private Task<NearShelterDrawn>? _nearShelterDrawing;
    private bool _nearShelterHanded;
    private double _nearShelterX;
    private double _nearShelterY;

    // One drawn map: the field, its texels packed for the device, the packing's height step, the triangles it was drawn
    // from, and the same square with the level's ground drawn in as well -- what the snow's own surface stands on.
    private sealed record NearShelterDrawn(
        ShelterHeightField Field, Bgra32[] Texels, float Scale, ShelterTriangles From, ShelterHeightField? Ground);

    /// <summary>Gathers the level's solid triangles, for the fine maps drawn from them.</summary>
    /// <param name="shelter">The permanent placements used by the level-wide roof map.</param>
    /// <param name="loaded">Where its models are found.</param>
    private void CollectShelterTriangles(WorldPlacement[] shelter, LoadedMission loaded)
    {
        long started = _loop.TimeSource.Milliseconds;
        _shelterTriangles = ShelterHeightField.CollectTriangles(
            shelter,
            collision: _titleRuntime.Formats.Collision,
            models: name => loaded.TryGetModel(name, out MefModel? model) ? model : null);
        _logger.Information(
            "Shelter",
            string.Create(System.Globalization.CultureInfo.InvariantCulture,
                $"{_shelterTriangles.Count} triangles kept for the near roof map in {_loop.TimeSource.Milliseconds - started} ms"));
    }

    /// <summary>Keeps a fine roof map under the eye while snow is lying, and hands it to the device.</summary>
    /// <param name="eye">The camera.</param>
    private void UpdateNearShelter(Camera3D eye)
    {
        bool wanted = _blizzard is { Enabled: true }
            && WeatherCVars.SnowCover.Value
            && _snowCover.DepthMetres > 0f
            && _shelterTriangles.Count > 0
            && !_shelterField.IsEmpty;

        if (_nearShelterDrawing is { IsCompleted: true } drawing)
        {
            _nearShelterDrawing = null;
            if (drawing.IsCompletedSuccessfully && ReferenceEquals(drawing.Result.From, _shelterTriangles))
            {
                HandOverNearShelter(drawing.Result);
            }
        }

        if (!wanted)
        {
            if (_nearShelterHanded)
            {
                _device.SetNearShelterMap(TextureHandle.None, ShelterMapTransform.None);
                _nearShelterHanded = false;
            }

            return;
        }

        double dx = eye.Position.X - _nearShelterX;
        double dy = eye.Position.Y - _nearShelterY;
        bool far = !_nearShelterHanded || (dx * dx) + (dy * dy) > NearShelterSlackMetres * NearShelterSlackMetres;
        if (!far || _nearShelterDrawing is not null)
        {
            return;
        }

        // Placed on the level's own half-metre lattice, so the two maps' cell edges agree where they meet.
        double half = NearShelterCells * NearShelterCellMetres * 0.5;
        double originX = Math.Floor((eye.Position.X - half) / ShelterHeightField.DefaultCellMetres) * ShelterHeightField.DefaultCellMetres;
        double originY = Math.Floor((eye.Position.Y - half) / ShelterHeightField.DefaultCellMetres) * ShelterHeightField.DefaultCellMetres;
        _nearShelterX = originX + half;
        _nearShelterY = originY + half;

        ShelterTriangles from = _shelterTriangles;
        // Falling snow also needs the combined ground when deformation is toggled off.
        TerrainData? terrain = _mission.Terrain;
        double lowZ = _shelterField.LowestZ - 200.0;
        double highZ = _shelterField.HighestZ + 200.0;
        _nearShelterDrawing = _work.Run(() =>
        {
            ShelterHeightField field = ShelterHeightField.BuildRegion(from, originX, originY, NearShelterCells, NearShelterCellMetres);
            Bgra32[] texels = field.Encode(out float scale);

            ShelterHeightField? ground = null;
            if (terrain is not null)
            {
                double perMetre = WorldScene.UnitsPerMetre;
                double span = NearShelterCells * NearShelterCellMetres;
                List<CollisionTriangle> land = [];
                TerrainRayTrace.CollectTriangles(
                    terrain,
                    new Vector3d(originX * perMetre, originY * perMetre, lowZ * perMetre),
                    new Vector3d((originX + span) * perMetre, (originY + span) * perMetre, highZ * perMetre),
                    land);
                ground = ShelterHeightField.BuildRegion(from, originX, originY, NearShelterCells, NearShelterCellMetres, land);
            }

            return new NearShelterDrawn(field, texels, scale, from, ground);
        });
    }

    private void HandOverNearShelter(NearShelterDrawn drawn)
    {
        GiveSnowLayerNearGround(drawn.Ground);
        ShelterHeightField field = drawn.Field;
        if (field.IsEmpty)
        {
            return;
        }

        if (_nearShelterMap.IsValid)
        {
            _device.UpdateTexture(_nearShelterMap, 0, drawn.Texels);
        }
        else
        {
            _nearShelterMap = _device.CreateTexture(
                new TextureDescription(
                    field.Width,
                    field.Depth,
                    MipLevels: 1,
                    TextureFilter.Point,
                    TextureAddressMode.Clamp) { HoldsData = true },
                drawn.Texels);
        }

        _device.SetNearShelterMap(
            _nearShelterMap,
            new ShelterMapTransform(
                (float)field.OriginX,
                (float)field.OriginY,
                (float)field.CellMetres,
                field.Width,
                field.Depth,
                field.LowestZ,
                drawn.Scale,
                (float)ShelterHeightField.SurfaceHeadroomMetres,
                (float)ShelterHeightField.MaxOverheadMetres));
        _nearShelterHanded = true;
    }

    /// <summary>Drops the fine roof map and the triangles it is drawn from, as leaving a level does.</summary>
    private void ReleaseNearShelter()
    {
        _shelterTriangles = ShelterTriangles.Empty;
        _nearShelterDrawing = null;
        ReleaseSnowLayer();
        _nearShelterHanded = false;
        _device.SetNearShelterMap(TextureHandle.None, ShelterMapTransform.None);
        if (_nearShelterMap.IsValid)
        {
            _device.DestroyTexture(_nearShelterMap);
            _nearShelterMap = TextureHandle.None;
        }
    }
}
