using OpenIGI.Core.Numerics;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.Igi2.Humans;
using OpenIGI.Game.Igi2.Soldiers;
using OpenIGI.Game.Igi2.Weapons;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.CloseCombat.Animation;

namespace OpenIGI.Game.Igi2.Player;

/// <content>
/// The moves from behind beyond the silent kill. The silent kill stays what activating a soldier from behind does. With the
/// alternate fire held as it is activated, the move is the non-lethal one what is in hand makes: a choke, or a blow with a
/// gun. With the garrote in hand, it is the garrote. Both run in the silent kill's slot, on the shared move's clock.
/// </content>
public sealed partial class Igi2HumanPlayer
{
    private readonly CloseCombatDriver _closeCombat = new();

    // How the body eases into and out of the move, fight or finish it is in: its blends, chosen as it began.
    private ClipBlend _attackerBlend;

    // How far the move has carried the player onto its victim, as last stood: taken back off for the move's own reckoning.
    private Vector3d _carried;
    private float _carriedTurn;
    private CloseCombatOffer? _pendingCloseCombat;

    // The player's own poses in the move, solved against the victim's.
    private Igi2ContactPoses? _attackerPoses;

    /// <summary>Gets the player's moves from behind.</summary>
    public CloseCombatDriver CloseCombat => _closeCombat;

    /// <summary>
    /// Gets the close-combat prompt on offer now: the presses of a struggle, or a fight's window and the time left to answer it.
    /// What can be begun is listed in the action menu, as the game lists every activation.
    /// </summary>
    public CloseCombatPrompt? CloseCombatPromptNow =>
        _closeCombat is { Busy: true, Clock: { } clock, Victim: { } victim } ? CloseCombatPrompts.Hold(victim, clock)
        : _front is { Fight: { } fight, Foe: { } foe } ? CloseCombatPrompts.Fight(foe, fight)
        : null;

    /// <summary>Gets where in a move the player is, packed for a snapshot (<see cref="CloseCombatShown"/>), or nought.</summary>
    public ushort CloseCombatShownPacked =>
        _front.Fight is { } fight ? CloseCombatShown.OfTake(fight.Take.Name, fight.Progress).Pack()
        : _finisher.Busy ? CloseCombatShown.OfTake(CoupDeGrace.Take, _finisher.Progress).Pack()
        : _closeCombat is { Busy: true, Clock: { Phase: not CloseCombatPhase.Done } clock } ? new CloseCombatShown(clock.Move, clock.Phase, clock.Progress).Pack()
        : (ushort)0;

    // A copy's poses in the move its server has it in, and the moment last shown.
    private Igi2ContactPoses? _shownPoses;

    /// <summary>Shows a co-op copy of a player in the move its server has it in, or hands it back to its clips with nought.</summary>
    /// <param name="packed">The packed moment.</param>
    public void ShowCloseCombat(ushort packed)
    {
        if (CloseCombatShown.Unpack(packed) is not { } shown)
        {
            _shownPoses?.Release();
            _shownPoses = null;
            return;
        }

        _shownPoses ??= Igi2ContactPoses.For(this);
        if (shown.Take is { } take)
        {
            _shownPoses?.PoseAttacker(take, shown.Progress);
        }
        else
        {
            _shownPoses?.PoseAttacker(shown.Move, shown.Phase, shown.Progress);
        }
    }

    /// <summary>Stands the player behind a soldier and starts a move on it at once, as activating it with the move chosen would.</summary>
    /// <param name="soldier">The soldier.</param>
    /// <param name="move">The move.</param>
    /// <remarks>For staging a move in a test or a capture.</remarks>
    public void StageCloseCombat(Igi2HumanSoldier soldier, CloseCombatMove move)
    {
        ArgumentNullException.ThrowIfNull(soldier);
        double back = WorldUnits.FromMetres(CloseCombatTiming.StagingMetresOf(move));
        Position = new Vector3d(
            soldier.Position.X + (SimMath.Sin(soldier.Gamma) * back),
            soldier.Position.Y - (SimMath.Cos(soldier.Gamma) * back),
            soldier.Position.Z);
        Gamma = soldier.Gamma;
        IdealGamma = soldier.Gamma;
        ActivatingTarget = soldier;
        IsActivating = true;
        _pendingCloseCombat = new CloseCombatOffer(soldier, move, move);
        Go(Igi2PlayerState.SilentKill);
    }

    // The prompt and activation must agree about the held item and modifier.
    private CloseCombatMove OfferedMove(Igi2HumanSoldier soldier)
    {
        WeaponCategory? held = SharedCategoryOf(HeldItem?.WeaponType.WeaponType);
        bool nonLethal = Has(Igi2PlayerSignal.AlternateFire);
        if (held != WeaponCategory.Garrote && !nonLethal)
        {
            return CloseCombatMove.None;
        }

        CloseCombatMove move = CloseCombatSelection.Select(held, lethal: false);
        if (move == CloseCombatMove.None || (nonLethal && held != WeaponCategory.Garrote && CloseCombatSelection.OutcomeOf(move) != CloseCombatOutcome.Unconscious))
        {
            return CloseCombatMove.None;
        }

        // The garrote is lunged from further back.
        if (move == CloseCombatMove.Garrote)
        {
            double dx = soldier.Position.X - Position.X, dy = soldier.Position.Y - Position.Y;
            move = CloseCombatTiming.GarroteAt(WorldUnits.ToMetres(Math.Sqrt((dx * dx) + (dy * dy))));
        }

        return move;
    }

