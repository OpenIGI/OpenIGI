using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Resources;
using OpenIGI.Game.MapLogic;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Igi1.World;

/// <summary>Draws the pieces a level's breakables have thrown, each with its own model from the level's packs.</summary>
/// <remarks>
/// A piece is drawn where the frame falls between its last two ticks, turned as its angles say (<see cref="MapShard.Turn"/>).
/// The original fades a piece out over its last two seconds; the device has no per-draw opacity, so a fading piece shrinks
/// away by the same measure instead. A model the packs do not hold is reported once and its pieces fly unseen.
/// </remarks>
internal sealed class MapShardRenderer : IMapShardPresenter
{
    private const string LogCategory = "MapLogic";

    private readonly IGraphicsDevice _device;
    private readonly ResourceRegistry _resources;
    private readonly MagicObjectRegistry _magic;
    private readonly IOpenIgiLogger _logger;
    private readonly Dictionary<string, HeldWeaponRenderer?> _models = new(StringComparer.OrdinalIgnoreCase);
    private LoadedMission? _mission;
    private bool _disposed;

    public MapShardRenderer(IGraphicsDevice device, ResourceRegistry resources, MagicObjectRegistry magic, IOpenIgiLogger? logger = null)
    {
        _device = device ?? throw new ArgumentNullException(nameof(device));
        _resources = resources ?? throw new ArgumentNullException(nameof(resources));
        _magic = magic ?? throw new ArgumentNullException(nameof(magic));
        _logger = logger ?? NullLogger.Instance;
    }

    public FixedFunctionSun? Sun { get; set; }

    public void Load(LoadedMission mission)
    {
        ArgumentNullException.ThrowIfNull(mission);
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!ReferenceEquals(_mission, mission))
        {
            Release();
            _mission = mission;
        }
    }

    public void Draw(IReadOnlyList<MapShard> shards, in Camera3D camera, in Matrix4f projection, float alpha)
    {
        ArgumentNullException.ThrowIfNull(shards);
        ObjectDisposedException.ThrowIf(_disposed, this);
        foreach (MapShard shard in shards)
        {
            if (Model(shard.Model) is not { } model)
            {
                continue;
            }

            Vector3d position = Vector3d.Lerp(shard.PreviousPosition, shard.Position, alpha);
            Vector3d angles = shard.PreviousAngles + ((shard.Angles - shard.PreviousAngles) * alpha);
            float shown = shard.PreviousOpacity + ((shard.Opacity - shard.PreviousOpacity) * alpha);
            float size = shard.BaseOpacity > 0 ? Math.Clamp(shown / shard.BaseOpacity, 0f, 1f) : 1f;
            if (size <= 0f)
            {
                continue;
            }

            Matrix3f turn = MapShard.Turn(angles);
            if (size < 1f)
            {
                turn *= new Matrix3f(size, 0f, 0f, 0f, size, 0f, 0f, 0f, size);
            }

            model.Sun = Sun;
            model.Draw(new BoneAttachment(position, turn), camera, projection, firedThisTick: false, shotSequence: 0, WeaponDrawParts.BodyOnly);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Release();
    }

    // A piece's model, built the first time one is drawn.
    private HeldWeaponRenderer? Model(string name)
    {
        if (_models.TryGetValue(name, out HeldWeaponRenderer? known))
        {
            return known;
        }

        HeldWeaponRenderer? model = null;
        if (_mission is { } mission)
        {
            model = new HeldWeaponRenderer(_device, _resources, _magic, _logger);
            if (!model.Load(mission, name))
            {
                _logger.Warning(LogCategory, $"The packs hold no piece model '{name}'; its pieces fly unseen.");
                model.Dispose();
                model = null;
            }
        }

        _models[name] = model;
        return model;
    }

    private void Release()
    {
        foreach (HeldWeaponRenderer? model in _models.Values)
        {
            model?.Dispose();
        }

        _models.Clear();
    }
}
