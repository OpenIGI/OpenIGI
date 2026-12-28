using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Animation;
using OpenIGI.Game.Player;

namespace OpenIGI.Game.Igi1.Player;

/// <summary>
/// A placed soldier's drawable state: the declared skeleton posed by the declared stand animation,
/// facing the declared heading.
/// </summary>
/// <remarks>
/// <para>
/// This is the soldier init handler (<c>0x456E50</c>) and the tail of <c>Human</c>'s (<c>0x45F890</c>)
/// without the scene graph. The original builds the bone
/// object from the task's <c>Bone Heirachy</c> id (<c>0x4D9620</c>), plays its <c>Stand Animation</c>
/// on bone 0 of the rig, resolves the ordinary <c>Model</c> parameter by name, and writes the facing
/// as a pure Z rotation of <c>Gamma</c> into the object's own 3×3 (<c>0x4B3BE0</c>).
/// </para>
/// <para>
/// The pose is in the object's space with the facing baked in (<c>0x4D38C0</c> builds the palette with
/// a zero root position under the object's 3×3), so the world position is added by whoever draws it —
/// the same convention as <see cref="HumanView"/>.
/// </para>
/// </remarks>
public sealed partial class SoldierView : OpenIGI.Game.Saves.IExchangedState
{
    private BoneObject _bones;
    private BonePose? _pose;
    private BonePose? _unrotatedPose;

    // A pose another body lends it, in its own frame, which it stands in instead of its clips' (BorrowPose): its root's height
    // taken out and kept apart, as the clips' root height is (RootSample).
    private BonePose? _borrowed;
    private float _borrowedRootHeight;

    /// <summary>Initializes a new instance of the <see cref="SoldierView"/> class.</summary>
    /// <param name="soldier">The placed task, already bound from the level script.</param>
    /// <param name="set">The animation set whose skeleton the task's <c>Bone Heirachy</c> names.</param>
    /// <exception cref="ArgumentNullException">A required argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The set is not the declared skeleton.</exception>
    public SoldierView(HumanSoldierTask soldier, BoneAnimationSet set)
    {
        ArgumentNullException.ThrowIfNull(soldier);
        ArgumentNullException.ThrowIfNull(set);
        if (set.Skeleton.Id != soldier.BoneHierarchy)
        {
            throw new ArgumentException(
                $"'{soldier.Name}' declares skeleton {soldier.BoneHierarchy}, but this set is skeleton {set.Skeleton.Id}.",
                nameof(set));
        }

        Soldier = soldier;
        _bones = new BoneObject(set);

        // 0x456E50: -1 means "no stand declared" and plays the class's fallback (2; 6 for a female
        // soldier's 0x454F10); a declared id that is not in the set prints "Animation #%d not found" and
        // plays the fallback too. Both go to bone 0 with flags 0 - the immediate arm, loop bit clear.
        int declared = soldier.StandAnimation;
        DeclaredStandAnimationFound = declared >= 0 && set.TryGet(declared, out _);
        StandAnimation = declared >= 0 && DeclaredStandAnimationFound
            ? declared
            : soldier.Class.FallbackStandAnimation;
        CurrentAnimation = StandAnimation;

        // The stand animation LOOPS. 0x456E50 passes flags 0, whose bit 0 is the loop bit -- but a stand
        // clip that runs out and holds its last frame leaves a soldier frozen, which is not what the game
        // does. The idle-animation countdown in HumanAI's per-tick re-triggers it, so the
        // observable behaviour is a continuously standing guard either way; looping here is the same
        // result without needing the AI attached.
        _bones.Play(0, StandAnimation, loops: true);

        // 0x45F890's last line: 0x4B3BE0(human + 120, gamma), the plain Z rotation - which is
        // Z(gamma)*Y(0)*X(0) of the same composition 0x4B38E0 builds. The declared facing, no mirror.
        Position = soldier.Position;
        Orientation = Matrix3f.FromEngineEulerAngles(0f, 0f, soldier.Gamma);
    }

    /// <summary>Gets the placed task this view draws.</summary>
    public HumanSoldierTask Soldier { get; }

    /// <summary>
    /// Gets the body's damage state, made on its first hit (<c>0x489C30</c>); <see langword="null"/> until then. A human
    /// carries its own health in the original, so this is the body's and no table's beside it.
    /// </summary>
    public HumanHealth? Health { get; internal set; }

    /// <summary>Gets the settings row the body's mind was configured from (<c>0x406F70</c>), or <see langword="null"/> for none.</summary>
    public OpenIGI.Game.Igi1.Ai.AiCombatParameters? Combat { get; internal set; }

    /// <summary>
    /// Gets the bound its model was authored with, metres (<c>Human+0xA0</c>): what its detector marker and the rays that
    /// test it are sized by. Zero until its model is known.
    /// </summary>
    public float DetectorMarkerScaleMetres { get; internal set; }

    /// <summary>
    /// Gets what the body was drawn and stepped as before it left the world, or <see langword="null"/> while it is in it:
    /// a guard generator makes the next guard from it.
    /// </summary>
    internal (Ai.SoldierAgent Agent, Ai.SoldierModelGroup Group)? GoneBody { get; set; }

