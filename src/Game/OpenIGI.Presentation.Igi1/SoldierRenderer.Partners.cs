using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Multiplayer;
using OpenIGI.Game.World;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Igi1;

/// <summary>A co-op session's partners, each drawn as the player's own body is drawn.</summary>
public sealed partial class SoldierRenderer
{
    private readonly Dictionary<object, PlayerBodyRenderer> _partners = [];
    private readonly Dictionary<object, string> _partnerNames = [];

    // Each standing partner's health, for its name tag.
    private readonly Dictionary<object, float?> _partnerHealth = [];

    // The partners spawn protection shields now, drawn in the shielded look; and the ranges list that drawing reuses.
    private readonly HashSet<object> _partnerShielded = [];
    private readonly List<MeshDrawRange> _shieldRanges = [];

    /// <inheritdoc/>
    public void DrawShieldedPartners(in Camera3D camera)
    {
        if (_partnersHidden || _partnerShielded.Count == 0)
        {
            return;
        }

        foreach (object key in _partnerShielded)
        {
            if (_partners.TryGetValue(key, out PlayerBodyRenderer? body) && !_fallen.ContainsKey(key))
            {
                // The "out of the fight" look: a soft blue outline over a faint blue fill, through walls.
                body.DrawSilhouette(camera, SilhouetteGroup.Disabled, _shieldRanges);
            }
        }
    }

    // The fallen partners: what lies where, and how far each one's revival has gone.
    private readonly Dictionary<object, (Vector3d Feet, float? Progress)> _fallen = [];

    // A body lying a little above its feet: where a revive mark stands over it, in metres.
    private const double ReviveMarkLift = 0.7;

    // Whether the partners are out of sight -- a scene playing -- though still followed, so each is as it was after.
    private bool _partnersHidden;

    /// <inheritdoc/>
    public void HidePartnerBodies(bool hidden) => _partnersHidden = hidden;

    /// <inheritdoc/>
    public IReadOnlyList<WorldNameTag> NameTags()
    {
        List<WorldNameTag> tags = [];
        if (_partnersHidden)
        {
            return tags;
        }

        foreach ((object key, PlayerBodyRenderer body) in _partners)
        {
            if (!_fallen.ContainsKey(key) && _partnerNames.TryGetValue(key, out string? name) && body.HeadAnchorMetres() is { } head)
            {
                tags.Add(new WorldNameTag(head, name, _partnerHealth.GetValueOrDefault(key)));
            }
        }

        return tags;
    }
    /// <inheritdoc/>
    public IReadOnlyList<ReviveMarker> ReviveMarkers()
    {
        List<ReviveMarker> marks = [];
        if (_partnersHidden)
        {
            return marks;
        }

        foreach ((object key, (Vector3d feet, float? revive)) in _fallen)
        {
            // Only one a teammate can bring back is marked; a fallen enemy just lies there.
            if (revive is not { } progress)
            {
                continue;
            }

            Vector3d metres = feet / OpenIGI.Game.Ai.AiViewCone.UnitsPerMetre;
            marks.Add(new ReviveMarker(
                new Vector3d(metres.X, metres.Y, metres.Z + ReviveMarkLift), _partnerNames.GetValueOrDefault(key) ?? "Teammate", progress));
        }

        return marks;
    }

    private readonly Dictionary<object, (SoldierHeldWeapon? Gun, int ShotSequence, GunFlame Flame)> _partnerGuns = [];

    // The partners carrying the bomb modes' bomb, and what draws it on their backs (made the first time one does).
    private readonly HashSet<object> _partnerBombs = [];

    // The partners holding the bomb in hand, whose charge is drawn there instead.
    private readonly HashSet<object> _partnerHolding = [];
    private BombRenderer? _carriedBombs;

    // The garrote in a body's hands in a move.
    private GarroteRenderer? _garrote;

    // The rig's chest, which the charge rides on.
    private const int BombBone = 3;
    private (LoadedMission Mission, string Model, BoneAnimationSet Animations)? _partnerLoad;

