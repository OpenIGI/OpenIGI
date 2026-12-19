using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Animation;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.CloseCombat.Animation;

namespace OpenIGI.Game.Igi2.Humans;

/// <summary>A body of the sequel's posed in a move from behind: its pose solved against the other body's each tick, set as its override.</summary>
/// <remarks>
/// The solve starts from the body as it stood when the move began, so a guard keeps his own stance's shape and the player his, and
/// is scaled to that stance's hip height. The sequel's rig is read by its shape (<see cref="HumanRigFinder"/>).
/// </remarks>
public sealed class Igi2ContactPoses
{
    private readonly Igi2Human _human;
    private readonly ContactClipBuilder _builder;
    private readonly BoneSkeleton _skeleton;
    private readonly BonePose _start;
    private readonly PoseFade _fade = new();

    private Igi2ContactPoses(Igi2Human human, BoneSkeleton skeleton, ContactClipBuilder builder, BonePose start)
    {
        _human = human;
        _skeleton = skeleton;
        _builder = builder;
        _start = start;
    }

    /// <summary>Makes the poser for a body as it stands now.</summary>
    /// <param name="human">The body.</param>
    /// <returns>The poser, or <see langword="null"/> for a body with no rig or one not built like a person.</returns>
    public static Igi2ContactPoses? For(Igi2Human human)
    {
        ArgumentNullException.ThrowIfNull(human);
        if (human.Animation is not Igi2HumanAnimation { Rig: { } hierarchy } || human.BodyPose() is not { } now)
        {
            return null;
        }

        BoneSkeleton skeleton = hierarchy.CreateSkeleton();
        if (HumanRigFinder.Find(skeleton) is not { } rig)
        {
            return null;
        }

        float hips = Math.Max(now.Pose.Positions[0].Z, 1024f);
        return new Igi2ContactPoses(human, skeleton, new ContactClipBuilder(skeleton, rig, ContactClipBuilder.LocalRotations(now.Pose), hips), now.Pose);
    }

    /// <summary>Eases the body from how it stood as the move began into the poses the move gives it.</summary>
    /// <param name="seconds">How long it takes.</param>
    /// <param name="turn">How far the frame it is posed in is turned from its own, in radians: a victim's facing less its attacker's.</param>
    /// <param name="by">Where it stood in that frame, in world units: a victim's place from its attacker's feet.</param>
    public void FadeIn(float seconds, float turn = 0f, Vector3f by = default)
    {
        BonePose start = turn == 0f ? _start : BonePose.Turn(_start, Matrix3f.RotationZ(turn));
        _fade.Start(by == default ? start : Moved(start, by), seconds);
    }

    /// <summary>Gets where the victim began, in world units, in the attacker's frame, for the solve to ease out.</summary>
    /// <param name="move">The move.</param>
    /// <returns>The hips' start.</returns>
    public Vector3f VictimStart(CloseCombatMove move) => _builder.VictimStart(move);

    /// <summary>Gets the attacker's motion in the frame used by the victim's pose.</summary>
    /// <param name="clock">The move's current sample.</param>
    /// <returns>Travel across the ground, in world units.</returns>
    public Vector3f TakeTravel(CloseCombatClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        return _builder.AttackerTravel(clock.Move, clock.Phase, clock.Progress);
    }

    /// <summary>Poses the body as the attacker of a move at a moment.</summary>
    /// <param name="move">The move.</param>
    /// <param name="phase">The phase.</param>
    /// <param name="progress">How far through it.</param>
    public void PoseAttacker(CloseCombatMove move, CloseCombatPhase phase, float progress)
    {
        BonePose pose = _builder.AttackerPose(move, phase, progress, out Vector3f hips);
        _human.PoseOverride = _fade.Next(Moved(pose, hips));
    }

    /// <summary>Poses the body as the victim of a move at a moment, in the attacker's frame from the attacker's feet.</summary>
    /// <param name="move">The move.</param>
    /// <param name="phase">The phase.</param>
    /// <param name="progress">How far through it.</param>
    /// <param name="offset">Where the victim really began against where the move starts it, eased out over the pull-in.</param>
    public void PoseVictim(CloseCombatMove move, CloseCombatPhase phase, float progress, Vector3f offset)
    {
        BonePose pose = _builder.VictimPose(move, phase, progress, offset, out Vector3f hips);
        _human.PoseOverride = _fade.Next(Moved(pose, hips));
    }

    /// <summary>Gets where a face-to-face take starts the foe, in world units, in the attacker's frame.</summary>
    /// <param name="take">The take.</param>
    /// <returns>The hips' start.</returns>
    public Vector3f VictimStart(string take) => _builder.VictimStart(take);

    /// <summary>Poses the body as the attacker of a face-to-face take at a moment.</summary>
    /// <param name="take">The take.</param>
    /// <param name="at">How far through it, 0 to 1.</param>
    public void PoseAttacker(string take, float at)
    {
        BonePose pose = _builder.AttackerPose(take, at, out Vector3f hips);
        _human.PoseOverride = _fade.Next(Moved(pose, hips));
    }

    /// <summary>Poses the body as the foe of a face-to-face take at a moment, in the attacker's frame from the attacker's feet.</summary>
    /// <param name="take">The take.</param>
    /// <param name="at">How far through it, 0 to 1.</param>
    /// <param name="offset">Where the foe really stood against where the take starts it, eased out over the fight's first moments.</param>
    public void PoseVictim(string take, float at, Vector3f offset)
    {
        BonePose pose = _builder.VictimPose(take, at, out Vector3f hips);
        _human.PoseOverride = _fade.Next(Moved(pose, hips + offset));
    }

    /// <summary>Hands the body back to its clips.</summary>
    /// <param name="blendSeconds">How long it eases from the move's last pose back into them; nought is a cut.</param>
    public void Release(float blendSeconds = 0f) => _human.ReleasePoseOverride(blendSeconds);

    // The pose with its root put at the hips, as the clips' pose carries it.
    private BonePose Moved(BonePose pose, Vector3f by)
    {
        Vector3f[] positions = new Vector3f[pose.BoneCount];
        for (int bone = 0; bone < positions.Length; bone++)
        {
            positions[bone] = pose.Positions[bone] + by;
        }

        return BonePose.FromBones(pose.Rotations, positions, _skeleton.Parents);
    }
}
