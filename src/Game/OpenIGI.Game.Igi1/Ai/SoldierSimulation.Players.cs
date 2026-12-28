using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.Ai;

public sealed partial class SoldierSimulation
{
    private readonly Dictionary<object, SoldierPlayerBody> _partnerBodies = [];
    private readonly Dictionary<int, BoneAnimationSet> _lookAnimations = [];
    internal (LoadedMission Mission, string Model, BoneAnimationSet Animations)? PartnerLoad { get; private set; }
    internal Func<int, LoadedMission?>? BorrowLevel { get; set; }
    internal event Action<IReadOnlyList<PartnerBody>>? PartnersPosed;

    internal SoldierPlayerBody? BodyOf(object key) => _partnerBodies.GetValueOrDefault(key);

    private void ForgetPlayers()
    {
        _playerBody.Release();
        _partnerBodies.Clear();
        _lookAnimations.Clear();
        PartnerLoad = null;
        BorrowLevel = null;
    }

    /// <summary>Loads the collision and animation rig used by the local player and any co-op partners.</summary>
    public bool LoadPlayerBody(LoadedMission mission, string model, BoneAnimationSet animations, Vector3d position, float gamma, string? look = null)
    {
        ArgumentNullException.ThrowIfNull(mission);
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(animations);
        PartnerLoad = (mission, model, animations);
        if (look is null)
        {
            return _playerBody.Load(mission, model, animations, position, gamma);
        }

        (LoadedMission lookMission, string resolved) = ResolveLook(mission, look, model);
        return _playerBody.Load(lookMission, resolved, AnimationsFor(resolved, lookMission, animations), position, gamma);
    }

    /// <summary>Poses each partner's collision rig in its own stance, including traversal clips and deaths.</summary>
    public void FollowPartnerBodies(IReadOnlyList<PartnerBody> partners)
    {
        ArgumentNullException.ThrowIfNull(partners);
        if (PartnerLoad is not { } load)
        {
            return;
        }

        HashSet<object> present = [];
        foreach (PartnerBody partner in partners)
        {
            (LoadedMission mission, string model) = ResolveLook(load.Mission, partner.Model, load.Model);
            if (!_partnerBodies.TryGetValue(partner.Key, out SoldierPlayerBody? body) || body.Loaded?.Model != model)
            {
                body = new SoldierPlayerBody(this);
                if (!body.Load(mission, model, AnimationsFor(model, mission, load.Animations), partner.Feet, partner.Facing))
                {
                    continue;
                }

                _partnerBodies[partner.Key] = body;
            }

            present.Add(partner.Key);
            body.FollowPartner(partner);
        }

        foreach (object gone in _partnerBodies.Keys.Where(key => !present.Contains(key)).ToArray())
        {
            _partnerBodies.Remove(gone);
        }

        PartnersPosed?.Invoke(partners);
    }

    // Where a look's model comes from: this mission's packs, else the level the look's catalogue entry names as one that
    // ships it (BorrowLevel, the host opening that level's own pack), else the fallback model of this mission.
    internal (LoadedMission Mission, string Model) ResolveLook(LoadedMission mission, string? wanted, string fallback)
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
    internal BoneAnimationSet AnimationsFor(string model, LoadedMission mission, BoneAnimationSet player)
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
}

internal sealed partial class SoldierPlayerBody
{
    internal void FollowPartner(in PartnerBody partner)
    {
        if (partner.Dead)
        {
            if (!IsActive)
            {
                Kill(HumanPlayerDeath.Choose(0, HumanHitZoneTable.Player, 0), partner.Feet, partner.Facing);
            }

            Tick();
            return;
        }

        if (IsActive)
        {
            Revive();
        }

        if (partner.ClipTime is { } time)
        {
            PoseClip(partner.Animation, time, partner.Feet, partner.Facing);
            return;
        }

        StopClimbing();
        PlayerBodyPose pose = partner.Pose;
        Follow(partner.Feet, partner.Facing, partner.Animation, partner.Loops, in pose);
    }
}