    // The model each partner's body was built from, so a change of look rebuilds it.
    private readonly Dictionary<object, string> _partnerModels = [];

    // The player's clips on each look's own skeleton, by skeleton id: built once, shared by every body of that skeleton.
    private readonly Dictionary<int, BoneAnimationSet> _lookAnimations = [];

    /// <inheritdoc/>
    public void FollowPartnerBodies(IReadOnlyList<PartnerBody> partners)
    {
        ArgumentNullException.ThrowIfNull(partners);
        if (_partnerLoad is not { } load)
        {
            return;
        }

        HashSet<object> present = [];
        foreach (PartnerBody partner in partners)
        {
            present.Add(partner.Key);

            // Its look, from this level or the one that ships it; the level's own player's otherwise. A look changed (the
            // scoreboard naming it a moment after the body first showed) builds the body again.
            (LoadedMission lookMission, string look) = ResolveLook(load.Mission, partner.Model, load.Model);
            BoneAnimationSet animations = AnimationsFor(look, lookMission, load.Animations);
            if (_partners.TryGetValue(partner.Key, out PlayerBodyRenderer? body) && _partnerModels.GetValueOrDefault(partner.Key) != look)
            {
                body.Release();
                _sim.UsePartnerBody(partner.Key, null);
                _partners.Remove(partner.Key);
                _fallen.Remove(partner.Key);
                body = null;
            }

            if (body is null)
            {
                SoldierPlayerBody state = new();
                body = new PlayerBodyRenderer(this, _device, _sim, _logger, state);
                if (!body.Load(lookMission, look, animations, partner.Feet, partner.Facing))
                {
                    continue;
                }

                // Its rounds are met on the body it is drawn with, in its own stance.
                _sim.UsePartnerBody(partner.Key, state);
                _partners[partner.Key] = body;
                _partnerModels[partner.Key] = look;
            }

            // A name shown over its head only while the session shows it: a team mate's, never an enemy's.
            if (partner.Name is { Length: > 0 } fallenName)
            {
                _partnerNames[partner.Key] = fallenName;
            }
            else
            {
                _partnerNames.Remove(partner.Key);
            }

            // A fallen partner falls once and lies there; stood up again, it walks on from where it lay.
            if (partner.Dead)
            {
                if (!_fallen.ContainsKey(partner.Key))
                {
                    body.Kill(OpenIGI.Game.Igi1.Player.HumanPlayerDeath.Choose(0, OpenIGI.Game.Player.HumanHitZoneTable.Player, 0), partner.Feet, partner.Facing);
                }

                _fallen[partner.Key] = (partner.Feet, partner.Revive);
                body.Tick();
                continue;
            }

            if (_fallen.Remove(partner.Key))
            {
                body.Revive();
            }

            // A partner on a ladder or at a task is posed where its own body is, on the path the player's own is drawn on:
            // the clip held at its time, its root height the ladder's or the interaction's. Anyone else walks as the
            // player's body follows the player.
            if (partner.ClipTime is { } time)
            {
                body.PoseClip(partner.Animation, time, partner.Feet, partner.Facing);
            }
            else
            {
                body.StopClimbing();
                PlayerBodyPose pose = partner.Pose;
                body.Follow(partner.Feet, partner.Facing, partner.Animation, partner.Loops, in pose);
                body.Tick();
            }

            if (partner.Name is { Length: > 0 } name)
            {
                _partnerNames[partner.Key] = name;
            }

            _partnerHealth[partner.Key] = partner.Health;
            if (partner.Shielded)
            {
                _partnerShielded.Add(partner.Key);
            }
            else
            {
                _partnerShielded.Remove(partner.Key);
            }

            if (partner.CarriesBomb)
            {
                _partnerBombs.Add(partner.Key);
            }
            else
            {
                _partnerBombs.Remove(partner.Key);
            }

            if (partner.Weapon?.WeaponId == Igi1BombWeapon.Id)
            {
                _partnerHolding.Add(partner.Key);
            }
            else
            {
                _partnerHolding.Remove(partner.Key);
            }

            SoldierHeldWeapon? held = partner.Weapon?.GunModel is { Length: > 0 } model
                ? _armoury.HeldWeaponFor(load.Mission, model)
                : null;
            _partnerGuns.TryGetValue(partner.Key, out var before);
            GunFlame flame = before.Gun == held && before.Flame is not null ? before.Flame : new GunFlame();
            int shots = before.Gun == held ? before.ShotSequence : 0;
            _partnerGuns[partner.Key] = (held, partner.Fired ? shots + 1 : shots, flame);
        }

        foreach (object gone in _partners.Keys.Where(key => !present.Contains(key)).ToArray())
        {
            _partners[gone].Release();
            _sim.UsePartnerBody(gone, null);
            _partners.Remove(gone);
            _partnerGuns.Remove(gone);
            _partnerBombs.Remove(gone);
            _partnerHolding.Remove(gone);
            _partnerNames.Remove(gone);
            _partnerHealth.Remove(gone);
            _partnerShielded.Remove(gone);
            _fallen.Remove(gone);
            _partnerModels.Remove(gone);
        }
    }

