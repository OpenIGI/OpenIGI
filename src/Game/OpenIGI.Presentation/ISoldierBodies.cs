using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Player;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;

namespace OpenIGI.Presentation;

/// <summary>One view of the level's soldiers. The game owns their roster, commands and shot poses.</summary>
public interface ISoldierBodies : IDisposable
{
    /// <summary>Gets or sets whether the followed body is actually drawn this frame.</summary>
    /// <value>
    /// <see langword="true"/> once the camera has left the head far enough for a body to be a body
    /// rather than the inside of a skull filling the screen.
    /// </value>
    /// <remarks>
    /// Deliberately separate from <c>FollowPlayerBody</c>'s latch, and read per FRAME rather than
    /// per tick. The follow keeps placing, animating and capturing the tick pair for the whole of the
    /// move between the two views; only the draw is switched, so crossing the threshold cannot be
    /// mistaken for the body appearing out of nowhere and reset the interpolation and temporal history
    /// that make it move smoothly.
    /// </remarks>
    bool PlayerBodyFollowVisible { get; set; }

    /// <summary>
    /// Gets or sets the title's own view culling, which the bodies are drawn by as the world's placements are, or
    /// <see langword="null"/> for none. Ignored by a title whose culling leaves no body out.
    /// </summary>
    IPlacementVisibility? Visibility
    {
        get => null;
        set => _ = value; // Ignored: only an implementer that keeps the value overrides this.
    }

    /// <summary>Draws a team-coloured through-wall glow over every soldier the last binocular scan marked.</summary>
    /// <remarks>
    /// Reuses the same inverted-hull selection glow as <c>DrawOutline</c>, keyed by the contacts
    /// <see cref="ISoldierRoster.BinocularTargets"/> cached this frame, so a scanned enemy stays legible through cover
    /// while the remastered optics are up. Must run inside the scene-capture pass, before the resolve, so
    /// the glow carries the lens and bloom with the rest of the world.
    /// </remarks>
    /// <param name="camera">The eye the scene is being drawn through.</param>
    /// <param name="radiusPixels">The glow's screen-space radius, in pixels.</param>
    void DrawBinocularOutlines(in Camera3D camera, float radiusPixels);

    /// <summary>
    /// Draws every other player spawn protection shields now in the shielded look -- a soft outline over a faint fill, seen
    /// through walls -- so everyone can tell at a glance who cannot be hurt yet. Over the finished scene, as the binoculars'
    /// marks are.
    /// </summary>
    /// <param name="camera">The eye the scene is being drawn through.</param>
    void DrawShieldedPartners(in Camera3D camera)
    {
    }

    /// <summary>
    /// Poses the ghost a race shows, once a tick: the runner's body as its track has it (<see cref="Game.Multiplayer.ReplicatedHuman"/>),
    /// drawn as a partner's copy is but part of nothing in the level -- nothing sees it, meets it or is hit by it.
    /// </summary>
    /// <param name="frame">The runner's body this tick, or <see langword="null"/> to take the ghost away.</param>
    void FollowGhost(Game.Multiplayer.ReplicatedHuman? frame)
    {
    }

    /// <summary>Hands the ghost a race shows to the picture's ghost pass, which lays it over the lit scene, seen through walls.</summary>
    /// <param name="camera">The eye the scene is being drawn through.</param>
    /// <param name="look">How the ghost looks this frame: its time, its presence and its cloak.</param>
    void DrawGhost(in Camera3D camera, in GhostLook look)
    {
    }

    /// <summary>
    /// Follows the guards' last known place once a tick: a copy of the player's body posed as the player is while the guards have
    /// them, held still where they lose them. <b>Not retail.</b>
    /// </summary>
    /// <param name="player">The player's body this tick, or <see langword="null"/> to take the copy away.</param>
    void FollowLastKnown(Game.Multiplayer.ReplicatedHuman? player)
    {
    }

