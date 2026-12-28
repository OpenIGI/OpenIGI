using OpenIGI.Formats.World;
using OpenIGI.Game.Igi2.Animation;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi2.World;

/// <summary>One level's model table, placements, terrain, forest and animation sets.</summary>
public sealed class Igi2WorldGeometry : IWorldGeometry
{
    private readonly Igi2ModelTable _table;
    private readonly Lazy<Igi2AnimationLibrary> _clips;
    private readonly Lazy<Igi2Forest> _forest;
    private readonly Lazy<Igi2TerrainSurface> _terrain;

    internal Igi2WorldGeometry(WorldBuildRequest request, Igi2ModelTable table, Igi2WorldScene? placed = null)
    {
        _table = table;
        IReadOnlyList<LoadedPack> packs = request.Mission.PacksInLoadOrder;
        Models = Igi2DrawableScene.Models(table, packs);
        Placed = placed ?? Igi2WorldScene.Build(request.LevelRoot, Models);
        _clips = new(() => Igi2AnimationLibrary.Load(packs, request.Resources, request.Logger));
        _forest = new(() => Igi2Forest.Build(request.LevelRoot, request.Resources, request.Logger));
        _terrain = new(() => Igi2TerrainSurface.Build(request.LevelRoot, request.Resources, request.Logger));
    }

    /// <inheritdoc/>
    public Func<string, MefModel?> Models { get; }

    /// <summary>Gets the placements before filtering out characters or expanding their drawable attachments.</summary>
    public Igi2WorldScene Placed { get; }

    /// <summary>Gets the terrain used for collision, rendering and water depth queries.</summary>
    public Igi2TerrainSurface Terrain => _terrain.Value;

    /// <summary>Gets the trees both the collision world and the forest presenter use.</summary>
    public Igi2Forest Forest => _forest.Value;

    internal Igi2AnimationLibrary Clips => _clips.Value;

    /// <inheritdoc/>
    public string? MaterialTexture(string name, int slot) =>
        _table.TryResolveTexture(name, slot, out string? texture) ? texture : null;

    internal static Igi2ModelTable TableFor(LoadedMission mission) =>
        Igi2ModelTable.Create([.. mission.PacksInLoadOrder.Select(static pack => pack.Pack)]);

    // Tools can still provide just the loaded mission and ground. Production builds already own these placements.
    internal static Igi2WorldGeometry For(in WorldBuildRequest request, in WorldBuildResult built) =>
        built.Geometry as Igi2WorldGeometry ?? new Igi2WorldGeometry(request, TableFor(request.Mission));
}
