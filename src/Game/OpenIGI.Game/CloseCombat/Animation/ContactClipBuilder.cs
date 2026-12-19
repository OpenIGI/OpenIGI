using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Animation;

namespace OpenIGI.Game.CloseCombat.Animation;

/// <summary>Makes a skeleton's poses for the moves: the attacker's clip for each phase, and the victim's pose for each moment.</summary>
/// <remarks>
/// Both are solved from the contact sheets on the skeleton's own base pose, scaled to its height, so the hands land on the other
/// body where the sheet says. The attacker's clip lasts exactly as long as its phase does, so the body and the move's clock keep
/// step without any time mapping.
/// </remarks>
public sealed class ContactClipBuilder
{
    private const float TicksPerSecond = 30f;

    private readonly BoneSkeleton _skeleton;
    private readonly ContactPoseSolver _solver;
    private readonly Quaternion32[] _base;
    private readonly float _unitsPerSheetMetre;
    private readonly HumanRig _rig;
    private readonly MotionLibrary? _motion;
    private Vector3f? _knockOutHead;

    // The match onto this skeleton of each stand the takes were made on, by the stand: made the first time a take of it is solved.
    private readonly Dictionary<MotionFrame, MotionRetarget> _retargets = new(ReferenceEqualityComparer.Instance);

    /// <summary>Initializes a new instance of the <see cref="ContactClipBuilder"/> class.</summary>
    /// <param name="skeleton">The skeleton.</param>
    /// <param name="rig">Which of its bones the contacts move.</param>
    /// <param name="basePose">The local rotations it stands in of its own accord, which the solve starts from.</param>
    /// <param name="standingPelvisUnits">How high its hips stand in that pose, in world units, which scales the sheets to it.</param>
    public ContactClipBuilder(BoneSkeleton skeleton, HumanRig rig, ReadOnlySpan<Quaternion32> basePose, float standingPelvisUnits)
        : this(skeleton, rig, basePose, standingPelvisUnits, MotionLibrary.Current)
    {
    }

    internal ContactClipBuilder(BoneSkeleton skeleton, HumanRig rig, ReadOnlySpan<Quaternion32> basePose, float standingPelvisUnits, MotionLibrary? motion)
    {
        ArgumentNullException.ThrowIfNull(skeleton);
        ArgumentNullException.ThrowIfNull(rig);
        _skeleton = skeleton;
        _rig = rig;
        _solver = new ContactPoseSolver(skeleton, rig);
        _base = basePose.ToArray();
        _unitsPerSheetMetre = standingPelvisUnits / ContactSheet.StandingPelvisMetres;

        // The full motion: every bone of the take followed, not the landmarks alone.
        _motion = motion;
    }

    /// <summary>The sheet a take with neither full motion nor a sheet of its own is shown with: a blow.</summary>
    public const string FallbackSheet = "bash_back";

    // A body at a moment of a sheet: its landmarks in metres, and its whole frame when the motion has the take. A take known to
    // neither (a face-to-face take without the player's motion) is shown with the fallback blow.
    private (ContactPose Pose, MotionFrame? Frame, MotionRetarget? Retarget) Sample(string sheet, ContactActor actor, float at)
    {
        if (_motion is not null && _motion.TryGet(sheet, out MotionTake? take) && take.Sample(actor, at) is { } frame)
        {
            return (frame.Landmarks(), frame, RetargetFor(take.Stand));
        }

        // Without an optional lunge recording, use the built-in paired poses and
        // extend the approach. The generic fallback is an unrelated single blow.
        if (sheet == GarroteTake.Lunge.Name)
        {
            float contact = GarroteTake.Lunge.GripFraction * GarroteTake.Lunge.End;
            float close = GarroteTake.Close.GripFraction;
            float time = at < contact ? close * at / contact
                : close + ((1f - close) * (at - contact) / (GarroteTake.Lunge.End - contact));
            ContactPose pose = ContactSheet.Named(GarroteTake.Close.Name).Pose(actor, time);
            if (actor == ContactActor.Victim)
            {
                float extra = (float)(GarroteTake.Lunge.StartMetres - GarroteTake.Close.StartMetres);
                pose = Shifted(pose, new Vector3f(0f, extra * (1f - Ease(0f, contact, at)), 0f));
            }

            return (pose, null, null);
        }

        return (ContactSheet.Named(ContactSheet.Has(sheet) ? sheet : FallbackSheet).Pose(actor, at), null, null);
    }

