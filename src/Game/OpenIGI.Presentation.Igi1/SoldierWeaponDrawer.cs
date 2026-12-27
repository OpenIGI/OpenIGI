using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Formats.World;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Igi1;

/// <summary>Draws the soldiers: each body, the weapon in its hand, the stationary and vehicle guns, and their muzzle flames.</summary>
/// <remarks>
/// The order is the original's and is kept: the guns on their stands and the vehicles' guns first, then each
/// soldier's weapon ahead of his body, which carry different previous transforms into the geometry pass.
/// </remarks>
/// <param name="groups">The groups the renderer draws; shared, not copied.</param>
/// <param name="device">The device to draw with.</param>
/// <param name="armoury">What each soldier and gun is armed with.</param>
/// <param name="frames">What resolves a soldier drawn before its frame was.</param>
/// <param name="textures">The textures the models name, loaded on first use.</param>
/// <param name="logger">Where a stationary gun's first draw is reported.</param>
internal sealed class SoldierWeaponDrawer(
    List<SoldierGroup> groups,
    IGraphicsDevice device,
    SoldierArmoury armoury,
    SoldierFrameInterpolator frames,
    Func<TexTextureCache> textures,
    IOpenIgiLogger logger)
{
    private readonly List<SoldierGroup> _groups = groups;

    /// <summary>Gets or sets where the level's light is read from, or none to draw at the textures.</summary>
    public Func<FixedFunctionSun?>? Sun { get; set; }

    // The light in a model's own frame: the orientation takes the model to the world as M * v, so its transpose (the
    // row-vector Transform) takes the world's light back.
    private void LightModel(Matrix3f orientation) =>
        _device.SetVertexSun(Sun?.Invoke() is { } sun ? orientation.Transform(sun.Direction) : Vector3f.Zero);
    private readonly IGraphicsDevice _device = device;
    private readonly SoldierArmoury _armoury = armoury;
    private readonly SoldierFrameInterpolator _frames = frames;
    private readonly Func<TexTextureCache> _textures = textures;
    private readonly SubsetTextureMemo _subsetTextures = new();
    private readonly IOpenIgiLogger _logger = logger;

    /// <summary>Gets or sets the sector cull the soldiers are drawn by, or <see langword="null"/> for none.</summary>
    public Game.Igi1.World.Igi1SectorVisibility? Visibility { get; set; }

    /// <summary>Gets or sets where the level's detail settings are read from, or none to draw every body whole.</summary>
    public Func<ModelLodPolicy?>? Lod { get; set; }

    /// <summary>Gets the eye the soldiers were last drawn from, which the tick poses their lower levels for.</summary>
    public Camera3D? LastEye { get; private set; }

    /// <summary>Gets that eye's horizontal half-angle tangent.</summary>
    public float LastFieldOfView { get; private set; } = 1f;

    /// <summary>Draws every active soldier's body and held weapon, and the stationary and vehicle guns.</summary>
    /// <param name="camera">The eye.</param>
    /// <param name="projection">The current world projection.</param>
    public void Draw(in Camera3D camera, in Matrix4f projection)
    {
        if (_groups.Count == 0 && _armoury.StationaryWeaponVisuals.Count == 0 && _armoury.VehicleGuns is null)
        {
            return;
        }

        _device.SetProjection(projection);
        _device.SetCullMode(CullMode.None);
        _device.SetDepthState(DepthState.TestAndWrite);

        // StationaryGun's holder is a separate authored model. An AI gunner replaces it with the
        // mounted soldier's hand attachment, but the first-person player has no equivalent world
        // attachment, so the holder stays visible while the player owns the task.
        DrawStationaryGuns(camera, projection);
        DrawVehicleGuns(camera, projection);

        // Motion is a geometry-pass concern: only the G-buffer records it, and the previous pose is
        // built against the scene camera, which the shadow cascades' light cameras are not.

        // Narrowed to the outside's window only from the frame's own eye; a light's view of the soldiers has no window.
        Game.Igi1.World.Igi1SectorVisibility? clipping = Visibility is { } eyeCull && eyeCull.IsEye(camera) ? eyeCull : null;

        // Each view picks its own level for each body (0x49F700); the frame's eye is the one the tick poses them for.
        ModelLodPolicy? lod = Lod?.Invoke() is { HasBoneSettings: true } settings ? settings : null;
        // The lens as authored, not as widened for the screen: a wide screen sees more, not coarser. See WidescreenLens.
        float fieldOfView = WidescreenLens.AuthoredTangent(projection);
        if (Visibility is null || Visibility.IsEye(camera))
        {
            LastEye = camera;
            LastFieldOfView = fieldOfView;
        }

        // Which soldiers can land in this view at all, by each soldier's own bounds, tested per view and the shadow
        // views among them: every pass draws through here -- the eye, each cascade, and
        // each face of every lamp's cube -- and a lamp's face sees a quarter of the sky, so most of the level's
        // soldiers were posed, bound and drawn into faces they could not reach, for the rasteriser to clip away.
        // The side planes only, as a shadow pancaked onto its near plane has to be culled (see SphereWithinSides).
        FrustumCulling.Frustum frustum = FrustumCulling.Frustum.FromProjection(projection);

        ViewClip? appliedClip = null;
        foreach (SoldierGroup group in _groups)
        {
            foreach (SoldierMember member in group.Soldiers)
            {
                member.DrewWeapon = false;
                if (member.Wounds is { } wounds)
                {
                    wounds.Drawn = false;
                }

                if (!ConditionalContainerGate.IsTaskActive(member.Agent.View.Soldier))
                {
                    continue;
                }

                // A dead soldier keeps being drawn until its HumanAI takes the body out of the world, ten
                // seconds after it lands and only once no render drew it (0x44F410). Each soldier carries its
                // own skinned mesh, so a corpse is posed by its own death clip.
                if (!member.HasFrameState)
                {
                    _frames.ResolveFrameState(member, 1f, smooth: false);
                }

                // Every pass the frame draws a soldier in leaves out the ones the sector cull does, its shadow among them.
                if (Visibility is { } cull && !IsDrawn(cull, group, member))
                {
                    continue;
                }

                // Beyond its cutoff a body is not drawn at all, nor the gun in its hand.
                int level = lod is null ? 0 : SoldierLevelOfDetail.Select(lod, group, member, camera, fieldOfView);
                if (level < 0)
                {
                    continue;
                }

                if (!frustum.SphereWithinSides(camera.CreateModelView(member.BoundsWhere, member.DrawnOrientation), ViewBounds(group)))
                {
                    continue;
                }

                Matrix4f modelView = camera.CreateModelView(member.DrawnWhere, member.DrawnOrientation);
                ViewClip? clip = clipping?.ClipOfObject(WorldScene.ToUnits(member.BoundsWhere));
                if (clip != appliedClip)
                {
                    _device.SetDrawClip(clip);
                    appliedClip = clip;
                }

                // The pose blend applies to the body's animated mesh in every pass — the shadow pass
                // blends too, or the body would stand a step from its own shadow.
                _device.SetPoseInterpolation(member.PoseBlend, member.PreviousPoseBlend);

                // The gun first, with its OWN previous transform: it is placed by the hand bone, and
                // handing it the body's previous pose would report it sliding by the distance between
                // the two.
                DrawWeapon(member, camera, projection);

                // Matte, and out of the ambient occlusion: see SurfaceMaterial.Body. The occlusion's
                // right repair is a thickness test in the search itself; until that exists, soldiers
                // are left out rather than shaded wrongly.
                _device.SetMaterialOverride(SurfaceMaterial.Body with
                {
                    NoHistory = member.NoHistoryThisFrame,
                });

                LightModel(member.DrawnOrientation);

                // 0x49F700 fogs the body along its sphere: its origin's depth, either side by the mesh's radius (Fog_SetRange).
                if (OpenIGI.Core.Configuration.Presets.GraphicsPresetRegistry.Default.IsVanillaLook
                    && group.Body.Model is { } fogged)
                {
                    Vector3d offset = member.BoundsWhere - camera.Position;
                    Matrix3f view = camera.Orientation;
                    float depth = (float)((view.M31 * offset.X) + (view.M32 * offset.Y) + (view.M33 * offset.Z));
                    float radius = (float)(fogged.RenderSphereRadius / WorldScene.UnitsPerMetre);
                    _device.SetObjectFogRange(depth - radius, depth + radius);
                }

                if (member.Styled is { } styled)
                {
                    // A mod's body in his place (SoldierRenderer.BodyStyle): the same pass, the same placement. A failed draw is
                    // logged, the device is reset below all the same, and the body is let go of on the next tick.
                    SoldierRenderer.RunStyled(
                        _logger,
                        member,
                        "A mod's soldier body's Draw",
                        (styled, Camera: camera, IsEye: Visibility is null || Visibility.IsEye(camera), ModelView: modelView),
                        static draw => draw.styled.Draw(in draw.Camera, draw.IsEye, in draw.ModelView));
                }
                else if (level > 0 && level == member.Level && member.LevelMesh.IsValid)
                {
                    SoldierLevel lower = group.Lower[level - 1];
                    SoldierLevelOfDetail.Flush(_device, group, member);
                    DrawSubsets(lower.Geometry, lower.Instance, lower.Pack, member.LevelMesh, modelView,
                        SurfaceMaterial.Body with { NoHistory = member.NoHistoryThisFrame });
                }
                else
                {
                    DrawSubsets(group, member, modelView);
                    if (member.Wounds is { } drawnWounds)
                    {
                        drawnWounds.Drawn = true;
                    }
                }

                _device.SetVertexSun(Vector3f.Zero);

                _device.SetMaterialOverride(SurfaceMaterial.Default);
                _device.ClearPoseInterpolation();
                _device.SetObjectFogRange(0f, 0f);
            }
        }

        if (appliedClip is not null)
        {
            _device.SetDrawClip(null);
        }
    }

    /// <summary>Whether the sector cull lets a soldier be drawn from the frame's eye, or there is no cull.</summary>
    public bool IsSectorVisible(SoldierGroup group, SoldierMember member) =>
        Visibility is not { } cull || IsDrawn(cull, group, member);

    /// <summary>How far past its render sphere a soldier's pose and the gun in its hand can reach, as a multiple.</summary>
    /// <remarks>
    /// A bounds scale: the sphere is the mesh's rest pose, and the frame's pose -- a
    /// crouch, a fall, a ragdoll's limbs -- and the weapon held out at arm's length move outside it. Twice the
    /// radius takes in a body lying at full length from its root and a rifle in either hand.
    /// </remarks>
    private const float ViewBoundsScale = 2f;

    /// <summary>A soldier's bounds for the view cull, in its own space: the sector cull's sphere, scaled.</summary>
    private static BoundingSphere ViewBounds(SoldierGroup group)
    {
        if (group.Body.Model is not { } model)
        {
            // Nothing to bound it by: a sphere no body escapes, so it is drawn wherever it could reach.
            return new BoundingSphere(Vector3f.Zero, 8f);
        }

        Vector3f root = model.BoneHierarchy is { BoneCount: > 0 } rig ? rig.Translations[0] : Vector3f.Zero;
        float toMetres = (float)(1.0 / WorldScene.UnitsPerMetre);
        return new BoundingSphere(
            (model.RenderSphereCentre + root) * toMetres,
            model.RenderSphereRadius * toMetres * ViewBoundsScale);
    }

    private static bool IsDrawn(Game.Igi1.World.Igi1SectorVisibility cull, SoldierGroup group, SoldierMember member) =>
        Game.Igi1.Ai.SoldierViewBounds.IsInSector(cull, group.Body, WorldScene.ToUnits(member.BoundsWhere), member.DrawnOrientation);

    private void DrawStationaryGuns(in Camera3D camera, in Matrix4f projection)
    {
        foreach ((AiStationaryGun gun, SoldierHeldWeapon? visual) in _armoury.StationaryWeaponVisuals)
        {
            // 0x474190 poses the gun on its stand every tick, whoever is on it (0x474420): an AI gunner holds his own
            // weapon, which 0x4600C0 keeps on his hand, and works the stand's. Another game's gun on the mount draws itself.
            if (visual is null || gun.IsHandedOver)
            {
                continue;
            }

            if (_armoury.FirstDrawOf(gun.TaskId))
            {
                _logger.Information(
                    SoldierRenderer.LogCategory + ".Gunner",
                    $"static visual task={gun.TaskId} weapon={gun.WeaponId} "
                    + $"position=({gun.Position.X:0.##},{gun.Position.Y:0.##},{gun.Position.Z:0.##}) drawn");
            }

            // 0x474420's pose: on the stand's mount point, turned and elevated by the shown aim. The
            // gun's barrel is authored on local +Y and the stand's on local -Y; the π inside
            // GunOrientation is what swings one onto the other.
            if (visual.Presentation is { } presentation)
            {
                presentation.Draw(
                    new BoneAttachment(gun.GunPosition, gun.GunOrientation),
                    camera,
                    projection,
                    showFlame: false,
                    shotSequence: 0,
                    WeaponDrawParts.BodyOnly);
            }
            else
            {
                // No multipart presenter is built for the level's weapons, so the gun is drawn the way a
                // soldier's is: as its one rigid mesh. Requiring the presenter here is what left every
                // stand empty.
                DrawRigidWeapon(visual, gun.GunPosition / WorldScene.UnitsPerMetre, gun.GunOrientation, camera);
            }
        }
    }

    private void DrawVehicleGuns(in Camera3D camera, in Matrix4f projection)
    {
        if (_armoury.VehicleGuns is not { } guns)
        {
            return;
        }

        foreach (VehicleGunVisual gun in guns())
        {
            if (!_armoury.TryGetVehicleWeapon(gun.WeaponModel, out SoldierHeldWeapon? visual) || visual is null)
            {
                continue;
            }

            if (visual.Presentation is { } presentation)
            {
                presentation.Draw(
                    new BoneAttachment(gun.PositionUnits, gun.Orientation),
                    camera,
                    projection,
                    showFlame: false,
                    shotSequence: 0,
                    WeaponDrawParts.BodyOnly);
            }
            else
            {
                DrawRigidWeapon(visual, gun.PositionUnits / WorldScene.UnitsPerMetre, gun.Orientation, camera);
            }
        }
    }

    /// <summary>Draws the muzzle flames visible this frame in the forward pass.</summary>
    /// <param name="camera">The eye.</param>
    /// <param name="projection">The current world projection.</param>
    public void DrawMuzzleFlashes(in Camera3D camera, in Matrix4f projection)
    {
        foreach (SoldierGroup group in _groups)
        {
            foreach (SoldierMember member in group.Soldiers)
            {
                member.Flame.Observe(_device.RenderFrame, member.Agent.ShotSequence);
                if (!member.DrewWeapon
                    || member.Weapon?.Presentation is not { } presentation
                    || !member.Flame.Visible(_device.RenderFrame))
                {
                    continue;
                }

                presentation.Draw(
                    new BoneAttachment(
                        member.DrawnWeaponOrigin * WorldScene.UnitsPerMetre,
                        member.DrawnWeaponRotation),
                    camera,
                    projection,
                    showFlame: true,
                    member.Agent.ShotSequence,
                    WeaponDrawParts.FlameOnly);
            }
        }

        // A gun the player is firing from its stand flames at the same pose DrawStationaryGuns drew.
        foreach ((AiStationaryGun gun, SoldierHeldWeapon? visual) in _armoury.StationaryWeaponVisuals)
        {
            GunFlame flame = _armoury.MountedFlame(gun);
            flame.Observe(_device.RenderFrame, gun.ShotSequence);
            if (gun.IsHandedOver || visual?.Presentation is not { } gunPresentation || !flame.Visible(_device.RenderFrame))
            {
                continue;
            }

            gunPresentation.Draw(
                new BoneAttachment(gun.GunPosition, gun.GunOrientation),
                camera,
                projection,
                showFlame: true,
                gun.ShotSequence,
                WeaponDrawParts.FlameOnly);
        }

        // A vehicle gun's flame rides the weapon object DrawVehicleGuns drew. Only a
        // weapon model with a gun-flame child has one: a T80's M2HB does, its cannon does not.
        if (_armoury.VehicleGuns is { } vehicleGuns)
        {
            foreach (VehicleGunVisual gun in vehicleGuns())
            {
                GunFlame flame = _armoury.MountedFlame(gun.Vehicle, gun.Index);
                flame.Observe(_device.RenderFrame, gun.ShotSequence);
                if (!flame.Visible(_device.RenderFrame)
                    || !_armoury.TryGetVehicleWeapon(gun.WeaponModel, out SoldierHeldWeapon? visual)
                    || visual?.Presentation is not { } vehiclePresentation)
                {
                    continue;
                }

                vehiclePresentation.Draw(
                    new BoneAttachment(gun.PositionUnits, gun.Orientation),
                    camera,
                    projection,
                    showFlame: true,
                    gun.ShotSequence,
                    WeaponDrawParts.FlameOnly);
            }
        }
    }

    /// <summary>Draws the weapon a soldier is holding, at its hand bone's own world transform.</summary>
    /// <param name="member">The soldier.</param>
    /// <param name="camera">The eye.</param>
    /// <param name="projection">The current world projection.</param>
    /// <remarks>
    /// <para>
    /// The attachment handlers (<c>0x4600C0</c>) do exactly two things: they add the
    /// object's own position to the bone's, and they <b>copy the bone's rotation whole</b>. There is no
    /// per-weapon offset anywhere in the engine, so the model's own origin is where the hand grips it.
    /// </para>
    /// <para>
    /// The transform itself — hand bone through the body's heading, interpolated between ticks — was
    /// resolved by <see cref="SoldierFrameInterpolator.ResolveFrameState"/>. The composed rotation is <c>heading · bone</c>,
    /// applied as <c>M·v</c>, which is the convention
    /// <see cref="Camera3D.CreateModelView(Vector3d, Matrix3f)"/> and the bone palette both use —
    /// <b>not</b> <see cref="Matrix3f.Transform(Vector3f)"/>'s row-vector one, which is its inverse.
    /// </para>
    /// <para>
    /// A gun is rigid, so unlike the body its previous <em>transform</em> reprojects every vertex
    /// exactly; last frame's is reported as its previous pose on the geometry pass.
    /// </para>
    /// </remarks>
    internal void DrawWeapon(SoldierMember member, in Camera3D camera, in Matrix4f projection)
    {
        if (member.Weapon is not { } weapon || !member.HasWeaponFrameState || member.Styled is { HidesHeldWeapon: true })
        {
            return;
        }

        member.DrewWeapon = true;
        if (weapon.Presentation is { } presentation)
        {
            presentation.Sun = Sun?.Invoke();
            // Body only: the muzzle flame is LIGHT, and drawing it here put it into the deferred
            // G-buffer to be shaded like scenery -- a one-frame dark square at the muzzle. It is
            // drawn by DrawMuzzleFlashes instead, in the forward pass, like the player's own.
            presentation.Draw(
                new BoneAttachment(
                    member.DrawnWeaponOrigin * WorldScene.UnitsPerMetre,
                    member.DrawnWeaponRotation),
                camera,
                projection,
                showFlame: false,
                member.Agent.ShotSequence,
                WeaponDrawParts.BodyOnly);
            return;
        }

        DrawRigidWeapon(weapon, member.DrawnWeaponOrigin, member.DrawnWeaponRotation, camera);
    }

    /// <summary>Draws a weapon in a hand that is not a soldier's: a co-op partner's.</summary>
    /// <param name="weapon">The weapon's model.</param>
    /// <param name="hand">The hand it hangs off, in engine units.</param>
    /// <param name="camera">The camera.</param>
    /// <param name="projection">The projection.</param>
    /// <param name="shotSequence">Its shots so far.</param>
    internal void DrawHeld(SoldierHeldWeapon weapon, BoneAttachment hand, in Camera3D camera, in Matrix4f projection, int shotSequence)
    {
        if (weapon.Presentation is { } presentation)
        {
            presentation.Sun = Sun?.Invoke();
            presentation.Draw(hand, camera, projection, showFlame: false, shotSequence, WeaponDrawParts.BodyOnly);
            return;
        }

        DrawRigidWeapon(weapon, hand.Position / WorldScene.UnitsPerMetre, hand.Rotation, camera);
    }

    /// <summary>A held weapon handed whole to the picture's ghost pass, at the hand that holds it: a race's ghost's gun.</summary>
    /// <param name="weapon">The weapon.</param>
    /// <param name="hand">Where the hand holds it.</param>
    /// <param name="camera">The eye.</param>
    /// <param name="look">How the ghost looks this frame.</param>
    /// <param name="ranges">A list to gather the gun's index ranges in, reused.</param>
    /// <remarks>
    /// A weapon of several parts is put together by its presenter, each part at its own place on the hand: the model's own mesh
    /// has its parts where the file keeps them, not where the hand holds them.
    /// </remarks>
    internal void DrawHeldGhost(SoldierHeldWeapon weapon, BoneAttachment hand, in Camera3D camera, in GhostLook look, List<MeshDrawRange> ranges)
    {
        if (weapon.Presentation is { } presentation && presentation.DrawGhost(hand, camera, look, ranges))
        {
            return;
        }

        ranges.Clear();
        foreach (MeshSubset subset in weapon.Geometry.Subsets)
        {
            if (subset.IndexCount > 0)
            {
                ranges.Add(new MeshDrawRange(subset.IndexOffset, subset.IndexCount));
            }
        }

        if (ranges.Count > 0)
        {
            Matrix4f modelView = camera.CreateModelView(hand.Position / WorldScene.UnitsPerMetre, hand.Rotation);
            _device.DrawGhost(weapon.Mesh, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(ranges), modelView, look);
        }
    }

    // A weapon model drawn whole as one rigid mesh, for when no multipart presenter was built for it.
    // The origin is in metres, as CreateModelView takes it.
    private void DrawRigidWeapon(SoldierHeldWeapon weapon, Vector3d originMetres, Matrix3f rotation, in Camera3D camera)
    {
        Matrix4f modelView = camera.CreateModelView(originMetres, rotation);
        LightModel(rotation);

        TexTextureCache cache = _textures();
        TextureHandle[] textures = _subsetTextures.For(weapon.Geometry, weapon.Instance, weapon.Pack, cache);
        for (int s = 0; s < weapon.Geometry.Subsets.Length; s++)
        {
            MeshSubset subset = weapon.Geometry.Subsets[s];
            if (subset.IndexCount == 0)
            {
                continue;
            }

            TextureHandle diffuse = textures[s];
            _device.SetMaterialOverride(cache.ForUpload(diffuse, SurfaceMaterial.Default));
            _device.DrawMesh(
                weapon.Mesh,
                subset.IndexOffset,
                subset.IndexCount,
                modelView,
                diffuse,
                TextureHandle.None,
                BlendMode.Opaque);
        }

        _device.SetVertexSun(Vector3f.Zero);
    }

    // Share the draw path's cache so first visibility never has to open a new body material.
    public void WarmBodyTextures(SoldierGroup group) =>
        _subsetTextures.For(group.Geometry, group.Instance, group.Pack, _textures());

    // Every textured subset of a body's own mesh, opaque, through the material the caller set.
    public void DrawSubsets(SoldierGroup group, SoldierMember member, in Matrix4f modelView, bool player = false)
    {
        // The poses the ticks queued go on the mesh now that something is drawing it.
        SoldierSkinning.Flush(_device, member, group.Geometry, group.Body.Model);
        SurfaceMaterial body = player ? new SurfaceMaterial(Matte: true) : SurfaceMaterial.Body;
        DrawSubsets(group.Geometry, group.Instance, group.Pack, member.Mesh, modelView,
            body with { NoHistory = member.NoHistoryThisFrame });
    }

    private void DrawSubsets(MeshGeometry geometry, MtpInstance? named, LoadedPack? from, MeshHandle mesh, in Matrix4f modelView, SurfaceMaterial body)
    {
        TexTextureCache cache = _textures();
        TextureHandle[] textures = _subsetTextures.For(geometry, named, from, cache);
        for (int s = 0; s < geometry.Subsets.Length; s++)
        {
            MeshSubset subset = geometry.Subsets[s];
            if (subset.IndexCount == 0)
            {
                continue;
            }

            TextureHandle diffuse = textures[s];
            _device.SetMaterialOverride(cache.ForUpload(diffuse, body));

            // DrawBoneMesh (0x49F700) draws the tinted lenses opaque with alpha testing off.
            // Priboi and both Mafia models share this texture in different slots. Other sorted
            // groups, including the cut-outs in Anya's headset, keep the port's usual test.
            bool lenses = subset.Blend == SubsetBlend.Translucent && named is { } instance && from is not null
                && from.TryGetTextureName(instance, subset.MaterialSlot, out string name)
                && name.Equals("009_09_1_argb8888", StringComparison.OrdinalIgnoreCase);
            if (lenses)
            {
                _device.SetAlphaReference(0);
            }

            _device.DrawMesh(
                mesh,
                subset.IndexOffset,
                subset.IndexCount,
                modelView,
                diffuse,
                TextureHandle.None,
                BlendMode.Opaque);

            if (lenses)
            {
                _device.SetAlphaReference(IGraphicsDevice.DefaultAlphaReference);
            }
        }
    }
}