    /// <summary>Gets the bone object the stand animation plays on.</summary>
    public BoneObject Bones => _bones;

    /// <summary>Gets the animation actually standing in — the declared id, or the fallback.</summary>
    public int StandAnimation { get; }

    /// <summary>
    /// Gets a value indicating whether the declared <c>Stand Animation</c> resolved in the set. When the
    /// task declared one and this is <see langword="false"/>, the original prints
    /// <c>"Animation #%d not found"</c> — a caller that wants that diagnostic checks here.
    /// </summary>
    public bool DeclaredStandAnimationFound { get; }

    /// <summary>Gets the world position, in engine units. The declared <c>Position</c> until an AI moves it.</summary>
    public Vector3d Position { get; private set; }

    /// <summary>Gets the world 3×3 — the original's <c>Human+120</c>, a pure Z rotation of the heading.</summary>
    public Matrix3f Orientation { get; private set; }

    /// <summary>Moves and turns the body, which is what the AI's steering does each tick.</summary>
    /// <param name="position">The new world position, in engine units.</param>
    /// <param name="orientation">The new world 3×3.</param>
    public void PlaceAt(Vector3d position, Matrix3f orientation)
    {
        Position = position;
        if (Orientation != orientation)
        {
            Orientation = orientation;
            _pose = null;
        }
    }

    /// <summary>Switches the rig to a walk cycle, or back to standing.</summary>
    /// <param name="walking">Whether the soldier is moving.</param>
    /// <param name="walkAnimation">The walk clip's id, from the locomotion table's forward state.</param>
    /// <param name="keepPhase">Whether a new clip starts at the old one's phase, as a change of gait does.</param>
    /// <returns><see langword="true"/> when the requested clip resolved in this soldier's set.</returns>
    public bool SetMoving(bool walking, int walkAnimation, bool keepPhase = false)
    {
        int wanted = walking ? walkAnimation : StandAnimation;

        // 0x4D6520 and 0x4D65B0: the old clip's time over its length, then the new clip's length times that.
        float? phase = keepPhase && wanted != CurrentAnimation && _bones.SourceOf(0) is { Animation.Duration: > 0f } old
            ? old.Time / old.Animation.Duration
            : null;
        if (!PlayStateAnimation(wanted, loops: true))
        {
            return false;
        }

        if (phase is { } carried && _bones.SourceOf(0) is { } started)
        {
            started.SetTime(started.Animation.Duration * carried);
        }

        return true;
    }

    /// <summary>Plays the clip selected by a HumanSoldier state with that table entry's loop mode.</summary>
    /// <param name="animation">The animation id from <c>0x53ED10</c>.</param>
    /// <param name="loops"><see langword="true"/> when the table's mode is one.</param>
    /// <returns><see langword="true"/> when the animation exists on this soldier's rig.</returns>
    /// <remarks>
    /// This is separate from <see cref="SetMoving"/> because most soldier states are one-shots. Treating
    /// rack, recover, reload, roll and stance-transition clips as walk cycles made their completion event
    /// unreachable and left the body machine permanently in the wrong state.
    /// </remarks>
    public bool PlayStateAnimation(int animation, bool loops) => PlayStateAnimation(animation, loops, blendSeconds: 0f);

    /// <summary>Plays a locomotion state's clip, cross-fading into it from whatever the body played.</summary>
    /// <param name="animation">The clip.</param>
    /// <param name="loops">Whether it repeats.</param>
    /// <param name="blendSeconds">How long it eases in; nought is a cut.</param>
    /// <returns><see langword="false"/> when the clip is not in the set or the body is dead.</returns>
    public bool PlayStateAnimation(int animation, bool loops, float blendSeconds)
    {
        if (IsDead)
        {
            return false;
        }

        if (animation == CurrentAnimation
            && _bones.SourceOf(0) is { } current
            && current.Loops == loops)
        {
            return true;
        }

        if (!_bones.Set.TryGet(animation, out _))
        {
            return false;
        }

        CurrentAnimation = animation;
        _bones.Play(0, animation, loops, blendSeconds: blendSeconds);
        _pose = null;
        _unrotatedPose = null;
        return true;
    }

    /// <summary>Plays a weapon's <c>UpperBody*</c> clip on the torso, leaving the legs alone.</summary>
    /// <param name="animation">The upper-body animation id out of the weapon record.</param>
    /// <param name="loops">Whether the clip repeats.</param>
    /// <param name="blendSeconds">How long to cross-fade into it.</param>
    /// <returns><see langword="true"/> when the clip resolved in this rig's set.</returns>
    /// <remarks>
    /// <para>
    /// <b>Bone 1, which is the whole of the split.</b> <c>0x4137E0</c> picks one full-body and one
    /// upper-body id per weapon action; the full-body id goes to bone 0 of the first-person rig
    /// (<c>0x489F20</c>) and the upper-body id to <b>bone 1 of the human's own skeleton-0 rig</b>
    /// (<c>0x489ED0</c> → <c>0x4D6130</c>, with bone 1 written as a literal). So retail plays these on
    /// the body every time the player fires or reloads, invisibly — the data and the dispatch were
    /// always there, and the third-person view is only what makes them visible.
    /// </para>
    /// <para>
    /// The split works because of how the rig is shaped: bones 0–3 are the
    /// pelvis and spine, the head and both arms hang off the spine top, the weapon chain 20–22 hangs off
    /// <b>bone 1</b>, and the two legs hang off the root. So bone 1's subtree is exactly torso, head,
    /// arms and weapon, and bone 0's clip keeps the legs.
    /// </para>
    /// </remarks>
    public bool PlayUpperBodyAnimation(int animation, bool loops, float blendSeconds = 0f) =>
        PlayUpperBodyAnimation(animation, loops, blendSeconds, restart: false);