    /// <summary>Hands the last known place's copy of the player to the picture's ghost pass, while the guards hunt for them.</summary>
    /// <param name="camera">The eye the scene is being drawn through.</param>
    /// <param name="seconds">The frame's time, in seconds, which its burn in and out runs on.</param>
    void DrawLastKnown(in Camera3D camera, double seconds)
    {
    }

    /// <summary>Collects every nearby soldier's bones, and the capsules a ragdoll of it collides with, for the debug view.</summary>
    /// <param name="eye">Where the eye is, in metres.</param>
    /// <param name="range">How far out to look, in metres.</param>
    /// <param name="capsules">Whether to add the capsules as well as the bones.</param>
    /// <param name="into">Receives the marks.</param>
    void CollectBoneMarks(Vector3d eye, double range, bool capsules, List<BoneDebugMark> into)
    {
    }

    /// <summary>Collects what the AI debug view draws of the guards near the eye (<c>ai_debug</c>). <b>Not retail.</b></summary>
    /// <param name="eye">Where the eye is, in metres.</param>
    /// <param name="range">How far out to look, in metres.</param>
    /// <param name="level">How much to draw: 1 to 3.</param>
    /// <param name="into">Receives the marks.</param>
    void CollectAiMarks(Vector3d eye, double range, int level, List<AiDebugMark> into)
    {
    }

    /// <summary>Draws each body's mark on the ground under it, over the lit world, for a title whose bodies cast one.</summary>
    /// <param name="camera">The eye.</param>
    /// <param name="projection">The world's projection.</param>
    void DrawGroundShadows(in Camera3D camera, in Matrix4f projection)
    {
    }

    /// <summary>
    /// Gets what else the last binocular scan marked -- another game's humans in the level -- and the class of contact each is, for
    /// whatever draws them to outline as <see cref="DrawBinocularOutlines"/> outlines the level's own.
    /// </summary>
    IReadOnlyDictionary<object, OpenIGI.Game.Player.BinocularMarkerColor> BinocularMarkedOthers => NoneMarked;

    /// <summary>Nothing marked.</summary>
    private static readonly IReadOnlyDictionary<object, OpenIGI.Game.Player.BinocularMarkerColor> NoneMarked = new Dictionary<object, OpenIGI.Game.Player.BinocularMarkerColor>();

    /// <summary>Builds the meshes for actors already prepared by the mission.</summary>
    /// <param name="mission">The level supplying the models and textures.</param>
    /// <returns>The number of bodies ready to draw.</returns>
    int Present(LoadedMission mission);

    /// <summary>Attaches the models of weapons selected by the simulation.</summary>
    /// <param name="mission">The level supplying the weapon models.</param>
    /// <returns>The number of weapons ready to draw.</returns>
    int PresentWeapons(LoadedMission mission);

    /// <summary>Tells the bodies the frame's main camera, for what the picture needs of it.</summary>
    /// <param name="camera">The frame's main camera.</param>
    /// <param name="projection">Its projection.</param>
    /// <remarks>
    /// Which soldiers the original's render drew and re-skinned is not read from here: the simulation looks for itself, once a
    /// tick, from the original's camera, so the level plays the same however it is watched.
    /// </remarks>
    void ObserveView(in Camera3D camera, in Matrix4f projection);

    /// <summary>Uploads the local player's already prepared rig.</summary>
    bool PresentPlayerBody();

    /// <summary>Resolves where every soldier is drawn for one rendered frame.</summary>
    /// <param name="tickFraction">How far the frame sits between the last two ticks, 0 to 1.</param>
    /// <param name="smooth">
    /// Whether to draw between the two tick states. Off, every value is this tick's verbatim — the
    /// original's stepped presentation, which the vanilla reference captures depend on being exact.
    /// </param>
    /// <remarks>
    /// Once per frame, before any pass draws. <see cref="Draw"/> runs once per shadow cascade and once
    /// for the geometry pass, so anything resolved per frame — the blend, the ground snap, the motion
    /// bookkeeping — has to be resolved here or the passes would disagree with each other.
    /// </remarks>
    void BeginFrame(float tickFraction, bool smooth);

