using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Multiplayer;
using OpenIGI.Game.Weapons;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Igi1;

/// <content>
/// A body drawn only by the picture's ghost pass: built as a co-op partner's is, from the level's own player's look, posed from a
/// player's frame (<see cref="ReplicatedHuman"/>), gun in hand. Never handed to the simulation: no round meets it, no guard sees
/// it, it casts no shadow. A race's ghost is one; the guards' last known place is another.
/// </content>
public sealed partial class SoldierRenderer
{
    /// <summary>One body the ghost pass draws, and its gun.</summary>
    /// <param name="owner">The renderer whose machinery and level it is drawn with.</param>
    private sealed class GhostFigure(SoldierRenderer owner)
    {
        // What the body follows, and the body; null until it is first shown.
        private readonly object _key = new();
        private readonly List<MeshDrawRange> _ranges = [];
        private PlayerBodyRenderer? _body;
        private bool _fallen;

        // Its gun, its shots as last seen, and how many it has fired and whether it did now.
        private SoldierHeldWeapon? _gun;
        private byte? _shots;
        private int _shotSequence;
        private GunFlame _flame = new();

        /// <summary>Gets a value indicating whether it is posed and shown.</summary>
        public bool Shown { get; private set; }

        /// <summary>Gets where its feet stand, in world units, once it has been placed.</summary>
        public Vector3d? FeetUnits => Shown ? _body?.FeetUnits : null;

        /// <summary>Holds the body still as it was last posed, or lets it be drawn between its ticks again.</summary>
        /// <param name="still">Whether it holds still.</param>
        public void HoldStill(bool still)
        {
            if (_body is { } body)
            {
                body.HoldsStill = still;
            }
        }

        /// <summary>Poses the body for a tick from a player's frame.</summary>
        /// <param name="frame">The frame, or <see langword="null"/> to take it away.</param>
        /// <param name="weapons">The weapon types its gun is named by.</param>
        public void Follow(ReplicatedHuman? frame, WeaponTypeRegistry? weapons)
        {
            if (frame is not { } human || owner._partnerLoad is not { } load)
            {
                Shown = false;
                return;
            }

            // Fired on the tick its shot count moved, as a client's partner is.
            bool fired = _shots is { } before && before != human.Shots;
            _shots = human.Shots;
            WeaponType? weapon = Game.Igi1.Multiplayer.Igi1ReplicatedWorld.HeldWeapon(human.Weapon, weapons);
            SoldierHeldWeapon? gun = weapon?.GunModel is { Length: > 0 } model ? owner._armoury.HeldWeaponFor(load.Mission, model) : null;
            if (_gun != gun)
            {
                _gun = gun;
                _flame = new GunFlame();
                _shotSequence = 0;
            }

            _shotSequence += fired ? 1 : 0;
            PartnerBody pose = PartnerBody.FromReplicated(_key, human, weapon, fired);
            if (_body is null)
            {
                PlayerBodyRenderer body = new(owner, owner._device, owner._sim, owner._logger, new SoldierPlayerBody());
                if (!body.Load(load.Mission, load.Model, load.Animations, pose.Feet, pose.Facing))
                {
                    Shown = false;
                    return;
                }

                _body = body;
            }

            Shown = true;
            if (pose.Dead)
            {
                // Fallen once, it lies there.
                if (!_fallen)
                {
                    _fallen = true;
                    _body.Kill(Game.Igi1.Player.HumanPlayerDeath.Choose(0, Game.Player.HumanHitZoneTable.Player, 0), pose.Feet, pose.Facing);
                }

                _body.Tick();
                return;
            }

            if (_fallen)
            {
                _fallen = false;
                _body.Revive();
            }

            if (pose.ClipTime is { } time)
            {
                _body.PoseClip(pose.Animation, time, pose.Feet, pose.Facing);
                return;
            }

            _body.StopClimbing();
            PlayerBodyPose upper = pose.Pose;
            _body.Follow(pose.Feet, pose.Facing, pose.Animation, pose.Loops, in upper);
            _body.Tick();
        }

        /// <summary>Settles where the body is drawn this frame.</summary>
        public void ResolveFrameState()
        {
            if (Shown)
            {
                _body?.ResolveFrameState();
            }
        }

        /// <summary>Hands the body, and its gun, to the ghost pass.</summary>
        /// <param name="camera">The eye.</param>
        /// <param name="look">How it looks this frame.</param>
        public void Draw(in Camera3D camera, in GhostLook look)
        {
            if (Shown && _body is { } body)
            {
                body.DrawGhost(camera, look, _ranges);
                if (_gun is { } gun && !_fallen && body.HandAttachment() is { } hand)
                {
                    owner._drawer.DrawHeldGhost(gun, hand, camera, look, _ranges);
                }
            }
        }

        /// <summary>Draws its visible flame, in the forward pass with the soldiers' and the partners'.</summary>
        /// <param name="camera">The eye.</param>
        /// <param name="projection">The projection.</param>
        public void DrawFlame(in Camera3D camera, in Matrix4f projection)
        {
            _flame.Observe(owner._device.RenderFrame, _shotSequence);
            if (Shown && !owner._partnersHidden && !_fallen && _gun?.Presentation is { } presentation
                && _body?.HandAttachment() is { } hand && _flame.Visible(owner._device.RenderFrame))
            {
                presentation.Draw(hand, camera, projection, showFlame: true, _shotSequence, WeaponDrawParts.FlameOnly);
            }
        }

        /// <summary>Lets the body go with the level.</summary>
        public void Release()
        {
            _body?.Release();
            _body = null;
            Shown = false;
            _fallen = false;
            _gun = null;
            _shots = null;
            _shotSequence = 0;
            _flame = new GunFlame();
        }
    }
}