    /// <summary>Plays a clip on the torso, from its start when <paramref name="restart"/> even if it is the one playing.</summary>
    /// <param name="animation">The clip.</param>
    /// <param name="loops">Whether it repeats.</param>
    /// <param name="blendSeconds">How long it eases in.</param>
    /// <param name="restart">
    /// Whether a request for the clip already playing starts it again: a player's second knife stab or shot asks for the same
    /// clip, and <c>0x4137E0</c> plays it again (<c>0x489ED0</c>), where a soldier's mind asking for its stance every tick
    /// must leave it running.
    /// </param>
    /// <returns><see langword="false"/> when the clip is not in the set or the body is dead.</returns>
    public bool PlayUpperBodyAnimation(int animation, bool loops, float blendSeconds, bool restart)
    {
        if (IsDead || animation < 0 || !_bones.Set.TryGet(animation, out _))
        {
            return false;
        }

        if (!restart
            && animation == UpperBodyAnimation
            && _bones.SourceOf(HumanUpperBody.Bone) is { } current
            && current.Loops == loops)
        {
            return true;
        }

        UpperBodyAnimation = animation;
        _bones.Play(HumanUpperBody.Bone, animation, loops, backwards: false, blendSeconds);
        _pose = null;
        _unrotatedPose = null;
        return true;
    }

    /// <summary>Gets the upper-body clip playing on bone 1, or <c>-1</c> when the torso is unclaimed.</summary>
    public int UpperBodyAnimation { get; private set; } = -1;

    /// <summary>Hands the torso back to the full-body clip on bone 0.</summary>
    /// <remarks>
    /// <c>0x489F00</c>, which <c>0x4137E0</c> calls when the action is zero — the human is holding
    /// nothing and the upper body has no weapon clip to be in.
    /// </remarks>
    public void StopUpperBodyAnimation()
    {
        if (UpperBodyAnimation < 0)
        {
            return;
        }

        UpperBodyAnimation = -1;
        _bones.Stop(HumanUpperBody.Bone);
        _pose = null;
        _unrotatedPose = null;
    }

    /// <summary>Gives the whole rig back to whatever is playing on bone 0.</summary>
    /// <remarks>
    /// <para>
    /// <b>An authored full-body clip owns the whole body.</b> A ladder, a wire, a keypad and a death are
    /// each one clip that animates the character from the boots up, and they play on bone 0 — so a
    /// weapon stance still sitting on bone 1, or a spine still bent to an aim, replaces the half of that
    /// clip above the waist and leaves a man climbing a ladder in a rifle pose. Every one of those
    /// entries comes through here first.
    /// </para>
    /// <para>
    /// A port decision, not a retail one, and it exists only because the port draws this body. Retail's
    /// bone 1 keeps its weapon clip through a climb, which costs it nothing: nobody ever sees the
    /// player's own body, and its <em>own</em> upper-body track is what the first-person arms are.
    /// </para>
    /// </remarks>
    public void ReleaseUpperBody()
    {
        StopUpperBodyAnimation();
        LookAlong(0f);
    }

    /// <summary>Turns the body to look along its view's pitch — <c>Human_ApplyLook</c> (<c>0x489F70</c>).</summary>
    /// <param name="pitchRadians">The view's pitch, positive up; zero when the human's look is off.</param>
    /// <remarks>
    /// <para>
    /// Every palette rebuild (<c>0x45F240</c>) ends with it: bone 1 is turned by the pitch, up to 55° either way, about
    /// the body's own side axis, and whatever is left over turns bone 4 the same way. The view's yaw would turn them
    /// about the body's up as well, but only a target written by <c>HumanView_SetTarget</c> (<c>0x465920</c>) ever
    /// makes it other than zero, and its one caller clears it. A human looks this way from its creation until its body
    /// machine turns the look off.
    /// </para>
    /// <para>
    /// Applied to every pose this rig builds, so the body drawn, the parts a round is tested against and the eye, gun
    /// and hand a soldier's brain reads all turn with it, as they do in the palette.
    /// </para>
    /// </remarks>
    public void LookAlong(float pitchRadians)
    {
        if (pitchRadians == LookPitch)
        {
            return;
        }

        LookPitch = pitchRadians;
        _pose = null;
        _unrotatedPose = null;
    }

