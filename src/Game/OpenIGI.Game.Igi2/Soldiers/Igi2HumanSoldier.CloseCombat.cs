using OpenIGI.Core.Numerics;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.Igi2.Humans;
using OpenIGI.Game.CloseCombat.Animation;

namespace OpenIGI.Game.Igi2.Soldiers;

/// <content>A soldier as a move from behind takes it: held where the hold puts it, then put down dead or out cold.</content>
public sealed partial class Igi2HumanSoldier : ICloseCombatTarget, IFinishableBody
{
    /// <summary>Gets whether a non-lethal move put the soldier down: out cold, not dead, though it lies as a body does.</summary>
    public bool IsUnconscious { get; internal set; }

    /// <summary>Gets where in a move the soldier is held, packed for a snapshot (<see cref="CloseCombatShown"/>), or nought.</summary>
    public ushort CloseCombatShownPacked { get; private set; }

    /// <summary>
    /// Shows the soldier as a co-op client's copy of it: held in the move the server has it in, at the moment the snapshot says, its
    /// pose solved here against where the server stands it.
    /// </summary>
    /// <param name="packed">The packed moment, or nought to hand the body back to its clips.</param>
    public void ShowCloseCombat(ushort packed)
    {
        if (CloseCombatShown.Unpack(packed) is not { } shown)
        {
            if (CloseCombatShownPacked != 0)
            {
                _contactPoses?.Release();
                _contactPoses = null;
                CloseCombatShownPacked = 0;
            }

            return;
        }

        _contactPoses ??= Igi2ContactPoses.For(this);
        if (shown.Take is { } take)
        {
            _contactPoses?.PoseVictim(take, shown.Progress, Vector3f.Zero);
        }
        else
        {
            _contactPoses?.PoseVictim(shown.Move, shown.Phase, shown.Progress, Vector3f.Zero);
        }

        CloseCombatShownPacked = packed;
    }

    // Whether a move holds the soldier now, its mind stopped and its body stood where the hold has it.
    private bool _heldByMove;

    // The soldier's poses in the move, solved against the attacker's; and the gap to ease out between where it stood and where the
    // move starts it.
    private Igi2ContactPoses? _contactPoses;
    private Vector3f _contactOffset;
    private bool _hasContactOffset;

    // Which way the soldier faced as the move took him, for easing him from how he stood into its poses.
    private float _seizedFacing;

    /// <inheritdoc/>
    int ICloseCombatTarget.Id => ActivateTaskId;

    /// <inheritdoc/>
    float ICloseCombatTarget.Facing => Gamma;

    /// <inheritdoc/>
    bool ICloseCombatTarget.IsDown => IsDead || _heldByMove;

    /// <inheritdoc/>
    /// <remarks>The silent kill's own test: only an active soldier of the enemy team can be taken.</remarks>
    bool ICloseCombatTarget.IsExempt => !IsActive || Team != 1 || Mind is { IsInvulnerable: true };

    /// <inheritdoc/>
    int IFinishableBody.Id => ActivateTaskId;

    /// <inheritdoc/>
    Vector3d IFinishableBody.Hips => Position;

    /// <inheritdoc/>
    bool IFinishableBody.IsOut => IsDead && IsUnconscious;

    /// <inheritdoc/>
    /// <remarks>Struck where it lies: out cold no more, but dead.</remarks>
    void IFinishableBody.FinishOff(Vector3d attacker) => IsUnconscious = false;

    /// <inheritdoc/>
    bool ICloseCombatTarget.PoseAllows => Pose == Humans.Igi2HumanPose.Standing;

    /// <inheritdoc/>
    /// <remarks>A soldier that sees its target swings at it in arm's reach.</remarks>
    bool ICloseCombatTarget.FightsBack => IsActive && !IsDead && Team == 1 && Mind is Ai.Runtime.Igi2HumanAi { IsDetection: true, IsInvulnerable: false };