    /// <summary>Draws every soldier.</summary>
    /// <param name="camera">The eye the scene is drawn from.</param>
    /// <param name="projection">The world's view-to-clip transform — soldiers use no other.</param>
    /// <remarks>
    /// Called once per shadow cascade and once for the geometry pass; everything per-frame was settled
    /// by <see cref="BeginFrame"/>, so every pass draws the same bodies in the same places.
    /// </remarks>
    void Draw(in Camera3D camera, in Matrix4f projection);

    /// <summary>Draws the player's third-person body, when it is active — what the death camera looks at.</summary>
    /// <param name="camera">The eye, which by now is the death camera pulled back off the body.</param>
    /// <param name="projection">The projection to draw with.</param>
    /// <remarks>
    /// Drawn on its own, not in the soldier loop, and only when active — so it never appears in front of
    /// the first-person view during normal play. The body sits at its own position lifted by the death
    /// clip's root height, exactly as a fallen soldier is (see <see cref="Draw"/>).
    /// </remarks>
    void DrawPlayerBody(in Camera3D camera, in Matrix4f projection);

    /// <summary>Draws the soldiers' visible muzzle flames additively.</summary>
    /// <param name="camera">The eye the scene is drawn from.</param>
    /// <param name="projection">The world's view-to-clip transform.</param>
    /// <remarks>
    /// Once per frame, in the <b>forward</b> pass — never from <see cref="Draw"/>, which serves the
    /// geometry and shadow passes where an additive glow would be shaded like scenery. The flame is
    /// drawn at the same resolved weapon transform the body pass used, so the two halves of the gun
    /// agree to the pixel.
    /// </remarks>
    void DrawMuzzleFlashes(in Camera3D camera, in Matrix4f projection);

    /// <summary>Draws rifle reflections against the world's depth buffer in the forward pass.</summary>
    void DrawScopeGlints(in Camera3D camera, in Matrix4f projection)
    {
    }

    /// <summary>Draws the soldiers' rounds' tracers over the lit scene: one pass in eleven, and every pass through a wall.</summary>
    /// <param name="camera">The eye the scene is drawn from.</param>
    /// <param name="projection">The world's view-to-clip transform.</param>
    /// <param name="renderHeight">The height of the image they are rasterised into, which sizes them.</param>
    /// <param name="retailLine">Whether to draw the original's thin unfogged line rather than the remaster's glowing streak.</param>
    void DrawGunShotTracers(in Camera3D camera, in Matrix4f projection, int renderHeight, bool retailLine)
    {
    }

    /// <summary>Where the third-person body's hand is this frame, for the weapon it is holding.</summary>
    /// <returns>
    /// The hand bone's world placement in engine units, or <see langword="null"/> when no body is being
    /// followed or the rig has no such bone.
    /// </returns>
    /// <remarks>
    /// <see cref="HumanAttachPoints.ThirdPersonWeapon"/> — bone 22, the arm <c>0x4600C0</c> resolves for
    /// a body seen from outside, which is the same bone a guard's rifle rides. Interpolated between the
    /// same two ticks the body itself is drawn between, or the gun steps at 30 Hz in a hand that glides.
    /// </remarks>
    BoneAttachment? PlayerBodyHandAttachment();