    /// <summary>Gets how the body looks off the way it faces -- see <see cref="LookWith"/>.</summary>
    public BodyLook Look { get; private set; }

    /// <summary>Gets how far the head is turned from the body, radians about the body's up: the look's whole turn.</summary>
    public float HeadTurn => Look.Turn;

    /// <summary>Turns the look left or right of where the body faces, and tips the head, as a guard glancing about does.</summary>
    /// <param name="look">
    /// The look: its turn the way a guard's eye is turned (<c>IGuardSenses.EyeTurn</c>), how much of that the trunk carries, and
    /// the head's nod; none for straight ahead.
    /// </param>
    /// <remarks>
    /// <b>Not retail</b>: the original never turns a head apart from its body. Laid on the pose last of all: the nod about the
    /// body's side, then the turn about its up -- with the body's IK on, spread down the trunk
    /// (<see cref="Animation.Ik.LookChain"/>), the head taking the rest -- so the head drawn and the head a round meets agree;
    /// the eye a guard sees by is turned by his senses instead, and both are taken back out of the eye bone wherever it is read
    /// (<c>SoldierSightQueries.PosedEye</c>).
    /// </remarks>
    public void LookWith(in BodyLook look)
    {
        if (IsDead || look == Look)
        {
            return;
        }

        Look = look;
        _pose = null;
        _unrotatedPose = null;
    }

    /// <summary>Gets the pitch the body looks along — see <see cref="LookAlong"/>.</summary>
    public float LookPitch { get; private set; }

    /// <summary>Gets how the body peeks from cover — see <see cref="PeekFrom"/>.</summary>
    public BodyPeek CoverPeek { get; private set; }

    /// <summary>Crouches the body behind low cover or leans it round a wall's edge, as a guard fighting from cover does.</summary>
    /// <param name="peek">How far out of his cover he is, and which way; none for none.</param>
    /// <remarks>
    /// <b>Not retail</b>: the original's guards never peek. Built in code on the rig (<see cref="PeekPose"/>) and laid on the pose
    /// before the look, so the body drawn, the parts a round is tested against and the eye and gun a guard's brain reads all go
    /// with it.
    /// </remarks>
    public void PeekFrom(BodyPeek peek)
    {
        if (IsDead || peek == CoverPeek)
        {
            return;
        }

        CoverPeek = peek;
        _pose = null;
        _unrotatedPose = null;
    }

    /// <summary>Gets how the body starts at what took it aback -- see <see cref="ReactWith"/>.</summary>
    public BodyReaction Reaction { get; private set; }

    /// <summary>Has the body start at something: drawn up, ducked or recoiled, as a guard taken aback is.</summary>
    /// <param name="reaction">How far into which start he is; none for none.</param>
    /// <remarks>
    /// <b>Not retail</b>: the original's guards never start. Built in code on the rig (<see cref="ReactionPose"/>) and laid on the
    /// pose before the look, over the peek; the head is moved by it and turned by none of it, so his eye faces where it faced.
    /// </remarks>
    public void ReactWith(BodyReaction reaction)
    {
        if (IsDead || reaction == Reaction)
        {
            return;
        }

        Reaction = reaction;
        _pose = null;
        _unrotatedPose = null;
    }

    /// <summary>Gets the roll the torso leans out by, radians, positive to the right — see <see cref="LeanAlong"/>.</summary>
    public float LeanRoll { get; private set; }

    /// <summary>Gets how far the weapon is up on its sights, nought to one — see <see cref="LeanAlong"/>.</summary>
    public float AimRaise { get; private set; }

    /// <summary>Leans the torso and settles the head onto the stock, as modern aim's lean and sights hold a player.</summary>
    /// <param name="roll">The lean, radians, positive to the right; the torso rolls out from the hips about the body's forward.</param>
    /// <param name="aim">How far the weapon is up on its sights, nought to one.</param>
    /// <remarks>
    /// <b>Not retail.</b> Laid over the pose after the look (<see cref="LookAlong"/>), so a player leaning round a corner and
    /// looking down it shows both: the torso and everything it carries -- the head, the arms, the weapon -- roll out over the
    /// hips, and on the sights the head tips onto the stock, toward the shoulder the weapon is on.
    /// </remarks>
    public void LeanAlong(float roll, float aim)
    {
        if (roll == LeanRoll && aim == AimRaise)
        {
            return;
        }

        LeanRoll = roll;
        AimRaise = aim;
        _pose = null;
        _unrotatedPose = null;
    }

    // How far the head tips onto the stock on the sights: towards the right shoulder, and down along the weapon.
    private const float CheekRoll = 0.20f;
    private const float CheekDip = 0.10f;

