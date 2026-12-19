using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.CloseCombat.Animation;
using OpenIGI.Game.CloseCombat.Front;
using OpenIGI.Game.Igi1.Physics;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Player;
using OpenIGI.Game.Weapons;

namespace OpenIGI.Game.Igi1.Ai;

/// <summary>The soldiers as the moves from behind and the body drag see them: who can be taken, who is out cold, which bodies are dragged.</summary>
public sealed partial class SoldierSimulation
{
    private readonly HashSet<SoldierView> _unconscious = [];
    private readonly Dictionary<SoldierView, Igi1CloseCombatTarget> _closeCombatTargets = [];
    private readonly Dictionary<SoldierView, Igi1DraggableBody> _draggableBodies = [];
    private readonly Dictionary<SoldierView, (Vector3d Anchor, int Bone)> _dragged = [];
    private readonly Dictionary<SoldierView, BodyLimbs> _bodyPoses = [];

    /// <summary>Gets whether a soldier was put down by a non-lethal move: out cold, not dead, though it lies as a body does.</summary>
    /// <param name="view">The soldier.</param>
    /// <returns>Whether it is out cold.</returns>
    public bool IsUnconscious(SoldierView view) => _unconscious.Contains(view);

    /// <summary>Gets the bodies on the ground out cold, which a finisher could kill where they lie.</summary>
    /// <returns>The bodies.</returns>
    public IEnumerable<IFinishableBody> FinishableBodies() => DraggableBodies().OfType<IFinishableBody>().Where(static body => body.IsOut);

    // The soldiers a move holds as a game that only plays clips shows them: the victim's clip, the attacker's feet, its facing.
    private readonly Dictionary<SoldierView, (int Clip, Vector3d Feet, float Facing)> _heldShown = [];

    // Where each held soldier's hips stand over the ground and which way the hold turns it: where its body is laid as it dies.
    private readonly Dictionary<SoldierView, (Vector3d Laid, float Facing)> _laidAt = [];

    /// <summary>Gets how a soldier a move holds is shown by clip, for a co-op client, or <see langword="null"/> when no move holds it.</summary>
    /// <param name="view">The soldier.</param>
    /// <returns>The victim clip, the attacker's feet it is stood at, and the attacker's facing it is turned to.</returns>
    public (int Clip, Vector3d Feet, float Facing)? HeldByMoveShownAs(SoldierView view) =>
        _heldShown.TryGetValue(view, out (int, Vector3d, float) shown) ? shown : null;

    /// <summary>Turns a soldier a move could be made on to face another way where it stands, for a test that stages a move at a heading.</summary>
    /// <param name="target">The soldier, as <see cref="CloseCombatTargets"/> gave it.</param>
    /// <param name="facing">Its new heading, in radians.</param>
    public static void TurnForTest(ICloseCombatTarget target, float facing)
    {
        if (target is Igi1CloseCombatTarget soldier)
        {
            soldier.Turn(facing);
        }
    }

    /// <summary>Gets the save's statement for the moves' marks on the soldiers: which of the down are out cold rather than dead.</summary>
    /// <remarks>A statement of its own, so a save made before it reads as it did: every soldier down is dead.</remarks>
    public OpenIGI.Game.Saves.ISaveSection CloseCombatSaveSection => new OpenIGI.Game.Saves.ExchangedSection("SaveCloseCombat", ExchangeCloseCombat);

    private void ExchangeCloseCombat(OpenIGI.Game.Saves.StateExchange exchange)
    {
        int[] ids = [.. _unconscious.Select(RuntimeIdOf).Where(static id => id >= 0)];
        int[] read = exchange.Run(ids, static (e, id) => e.Int(id));
        if (!exchange.IsReading)
        {
            return;
        }

        _unconscious.Clear();
        foreach (int id in read)
        {
            if (SoldierByRuntimeId(id) is { } view)
            {
                _unconscious.Add(view);
            }
        }
    }