    /// <inheritdoc/>
    /// <remarks>Posed by the takes, he stays where he stood and the attacker is carried onto him.</remarks>
    Vector3f? ICloseCombatTarget.TakeStart(CloseCombatMove move) => _contactPoses?.VictimStart(move);

    /// <inheritdoc/>
    Vector3f ICloseCombatTarget.TakeTravel(CloseCombatClock clock) => _contactPoses?.TakeTravel(clock) ?? Vector3f.Zero;

    /// <inheritdoc/>
    void ICloseCombatTarget.Seize(CloseCombatMove move)
    {
        _heldByMove = true;
        _contactPoses = Igi2ContactPoses.For(this);
        _hasContactOffset = false;
        _seizedFacing = Gamma;
        StopWeapon(onlyWhenBusy: true);
        Puppet = new Igi2SoldierPose(Position, Gamma, View.Pitch, Igi2SoldierState.Stand, Alive: true, Shots: 0);
    }

    /// <inheritdoc/>
    // Stood at the attacker's feet and turned with the attacker, its pose solved in the attacker's frame so the two bodies' contacts meet.
    void ICloseCombatTarget.Hold(in CloseCombatHold hold)
    {
        if (_contactPoses is not { } poses)
        {
            Puppet = new Igi2SoldierPose(new Vector3d(hold.Position.X, hold.Position.Y, Position.Z), hold.Facing, 0f, Igi2SoldierState.Stand, Alive: true, Shots: 0);
            return;
        }

        if (!_hasContactOffset)
        {
            Vector3d from = hold.VictimStart - hold.Attacker;
            Vector3f local = CloseCombatFrame.ToLocal(hold.AttackerFacing, new Vector3f((float)from.X, (float)from.Y, 0f));
            _contactOffset = local - (hold.Take is { } first ? poses.VictimStart(first) : poses.VictimStart(hold.Move));
            _hasContactOffset = true;

            // Drawn from how he stood, turned and stood in the attacker's frame the move's poses are solved in.
            poses.FadeIn(CloseCombatBlends.VictimIn, _seizedFacing - hold.AttackerFacing, local);
        }

        Puppet = new Igi2SoldierPose(new Vector3d(hold.Attacker.X, hold.Attacker.Y, Position.Z), hold.AttackerFacing, 0f, Igi2SoldierState.Stand, Alive: true, Shots: 0);
        if (hold.Take is { } take)
        {
            // Face to face: posed by the fight's take, eased from where it stood over the fight's first moments.
            CloseCombatShownPacked = CloseCombatShown.OfTake(take, hold.TakeAt).Pack();
            poses.PoseVictim(take, hold.TakeAt, _contactOffset * (1f - hold.AlignWeight));
            return;
        }

        CloseCombatShownPacked = new CloseCombatShown(hold.Move, hold.Phase, hold.Progress).Pack();
        float ease = hold.Phase == CloseCombatPhase.Align ? 1f - hold.AlignWeight : 0f;
        poses.PoseVictim(hold.Move, hold.Phase, hold.Progress, _contactOffset * ease);
        Puppet = new Igi2SoldierPose(new Vector3d(hold.Attacker.X, hold.Attacker.Y, Position.Z), hold.AttackerFacing, 0f, Igi2SoldierState.Stand, Alive: true, Shots: 0);
    }

    /// <inheritdoc/>
    /// <remarks>Either way the body goes down as the silent kill puts it down: no cry, no blood, its weapons dropped.</remarks>
    void ICloseCombatTarget.Finish(CloseCombatOutcome outcome, CloseCombatMove move, Vector3d attacker)
    {
        Puppet = null;
        _heldByMove = false;
        CloseCombatShownPacked = 0;
        _contactPoses?.Release();
        _contactPoses = null;
        IsUnconscious = outcome == CloseCombatOutcome.Unconscious;
        KillSilently(Gamma, Position);
    }

    /// <inheritdoc/>
    void ICloseCombatTarget.Free()
    {
        Puppet = null;
        _heldByMove = false;
        CloseCombatShownPacked = 0;
        _contactPoses?.Release();
        _contactPoses = null;
    }
}