    // 0x489F70 on a built pose: the turn about the body's side, its column 0 (the rig's own +X when unrotated).
    private BonePose Looked(BonePose pose, Matrix3f? root)
    {
        pose = Shouldered(pose, root);
        bool starts = Reaction.Kind != ReactionKind.None && Reaction.Amount > 0f;
        if (LookPitch == 0f && LeanRoll == 0f && AimRaise == 0f && Look.IsNone && CoverPeek.Kind == PeekKind.None && !starts && !IsGrounding && !IsTurning && !IsLeaning && Gesture.IsNone)
        {
            return pose;
        }

        Vector3f side = root is { } body ? new Vector3f(body.M11, body.M21, body.M31) : new Vector3f(1f, 0f, 0f);
        Vector3f ahead = root is { } facing ? new Vector3f(facing.M12, facing.M22, facing.M32) : new Vector3f(0f, 1f, 0f);
        BodyFrame frame = new(side, ahead, Up(root), (float)WorldUnits.PerMetre);

        // The body turned as it is drawn coming round after its facing, then the feet on the ground in its hips' frame, so the
        // peek plants its legs where they stand; the trunk's pitch and lean about the upper body's own axes.
        (pose, BodyFrame hips, BodyFrame upper) = TurnedAfterFacing(pose, frame);
        pose = Leaned(Grounded(pose, hips), hips);
        if (CoverPeek.Kind != PeekKind.None && Rig() is { } rig)
        {
            pose = PeekPose.Apply(pose, rig, CoverPeek, hips);
        }

        if (starts && Rig() is { } startled)
        {
            pose = ReactionPose.Apply(pose, startled, Reaction, hips);
        }

        side = upper.Right;
        ahead = upper.Ahead;

        float chest = Math.Clamp(LookPitch, -HumanUpperBody.LookLimitRadians, HumanUpperBody.LookLimitRadians);
        ReadOnlySpan<(int, Vector3f, float)> torso = [
            (HumanUpperBody.Bone, side, chest),
            (HumanUpperBody.NeckBone, side, LookPitch - chest - (AimRaise * CheekDip)),
            // A turn about the body's forward by a positive angle tips its top to the left, so a lean to the right turns by
            // the roll negated.
            (HumanUpperBody.Bone, ahead, -LeanRoll),
            (HumanUpperBody.NeckBone, ahead, -AimRaise * CheekRoll),
        ];

        // Last of what turns the head, so the eye bone's turn is this look times the rest, and undone by its inverse alone: a
        // listener's cock of the head under it, then the nod and the turn. A gesture's hand and hips come after, turning no eye.
        if (Gesture.HeadRoll != 0f)
        {
            pose = Cocked(pose.TurnSubtrees(torso), frame.Ahead);
            torso = [];
        }

        return Gestured(Glanced(pose, Up(root), frame.Right, torso), hips, upper);
    }

    /// <summary>
    /// The way <see cref="LookWith"/>'s turn goes about the body's up, in <see cref="BonePose.TurnAbout"/>'s terms: a guard's eye
    /// turned by <c>EyeTurn</c> and his head turned by the same agree.
    /// </summary>
    internal const float HeadTurnSign = -1f;

    /// <summary>The body's side, in the frame its pose is built in: the rig's own with no root.</summary>
    /// <param name="root">The body's matrix; <see langword="null"/> for the unrotated pose.</param>
    /// <returns>The side: its right.</returns>
    internal static Vector3f Side(Matrix3f? root) => root is { } body ? new Vector3f(body.M11, body.M21, body.M31) : new Vector3f(1f, 0f, 0f);

    /// <summary>Gets the way the body faces, in the pose's frame: the root's second column, or the rig's own forward unrotated.</summary>
    /// <param name="root">The body's matrix, or <see langword="null"/> for the pose unrotated.</param>
    /// <returns>The axis.</returns>
    internal static Vector3f Ahead(Matrix3f? root) => root is { } body ? new Vector3f(body.M12, body.M22, body.M32) : new Vector3f(0f, 1f, 0f);

    /// <summary>Gets the body's up, in the pose's frame: the root's third column, or the rig's own up unrotated.</summary>
    /// <param name="root">The body's matrix, or <see langword="null"/> for the pose unrotated.</param>
    /// <returns>The axis.</returns>
    internal static Vector3f Up(Matrix3f? root) => root is { } body ? new Vector3f(body.M13, body.M23, body.M33) : new Vector3f(0f, 0f, 1f);

    /// <summary>Starts one of the three authored ladder animations.</summary>
    /// <param name="animation">The state's animation id: 168, 169 or 170 in the player set.</param>
    /// <param name="loops">Whether the state loops its clip.</param>
    /// <param name="backwards">Whether it starts at the end and plays toward zero.</param>
    /// <param name="paused">Whether its time scale starts at zero.</param>
    /// <param name="blendSeconds">How long it eases in from what the body played; nought, as every ladder clip is, is a cut.</param>
    /// <returns><see langword="true"/> when the clip resolved in this set.</returns>
    /// <remarks>
    /// State 37 starts animation 168 looped and pauses at authored event 8; state 38 plays animation
    /// 170 backwards once; state 39 plays it forwards once; state 40 loops animation 169 while falling.
    /// </remarks>
    public bool StartLadderAnimation(int animation, bool loops, bool backwards = false, bool paused = false, float blendSeconds = 0f)
    {
        if (IsDead || !_bones.Set.TryGet(animation, out _))
        {
            return false;
        }

        // The clip is a whole body; see ReleaseUpperBody for why it has to be handed one.
        ReleaseUpperBody();

        CurrentAnimation = animation;
        BoneClip? clip = _bones.Play(0, animation, loops, backwards, blendSeconds);
        if (clip is not null)
        {
            // A new retail clip node carries flag 0x8000, so its first tick also reports an event at the
            // start time. Animation 168's event 8 at zero is what sounds the mount, and 170's is the first
            // rung of a climb onto the roof.
            clip.ArmStartEvents();
            if (paused)
            {
                clip.Rate = 0f;
            }
        }

        _pose = null;
        _unrotatedPose = null;
        return true;
    }