    /// <summary>Gets the soldiers a move from behind could be made on: every one that lives, has a mind, and is not a cutscene's.</summary>
    /// <returns>The targets.</returns>
    public IEnumerable<ICloseCombatTarget> CloseCombatTargets()
    {
        foreach ((SoldierView view, Igi1HumanAi brain) in Brains)
        {
            if (view.IsDead || _context.FindAgent(view) is not { } agent || agent.IsCutsceneActor)
            {
                continue;
            }

            if (!_closeCombatTargets.TryGetValue(view, out Igi1CloseCombatTarget? target))
            {
                target = new Igi1CloseCombatTarget(this, view, brain);
                _closeCombatTargets[view] = target;
            }

            yield return target;
        }
    }

    /// <summary>Gets the bodies on the ground that could be dragged: the dead, and those out cold.</summary>
    /// <returns>The bodies.</returns>
    public IEnumerable<IDraggableBody> DraggableBodies()
    {
        foreach ((SoldierView view, Igi1HumanAi brain) in Brains)
        {
            if (!view.IsDead || _context.FindAgent(view) is { IsCutsceneActor: true })
            {
                continue;
            }

            if (!_draggableBodies.TryGetValue(view, out Igi1DraggableBody? body))
            {
                body = new Igi1DraggableBody(this, view, brain);
                _draggableBodies[view] = body;
            }

            yield return body;
        }
    }

    /// <summary>Gets where a dragged body's grip is held this tick, and by which bone, for its ragdoll to be pulled by.</summary>
    /// <param name="view">The soldier.</param>
    /// <returns>The anchor and the bone, or <see langword="null"/> if no one drags it.</returns>
    public (Vector3d Anchor, int Bone)? DragOf(SoldierView view) => _dragged.TryGetValue(view, out var drag) ? drag : null;

    /// <summary>Tells the simulation where a corpse's ragdoll has its head, hips and feet, for a dragger to find its ends by.</summary>
    /// <param name="view">The soldier.</param>
    /// <param name="limbs">Where its head, hips, wrists and ankles lie.</param>
    /// <remarks>
    /// The body's ragdoll is the renderer's. A game with nothing drawn, such as a dedicated server, never reports one, and the
    /// body is then taken to lie along the way it faced.
    /// </remarks>
    public void ReportBodyPose(SoldierView view, in BodyLimbs limbs) => _bodyPoses[view] = limbs;

    /// <summary>Puts a soldier down at the end of a move: dead or out cold, silently, falling away from the attacker.</summary>
    /// <param name="view">The soldier.</param>
    /// <param name="outcome">What the move leaves it as.</param>
    /// <param name="move">The move.</param>
    /// <param name="attacker">Where the attacker stands, in world units.</param>
    /// <param name="laid">Where the move laid the body's hips on the ground and which way it turned it, or <see langword="null"/>.</param>
    public void TakeDown(SoldierView view, CloseCombatOutcome outcome, CloseCombatMove move, Vector3d attacker, (Vector3d Laid, float Facing)? laid = null)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (view.IsDead)
        {
            return;
        }

        if (outcome == CloseCombatOutcome.Unconscious)
        {
            _unconscious.Add(view);
        }

        // No cry: a hand over the mouth, a wire, a blow from behind. The body still makes its sound as it lands.
        _damage.SilentDeaths.Add(view);
        WeaponCategory category = WeaponCategory.Pistol;
        _context.HealthOf(view).ApplyDirect(0, float.MaxValue);

        // The blow or the pull comes from behind, at the neck: zone 13's neighbour in the table, the head's row.
        HumanHit neck = default;

        // A move that ends in a drag kills the victim in the attacker's hands: it dies where and as it is held, its corpse seeded from
        // the held pose with nothing pushing it and slumping from it, and is only then let go of by the move, for the drag to take on.
        if (move.EndsInDrag() && IsLent(view))
        {
            _bodyPoses[view] = BodyLimbs.From(bone => HeldBone(view, bone));
            if (Brains.TryGetValue(view, out Igi1HumanAi? held))
            {
                held.StandAt(view.Position, SoldierPuppet.FacingOf(view.Orientation));
            }

            _damage.Die(view, neck, view.Position, view.Position, category, SoldierDeathMode.Crumple, HeldFallOf(outcome));
            EndLending(view, view.Position, view.Orientation);
            Subdued(view, outcome);
            return;
        }

