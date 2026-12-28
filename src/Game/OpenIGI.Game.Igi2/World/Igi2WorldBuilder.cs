using OpenIGI.Formats.Ilff;
using OpenIGI.Formats;
using OpenIGI.Game.Igi2.Animation;
using OpenIGI.Game.World;
using OpenIGI.Engine.Tasks;

namespace OpenIGI.Game.Igi2.World;

/// <summary>Walks an I.G.I. 2 level into placements.</summary>
/// <remarks>
/// <para>
/// Three things the first game's walk does not do, and all three are why this is a seam rather than a
/// parameter.
/// </para>
/// <list type="number">
/// <item><description>
/// <b>Models resolve through a table over every open pack, in load order.</b>
/// <c>Game_CreateHandler</c> (<c>igi2ed 0x4469A0</c>) opens <c>common</c>, then <c>new</c>, then the
/// location's, then the level's — and <c>MTP_VirModel_GetPtr</c> (<c>0x41EED0</c>) returns the first
/// match walking from the head, so <b>common shadows the level</b>. That is the opposite of the first
/// game, where the level pack is opened second and wins.
/// </description></item>
/// <item><description>
/// <b>Lightmaps bind by task id</b>, out of the level's own archive, rather than by placement.
/// </description></item>
/// <item><description>
/// <b>Characters are skipped</b>, because their model is a character kind drawn by a character
/// presenter on a schedule the world pass does not own — the same division the first game draws under,
/// reached from a different set of type names.
/// </description></item>
/// </list>
/// <para>
/// The fifth <c>MTP_Load</c> in that handler is the <c>editor</c> pack, loaded from
/// <c>LOCAL:editor/</c> under a "Loading editor..." caption. It is the editor's own and no part of the
/// game, which is why four is the number here and not five.
/// </para>
/// </remarks>
public sealed class Igi2WorldBuilder : ITitleWorldBuilder
{
    /// <inheritdoc/>
    public MissionSun ReadMissionSun(GameTask levelRoot, int missionId)
    {
        DirectionalLightSettings? sun = DirectionalLightSettings.TryRead(levelRoot, out var light) ? light : null;
        return MissionSun.Bind(sun, Igi2SceneAtmosphere.Nightfall(sun) > Igi2SceneAtmosphere.NightBoundNightfall);
    }

    /// <inheritdoc/>
    public WorldBuildResult Build(in WorldBuildRequest request)
    {
        ArgumentNullException.ThrowIfNull(request.Mission);
        ArgumentNullException.ThrowIfNull(request.LevelRoot);
        ArgumentNullException.ThrowIfNull(request.Resources);

        PrepareLights(request.LevelRoot);
        IReadOnlyList<LoadedPack> packs = request.Mission.PacksInLoadOrder;
        Igi2ModelTable table = Igi2WorldGeometry.TableFor(request.Mission);

        // A level with no bake is not an error: the original rebuilds them when the archive is absent,
        // which is a tool path rather than a game one. The placements simply carry no lightmap name.
        Igi2LightmapIndex? lightmaps = request.Mission.TryReadLightmapArchive(request.Resources, out IresArchive? archive)
            && archive is not null
                ? Igi2LightmapIndex.Read(archive)
                : null;

        Igi2DrawableSceneResult result = Igi2DrawableScene.Build(
            request.Mission,
            request.LevelRoot,
            table,
            lightmaps,
            packs,
            request.Logger,
            request.Services is { } services && services.TryGet(out Igi2MagicObjTypes? magic) ? magic : null);

        Igi2WorldGeometry geometry = new(request, table, result.Placed);
        Igi2Ground ground = new(geometry.Terrain);
        return new WorldBuildResult(
            result.Scene,
            result.UnresolvedCount,
            result.LightmappedCount,
            ground.IsEmpty ? null : ground,
            Igi2RotateAttachments.Build(request.LevelRoot, result.Attachments),
            ObjectCollisionIndex.Build(
                result.Scene.Placements,
                AssetFormatProfile.Igi2.Collision,
                geometry.Models),
            Models: name => Igi2DrawableScene.Bind(table, packs, name),
            Animators: (model, _) => Igi2ModelAnimator.For(model, geometry.Clips),
            AnimationFiles: file => Igi2ModelAnimator.PreviewFile(file, packs, geometry.Clips))
        {
            Geometry = geometry,
        };
    }

    // The level owns prepared task state. A viewport may later sample another hour without
    // applying editor buttons, changing linked bands or setting a task's clock.
    private static void PrepareLights(GameTask root)
    {
        float hour = Flow.Igi2LevelFlowTask.StartingCameraTime(root);
        foreach (GameTask task in root.DescendantsAndSelf())
        {
            switch (task)
            {
                case Igi2DirlightTask sun:
                    sun.Prepare();
                    sun.SetTime(hour);
                    break;
                case Igi2GlobalLightTask light:
                    light.Prepare();
                    light.SetTime(hour);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    public override string ToString() => "I.G.I. 2 scene walk";
}