    private MotionRetarget RetargetFor(MotionFrame stand)
    {
        if (!_retargets.TryGetValue(stand, out MotionRetarget? retarget))
        {
            retarget = new MotionRetarget(_skeleton, _rig, _solver, _base, stand);
            _retargets[stand] = retarget;
        }

        return retarget;
    }

    /// <summary>Solves the attacker's pose at a moment of a take, centred on its own feet.</summary>
    /// <param name="take">The take.</param>
    /// <param name="at">How far through it, 0 to 1.</param>
    /// <param name="root">Receives where the pose puts the hips, in world units, above the feet.</param>
    /// <returns>The pose, rooted at its own origin.</returns>
    public BonePose AttackerPose(string take, float at, out Vector3f root)
    {
        Span<Quaternion32> locals = new Quaternion32[_skeleton.BoneCount];
        root = SolveAttacker(take, at, locals);
        return BonePose.Evaluate(_skeleton, locals);
    }

    // Both the baked clips and live poses use the same hand targets before the two-bone solve.
    private Vector3f SolveAttacker(string take, float at, Span<Quaternion32> locals)
    {
        (ContactPose pose, MotionFrame? frame, MotionRetarget? retarget) = Sample(take, ContactActor.Attacker, at);
        ContactPose target = Centred(pose.Scaled(_unitsPerSheetMetre));
        if (take == GarroteTake.Close.Name || take == GarroteTake.Lunge.Name)
        {
            GarroteTake recording = take == GarroteTake.Close.Name ? GarroteTake.Close : GarroteTake.Lunge;
            target = PairedHands(recording, at, target);
            Vector3f root = Solve(target, frame, retarget, locals);
            retarget?.RestoreGrip(_base, locals);
            return root;
        }

        if (take == CloseCombatChoreography.KnockOutTake && frame is not null && retarget is not null)
        {
            float key = at * CloseCombatChoreography.KnockOutLastFrame;
            float recover = Ease(51f, 78f, key);
            target = target with
            {
                RightHand = Vector3f.Lerp(KnockOutHand(target.RightHand, key), target.Pelvis + (new Vector3f(0.26f, 0.26f, 0.17f) * _unitsPerSheetMetre), recover),
                LeftHand = Vector3f.Lerp(target.LeftHand, target.Pelvis + (new Vector3f(-0.2f, 0.34f, 0.28f) * _unitsPerSheetMetre), recover),
            };

            // Keep the face clear of the guard on entry, then straighten during recovery.
            // Apply this before IK so the wrists and both foot plants keep their marks.
            float rise = (0.46f * (1f - Ease(29f, 39f, key))) + (0.60f * Ease(54f, 86f, key));
            (int Bone, Quaternion32 World)[] turns = retarget.Targets(frame);
            for (int i = 0; i < turns.Length && rise > 0f; i++)
            {
                int bone = turns[i].Bone;
                if (bone == _rig.Spine || bone == _rig.Chest || bone == _rig.Neck || bone == _rig.Head)
                {
                    float angle = bone == _rig.Head ? 0.45f * rise : rise;
                    turns[i].World = Quaternion32.FromAxisAngle(Vector3f.UnitX, angle) * turns[i].World;
                }
            }

            Vector3f root = _solver.Retarget(_base, turns, target, locals);
            retarget.RestoreGrip(_base, locals);
            return root;
        }

        return Solve(target, frame, retarget, locals);
    }