        // Its mind stands where its body was held, or the corpse would be laid back where the move began. A body the move laid down
        // dies in the pose it was laid in -- its rest clip, stood under its hips and turned as the attacker faces -- so its death and
        // its ragdoll go on from there rather than falling again from its feet.
        Brains.TryGetValue(view, out Igi1HumanAi? brain);
        if (laid is { } rest && view.Bones.Set.TryGet(CloseCombatChoreography.VictimRestClipId(move), out _))
        {
            EndLending(view, rest.Laid, Matrix3f.RotationZ(rest.Facing));
            if (brain is not null)
            {
                brain.StandAt(rest.Laid, rest.Facing);
                brain.DeathAnimationOverride = CloseCombatChoreography.VictimRestClipId(move);
            }
        }
        else
        {
            brain?.StandAt(view.Position, SoldierPuppet.FacingOf(view.Orientation));
        }

        // Down in the hands: the body goes on from the pose the move left it in, slumping from it.
        _damage.Die(view, neck, attacker, view.Position, category, SoldierDeathMode.Crumple, HeldFallOf(outcome));
        Subdued(view, outcome);
    }

    // The modern guards learn of a soldier put down: dead, or out cold, where he lies.
    private void Subdued(SoldierView view, CloseCombatOutcome outcome)
    {
        if (Brains.TryGetValue(view, out Igi1HumanAi? brain))
        {
            BodyEvents?.GuardSubdued(brain.RuntimeId, outcome != CloseCombatOutcome.Unconscious, view.Position);
        }
    }

    private static HeldFall HeldFallOf(CloseCombatOutcome outcome) =>
        outcome == CloseCombatOutcome.Unconscious ? HeldFall.KnockedOut : HeldFall.Killed;

    // How often the guards look for bodies, in ticks; how far they see one, in metres; and the half-angle of their look.
    private const int BodyCheckTicks = 10;
    private const double BodySightMetres = 15.0;
    private const double BodySightCosine = 0.5;

    // The bodies each guard has already come upon, so a guard goes to each only once.
    private readonly HashSet<(SoldierView Guard, SoldierView Body)> _foundBodies = [];

    // A guard who sees a body, dead or out cold, within his sight and his line of view goes to look at it, as he would at a noise
    // there. Not retail: the original's guards walk past their dead.
    private void DiscoverBodies()
    {
        if (!GameplayCVars.BodyDiscovery.Value || PuppetsOnly || _context.Cast is not { } cast)
        {
            return;
        }

        double reach = WorldUnits.FromMetres(BodySightMetres);
        Vector3d eyeHeight = new(0.0, 0.0, WorldUnits.FromMetres(1.6));
        Vector3d bodyHeight = new(0.0, 0.0, WorldUnits.FromMetres(0.3));
        foreach ((SoldierView body, Igi1HumanAi corpse) in Brains)
        {
            if (!body.IsDead || _context.FindAgent(body) is { IsCutsceneActor: true })
            {
                continue;
            }

            foreach ((SoldierView guard, Igi1HumanAi brain) in Brains)
            {
                // A guard the modern mind runs comes on bodies by its own sweep, and raises the base over them.
                if (guard.IsDead || IsLent(guard) || !brain.PlayerIsEnemy || _foundBodies.Contains((guard, body))
                    || Stealth?.MindOf(brain) is not null)
                {
                    continue;
                }

                Vector3d to = corpse.Position - brain.Position;
                double distance = Math.Sqrt((to.X * to.X) + (to.Y * to.Y));
                if (distance > reach || distance < 1.0)
                {
                    continue;
                }

                double ahead = ((-SimMath.Sin(brain.Facing) * to.X) + (SimMath.Cos(brain.Facing) * to.Y)) / distance;
                if (ahead < BodySightCosine || cast(brain.Position + eyeHeight, corpse.Position + bodyHeight, out _))
                {
                    continue;
                }

                _foundBodies.Add((guard, body));
                brain.ReceiveHumanNoise(OpenIGI.Game.Ai.AiEvent.Walk, corpse.Position, corpse.Position, reach);
            }
        }
    }

    // What the modern guards are told of a move or a drag, where they run the level; nothing on a co-op client, whose
    // soldiers' minds are the server's.
    private OpenIGI.Game.Ai.Stealth.IStealthBodyEvents? BodyEvents => PuppetsOnly ? null : Stealth?.BodyEvents;

    /// <summary>Forgets every move's mark on the soldiers, with the level.</summary>
    private void ClearCloseCombat()
    {
        _unconscious.Clear();
        _foundBodies.Clear();
        _heldShown.Clear();
        _laidAt.Clear();
        _closeCombatTargets.Clear();
        _draggableBodies.Clear();
        _dragged.Clear();
        _bodyPoses.Clear();
    }

    // The final drawn bone position in world units, including the borrowed root.
    private static Vector3d HeldBone(SoldierView view, int bone)
    {
        BonePose pose = view.UnrotatedPose();
        Vector3f local = bone < pose.BoneCount ? view.Orientation.Transposed().Transform(pose.Positions[bone]) : default;
        // A lent body is already at its solved hip height. Snapping it to the
        // ground here would start the drag below the final animated pose.
        return new Vector3d(view.Position.X + local.X, view.Position.Y + local.Y, view.Position.Z + view.RootSample.Z + local.Z);
    }

    private BodyLimbs Limbs(SoldierView view, Igi1HumanAi brain)
    {
        if (_bodyPoses.TryGetValue(view, out BodyLimbs pose))
        {
            return pose;
        }

        // Laid along the way it faced, head and feet a body's length either side of the hips, the wrists at its sides.
        double half = WorldUnits.FromMetres(0.85);
        double side = WorldUnits.FromMetres(0.3);
        double fx = -SimMath.Sin(brain.Facing);
        double fy = SimMath.Cos(brain.Facing);
        Vector3d hips = brain.Position;
        Vector3d At(double along, double across) =>
            new(hips.X + (fx * along) + (fy * across), hips.Y + (fy * along) - (fx * across), hips.Z);
        return new BodyLimbs(At(half, 0.0), hips, At(0.0, -side), At(0.0, side), At(-half, -side * 0.5), At(-half, side * 0.5));
    }

    // A co-op client's soldiers are copies the server poses: a move or a drag on one is the client's own side of it alone, its
    // player's body and view, while the server makes it on the soldier itself and sends the victim back as its clip.
    private sealed class Igi1CloseCombatTarget(SoldierSimulation simulation, SoldierView view, Igi1HumanAi brain) : ICloseCombatTarget
    {
        private readonly PoseFade _fadeIn = new();
        private BonePose? _heldPose;
        private float _heldFacing;
        private Vector3f _startOffset;
        private bool _hasStart;
        private bool _dropOnContact;
        private float _fallTurn;

        public int Id => brain.RuntimeId;

        public Vector3d Position => view.Position;

        public float Facing => brain.Facing;

        public bool IsDown => view.IsDead || simulation.IsLent(view);

        public bool IsExempt => !brain.PlayerIsEnemy || brain.IsInvulnerable;

        // A soldier that has the player in sight swings at them in arm's reach.
        public bool FightsBack => brain.SeesPlayer && !IsExempt && brain.Activity is not (AiSoldierActivity.Dead or AiSoldierActivity.Stunned or AiSoldierActivity.FallenFlat);

        public void Turn(float facing)
        {
            brain.StandAt(view.Position, facing);
            view.PlaceAt(view.Position, Matrix3f.RotationZ(facing));
        }

        public bool PoseAllows => brain.Activity is not (AiSoldierActivity.Dead) && brain.Body.PostureDeathAnimation is null;

        // Posed by the takes, he stays where he stood and the attacker is carried onto him, from where the take starts him.
        public Vector3f? TakeStart(CloseCombatMove move) =>
            simulation.PuppetsOnly ? null : Igi1CloseCombatClips.BuilderFor(view.Bones.Set)?.VictimStart(move);

        public Vector3f TakeTravel(CloseCombatClock clock) =>
            Igi1CloseCombatClips.BuilderFor(view.Bones.Set)?.AttackerTravel(clock.Move, clock.Phase, clock.Progress) ?? Vector3f.Zero;

        // Taken on face to face, the soldier keeps his gun: posed by the fight from where he stands.
        public void Confront()
        {
            if (simulation.PuppetsOnly)
            {
                return;
            }

            _dropOnContact = false;
            _heldPose = view.UnrotatedPose();
            _heldFacing = brain.Facing;
            _hasStart = false;
            simulation.BodyEvents?.GuardGrabbed(brain.RuntimeId, view.Position);
        }

        // Keep the carried pose through a paired approach.
        public void Seize(CloseCombatMove move)
        {
            if (simulation.PuppetsOnly)
            {
                return;
            }

            _heldPose = view.UnrotatedPose();
            _heldFacing = brain.Facing;
            _hasStart = false;
            _dropOnContact = CloseCombatChoreography.IsPairedTake(move) && _heldPose.BoneCount > HumanAttachPoints.ThirdPersonWeapon;
            if (!_dropOnContact)
            {
                Vector3d hand = simulation._context.FindAgent(view) is { } agent
                    ? agent.OriginBeforeTick + agent.GunOffset
                    : view.Position + new Vector3d(0.0, 0.0, WorldUnits.FromMetres(1.0));
                DropHeldItem(hand);
            }

            simulation.BodyEvents?.GuardGrabbed(brain.RuntimeId, view.Position);
        }

        private void DropHeldItem(Vector3d hand)
        {
            _dropOnContact = false;
            Vector3d away = new(-SimMath.Sin(brain.Facing) * WorldUnits.FromMetres(0.3), SimMath.Cos(brain.Facing) * WorldUnits.FromMetres(0.3), 0.0);
            simulation._damage.DropGun(view, hand, away);
        }

        // Posed in the attacker's frame and stood at the attacker's feet, so the two bodies' contacts meet where the sheet says;
        // the gap between where the victim really stood and where the sheet starts them is eased out over the pull-in.
        public void Hold(in CloseCombatHold hold)
        {
            if (simulation.PuppetsOnly)
            {
                return;
            }

            Vector3d at = hold.Attacker;
            bool paired = hold.Take is null && CloseCombatChoreography.IsPairedTake(hold.Move);
            CloseCombatTiming timing = paired ? CloseCombatTiming.Of(hold.Move) : default;
            float sinceContact = hold.Phase switch
            {
                CloseCombatPhase.Align => -1f,
                CloseCombatPhase.Hold => (hold.Progress - timing.NoiseFraction) * timing.HoldSeconds,
                _ => 1f,
            };
            if (_dropOnContact && (!paired || sinceContact >= 0f))
            {
                BonePose current = view.UnrotatedPose();
                Vector3f localHand = current.Positions[HumanAttachPoints.ThirdPersonWeapon];
                Vector3f hand = view.Orientation.Transposed().Transform(localHand);
                DropHeldItem(view.Position + new Vector3d(hand.X, hand.Y, hand.Z + view.RootSample.Z));
            }

            float heading = hold.AttackerFacing;
            if (paired && hold.Move == CloseCombatMove.KnockOut)
            {
                if (!_hasStart)
                {
                    _fallTurn = KnockOutFall.Turn(hold.VictimStart, heading, simulation.Cast);
                }

                if (_fallTurn != 0f)
                {
                    float turn = _fallTurn * KnockOutFall.Progress(hold.Phase, hold.Progress);
                    Vector3d delta = at - hold.VictimStart;
                    Vector3f rotated = CloseCombatFrame.ToWorld(turn, new Vector3f((float)delta.X, (float)delta.Y, 0f));
                    at = new Vector3d(hold.VictimStart.X + rotated.X, hold.VictimStart.Y + rotated.Y, at.Z);
                    heading += turn;
                }
            }

            double ground = simulation._context.SnapToGround(hold.Attacker.X, hold.Attacker.Y, at.Z);
            Matrix3f facing = Matrix3f.RotationZ(heading);
            if (Igi1CloseCombatClips.BuilderFor(view.Bones.Set) is not { } builder)
            {
                if (_heldPose is { } held)
                {
                    simulation.Lend(view, new Vector3d(hold.Position.X, hold.Position.Y, ground), Matrix3f.RotationZ(hold.Facing), held);
                }

                return;
            }

            if (!_hasStart)
            {
                Vector3d from = hold.VictimStart - at;
                Vector3f local = CloseCombatFrame.ToLocal(hold.AttackerFacing, new Vector3f((float)from.X, (float)from.Y, 0f));
                _startOffset = local - (hold.Take is { } first ? builder.VictimStart(first) : builder.VictimStart(hold.Move));
                _hasStart = true;

                // Drawn from how he stood into the move's pose, turned into the attacker's frame the pose is solved in.
                if (_heldPose is { } before)
                {
                    BonePose entry = BonePose.Turn(before, Matrix3f.RotationZ(_heldFacing - hold.AttackerFacing));
                    _fadeIn.Start(entry, CloseCombatBlends.VictimIn);
                }
            }

            BonePose pose;
            Vector3f hips;
            if (hold.Take is { } take)
            {
                // Face to face: posed by the fight's take, eased from where the foe stood over the fight's first moments.
                pose = builder.VictimPose(take, hold.TakeAt, out hips);
                hips += _startOffset * (1f - hold.AlignWeight);
                int shown = FrontTakes.VictimClipId(take);
                simulation._heldShown[view] = (shown, new Vector3d(at.X, at.Y, ground), hold.AttackerFacing);
            }
            else
            {
                simulation._heldShown[view] = (CloseCombatChoreography.VictimClipId(hold.Move, hold.Phase), new Vector3d(at.X, at.Y, ground), heading);
                float ease = hold.Phase == CloseCombatPhase.Align ? 1f - hold.AlignWeight : 0f;
                pose = builder.VictimPose(hold.Move, hold.Phase, hold.Progress, _startOffset * ease, out hips);
                const float RelaxSeconds = 5f / 30f;
                if (paired && _heldPose is { } ready && sinceContact < RelaxSeconds)
                {
                    // Release the carrying arm over five ticks after contact.
                    float carry = Math.Clamp(1f - (sinceContact / RelaxSeconds), 0f, 1f);
                    // The item has its own chain from the spine, separate from the arms.
                    int wrist = pose.Parents[HumanAttachPoints.ThirdPersonWeapon];
                    pose = pose.MixSubtree(pose.Parents[wrist], ready, carry)
                        .MixSubtree(HumanRagdollProfile.LeftUpperArm, ready, carry)
                        .MixSubtree(HumanRagdollProfile.RightUpperArm, ready, carry);
                }
            }

            Vector3f turned = CloseCombatFrame.ToWorld(heading, new Vector3f(hips.X, hips.Y, 0f));
            // BorrowPose replaces the previous root sample with this pose's own root (zero).
            // Subtracting the old standing height here sinks the first frame into the floor.
            Vector3d stood = new(at.X + turned.X, at.Y + turned.Y, ground + hips.Z);
            simulation._laidAt[view] = (new Vector3d(stood.X, stood.Y, ground), heading);
            simulation.Lend(view, stood, facing, _fadeIn.Next(pose));
        }

        // Dies in the pose the hold let it down in: the body is still lent, so its fall and its ragdoll start from there.
        public void Finish(CloseCombatOutcome outcome, CloseCombatMove move, Vector3d attacker)
        {
            if (simulation.PuppetsOnly)
            {
                return;
            }

            (Vector3d Laid, float Facing)? laid = simulation._laidAt.TryGetValue(view, out var at) ? at : null;
            simulation._heldShown.Remove(view);
            simulation._laidAt.Remove(view);
            simulation.TakeDown(view, outcome, move, attacker, laid);
            _heldPose = null;
        }

        public void Free()
        {
            if (simulation.PuppetsOnly)
            {
                return;
            }

            simulation._heldShown.Remove(view);
            simulation._laidAt.Remove(view);
            simulation.EndLending(view, view.Position, view.Orientation);
            _heldPose = null;
        }
    }

    private sealed class Igi1DraggableBody(SoldierSimulation simulation, SoldierView view, Igi1HumanAi brain) : IDraggableBody, IFinishableBody
    {
        public bool IsOut => view.IsDead && simulation._unconscious.Contains(view);

        // Struck where it lies: out cold no more, but dead.
        public void FinishOff(Vector3d attacker)
        {
            simulation._unconscious.Remove(view);
            simulation.BodyEvents?.GuardSubdued(brain.RuntimeId, lethal: true, view.Position);
        }

        private Vector3d _trail;

        public int Id => brain.RuntimeId;

        public Vector3d Hips => simulation.Limbs(view, brain).Hips;

        public Vector3d GripPoint(BodyGrip grip) => simulation.Limbs(view, brain).Of(grip);

        public bool CanBeDragged => view.IsDead && !simulation._dragged.ContainsKey(view);

        public void Grab(BodyGrip grip)
        {
            if (simulation.PuppetsOnly)
            {
                return;
            }

            BodyLimbs limbs = simulation.Limbs(view, brain);
            Vector3d end = limbs.Of(grip);
            _trail = limbs.Hips - end;
            simulation._dragged[view] = (end, BodyLimbs.BoneOf(grip));
            simulation.BodyEvents?.BodyCarried(brain.RuntimeId, carried: true);
        }

        public void Pull(Vector3d anchor)
        {
            if (simulation.PuppetsOnly)
            {
                return;
            }

            if (!simulation._dragged.TryGetValue(view, out var drag))
            {
                return;
            }

            simulation._dragged[view] = (anchor, drag.Bone);

            // The hips trail the hands by the body's own length, along the line they were last pulled from: a rope's follow.
            double length = _trail.Length;
            Vector3d hips = brain.Position;
            Vector3d from = new(hips.X - anchor.X, hips.Y - anchor.Y, 0.0);
            double across = from.Length;
            Vector3d dir = across > 1e-3 ? from / across : Flat(_trail);
            Vector3d next = new(anchor.X + (dir.X * length), anchor.Y + (dir.Y * length), hips.Z);
            double ground = simulation._context.SnapToGround(next.X, next.Y, hips.Z);
            next = new Vector3d(next.X, next.Y, ground);
            brain.DragCorpseTo(next);
            view.PlaceAt(next, view.Orientation);
            simulation._bodyPoses.Remove(view);
            simulation.BodyEvents?.BodyMoved(brain.RuntimeId, next);
        }

        public void Drop()
        {
            if (!simulation.PuppetsOnly)
            {
                simulation._dragged.Remove(view);
                simulation.BodyEvents?.BodyCarried(brain.RuntimeId, carried: false);
                simulation.BodyEvents?.BodyMoved(brain.RuntimeId, brain.Position);
            }
        }

        private static Vector3d Flat(Vector3d v)
        {
            double length = Math.Sqrt((v.X * v.X) + (v.Y * v.Y));
            return length > 1e-3 ? new Vector3d(v.X / length, v.Y / length, 0.0) : Vector3d.UnitY;
        }
    }
}