    /// <summary>Where the player's own body's head is drawn this frame, in metres, for scenario runs.</summary>
    internal Vector3d? PlayerBodyHeadForTesting => _playerBody.HeadAnchorMetres();

    /// <summary>Where a partner's body's head is drawn this frame, in metres, for scenario runs.</summary>
    /// <param name="key">The partner, as its body is followed.</param>
    /// <returns>The head, or <see langword="null"/> when no body of it is posed.</returns>
    internal Vector3d? PartnerHeadForTesting(object key) => _partners.TryGetValue(key, out PlayerBodyRenderer? body) ? body.HeadAnchorMetres() : null;

    /// <summary>Whether a partner's body has a hand a gun is drawn in this frame, for scenario runs.</summary>
    /// <param name="key">The partner, as its body is followed.</param>
    /// <returns>Whether it holds one.</returns>
    internal bool PartnerHoldsGunForTesting(object key) =>
        _partners.TryGetValue(key, out PlayerBodyRenderer? body) && body.HandAttachment() is not null;

    /// <inheritdoc/>
    public Func<int, LoadedMission?>? BorrowLevel { get; set; }

    // Where a look's model comes from: this mission's packs, else the level the look's catalogue entry names as one that
    // ships it (BorrowLevel, the host opening that level's own pack), else the fallback model of this mission.
    private (LoadedMission Mission, string Model) ResolveLook(LoadedMission mission, string? wanted, string fallback)
    {
        if (wanted is not { Length: > 0 } || mission.TryGetModel(wanted, out _))
        {
            return (mission, wanted is { Length: > 0 } ? wanted : fallback);
        }

        if (OpenIGI.Game.Multiplayer.PlayerSkins.Igi1.All.FirstOrDefault(s => s.Model == wanted) is { } skin
            && BorrowLevel?.Invoke(skin.HomeLevel) is { } home
            && home.TryGetModel(wanted, out _))
        {
            return (home, wanted);
        }

        return (mission, fallback);
    }

    // The clips a look's body plays: the player's own, on the look's own skeleton. Every human skeleton but one shares the
    // player's 33 bones and their order, and a clip is a root track and a rotation per bone, so the player's motion poses
    // any of them -- each on its own proportions, which its skeleton's rest pose carries. A look whose skeleton the
    // mission hasn't loaded, or one of another shape, keeps the player's set.
    private BoneAnimationSet AnimationsFor(string model, LoadedMission mission, BoneAnimationSet player)
    {
        if (OpenIGI.Game.Multiplayer.PlayerSkins.Igi1.All.FirstOrDefault(s => s.Model == model) is not { } skin || skin.Skeleton == player.Skeleton.Id)
        {
            return player;
        }

        if (_lookAnimations.TryGetValue(skin.Skeleton, out BoneAnimationSet? built))
        {
            return built;
        }

        BoneAnimationSet? own = mission.PacksInLoadOrder.SelectMany(static p => p.AnimationSets).FirstOrDefault(s => s.Skeleton.Id == skin.Skeleton);
        if (own is null || own.Skeleton.BoneCount != player.Skeleton.BoneCount || !own.Skeleton.Parents.SequenceEqual(player.Skeleton.Parents))
        {
            return player;
        }

        built = BoneAnimationSet.Create(own.Skeleton, [.. player.Animations]);
        _lookAnimations[skin.Skeleton] = built;
        return built;
    }