    // Preserve the wrist roll and asymmetry of the performance, but follow the
    // other actor's solved pose after retargeting changes the spine lengths.
    private ContactPose PairedHands(GarroteTake recording, float at, in ContactPose target)
    {
        float contact = recording.GripFraction * recording.End;
        float weight = Ease(contact * 0.65f, contact, at);
        if (weight <= 0f)
        {
            return target;
        }

        ContactSegment segment = new(recording.Name, 0f, recording.End, ContactAt: contact, RampIn: true);
        BonePose other = VictimPose(segment, at, Vector3f.Zero, out Vector3f hips);
        Vector3f centre = hips + other.Positions[_rig.Head] + (new Vector3f(0f, -0.055f, -0.075f) * _unitsPerSheetMetre);
        Vector3f half = (target.RightHand - target.LeftHand) * 0.5f;
        half = new Vector3f(Math.Clamp(half.X, 0.12f * _unitsPerSheetMetre, 0.19f * _unitsPerSheetMetre), half.Y * 0.55f, half.Z * 0.55f);
        return target with
        {
            LeftHand = Vector3f.Lerp(target.LeftHand, centre - half, weight),
            RightHand = Vector3f.Lerp(target.RightHand, centre + half, weight),
        };
    }

    private Vector3f KnockOutHand(Vector3f hand, float frame)
    {
        // The source wrist sweeps forward through the other body on the way up.
        // Draw a wider arc behind the shoulder, rejoining the take at the apex.
        float lift = Ease(23f, 33f, frame) * (1f - Ease(35f, 40f, frame));
        hand += new Vector3f(0.13f, -0.51f, 0.02f) * (lift * _unitsPerSheetMetre);
        if (frame <= 41f || frame >= 52f)
        {
            return hand;
        }

        // The two rigs have different neck lengths. Aim at the solved head surface,
        // then let the wrist glance down and away as the other body folds.
        if (_knockOutHead is null)
        {
            ContactSegment hold = CloseCombatChoreography.Segment(CloseCombatMove.KnockOut, CloseCombatPhase.Hold);
            BonePose victim = VictimPose(hold, hold.ContactAt, Vector3f.Zero, out Vector3f hips);
            _knockOutHead = hips + victim.Positions[_rig.Head];
        }

        float follow = Ease(44f, 49f, frame);
        Vector3f mark = _knockOutHead.Value + (new Vector3f(0f, -0.12f, 0.04f)
            + (new Vector3f(-0.15f, -0.10f, -0.55f) * follow)) * _unitsPerSheetMetre;
        float reach = Ease(42.5f, 44f, frame) * (1f - Ease(45f, 52f, frame));
        return Vector3f.Lerp(hand, mark, reach);
    }

    private static float Ease(float from, float to, float frame)
    {
        float t = Math.Clamp((frame - from) / (to - from), 0f, 1f);
        return t * t * (3f - (2f * t));
    }

    /// <summary>Solves the victim's pose at a moment of a take, in the frame the attacker's pose stands in.</summary>
    /// <param name="take">The take.</param>
    /// <param name="at">How far through it, 0 to 1.</param>
    /// <param name="root">Receives where the pose puts the victim's hips, in world units, in the attacker's frame.</param>
    /// <returns>The pose, rooted at its own origin.</returns>
    public BonePose VictimPose(string take, float at, out Vector3f root) =>
        VictimPose(new ContactSegment(take, 0f, 1f), at, Vector3f.Zero, out root);

    /// <summary>Gets how far the attacker's hips have travelled over the ground from a take's start, in world units, in its frame.</summary>
    /// <param name="take">The take.</param>
    /// <param name="at">How far through it, 0 to 1.</param>
    /// <returns>The travel.</returns>
    public Vector3f AttackerTravel(string take, float at)
    {
        Vector3f travel = Hips(take, ContactActor.Attacker, at) - Hips(take, ContactActor.Attacker, 0f);
        return new Vector3f(travel.X, travel.Y, 0f) * _unitsPerSheetMetre;
    }