    /// <summary>Gets where the whole-body clip is, in its own time: a climbing player's place on the ladder clip.</summary>
    public float LadderClipTime => _bones.SourceOf(0)?.Time ?? 0f;

    internal void SetInteractionProgress(float progress)
    {
        if (_bones.SourceOf(0) is { } clip)
        {
            HoldLadderClip(clip.Animation.Duration * progress);
        }
    }

    /// <summary>Holds the whole-body clip still at a time, as another player's window poses a climber from the server's.</summary>
    /// <param name="time">The clip's time.</param>
    public void HoldLadderClip(float time)
    {
        if (_bones.SourceOf(0) is { } clip)
        {
            clip.Rate = 0f;
            clip.SetTime(time);
            _pose = null;
            _unrotatedPose = null;
        }
    }

    /// <summary>Sets animation 168's time scale to −1, 0 or +1 authoring frame per tick.</summary>
    /// <param name="direction">The requested sign, clamped to −1, 0 or +1.</param>
    public void SetLadderPlaybackDirection(int direction)
    {
        if (_bones.SourceOf(0) is { } clip)
        {
            clip.Rate = Math.Sign(direction) * BoneAnimation.FrameStep;
        }
    }

    /// <summary>Gets the authored time of the rung event (8) the last tick crossed, if it crossed one.</summary>
    /// <remarks>
    /// The time, not just the crossing: the ladder states latch it and ignore a crossing of the time they
    /// last took, which is what lets a rung reverse without committing on its first tick back.
    /// </remarks>
    public float? LadderBoundaryTime =>
        _bones.SourceOf(0) is { } clip && clip.TryGetCrossedEvent(8, out float time) ? time : null;

    /// <summary>Gets whether the clip on bone 0 crossed an authored event on the last tick.</summary>
    /// <param name="eventId">The event, as an animation trigger names it.</param>
    /// <returns><see langword="true"/> when the last advance crossed it.</returns>
    public bool CrossedEvent(int eventId) => _bones.SourceOf(0)?.CrossedEvent(eventId) ?? false;

    /// <summary>Gets how far through the clip on bone 0 the rig is, 0 at the start of the rung and 1 at its end.</summary>
    /// <remarks>Counts up whichever way the clip plays, so a backward (down) rung still runs 0 → 1.</remarks>
    public float ClipProgress
    {
        get
        {
            if (_bones.SourceOf(0) is not { } clip)
            {
                return 1f;
            }

            float duration = clip.Animation.Duration;
            if (duration <= 0f)
            {
                return 1f;
            }

            float forward = Math.Clamp(clip.Time / duration, 0f, 1f);
            return clip.Rate < 0f || (clip.Rate == 0f && clip.Backwards) ? 1f - forward : forward;
        }
    }

    /// <summary>Gets whether the clip on bone 0 finished on the last <see cref="Tick"/> — the rung completed.</summary>
    public bool ClipEndedThisTick => _bones.SourceOf(0)?.EndedThisTick ?? false;

    /// <summary>How far the playing clip's own root-motion track moves the body, in engine units.</summary>
    /// <remarks>
    /// The engine moves a human by its clip's root motion and nothing else (M8), so this is the soldier's
    /// speed — no constant is chosen anywhere.
    /// </remarks>
    public Vector3f RootMotion() => _bones.RootMotionDelta();

    // A local traversal and a remote player's traversal must consume the same root sample and events.
    internal void AdvanceLadderClip(float facing, out Vector3d rootDelta, out float? eventTime, out bool ended)
    {
        Tick();
        Vector3f root = RootMotion();
        rootDelta = SoldierDeathFall.RotateAboutZ(new Vector3d(root.X, root.Y, root.Z), facing);
        eventTime = LadderBoundaryTime;
        ended = ClipEndedThisTick;
    }

    /// <summary>Gets a value indicating whether this soldier has been killed.</summary>
    public bool IsDead { get; private set; }

    /// <summary>Gets the animation currently playing on bone 0.</summary>
    public int CurrentAnimation { get; private set; }

    /// <summary>Advances the rig by one tick.</summary>
    /// <remarks>
    /// <para>
    /// <b>Nothing called this before, and the pose was cached with <c>??=</c></b> — so every soldier in the
    /// game stood frozen on the first frame its stand animation resolved to, which reads as a default A-pose.
    /// The clip has to be advanced and the cached pose dropped, exactly as the player's rig is.
    /// </para>
    /// <para>
    /// A non-looping clip that has run out holds its last frame, which is what a death animation wants and
    /// what <see cref="BoneClip"/> already does.
    /// </para>
    /// </remarks>
    public void Tick()
    {
        _bones.Tick();
        if (_bones.ChangedThisTick)
        {
            _pose = null;
            _unrotatedPose = null;
        }
    }

