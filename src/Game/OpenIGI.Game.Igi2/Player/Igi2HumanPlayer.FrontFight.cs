using OpenIGI.Core.Numerics;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.CloseCombat.Front;
using OpenIGI.Game.Igi2.Humans;
using OpenIGI.Game.CloseCombat.Animation;

namespace OpenIGI.Game.Igi2.Player;

/// <content>
/// Face-to-face fights. With nothing else to activate, activating a soldier faced within reach starts a chain on it: a kill, or a
/// knock-out with the alternate fire held. The fight then takes the movement keys (<see cref="FrontKeys.FromMoves"/>): forward
/// answers a chain's window, right a blow coming in, left starts the next chain once the player has control back, and back answers
/// nothing; a window missed or met with another of those keys fails. A soldier that sees the player in arm's reach swings at them.
/// The fight runs in the silent kill's slot, as the moves from behind do.
/// </content>
public sealed partial class Igi2HumanPlayer
{
    private readonly FrontFightDriver _front = new();
    private readonly FrontMelee _melee = new();
    private (ICloseCombatTarget Foe, bool Lethal, FrontSide? Defend)? _pendingFront;
    private int _frontRound;

    /// <summary>Gets the player's face-to-face fights.</summary>
    public FrontFightDriver Front => _front;

    /// <summary>Gets or sets the soldiers a fight could be had with, or <see langword="null"/> for none.</summary>
    public Func<IEnumerable<ICloseCombatTarget>>? FrontTargets { get; set; }

    /// <summary>
    /// Gets or sets whether the line between two points, in world units, is clear of the level's solid models: a fight is not
    /// offered through a wall. <see langword="null"/> takes every line as clear.
    /// </summary>
    public Func<Vector3d, Vector3d, bool>? FrontLineClear { get; set; }

    // The soldier a fight or a finish is on offer with this tick, for the action menu to list, or null.
    private object? _frontListed;

    /// <summary>Stands the player in front of a soldier and starts a fight on it at once.</summary>
    /// <param name="foe">The soldier.</param>
    /// <param name="lethal">Whether the finish kills.</param>
    /// <param name="defend">The side a blow comes in from, to stage a defence instead of a chain.</param>
    /// <remarks>For staging a fight in a test or a capture.</remarks>
    public void StageFront(ICloseCombatTarget foe, bool lethal, FrontSide? defend = null)
    {
        ArgumentNullException.ThrowIfNull(foe);
        double ahead = WorldUnits.FromMetres(1.0);
        Position = new Vector3d(foe.Position.X - (SimMath.Sin(foe.Facing) * ahead), foe.Position.Y + (SimMath.Cos(foe.Facing) * ahead), foe.Position.Z);
        Gamma = foe.Facing + MathF.PI;
        IdealGamma = Gamma;
        BeginFront(foe, lethal, defend);
    }

    // Each idle tick: a soldier whose clock in arm's reach has run swings, or a fresh activate press with nothing else offered
    // takes on the soldier faced. True when a fight began.
    private bool TryFrontFromIdle()
    {
        _frontListed = null;
        if (FrontTargets?.Invoke() is not { } targets || _closeCombat.Busy || _front.Busy)
        {
            _melee.Reset();
            return false;
        }

        if (_melee.Tick(1f / 30f, Position, targets) is { } swinger)
        {
            BeginFront(swinger, lethal: false, FrontMelee.SideOf(Position, Gamma, swinger.Position));
            return true;
        }

        if (EvaluateTarget is not null)
        {
            return false;
        }

        // What is on offer is listed in the action menu each tick, by the soldier's own badge, and taken on a fresh press.
        ICloseCombatTarget? foe = _front.Offer(Position, Gamma, targets, FrontLineClear ?? (static (_, _) => true));
        IFinishableBody? body = foe is null ? _finisher.Offer(Position, Gamma, targets.OfType<IFinishableBody>()) : null;
        _frontListed = (object?)foe ?? body;
        if (!Channels.WasPressed(Igi2HumanChannel.Activate))
        {
            return false;
        }

        if (foe is not null)
        {
            BeginFront(foe, lethal: !Has(Igi2PlayerSignal.AlternateFire), defend: null);
            return true;
        }

        return body is not null && TryFinish(body);
    }

    private void BeginFront(ICloseCombatTarget foe, bool lethal, FrontSide? defend)
    {
        if (foe is not Soldiers.Igi2HumanSoldier soldier)
        {
            return;
        }

        ActivatingTarget = soldier;
        IsActivating = true;
        _pendingFront = (foe, lethal, defend);
        Go(Igi2PlayerState.SilentKill);
    }

    // The silent kill's slot entered for a fight: set up as a move from behind is, then the fight runs it.
    private void EnterFront((ICloseCombatTarget Foe, bool Lethal, FrontSide? Defend) pending)
    {
        PreviousStance = Pose;
        Pose = Igi2HumanPose.Standing;
        CurrentUpperBody = 0;
        RequestedUpperBody = 0;
        Animation.ClearUpperBody(0.4f);
        AimPrecision(Igi2PrecisionType.Standing);
        IsLockAction = true;
        TimedActionTimer = 0;
        TimedActionTime = 0;
        CameraMode = 3;
        IsProgressBar = false;
        IsDisableDeltaTranslationScale = true;
        View.LookAhead();
        View.IsLockOrientation = true;
        MoveOnGround(0f, 1781.48681640625f, 0f, 1781.48681640625f);
        IsLockOrientation = true;
        if (pending.Defend is { } side)
        {
            _front.Defend(pending.Foe, side);
        }
        else
        {
            _front.Attack(pending.Foe, pending.Lethal, low: (_frontRound++ & 1) == 1);
        }

        BeginAttackerPoses(CloseCombatBlendKind.Fight);
        Locomotion.Current = (_, _) => RunFront();
    }

    private void RunFront()
    {
        ActionMenu.SetNoDrawTimeout(ActivationMenuHide);
        FrontKey pressed = FrontKeys.FromMoves(
            Channels.WasPressed(Igi2HumanChannel.MoveForwards),
            Channels.WasPressed(Igi2HumanChannel.MoveRight),
            Channels.WasPressed(Igi2HumanChannel.MoveBackwards),
            Channels.WasPressed(Igi2HumanChannel.MoveLeft));
        ICloseCombatTarget? foe = _front.Foe;
        FrontMoments moments = _front.Tick(1f / 30f, pressed, Position, Gamma);
        if (_front.Fight is { Node: not FrontNode.Done } fight)
        {
            _attackerPoses?.PoseAttacker(fight.Take.Name, fight.Progress);
        }

        if (moments.HasFlag(FrontMoments.AttackerHurt))
        {
            // A blow takes its share of the player's health, whatever the chest's multiplier.
            float multiplier = Math.Max(Damage.Multiplier(Igi2DamagePart.Chest), 1e-3f);
            HandleDamage(Igi2DamagePart.Chest, Damage.MaxDamage * FrontFightDriver.BlowHealth / multiplier, Vector3f.Zero);
        }

        if (moments.HasFlag(FrontMoments.Finished) && foe is Soldiers.Igi2HumanSoldier { IsUnconscious: false, IsDead: true } killed)
        {
            KilledByYou(killed);
        }

        if (Has(Igi2PlayerSignal.Dead))
        {
            _front.BreakOff();
        }

        if (_front.Busy)
        {
            return;
        }

        EndAttackerPoses();
        IsActivateLocked = false;
        EndTimedAction();
    }
}
