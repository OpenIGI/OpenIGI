using System.Runtime.CompilerServices;
using OpenIGI.Core.Numerics;
using OpenIGI.Formats;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Animation;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.CloseCombat.Animation;
using OpenIGI.Game.CloseCombat.Edges;
using OpenIGI.Game.CloseCombat.Front;
using OpenIGI.Game.Igi1.Physics;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.Player;

/// <summary>The moves' clips on the first game's human rig: the attacker's for every phase, added to each human set as it is read, and the victim's poses.</summary>
/// <remarks>
/// Every pose is solved from the contact sheets on the set's own stand, scaled to that stand's hip height. The attacker's
/// clips are added under <see cref="CloseCombatChoreography.ClipId"/>, so a body plays them like any of the set's own.
/// </remarks>
public static class Igi1CloseCombatClips
{
    /// <summary>The set's own stand, the soldiers' state 0 clip (the table at <c>0x53ED10</c>): the pose every solve starts from.</summary>
    private const int Stand = 2;

    private static readonly ConditionalWeakTable<BoneSkeleton, ContactClipBuilder> Builders = new();

    private static int _registered;

    /// <summary>Adds the clips to the first game's human sets, once a process.</summary>
    public static void Register()
    {
        if (Interlocked.Exchange(ref _registered, 1) == 0)
        {
            AnimationSetExtensions.Register(AssetFormatProfile.Igi1, For);
        }
    }

    /// <summary>Gets the builder for a set's skeleton, made on first use from its stand.</summary>
    /// <param name="set">The set.</param>
    /// <returns>The builder, or <see langword="null"/> for a set that is not the human rig or has no stand.</returns>
    public static ContactClipBuilder? BuilderFor(BoneAnimationSet set)
    {
        ArgumentNullException.ThrowIfNull(set);
        if (Builders.TryGetValue(set.Skeleton, out ContactClipBuilder? built))
        {
            return built;
        }

        if (!HumanRagdollProfile.Matches(set.Skeleton) || HumanRigFinder.Find(set.Skeleton) is not { } rig || !set.TryGet(Stand, out BoneAnimation stand))
        {
            return null;
        }

        Quaternion32[] basePose = new Quaternion32[set.Skeleton.BoneCount];
        for (int bone = 0; bone < basePose.Length; bone++)
        {
            ReadOnlySpan<BoneRotationKey> keys = bone < stand.BoneCount ? stand.Rotations(bone) : default;
            basePose[bone] = keys.Length > 0 ? keys[0].Rotation : Quaternion32.Identity;
        }

        float hips = stand.Translation.Length > 0 ? stand.Translation[0].Position.Z : 4096f;
        ContactClipBuilder builder = new(set.Skeleton, rig, basePose, hips);
        Builders.AddOrUpdate(set.Skeleton, builder);
        return builder;
    }

    private static IReadOnlyList<BoneAnimation> For(BoneAnimationSet set)
    {
        if (BuilderFor(set) is not { } builder)
        {
            // The view rig's: the arms holding the garrote ready.
            return Igi1GarroteViewClips.For(set);
        }

        List<BoneAnimation> clips = [];
        foreach ((CloseCombatMove move, CloseCombatPhase phase) in CloseCombatChoreography.All())
        {
            clips.Add(builder.AttackerClip(move, phase));
            clips.Add(builder.VictimClip(move, phase));
            if (phase == CloseCombatPhase.Release)
            {
                clips.Add(builder.VictimRestClip(move));
            }
        }

        // Both sides of every face-to-face take: the foe is posed each tick where the fight is run, and played by its clip where it
        // is only shown.
        foreach (string take in FrontTakes.Names)
        {
            float seconds = FrontTakes.Get(take).Seconds;
            clips.Add(builder.AttackerClip(FrontTakes.ClipId(take), new ContactSegment(take, 0f, 1f), seconds));
            clips.Add(builder.VictimClip(FrontTakes.VictimClipId(take), take, seconds));
        }

        // Only the dragger needs a clip. The dragged body follows the hands.
        foreach (EdgeMoveKind edge in EdgeMoves.All)
        {
            string take = EdgeMoves.Take(edge);
            float seconds = EdgeMoves.Seconds(edge);
            clips.Add(builder.AttackerClip(EdgeMoves.ClipId(edge), new ContactSegment(take, 0f, 1f), seconds));
        }

        (int finishId, ContactSegment finish, float finishSeconds) = CloseCombatChoreography.CoupDeGrace;
        clips.Add(builder.AttackerClip(finishId, finish, finishSeconds));

        foreach (BodyDragStage stage in Enum.GetValues<BodyDragStage>())
        {
            (int id, ContactSegment segment, float seconds) = CloseCombatChoreography.Drag(stage);
            clips.Add(builder.AttackerClip(id, segment, seconds));
        }

        return clips;
    }
}
