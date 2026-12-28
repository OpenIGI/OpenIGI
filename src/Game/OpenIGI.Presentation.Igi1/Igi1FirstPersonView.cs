using System.Runtime.CompilerServices;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Igi1.Multiplayer;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Player;
using OpenIGI.Game.Player.Aim;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Igi1;

/// <summary>Project I.G.I.'s first-person view: the rig and the weapon in hand, or the optics that replace them, and the binoculars' range.</summary>
/// <param name="device">The device it draws with.</param>
/// <param name="player">The player it draws, whichever level it stands in; <see langword="null"/> while none stands.</param>
/// <param name="solids">What the binoculars' range is read off, the placed objects; <see langword="null"/> for none.</param>
/// <param name="logger">Where it reports the weapon it takes up.</param>
internal sealed class Igi1FirstPersonView(
    IGraphicsDevice device, Func<PlayerCamera?> player, Func<ObjectCollisionIndex?> solids, IOpenIgiLogger logger) : IMissionFirstPersonView
{
    private readonly IGraphicsDevice _device = device;
    private readonly IOpenIgiLogger _logger = logger;

    // What draws the charge in the planter's hand, made the first time one plants.
    private BombRenderer? _charges;
    private GarroteRenderer? _garrote;
    private readonly ConditionalWeakTable<HeldGun, GunFlame> _flames = new();
    private readonly ConditionalWeakTable<IViewModelPresenter, ArmPose> _poses = new();
    private readonly ConditionalWeakTable<IHeldWeaponPresenter, WeaponBinding> _weapons = new();

    // Modern aim's motion over the weapon -- the lag, the lean, the swing to the eye, the kick -- stepped once a drawn frame.
    private readonly ViewModelMotion _motion = new();
    private long _lastFrame;

    /// <inheritdoc/>
    public InspectableWeapon? Inspectable => player()?.Inspectable;

    // A launcher on the rifle has its own trigger path (0x473510). Only rounds from
    // the held gun advance this serial, even if several updates precede one draw.
    private GunFlame? ObserveGun(PlayerCamera? owner)
    {
        if (owner?.Weapons?.InHand is not { } held)
        {
            return null;
        }

        GunFlame flash = _flames.GetOrCreateValue(held.Gun);
        flash.Observe(_device.RenderFrame, held.Gun.ShotSequence);
        return flash;
    }

    /// <inheritdoc/>
    public void DrawWorldFlame(IHeldWeaponPresenter held, BoneAttachment hand, in Camera3D eye, in Matrix4f projection)
    {
        if (player() is { } owner && ObserveGun(owner)?.Visible(_device.RenderFrame) == true)
        {
            if (held is World.HeldWeaponRenderer weapon)
            {
                weapon.FlameScale = 1f;
            }

            held.Draw(hand, eye, projection, true, owner.ShotSequence, WeaponDrawParts.FlameOnly);
        }
    }

    /// <inheritdoc/>
    public FirstPersonResult Draw(in Camera3D eye, in FirstPersonFrame frame)
    {
        Rig mission = new(player(), solids());
        GunFlame? flash = ObserveGun(mission.Player);

        // The first-person view goes last, and in 0x4644A0's own order: pose the rig, draw the arms,
        // then ask the human where the weapon is and draw that. Only in player mode, because the
        // original draws it out of the human's own render and the free camera is not a human -- and
        // NOT once the player is dead, when the death camera is watching the body from the outside
        // and a pair of arms hanging in front of it would be exactly wrong.
        // Not while the entry shot is running: the camera is somewhere over the level, and a pair
        // of arms and a HUD hanging in front of it would be exactly wrong. They come up at the
        // moment the view is handed over, which is also the moment the player can use them.
        bool binocularsOpen = mission.Player is { IsBinocularsOpen: true };

        // Scoped, the Dragunov replaces the first-person picture with its scope overlay: retail's
        // 0x473040 latch branch draws snipersight.spr and never poses the rig, so the rifle and the
        // gloves are gone and only the scope picture remains. Hide the whole view model exactly as
        // the binoculars do, or the weapon mesh shows through the aperture.
        bool sniperScoped = mission.Player is { IsSniperScoped: true };
        float? binocularRangeMetres = null;
        bool drewRig = false;
        if (binocularsOpen && mission.Solids is { } rangeSolids)
        {
            // FUN_00471480's DISTANCE readout is a 1000 m ray cast from the eye along the aim
            // direction; its 0.000244140625 scale is 1/4096 = 1/UnitsPerMetre. The range is
            // whatever the centre crosshair rests on -- terrain or a placed object -- not the
            // nearest detected soldier, so a bare hillside still reads a distance. A ray that
            // reaches its 1000 m end unobstructed leaves the readout at the retail "1000+M".
            Vector3d forward = eye.Orientation.Transform(new Vector3d(0d, 0d, 1d));
            Vector3d rangeOrigin = new(
                eye.Position.X * WorldScene.UnitsPerMetre,
                eye.Position.Y * WorldScene.UnitsPerMetre,
                eye.Position.Z * WorldScene.UnitsPerMetre);
            const double RangeSpanUnits = 1000d * WorldScene.UnitsPerMetre;
            Vector3d rangeEnd = new(
                rangeOrigin.X + (forward.X * RangeSpanUnits),
                rangeOrigin.Y + (forward.Y * RangeSpanUnits),
                rangeOrigin.Z + (forward.Z * RangeSpanUnits));
            WorldTraceCast rangeTrace = frame.Terrain is { } rangeGround
                ? WorldTrace.Nearest(rangeSolids.Tracer(), TerrainRayTrace.Caster(rangeGround))
                : rangeSolids.Tracer();
            if (rangeTrace(
                    new WorldTraceRequest(rangeOrigin, rangeEnd, WorldTraceMask.World),
                    out WorldTraceHit rangeHit)
                && double.IsFinite(rangeHit.Distance))
            {
                binocularRangeMetres = (float)(rangeHit.Distance / WorldScene.UnitsPerMetre);
            }
        }
        // Not before the rig has a clip: see HumanView.IsPosed. At spawn that is the whole lowering
        // half of the first weapon's change, so the weapon rises into an empty frame, as in retail.
        if (frame.ShowViewModel && mission.Player is { View: { IsPosed: true } rig } && !binocularsOpen && !sniperScoped
            && mission.Player.ModeAnimation != Igi1BombAnimations.Defuse)
        {
            // A spectator, a replacement device and a late-loading view all observe the same rig independently.
            if (frame.Arms is { } presenter)
            {
                ArmPose previous = _poses.GetOrCreateValue(presenter);
                if (!ReferenceEquals(previous.Rig, rig) || previous.Revision != mission.Player.PoseRevision)
                {
                    presenter.Invalidate();
                    previous.Rig = rig;
                    previous.Revision = mission.Player.PoseRevision;
                }
            }

            // The view model gets its OWN projection: 0x49F700 saves the current view block,
            // rebuilds [16..19] from dword_B81700 -- HumanCamera+220, filled from HumanView+488 =
            // tan(30 degrees) -- and restores it afterwards, for any bone model with no LOD chain,
            // which the HumanView is (0x464660 leaves +212 at zero). The rebuild is sub_497D70's
            // own algebra, the SAME build every camera pass uses: [16] is the plain half-angle
            // tangent, [18] = halfWidth / [16] and [19] = Aspect43 * [18] are the pixel scales the
            // projection divides through (sub_50FE60 publishes them as the per-vertex xScale and
            // yScale). So against the world's tan(45), the arms and the weapon really are drawn
            // tan45/tan30 = 1.732x magnified about the screen centre -- which moves a hand held
            // below centre DOWN and out of frame. That is what holds the glove below the bottom
            // edge in retail. (An earlier pass refuted this as "larger is the wrong direction";
            // larger is exactly what hides it.)
            //
            // The vertical tangent is 3/4 of the horizontal one and does NOT follow the window's
            // aspect: [19] = Aspect43() * [18] works out to yScale = halfHeight / (0.75 * tan) at
            // EVERY aspect, so retail's vertical framing -- the glove at the bottom edge -- is
            // aspect-invariant. Dividing the tangent by the aspect instead (the world's widescreen
            // rule) shrinks the view model's vertical reach at 16:9 and pushes the hand off the
            // bottom of the frame. At 4:3 the two rules coincide, tanY = 0.433 and tanX = tan(30).
            // Hor+ (r_widescreen_fov) keeps that vertical framing and widens only the sides, unstretched.
            Matrix4f viewModelProjection = frame.Projection ?? ViewModelProjection.Create(frame.ViewModelTanX, frame.FarPlane, frame.AspectRatio);

            // Between-tick smoothing for everything the rig steps at 30 Hz: its origin (the eye
            // the body carried plus the clip's hold offset), its skin, and the weapon bone. The
            // LOOK is already per frame; without this the arms and the knife stepped at 30 Hz
            // against a camera that now glides -- which read as jitter -- and skipped several
            // poses per drawn frame whenever ticks ran back to back, which read as the animation
            // racing.
            Vector3d? rigOriginUnits = null;
            Matrix3f? rigOrientation = null;
            BoneAttachment? weaponAttachment = mission.Player.HeldWeapon;
            BoneAttachment? magazineAttachment = mission.Player.HeldWeaponSecondary;
            BoneAttachment? movingPartAttachment = mission.Player.HeldWeaponTertiary;
            float previousPoseShare = 0f;

            // The camera takes the landing dip and the hit shake whether or not Smooth Motion is on, so the rig has to
            // take them too: left at the body's eye it stays put while the view drops into it. With Smooth Motion off the
            // rig is drawn at the newest tick (blend 1) from the same eye the camera uses, the original's 7.5% extra drop with it.
            bool displaced = !frame.Smooth && mission.Player.IsViewDisplaced;
            bool modernAim = mission.Player.ModernAim.Enabled;
            // Select the sight measurements from the mesh that will actually draw this frame.
            if (frame.LoadedForWeapon is { } missionForWeapon && frame.Held is { } heldToFollow)
            {
                FollowHeldWeapon(heldToFollow, missionForWeapon);
            }

            bool replacement = modernAim && mission.Player.Ads.Profile?.Replacement is not null
                && frame.Held is World.HeldWeaponRenderer { UsesReplacement: true };
            float rigBlend = frame.Smooth ? frame.TickBlend : 1f;
            RigOffset motion = Motion(mission.Player, eye, rigBlend, modernAim);
            if ((frame.Smooth || displaced || modernAim) && mission.Player.HasViewTickPair)
            {
                (
                    Vector3d smoothedOrigin,
                    Matrix3f smoothedOrientation,
                    BoneAttachment? smoothedWeapon,
                    BoneAttachment? smoothedMagazine,
                    BoneAttachment? smoothedMovingPart) =
                    modernAim ? mission.Player.SmoothedRig(rigBlend, motion, replacement) : mission.Player.SmoothedRig(rigBlend);
                rigOriginUnits = smoothedOrigin;
                rigOrientation = smoothedOrientation;
                weaponAttachment = smoothedWeapon ?? weaponAttachment;
                magazineAttachment = smoothedMagazine ?? magazineAttachment;
                movingPartAttachment = smoothedMovingPart ?? movingPartAttachment;
                previousPoseShare = 1f - rigBlend;
            }

            // The retail rig is foreground-only: it draws after the world under its own transform
            // layer, so an already-rendered wall must not be allowed to cut through the hands or
            // weapon. Resetting only depth keeps normal arm-versus-weapon self-occlusion.
            ViewModelDepth.Begin(_device);
            // The arms and the weapon are not the world: the eye adaptation must not meter them
            // and the indirect gather must not bounce light off them, or holstering changes the
            // lighting of a room that has not moved.
            _device.SetFirstPersonGeometry(true);
            if (frame.Arms is { } litArms)
            {
                litArms.Sun = frame.Sun;
            }

            if (frame.Held is { } litHeld)
            {
                litHeld.Sun = frame.Sun;
            }

            Camera3D rigEye = frame.Inspection?.Eye ?? eye;
            Vector3f spread = default;
            if (frame.Arms is World.ViewModelRenderer arms)
            {
                arms.InspectionPose = null;
                if (frame.Inspection is { } inspection && mission.Player.InspectionPose(1f - previousPoseShare) is { } pose)
                {
                    if (inspection.Spread != 0)
                    {
                        var palms = mission.Player.ViewPalms(1f - previousPoseShare);
                        spread = (palms.Right - palms.Left).NormalizedOr(Vector3f.UnitX) * (inspection.Spread * (float)WorldUnits.PerMetre);
                    }

                    arms.InspectionPose = InspectionArms.Solve(pose, eye, rigEye, rigOriginUnits ?? rig.Position,
                        rigOrientation ?? rig.Orientation, 29, 6, spread, inspection.Hands);
                }
            }

            frame.Arms?.Draw(rig, rigEye, viewModelProjection, rigOriginUnits, previousPoseShare, rigOrientation);

            // Through the sights the flame is drawn a third of its size, so it does not hide what the round is aimed at.
            if (frame.Held is World.HeldWeaponRenderer flame)
            {
                flame.FlameScale = modernAim ? 1f - (0.65f * AimDownSights.Shape(mission.Player.Ads.Smoothed(rigBlend))) : 1f;
            }

            bool garrote = mission.Player.Weapons?.InHand?.Weapon.Category == Game.Weapons.WeaponCategory.Garrote;
            if (mission.Player.Weapons?.HideFirstPersonWeapon != true
                && !garrote
                && !mission.Player.HandsOnBomb
                && !mission.Player.HoldsBomb
                && mission.Player.HeldWeaponType is { GunModel.Length: > 0 }
                && weaponAttachment is { } attachment
                && frame.Held is { IsReady: true })
            {
                if (frame.Held is World.HeldWeaponRenderer { ModelName: World.MinimiBelt.Body } held
                    && mission.Player.Weapons is { } weapons)
                {
                    held.FeedTime = frame.SimulationSeconds;
                    held.Reloading = weapons.State == HumanWeaponState.Reloading;
                    held.Rounds = weapons.InHand?.Gun.RoundsInClip ?? 0;
                    held.Reserve = held.Reloading ? weapons.InHand?.Gun.Reserve(weapons.Ammunition) ?? 0 : 0;
                }

                frame.Held.Draw(
                    attachment,
                    rigEye,
                    viewModelProjection,
                    flash?.Visible(_device.RenderFrame) == true,
                    mission.Player.ShotSequence,
                    WeaponDrawParts.All,
                    magazineAttachment,
                    movingPartAttachment);
            }

            // Use the very same pose blend, view sway and origin as the arm skin above.
            if (garrote && mission.Player.Weapons?.HideFirstPersonWeapon != true)
            {
                _garrote ??= new GarroteRenderer(_device);
                _garrote.Sun = frame.Sun;
                (Vector3f left, Vector3f right) = frame.Arms is World.ViewModelRenderer { InspectionPose: { } solved }
                    ? PlayerCamera.InspectionPalms(solved) : mission.Player.ViewPalms(1f - previousPoseShare);
                Matrix3f turn = (rigOrientation ?? rig.Orientation).Transposed();
                Vector3d origin = rigOriginUnits ?? rig.Position;
                _garrote.Draw(Place(left), Place(right), rigEye, viewModelProjection,
                    turn.Transform(Vector3f.UnitZ), frame.Inspection?.Spread ?? 0f);

                Vector3d Place(Vector3f point)
                {
                    Vector3f p = turn.Transform(point);
                    return origin + new Vector3d(p.X, p.Y, p.Z);
                }
            }

            if (mission.Player.FirstPersonBombClip is { } bombClip)
            {
                DrawCharge(rig, bombClip.Animation, bombClip.Time, weaponAttachment, rigEye, viewModelProjection, frame.Sun);
            }

            _device.SetFirstPersonGeometry(false);
            drewRig = true;
        }

        return new FirstPersonResult(drewRig, binocularRangeMetres);
    }

    // The charge the arms hold -- up, walking, or being set down -- where their clip hangs it on the hand, moved with the drawn
    // weapon bone so it keeps to the hand between ticks as the arms do.
    private void DrawCharge(HumanView rig, int animation, float time, BoneAttachment? drawnWeapon, in Camera3D eye, in Matrix4f projection, FixedFunctionSun? sun)
    {
        _charges ??= new BombRenderer(_device, _logger);
        _charges.Sun = sun;
        Vector3d shift = drawnWeapon is { } drawn ? drawn.Position - rig.HeldWeapon.Position : default;
        foreach (Igi2AttachedPart part in Igi1BombAnimations.InHand(rig.Pose(), animation, time))
        {
            Vector3d at = new(
                rig.Position.X + part.Position.X + shift.X,
                rig.Position.Y + part.Position.Y + shift.Y,
                rig.Position.Z + part.Position.Z + shift.Z);
            _charges.DrawModel(part.Model, new BoneAttachment(at, part.Orientation), eye, projection);
        }
    }

    // Steps modern aim's motion through this drawn frame from the look it is drawn with; puts it to rest with modern aim off.
    private RigOffset Motion(PlayerCamera player, in Camera3D eye, float blend, bool modernAim)
    {
        long now = System.Diagnostics.Stopwatch.GetTimestamp();
        float seconds = _lastFrame == 0 ? 0f : (float)System.Diagnostics.Stopwatch.GetElapsedTime(_lastFrame, now).TotalSeconds;
        _lastFrame = now;
        if (!modernAim)
        {
            _motion.Reset();
            return RigOffset.Identity;
        }

        Vector3d forward = eye.Orientation.Transform(new Vector3d(0d, 0d, 1d));
        float yaw = (float)Math.Atan2(forward.X, forward.Y);
        float pitch = (float)Math.Asin(Math.Clamp(forward.Z, -1d, 1d));
        return _motion.Advance(new ViewModelMotionFrame(
            seconds,
            yaw,
            pitch,
            player.StrafeInput,
            player.ShotSequence,
            player.Ads.Profile,
            AimDownSights.Shape(player.Ads.Smoothed(blend)),
            player.Mount.IsMounted,
            player.Mount.Sequence));
    }

    // What one frame draws from: the player and the solids its binoculars range on.
    private readonly record struct Rig(PlayerCamera? Player, ObjectCollisionIndex? Solids);

    private sealed class ArmPose
    {
        public HumanView? Rig { get; set; }
        public long Revision { get; set; }
    }

    private sealed class WeaponBinding
    {
        public LoadedMission? Mission { get; set; }
        public WeaponType? Weapon { get; set; }
    }

    /// <inheritdoc/>
    public void FollowHeldWeapon(IHeldWeaponPresenter held, LoadedMission loadedMission)
    {
        ArgumentNullException.ThrowIfNull(held);
        ArgumentNullException.ThrowIfNull(loadedMission);
        // The bomb has no gun model. Its charge is drawn from the kit in DrawCharge.
        if (player()?.HeldWeaponType is not { GunModel.Length: > 0 } weapon)
        {
            return;
        }

        WeaponBinding binding = _weapons.GetOrCreateValue(held);
        if (held.IsReady && ReferenceEquals(binding.Mission, loadedMission) && ReferenceEquals(binding.Weapon, weapon))
        {
            return;
        }

        if (held.Load(loadedMission, weapon.GunModel))
        {
            binding.Mission = loadedMission;
            binding.Weapon = weapon;
            _logger.Information("Weapon", $"Holding {weapon.ScriptId} ('{weapon.GunModel}') on view bone "
                + $"{HumanAttachPoints.FirstPersonWeapon}.");
        }
    }
}