    /// <summary>
    /// The two literal death animations, from the soldier class's <b>two special</b> death states —
    /// <c>0x45C5A0</c> plays 24 and <c>0x45C650</c> plays 25.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>These are not the ordinary death clips, and using them was the floating-corpse bug.</b> The
    /// soldier class has <em>three</em> death states — entries 32, 33 and 34 of its 38-state machine — and
    /// the third (<c>0x45C440</c>) is the general one, which works its id out from the killing weapon, the
    /// zone struck and which way the round came. <see cref="SoldierDeath.Choose"/> is that function.
    /// </para>
    /// <para>
    /// Measured over the retail sets: on skeleton 1, clip 24 starts from a crouch (root Z 2219 → 1020) and
    /// clip 25 is a 15-tick twitch already on the floor (462 → 523), while the clips the general state
    /// names — 22, 23, 28, 30, 71 — all run from the standing pelvis height of 3877 down to 524…772. So
    /// playing 24 or 25 on a guard who was standing left the body at standing height with a lying pose,
    /// which is exactly what a floating corpse looks like. Kept because the two literals are real; no
    /// longer what kills a guard.
    /// </para>
    /// </remarks>
    public static IReadOnlyList<int> LiteralDeathAnimations { get; } = [24, 25];

    /// <summary>
    /// Gets where the playing clip's own root-motion track currently puts the skeleton root, in engine
    /// units, in the body's model space — the original's <c>Human+1300</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The soldier update calls <c>sub_4D2FB0(human + 1300, human + 1312, human + 104)</c> every tick, so
    /// <c>+1300</c> is this and <c>+1312</c> is the per-tick delta the mover consumes. <c>0x48A340</c> —
    /// which the AI's eye, the wall sweep and the ground query all locate a bone with — adds <c>+1300</c>
    /// to the bone's rotated position, so a bone's true offset from the body's origin includes it.
    /// </para>
    /// <para>
    /// It matters because a skeleton's rest translation for bone 0 is <b>zero</b> in every retail set, so
    /// the pose puts the pelvis at the object origin and the feet almost a metre below it. The root
    /// track's Z is what bridges that: 3877 units (0.95 m) standing, and 524…772 once a death clip has
    /// run. Only the Z is used here — the horizontal part is already carried by the body's own position,
    /// which the mover advances by the same track's delta, and a Z-only heading rotation leaves Z alone
    /// anyway.
    /// </para>
    /// </remarks>
    public Vector3f RootSample => _borrowed is not null ? new Vector3f(0f, 0f, _borrowedRootHeight) : _bones.SampleRootMotion();

    /// <summary>Kills the soldier and starts its death animation.</summary>
    /// <param name="deathAnimation">
    /// The animation id to play — what <see cref="SoldierDeath.Choose"/> named. <c>-1</c> keeps the
    /// current clip, which is what the original's own switch does when no arm names one.
    /// </param>
    /// <remarks>
    /// The soldier keeps being drawn and keeps ticking — a dead guard in the original falls and stays on the
    /// ground. Vanishing was the port having nothing to play; the clip holds its last frame once it runs out,
    /// so the body settles and stays.
    /// </remarks>
    public void Kill(int deathAnimation)
    {
        if (IsDead)
        {
            return;
        }

        // Before IsDead, which the release's own guards test: a fall is an authored full-body clip like
        // a climb, and a corpse must not go down still holding a rifle stance in its shoulders.
        ReleaseUpperBody();
        LetGoOfBearing();

        IsDead = true;

        // The task's own death latch (Human+3317) is set by the death path itself, so everything later in the
        // level walk this tick -- areas, conditions, the level flow -- already reads the soldier as dead.
        Soldier.IsDead = true;
        if (deathAnimation >= 0 && _bones.Set.TryGet(deathAnimation, out _))
        {
            CurrentAnimation = deathAnimation;
            _bones.Play(0, deathAnimation, loops: false);
            _pose = null;
            _unrotatedPose = null;
        }
    }

    /// <summary>Rebuilds this body at its authored spawn, as a GuardGenerator clone does.</summary>
    /// <remarks>
    /// The native generator recursively clones the stored task template rather than reviving the corpse
    /// object in place. Replacing the bone object clears every animation channel and event cursor while
    /// retaining this managed view's identity, which is important because renderer registries key on it.
    /// </remarks>
    public void Respawn()
    {
        BoneAnimationSet set = _bones.Set;
        _bones = new BoneObject(set);
        _bones.Play(0, StandAnimation, loops: true);
        LetGoOfBearing();

        IsDead = false;
        CurrentAnimation = StandAnimation;
        Position = Soldier.Position;
        Orientation = Matrix3f.FromEngineEulerAngles(0f, 0f, Soldier.Gamma);
        _pose = null;
        _unrotatedPose = null;
    }