    // Poses the skeleton on its marks: by the frame's every bone when there is one, else by the landmarks.
    private Vector3f Solve(in ContactPose target, MotionFrame? frame, MotionRetarget? retarget, Span<Quaternion32> locals) =>
        frame is not null && retarget is not null
            ? _solver.Retarget(_base, retarget.Targets(frame), target, locals)
            : _solver.Solve(_base, target, locals);

    /// <summary>Builds the attacker's clip for a phase of a move.</summary>
    /// <param name="move">The move.</param>
    /// <param name="phase">The phase.</param>
    /// <returns>The clip, under <see cref="CloseCombatChoreography.ClipId"/>.</returns>
    public BoneAnimation AttackerClip(CloseCombatMove move, CloseCombatPhase phase) => AttackerClip(
        CloseCombatChoreography.ClipId(move, phase),
        CloseCombatChoreography.Segment(move, phase),
        CloseCombatChoreography.Seconds(move, phase));

    /// <summary>Builds a clip for the attacker's side of a stretch of a sheet.</summary>
    /// <param name="id">The clip's id.</param>
    /// <param name="segment">The stretch.</param>
    /// <param name="seconds">How long the clip lasts.</param>
    /// <returns>The clip.</returns>
    public BoneAnimation AttackerClip(int id, ContactSegment segment, float seconds)
    {
        return Keyed(id, seconds, segment.Loops, (progress, locals) =>
        {
            // The attacker stands at its own feet: only the hips' height is carried, the move holds it where it is.
            Vector3f root = SolveAttacker(segment.Sheet, segment.At(progress), locals);
            return new Vector3f(0f, 0f, root.Z);
        });
    }

    /// <summary>
    /// Builds the victim's clip for a phase of a move, rooted at the attacker's feet in the attacker's frame: what a game that only
    /// plays clips, a co-op client, shows the victim with, stood where the attacker stands and turned as it faces.
    /// </summary>
    /// <param name="move">The move.</param>
    /// <param name="phase">The phase.</param>
    /// <returns>The clip, under <see cref="CloseCombatChoreography.VictimClipId"/>.</returns>
    public BoneAnimation VictimClip(CloseCombatMove move, CloseCombatPhase phase) => Keyed(
        CloseCombatChoreography.VictimClipId(move, phase),
        CloseCombatChoreography.Seconds(move, phase),
        CloseCombatChoreography.Segment(move, phase).Loops,
        (progress, locals) =>
        {
            BonePose pose = VictimPose(move, phase, progress, Vector3f.Zero, out Vector3f root);
            LocalRotations(pose).CopyTo(locals);
            return root;
        });

    /// <summary>
    /// Builds the victim's side of a take, rooted at the attacker's feet in the attacker's frame: what a game that only plays clips
    /// shows a victim posed by the take.
    /// </summary>
    /// <param name="id">The clip's id.</param>
    /// <param name="take">The take.</param>
    /// <param name="seconds">How long the clip lasts.</param>
    /// <returns>The clip.</returns>
    public BoneAnimation VictimClip(int id, string take, float seconds) => Keyed(id, seconds, false, (progress, locals) =>
    {
        BonePose pose = VictimPose(take, progress, out Vector3f root);
        LocalRotations(pose).CopyTo(locals);
        return root;
    });

    /// <summary>Builds the victim's rest clip for a move: the last moment of its release, held, its hips over its own root.</summary>
    /// <param name="move">The move.</param>
    /// <returns>The clip, under <see cref="CloseCombatChoreography.VictimRestClipId"/>.</returns>
    public BoneAnimation VictimRestClip(CloseCombatMove move) => Keyed(
        CloseCombatChoreography.VictimRestClipId(move),
        0.2f,
        false,
        (_, locals) =>
        {
            BonePose pose = VictimPose(move, CloseCombatPhase.Release, 1f, Vector3f.Zero, out Vector3f root);
            LocalRotations(pose).CopyTo(locals);

            // Rooted over its own hips: a body is drawn where it stands, lifted by its clip's root height alone.
            return new Vector3f(0f, 0f, root.Z);
        });

