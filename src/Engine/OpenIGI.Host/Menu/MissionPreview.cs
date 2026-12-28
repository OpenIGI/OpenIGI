using OpenIGI.Presentation.Cameras;
using OpenIGI.Presentation;
using OpenIGI.Core.Graphics;
using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Tasks;
using OpenIGI.Engine.Titles;
using OpenIGI.Engine.Vfs;
using OpenIGI.Game.World;
using OpenIGI.Host.Lighting;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;

namespace OpenIGI.Host.Menu;

/// <summary>
/// A mission built for the menu backdrop, everything in it produced away from the graphics device and
/// away from the running game, ready for the render thread to turn into renderers.
/// </summary>
/// <remarks>
/// <para>
/// The point of this type is what it does <b>not</b> hold: no <see cref="TextureHandle"/>, no renderer,
/// nothing owned by the GL context. Every field is plain data or a task tree, so all of it can be built on
/// a worker; the handover on the render thread is then only the uploads, which is the part that genuinely
/// has to happen there.
/// </para>
/// <para>
/// It carries its own <see cref="Resources"/> and <see cref="FileSystem"/> because that is what made the
/// load safe to run in the background at all — see <see cref="MissionPreviewLoader"/> — and because a
/// <see cref="IWorldPresenter"/> reads models and textures through the registry it was given for as long as
/// it lives. Dropping the preview drops the whole context with it.
/// </para>
/// </remarks>
/// <param name="PreparedWorld">The complete title-specific CPU world used when the preview becomes playable.</param>
/// <param name="Context">The session snapshot the worker was given, including title services and language.</param>
/// <param name="ContentRevision">The content layers in use when loading began.</param>
/// <param name="Session">The bindings registered against the private script namespace.</param>
/// <param name="Loop">
/// The private loop the level was built into: its task tree, its script namespace, its variables. Held
/// because a preview is not only looked at — pressing Play <em>promotes</em> the backdrop into the played
/// mission, and promotion is this loop becoming the game's own rather than the level being loaded a second
/// time. A preview that is never promoted simply never has it advanced, which is what it was before.
/// </param>
/// <param name="TerrainSurface">The terrain's material surface, or <see langword="null"/> for a level with no usable terrain.</param>
/// <param name="GroundDetail">
/// A packed detail map per ground tile, in tile order, derived on the worker. The single most expensive
/// thing a backdrop swap used to do on the render thread; here it is already done and only wants uploading.
/// </param>
/// <param name="PointsOfInterest">
/// The places in the level worth circling behind the menu, the player's spawn first. Derived on the worker
/// from where the level put its geometry — see <see cref="MissionShowcasePoints"/>.
/// </param>
/// <param name="Sun">The level's directional light, or <see langword="null"/> when it declares none.</param>
/// <param name="ProbeField">A shipped or cached probe field, or <see langword="null"/> when the mission has no bake.</param>
/// <param name="Lamps">
/// The level's proposed fixtures and glowing geometry, surveyed on the worker. What used to be the single
/// largest cost of promoting a backdrop (around 140 ms of texture decoding on the render thread), and
/// also what a backdrop needs in order to be lit the way the mission is: a lamplit room previewed with its
/// lamps off is a different picture.
/// </param>
/// <param name="DistanceField">
/// The level's cached distance field, read on the worker, or <see langword="null"/> when the cache missed
/// or the field is not wanted. Uploading it is the render thread's; reading it is not.
/// </param>
/// <param name="PendingDistanceField">
/// A bake started on the worker when the cache missed, or <see langword="null"/>. The render loop collects
/// it exactly as it collects a bake started by a played mission, so a backdrop that was browsed long enough
/// hands the mission a finished field, and one that was not hands it the bake in flight.
/// </param>
/// <param name="DistanceFieldResolution">The voxel resolution the field was read or is being baked at.</param>
/// <param name="BeforePlay">
/// Puts the level back as a cold load finds it. The backdrop shows every section the level streams in by area (see
/// <see cref="ConditionalContainerGate.OpenEveryArea"/>); a promoted mission runs this first, so its areas start as
/// the level's own.
/// </param>
/// <param name="Decoded">
/// The level's textures, decoded on the thread pool while the rest of this was being built. The render
/// thread then only uploads them — see <see cref="TextureDecodeCache"/>.
/// </param>
public sealed record MissionPreview(
    PreparedWorld PreparedWorld,
    MissionPreviewContext Context,
    long ContentRevision,
    TitleSession Session,
    GameLoop Loop,
    TerrainSurface? TerrainSurface,
    IReadOnlyList<Bgra32[]> GroundDetail,
    IReadOnlyList<ShowcasePoint> PointsOfInterest,
    DirectionalLightSettings? Sun,
    IrradianceVolume? ProbeField,
    EmissiveLightProposer.Proposal Lamps,
    SceneDistanceField? DistanceField,
    DistanceFieldBake? PendingDistanceField,
    int DistanceFieldResolution,
    TextureDecodeCache? Decoded,
    Action BeforePlay)
{
    /// <summary>Gets the previewed mission's id.</summary>
    public int MissionId => Mission.Descriptor.Id;

    /// <summary>Gets the mission loaded in the private loop.</summary>
    public LoadedMission Mission => PreparedWorld.Request.Mission;

    /// <summary>Gets the level root owned by this preview's loop.</summary>
    public LevelTask LevelRoot => (LevelTask)PreparedWorld.Request.LevelRoot;

    /// <summary>Gets the title's placed scene.</summary>
    public WorldScene Scene => PreparedWorld.Result.Scene;

    /// <summary>Gets the collision index for the preview's placements.</summary>
    public ObjectCollisionIndex Solids => PreparedWorld.Solids;

    /// <summary>Gets the private registry containing this level's packs.</summary>
    public ResourceRegistry Resources => PreparedWorld.Request.Resources;

    /// <summary>Gets the file system carrying the preview's mission alias.</summary>
    public VirtualFileSystem FileSystem => Resources.FileSystem;

    /// <summary>Gets the title's standable ground, when present.</summary>
    public IGroundHeightField? Ground => PreparedWorld.Ground;

    /// <summary>Whether this preview still belongs to the current session and content layers.</summary>
    /// <param name="context">The active title's preview context.</param>
    /// <returns>True when the title services and effective layers still match the preparation.</returns>
    public bool IsCurrent(MissionPreviewContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return ReferenceEquals(Context, context) && ContentRevision == context.Overrides.Revision;
    }
}