    private void ChooseCloseCombat(Igi2HumanSoldier soldier)
    {
        CloseCombatMove move = OfferedMove(soldier);
        _pendingCloseCombat = move == CloseCombatMove.None ? null : new CloseCombatOffer(soldier, move, move);
    }

    // The silent kill's slot entered for another move: as the silent kill sets up, then the move's clock runs it.
    private void EnterCloseCombat(CloseCombatOffer offer)
    {
        PreviousStance = Pose;
        Pose = Igi2HumanPose.Standing;
        CurrentUpperBody = 0;
        RequestedUpperBody = 0;
        Animation.ClearUpperBody(0.4f);
        AimPrecision(Igi2PrecisionType.Standing);
        IsLockAction = true;
        TimedActionTimer = 0;
        CameraMode = 3;
        IsProgressBar = true;
        IsDisableDeltaTranslationScale = true;
        CloseCombatTiming timing = CloseCombatTiming.Of(offer.Move);
        TimedActionTime = (int)((timing.AlignSeconds + timing.HoldSeconds + timing.ReleaseSeconds) * 30f);
        View.LookAhead();
        View.IsLockOrientation = true;
        MoveOnGround(0f, 1781.48681640625f, 0f, 1781.48681640625f);
        IsLockOrientation = true;
        _closeCombat.Begin(offer, lethal: false);
        _carried = default;
        _carriedTurn = 0f;
        BeginAttackerPoses(CloseCombatBlends.KindOf(offer.Move));
        Locomotion.Current = (_, _) => RunCloseCombat(offer.Target);
    }

    private void RunCloseCombat(ICloseCombatTarget victim)
    {
        ActionMenu.SetNoDrawTimeout(ActivationMenuHide);
        if (_closeCombat.Clock is { CountsPresses: true, Phase: CloseCombatPhase.Hold } pressed)
        {
            // A choke's bar fills with the presses, not with time.
            TimedActionTimer = (int)(pressed.PressProgress * TimedActionTime);
        }
        else if (TimedActionTimer < TimedActionTime)
        {
            TimedActionTimer++;
        }

        // Activate, pressed again and again, puts a choked victim out; fire, once enough presses are in, breaks the neck instead.
        if (Channels.WasPressed(Igi2HumanChannel.Activate))
        {
            _closeCombat.Press();
        }

        if (Channels.WasPressed(Igi2HumanChannel.Fire))
        {
            _closeCombat.RequestLethal();
        }

        CloseCombatMoments moments = _closeCombat.Tick(1f / 30f, Position - _carried, Gamma - _carriedTurn);
        if (_closeCombat.Carry is { } carry)
        {
            // Carried onto the victim in step with the take: stood and turned by what it has carried so far.
            Position = new Vector3d(Position.X - _carried.X + carry.Offset.X, Position.Y - _carried.Y + carry.Offset.Y, Position.Z);
            Gamma += carry.Turn - _carriedTurn;
            IdealGamma = Gamma;
            _carried = new Vector3d(carry.Offset.X, carry.Offset.Y, 0.0);
            _carriedTurn = carry.Turn;
        }

        if (_closeCombat.Clock is { Phase: not CloseCombatPhase.Done } clock)
        {
            _attackerPoses?.PoseAttacker(clock.Move, clock.Phase, clock.Progress);
        }
        if (moments.HasFlag(CloseCombatMoments.Finished) && victim is Igi2HumanSoldier { IsUnconscious: false, IsDead: true } killed)
        {
            KilledByYou(killed);
        }

        if (Has(Igi2PlayerSignal.Hit) || Has(Igi2PlayerSignal.Dead))
        {
            _closeCombat.BreakOff();
        }

        if (_closeCombat.Busy)
        {
            return;
        }

        _closeCombat.BreakOff();
        EndAttackerPoses();
        IsActivateLocked = false;
        EndTimedAction();
    }

    // Takes the body's pose over for a move, a fight or a finish, easing into it from how the body stood.
    private void BeginAttackerPoses(CloseCombatBlendKind kind)
    {
        _attackerBlend = CloseCombatBlends.Of(kind);
        _attackerPoses = Igi2ContactPoses.For(this);
        _attackerPoses?.FadeIn(_attackerBlend.In);
    }

    // Hands the body back to its clips, easing out of the move's last pose.
    private void EndAttackerPoses()
    {
        _attackerPoses?.Release(_attackerBlend.Out);
        _attackerPoses = null;
    }

    // An IGI2 weapon kind as the shared move selection reads it: guns, pistols, shotguns and knives are the same four.
    private static WeaponCategory? SharedCategoryOf(int? category) => category switch
    {
        null => null,
        Igi2WeaponTypeKind.Gun => WeaponCategory.Gun,
        Igi2WeaponTypeKind.Pistol => WeaponCategory.Pistol,
        Igi2WeaponTypeKind.Shotgun => WeaponCategory.Shotgun,
        Igi2WeaponTypeKind.Knife => WeaponCategory.Knife,
        Igi2WeaponTypeKind.Garrote => WeaponCategory.Garrote,
        _ => WeaponCategory.Grenade,
    };
}