    /// <summary>Draws a selection glow around one soldier.</summary>
    /// <param name="index">The soldier's index in the order <see cref="ISoldierRoster.Snapshot"/> fills.</param>
    /// <param name="camera">The eye the frame is drawn from.</param>
    /// <param name="colour">The glow colour.</param>
    /// <param name="radius">How far the glow reaches past the silhouette, in pixels.</param>
    /// <param name="throughWalls">Whether it ignores the depth buffer.</param>
    /// <returns><see langword="true"/> when something was drawn.</returns>
    /// <remarks>
    /// <para>
    /// The pose is handed to the device the same way the ordinary draw hands it over, because a
    /// soldier's mesh is uploaded as two poses the shader blends between. Without it the glow would
    /// stand in whichever pose was uploaded last and lag a step behind the body inside it.
    /// </para>
    /// <para>
    /// The walk mirrors <see cref="ISoldierRoster.Snapshot"/> exactly — group, then member — because that walk is what
    /// defines the handle the inspector asks with.
    /// </para>
    /// </remarks>
    bool DrawOutline(int index, in Camera3D camera, Bgra32 colour, float radius, bool throughWalls);

    /// <summary>Stands the player's body at a place and draws it, outside death and outside climbing.</summary>
    /// <param name="feetUnits">Where the body stands, in engine units — the level's own spawn.</param>
    /// <param name="facing">Which way it faces, as the spawn's gamma.</param>
    /// <remarks>
    /// <para>
    /// A third reason to draw the body, and deliberately a separate flag rather than a reuse of either
    /// existing one. The mission-entry shot dives onto the character standing at their spawn and seats
    /// the view inside their head, so it needs the body visible for a second — but it must not touch
    /// <c>_playerBodyActive</c>, which is the death latch and also drives the fall's per-tick re-skin and
    /// the knock-back, nor the climbing latch, which the ladder code clears on its own schedule.
    /// </para>
    /// <para>
    /// <b>It has to place and re-skin, not merely make visible.</b> <c>LoadPlayerBody</c> uploads
    /// the model's REST mesh and leaves the body unplaced — the death path places and poses it, the
    /// climbing path places and poses it, and until one of them runs there is no pose in the vertex
    /// buffer at all. Drawing it in that state put enormous black shards across the middle of the descent,
    /// which is exactly what an unskinned rig looks like when its vertices are still at the origin.
    /// </para>
    /// <para>
    /// Cleared by <see cref="HidePlayerBody"/> and by <c>Release</c>, so a mission that ends
    /// mid-shot does not leave a body standing in the next one.
    /// </para>
    /// </remarks>
    void StandPlayerBodyAt(Vector3d feetUnits, float facing);

    /// <summary>Puts the player's third-person body away, as a shot that showed it ends.</summary>
    void HidePlayerBody();

    /// <summary>Gets the other players' names and where they stand over the bodies drawn this frame.</summary>
    /// <returns>The tags; none outside a session.</returns>
    IReadOnlyList<WorldNameTag> NameTags() => [];

    /// <summary>Shows a look standing in the level, for a player choosing it; <see langword="null"/> takes it away.</summary>
    /// <param name="mission">The level it stands in.</param>
    /// <param name="model">Its model, or <see langword="null"/>.</param>
    /// <param name="feet">Where it stands, in world units.</param>
    /// <param name="facing">Its heading, a gamma.</param>
    /// <param name="gun">The weapon in its hand, held as a partner's is, or <see langword="null"/>.</param>
    void ShowPreviewBody(
        OpenIGI.Game.World.LoadedMission mission, string? model, Vector3d feet, float facing, OpenIGI.Game.Weapons.WeaponType? gun = null)
    {
    }

    /// <summary>Steps the shown look's idle a tick.</summary>
    void TickPreviewBody()
    {
    }

    /// <summary>Draws the shown look, and nothing else of this renderer's.</summary>
    /// <param name="camera">The eye.</param>
    /// <param name="projection">The lens.</param>
    void DrawPreviewBody(in Camera3D camera, in Matrix4f projection)
    {
    }

    /// <summary>Gets the fallen teammates there are to revive, each marked where it lies.</summary>
    /// <returns>The marks.</returns>
    IReadOnlyList<ReviveMarker> ReviveMarkers() => [];
}