    // Not retail: Project I.G.I. kept no save games. What a save keeps of a body is where it stands and how it is turned,
    // whether it is dead, and the clip its whole body plays and how far through. What its shoulders were doing is not kept:
    // its mind starts afresh and takes its stance up again.
    void OpenIGI.Game.Saves.IExchangedState.Exchange(OpenIGI.Game.Saves.StateExchange exchange)
    {
        Vector3d position = exchange.Position(Position);
        Matrix3f orientation = exchange.Frame(Orientation);
        bool dead = exchange.Bool(IsDead);
        int animation = exchange.Int(CurrentAnimation);
        BoneClip? playing = _bones.SourceOf(0);
        bool loops = exchange.Bool(playing?.Loops ?? true);
        float time = exchange.Real(playing?.Time ?? 0f);
        if (!exchange.IsReading)
        {
            return;
        }

        PlaceAt(position, orientation);
        if (dead && !loops)
        {
            Kill(animation);
        }
        else if (dead)
        {
            // One that died with no death clip to play lies as the clip it was in left it.
            ReleaseUpperBody();
            PlayStateAnimation(animation, loops: true);
            Kill(-1);
        }
        else
        {
            ReleaseUpperBody();
            PlayStateAnimation(animation, loops);
        }

        if (CurrentAnimation == animation)
        {
            _bones.SourceOf(0)?.SetTime(time);
        }

        _pose = null;
        _unrotatedPose = null;
    }

    /// <summary>Gets the current pose, in the object's own space with the facing baked in.</summary>
    /// <returns>The posed rig.</returns>
    public BonePose Pose() => _pose ??= _borrowed is { } borrowed ? Turned(borrowed, Orientation) : Looked(_bones.Pose(Orientation), Orientation);

    /// <summary>Gets the pose built with an identity root, for a renderer that applies the facing itself.</summary>
    /// <returns>The posed rig, unrotated.</returns>
    /// <remarks>
    /// Exactly equivalent to <see cref="Pose"/> under <see cref="Orientation"/>, because the root
    /// rotation only ever left-multiplies every bone — the trade the port's skinned draw already makes
    /// so that a shared pose skins once and turns per soldier (see <c>ViewModelRenderer</c>).
    /// </remarks>
    public BonePose UnrotatedPose() => _unrotatedPose ??= _borrowed ?? Looked(_bones.Pose(), null);

    /// <summary>Gets the pose the clocks will reach on the next tick -- what a cast re-posing the body between ticks sees.</summary>
    /// <returns>The posed rig under <see cref="Orientation"/>, one tick on; not cached.</returns>
    public BonePose PoseAhead() => _borrowed is { } borrowed ? Turned(borrowed, Orientation) : Looked(_bones.PoseAhead(Orientation), Orientation);

    /// <summary>Gets <see cref="PoseAhead"/> built with an identity root.</summary>
    /// <returns>The posed rig, unrotated, one tick on; not cached.</returns>
    public BonePose UnrotatedPoseAhead() => _borrowed ?? Looked(_bones.PoseAhead(), null);

    /// <summary>Gets whether the soldier stands in a pose another body lends it (<see cref="BorrowPose"/>).</summary>
    public bool IsPoseBorrowed => _borrowed is not null;

    /// <summary>Gets the active rig size without sampling any animation or IK.</summary>
    public int BoneCount => _borrowed?.BoneCount ?? _bones.Set.Skeleton.BoneCount;

    /// <summary>
    /// Stands the soldier in a pose another body lends it, in place of its own clips', until given back: what it is drawn in and
    /// what a round meets. Its own clips run on beneath, unseen.
    /// </summary>
    /// <param name="pose">The pose on this soldier's skeleton, in its own frame (unturned by <see cref="Orientation"/>); <see langword="null"/>
    /// to stand in its own again.</param>
    /// <remarks>
    /// The pose's root height is the soldier's root height while it is lent (<see cref="RootSample"/>), as a clip's is: the pose
    /// is kept with its root lowered to the soldier's origin, where its own clips keep theirs.
    /// </remarks>
    public void BorrowPose(BonePose? pose)
    {
        _pose = null;
        _unrotatedPose = null;
        if (pose is null || pose.BoneCount == 0)
        {
            _borrowed = null;
            return;
        }

        int root = pose.Parents.IndexOf(BoneSkeleton.NoParent);
        _borrowedRootHeight = pose.Positions[root < 0 ? 0 : root].Z;
        Vector3f[] lowered = pose.Positions.ToArray();
        for (int bone = 0; bone < lowered.Length; bone++)
        {
            lowered[bone] = new Vector3f(lowered[bone].X, lowered[bone].Y, lowered[bone].Z - _borrowedRootHeight);
        }

        _borrowed = BonePose.FromBones(pose.Rotations, lowered, pose.Parents);
    }

    // A pose in the soldier's own frame turned by its facing.
    private static BonePose Turned(BonePose pose, Matrix3f orientation) => BonePose.Turn(pose, orientation);

}