    // A clip keyed every frame step from a solve per moment: each bone's local rotation and the root's place.
    private BoneAnimation Keyed(int id, float seconds, bool loops, Func<float, Quaternion32[], Vector3f> solve) =>
        KeyedClip(_skeleton, id, seconds, loops, solve);

    /// <summary>Makes a clip keyed every frame step from a pose per moment: each bone's local rotation and the root's place.</summary>
    /// <param name="skeleton">The skeleton.</param>
    /// <param name="id">The clip's id.</param>
    /// <param name="seconds">How long it lasts.</param>
    /// <param name="loops">Whether it loops.</param>
    /// <param name="solve">Fills the local rotations for a moment, 0 to 1, and returns the root's place.</param>
    /// <returns>The clip.</returns>
    public static BoneAnimation KeyedClip(BoneSkeleton skeleton, int id, float seconds, bool loops, Func<float, Quaternion32[], Vector3f> solve)
    {
        ArgumentNullException.ThrowIfNull(skeleton);
        ArgumentNullException.ThrowIfNull(solve);
        int steps = Math.Max(1, (int)MathF.Ceiling(seconds * TicksPerSecond));
        float duration = steps * BoneAnimation.FrameStep;
        int bones = skeleton.BoneCount;
        List<BoneRotationKey>[] rotations = new List<BoneRotationKey>[bones];
        for (int bone = 0; bone < bones; bone++)
        {
            rotations[bone] = new List<BoneRotationKey>(steps + 1);
        }

        List<BoneTranslationKey> roots = new(steps + 1);
        Quaternion32[] locals = new Quaternion32[bones];
        for (int step = 0; step <= steps; step++)
        {
            float time = step * BoneAnimation.FrameStep;
            Vector3f root = solve(step / (float)steps, locals);
            for (int bone = 0; bone < bones; bone++)
            {
                rotations[bone].Add(new BoneRotationKey(locals[bone], time, locals[bone], locals[bone]));
            }

            roots.Add(new BoneTranslationKey(root, time, Vector3f.Zero, Vector3f.Zero));
        }

        return BoneAnimation.Create(
            id,
            duration,
            [.. rotations.Select(static r => (IReadOnlyList<BoneRotationKey>)r)],
            [.. roots],
            flags: loops ? BoneAnimation.CyclicFlag : 0u);
    }

    /// <summary>Solves the victim's pose at a moment of a move, in the attacker's frame: forward +Y from the attacker's feet.</summary>
    /// <param name="move">The move.</param>
    /// <param name="phase">The phase.</param>
    /// <param name="progress">How far through it.</param>
    /// <param name="offset">Added to every landmark, in world units: where the victim actually began, eased out over the pull-in.</param>
    /// <param name="root">Receives where the pose puts the victim's hips, in world units, in the attacker's frame.</param>
    /// <returns>The pose, rooted at its own origin: the hips' place is <paramref name="root"/>, for the body to be stood by.</returns>
    public BonePose VictimPose(CloseCombatMove move, CloseCombatPhase phase, float progress, Vector3f offset, out Vector3f root)
    {
        ContactSegment segment = CloseCombatChoreography.Segment(move, phase);
        return VictimPose(segment, segment.At(progress), offset, out root);
    }

