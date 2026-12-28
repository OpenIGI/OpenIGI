using OpenIGI.Formats;
using OpenIGI.Formats.World;
using OpenIGI.Game.World;
using OpenIGI.Engine.Tasks;

namespace OpenIGI.Game.Igi1.World;

/// <summary>Walks a Project I.G.I. level into placements.</summary>
/// <remarks>
/// <para>
/// A wrapper, and deliberately nothing more. <see cref="WorldScene.Build"/> is unchanged and still lives
/// in the shared project beside the type it produces; what moved is <em>who decides to call it</em>. The
/// host used to, which made the host a host only this game could load a mission into.
/// </para>
/// <para>
/// Its counts come back as nought because this walk does not keep them: it reports what it could not
/// place through the log as it goes, rather than tallying. That is worth leaving alone — the numbers are
/// for a developer overlay, and inventing them here would mean re-walking the scene to count what the
/// walk already logged.
/// </para>
/// </remarks>
public sealed class Igi1WorldBuilder : ITitleWorldBuilder
{
    /// <inheritdoc/>
    public MissionSun ReadMissionSun(GameTask levelRoot, int missionId)
    {
        bool night = SkyDomeColours.TryRead(levelRoot, out SkyDomeColours dome) && dome.IsNight;
        // Nuclear Infiltration opens at dusk. The guards keep their night routine without a sky renderer.
        float opening = missionId == 13 && night ? 19.6f : -1f;
        return MissionSun.Bind(DirectionalLightSettings.TryRead(levelRoot, out var light) ? light : null, night, opening);
    }

    /// <inheritdoc/>
    public WorldBuildResult Build(in WorldBuildRequest request)
    {
        ArgumentNullException.ThrowIfNull(request.Mission);
        ArgumentNullException.ThrowIfNull(request.LevelRoot);

        Igi1Quirks quirks = request.Services?.TryGet(out Igi1Quirks? published) == true ? published : new Igi1Quirks();
        WorldScene scene = WorldScene.Build(
            request.Mission, request.LevelRoot, request.Magic, request.Logger, request.VehiclePhysics, quirks.DestroyedModelArchiveName);
        LoadedMission mission = request.Mission;
        Igi1WorldGeometry geometry = new(mission);
        ObjectCollisionIndex solids = ObjectCollisionIndex.Build(
            scene.Placements,
            AssetFormatProfile.Igi1.Collision,
            geometry.Models);

        // The sector cull reads the buildings' attach trees, which only the magic table expands; a walk without one placed
        // no rooms to cull.
        Igi1SectorVisibility? visibility = request.Magic is { } magic
            ? Igi1SectorVisibility.Build(scene, mission.TryGetModel, magic, solids)
            : null;
        Engine.Tasks.GameTask levelRoot = request.LevelRoot;
        Lazy<IReadOnlyDictionary<string, Igi1BodyRig>> rigs = new(() => Igi1ModelAnimator.Rigs(levelRoot));
        return new WorldBuildResult(
            scene, 0, 0, Solids: solids, Visibility: visibility, Models: mission.BindModel, Animators: (model, name) => Igi1ModelAnimator.For(model, mission, name, rigs.Value),
            AnimationFiles: file => Igi1ModelAnimator.PreviewFile(file, mission, rigs.Value))
        {
            Geometry = geometry,
        };
    }

    private sealed class Igi1WorldGeometry(LoadedMission mission) : IWorldGeometry
    {
        public Func<string, MefModel?> Models => Find;

        public string? MaterialTexture(string name, int slot) =>
            mission.TryGetTextureName(name, slot, out string texture) ? texture : null;

        private MefModel? Find(string name) => mission.TryGetModel(name, out MefModel? model) ? model : null;
    }

    /// <inheritdoc/>
    public override string ToString() => "Project I.G.I. scene walk";
}