    // The player's body was built from these; each partner's is built the same way.
    private void RememberPartnerLoad(LoadedMission mission, string model, BoneAnimationSet animations) =>
        _partnerLoad = (mission, model, animations);

    private void ResolvePartnerFrameStates()
    {
        foreach (PlayerBodyRenderer body in _partners.Values)
        {
            body.ResolveFrameState();
        }

        ResolveGhostFrameStates();
    }

    private void DrawPartners(in Camera3D camera, in Matrix4f projection)
    {
        if (_partnersHidden)
        {
            return;
        }

        foreach ((object key, PlayerBodyRenderer body) in _partners)
        {
            body.Draw(in camera, in projection);
            DrawGarrote(body, in camera, in projection);

            // The weapon in its hand, drawn as a soldier's is: the gun's body only, its flame being light.
            if (_partnerGuns.TryGetValue(key, out var gun)
                && gun.Gun is { } held
                && body.HandAttachment() is { } hand)
            {
                _drawer.DrawHeld(held, hand, camera, projection, gun.ShotSequence);
            }

            // The bomb: in the carrier's hands while it holds it, where I.G.I. 2's carry clip hangs it; else on its back.
            if (!_partnerBombs.Contains(key) || _fallen.ContainsKey(key))
            {
                continue;
            }

            _carriedBombs ??= new BombRenderer(_device, _logger);
            _carriedBombs.Sun = Sun?.Invoke();
            if (_partnerHolding.Contains(key))
            {
                if (body.TryGetPosedFrame(out BonePose pose, out Vector3d where, out Matrix3f turned))
                {
                    foreach (Igi2AttachedPart part in Igi1BombAnimations.InHand(pose, Igi1BombAnimations.Hold, 0f))
                    {
                        _carriedBombs.DrawModel(part.Model, PlayerBodyRenderer.InFrame(where, turned, part.Position, part.Orientation), camera, projection);
                    }
                }
            }
            else if (body.BoneAttachmentOf(BombBone) is { } chest)
            {
                _carriedBombs.DrawCarried(chest, camera, projection);
            }
        }
    }

    // The partners' visible flames, in the forward pass with the soldiers'.
    private void DrawPartnerMuzzleFlashes(in Camera3D camera, in Matrix4f projection)
    {
        foreach ((object key, PlayerBodyRenderer body) in _partners)
        {
            if (!_partnerGuns.TryGetValue(key, out var gun))
            {
                continue;
            }

            gun.Flame.Observe(_device.RenderFrame, gun.ShotSequence);
            if (!_partnersHidden && gun.Gun?.Presentation is { } presentation
                && body.HandAttachment() is { } hand && gun.Flame.Visible(_device.RenderFrame))
            {
                presentation.Draw(hand, camera, projection, showFlame: true, gun.ShotSequence, WeaponDrawParts.FlameOnly);
            }
        }
    }

    private void ReleasePartners()
    {
        foreach ((object key, PlayerBodyRenderer body) in _partners)
        {
            body.Release();
            _sim.UsePartnerBody(key, null);
        }

        _partners.Clear();
        _partnerGuns.Clear();
        _partnerBombs.Clear();
        _partnerHolding.Clear();
        _carriedBombs?.Dispose();
        _garrote?.Dispose();
        _garrote = null;
        _carriedBombs = null;
        _partnerNames.Clear();
        _partnerHealth.Clear();
        _partnerShielded.Clear();
        _partnerLoad = null;
        ReleaseGhost();
    }
}