    // The victim at a moment of a stretch of a sheet.
    private BonePose VictimPose(ContactSegment segment, float at, Vector3f offset, out Vector3f root)
    {
        Span<Quaternion32> locals = new Quaternion32[_skeleton.BoneCount];

        // In the frame the attacker's clip stands in: centred on the attacker's hips at the same moment, as its clip is; and drawn
        // across the ground into the hold, its neck at the attacker's hands at the segment's moment of contact.
        Vector3f attackerHips = Sample(segment.Sheet, ContactActor.Attacker, at).Pose.Pelvis * _unitsPerSheetMetre;
        // A take of the full motion is already stood where the attacker's take puts it, on its actor reference: only the landmarks
        // alone, which carry no such reference, are drawn into the hold.
        Vector3f pull = _motion is not null && _motion.TryGet(segment.Sheet, out _)
            ? Vector3f.Zero
            : ContactPull(segment.Sheet, segment.ContactAt, segment.By) * segment.Pull(at);
        Vector3f shift = new(offset.X - attackerHips.X + pull.X, offset.Y - attackerHips.Y + pull.Y, offset.Z);
        (ContactPose victim, MotionFrame? frame, MotionRetarget? retarget) = Sample(segment.Sheet, ContactActor.Victim, at);
        root = Solve(Shifted(victim.Scaled(_unitsPerSheetMetre), shift), frame, retarget, locals);
        BonePose pose = BonePose.Evaluate(_skeleton, locals);
        if (segment.Sheet == CloseCombatChoreography.KnockOutTake && frame is not null)
        {
            // Lead the collapse with a short head reaction, followed by the shoulders.
            // Leave the planted legs and the final ground pose untouched.
            float key = at * CloseCombatChoreography.KnockOutLastFrame;
            float nod = Ease(44f, 47f, key) * (1f - Ease(53f, 68f, key));
            float fold = Ease(44f, 50f, key) * (1f - Ease(58f, 69f, key));
            pose = pose.TurnSubtree(_rig.Head, Vector3f.UnitX, -0.25f * (1f - Ease(60f, 75f, key)))
                .TurnSubtree(_rig.Neck, Vector3f.UnitX, -0.36f * nod)
                .TurnSubtree(_rig.Chest, Vector3f.UnitX, -0.30f * fold);
        }

        return pose;
    }

    /// <summary>Solves the attacker's pose at a moment of a move, centred on its own feet: for a body posed each tick rather than by a clip.</summary>
    /// <param name="move">The move.</param>
    /// <param name="phase">The phase.</param>
    /// <param name="progress">How far through it.</param>
    /// <param name="root">Receives where the pose puts the hips, in world units, above the feet.</param>
    /// <returns>The pose, rooted at its own origin.</returns>
    public BonePose AttackerPose(CloseCombatMove move, CloseCombatPhase phase, float progress, out Vector3f root)
    {
        ContactSegment segment = CloseCombatChoreography.Segment(move, phase);
        return AttackerPose(segment.Sheet, segment.At(progress), out root);
    }

    /// <summary>
    /// Gets how far the attacker's hips have travelled over the ground since the move began, in world units, in the attacker's frame:
    /// the step back a take makes as it pulls its victim, which the attacker's body is moved by so its feet stay planted.
    /// </summary>
    /// <param name="move">The move.</param>
    /// <param name="phase">The phase.</param>
    /// <param name="progress">How far through it.</param>
    /// <returns>The travel; a looping phase adds none of its own over a whole loop.</returns>
    public Vector3f AttackerTravel(CloseCombatMove move, CloseCombatPhase phase, float progress)
    {
        if (move.IsGarrote())
        {
            // These approaches are recorded in a moving frame. Keep the guard
            // planted until contact, then retain the player's recorded steps.
            ContactSegment align = CloseCombatChoreography.Segment(move, CloseCombatPhase.Align);
            float at = CloseCombatChoreography.Segment(move, phase).At(progress);
            float planted = Math.Min(at, align.To);
            Vector3f approach = VictimStart(align.Sheet) - VictimStart(align.Sheet, planted);
            if (_motion is null || !_motion.TryGet(align.Sheet, out _))
            {
                approach -= ContactPull(align.Sheet, align.ContactAt, align.By) * align.Pull(planted);
            }

            Vector3f after = (Hips(align.Sheet, ContactActor.Attacker, at) - Hips(align.Sheet, ContactActor.Attacker, planted)) * _unitsPerSheetMetre;
            return new Vector3f(approach.X + after.X, approach.Y + after.Y, 0f);
        }

        Vector3f travel = Vector3f.Zero;
        foreach (CloseCombatPhase before in (ReadOnlySpan<CloseCombatPhase>)[CloseCombatPhase.Align, CloseCombatPhase.Hold, CloseCombatPhase.Release])
        {
            ContactSegment segment = CloseCombatChoreography.Segment(move, before);
            bool current = before == phase;
            float to = current ? segment.At(progress) : segment.To;
            if (!segment.Loops || current)
            {
                travel += Hips(segment.Sheet, ContactActor.Attacker, to) - Hips(segment.Sheet, ContactActor.Attacker, segment.From);
            }

            if (current)
            {
                break;
            }
        }

        return new Vector3f(travel.X, travel.Y, 0f) * _unitsPerSheetMetre;
    }

    private Vector3f Hips(string sheet, ContactActor actor, float at) =>
        Sample(sheet, actor, at).Pose.Pelvis;

    /// <summary>Gets a pose's bones as local rotations, each turned from its parent's: the form a solve starts from.</summary>
    /// <param name="pose">The pose.</param>
    /// <returns>The local rotations.</returns>
    public static Quaternion32[] LocalRotations(BonePose pose)
    {
        ArgumentNullException.ThrowIfNull(pose);
        Quaternion32[] world = new Quaternion32[pose.BoneCount];
        Quaternion32[] locals = new Quaternion32[pose.BoneCount];
        for (int bone = 0; bone < world.Length; bone++)
        {
            world[bone] = BonePose.ToQuaternion(pose.Rotations[bone]);
            int parent = pose.Parents[bone];
            locals[bone] = parent < 0 ? world[bone] : (world[parent].Conjugate() * world[bone]).Normalized();
        }

        return locals;
    }

    /// <summary>Gets where the victim's hips are at the start of a move, in world units, in the attacker's frame.</summary>
    /// <param name="move">The move.</param>
    /// <returns>The hips.</returns>
    public Vector3f VictimStart(CloseCombatMove move)
    {
        ContactSegment segment = CloseCombatChoreography.Segment(move, CloseCombatPhase.Align);
        return VictimStart(segment.Sheet, segment.From);
    }

    /// <summary>Gets where the victim's hips are at a moment of a take, in world units, in the attacker's frame.</summary>
    /// <param name="take">The take.</param>
    /// <param name="at">How far through it, 0 to 1.</param>
    /// <returns>The hips, on the ground.</returns>
    public Vector3f VictimStart(string take, float at = 0f)
    {
        Vector3f hips = (Hips(take, ContactActor.Victim, at) - Hips(take, ContactActor.Attacker, at)) * _unitsPerSheetMetre;
        return new Vector3f(hips.X, hips.Y, 0f);
    }

    // How far across the ground the victim must move for the grip's hand to meet its mark at a moment, in world units.
    private Vector3f ContactPull(string sheet, float at, ContactGrip grip)
    {
        ContactPose attacker = Sample(sheet, ContactActor.Attacker, at).Pose;
        ContactPose victim = Sample(sheet, ContactActor.Victim, at).Pose;
        (Vector3f hand, Vector3f mark) = grip switch
        {
            ContactGrip.LeftHandToHead => (attacker.LeftHand, victim.Head),
            _ => ((attacker.LeftHand + attacker.RightHand) * 0.5f, victim.Neck),
        };
        Vector3f gap = (hand - mark) * _unitsPerSheetMetre;
        return new Vector3f(gap.X, gap.Y, 0f);
    }

    private static ContactPose Centred(in ContactPose pose)
    {
        Vector3f shift = new(-pose.Pelvis.X, -pose.Pelvis.Y, 0f);
        return Shifted(pose, shift);
    }

    private static ContactPose Shifted(in ContactPose pose, Vector3f by) => new(
        pose.Pelvis + by, pose.Chest + by, pose.Neck + by, pose.Head + by, pose.LeftShoulder + by, pose.RightShoulder + by,
        pose.LeftHand + by, pose.RightHand + by, pose.LeftHip + by, pose.RightHip + by, pose.LeftFoot + by, pose.RightFoot + by);
}
