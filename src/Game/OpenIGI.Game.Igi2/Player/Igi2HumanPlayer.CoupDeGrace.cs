using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.Igi2.Humans;
using OpenIGI.Game.CloseCombat.Animation;

namespace OpenIGI.Game.Igi2.Player;

/// <content>
/// Finishing off a soldier left out cold: with nothing else to activate and no soldier to fight, activating one faced on the ground
/// kills it where it lies. It runs in the silent kill's slot, as the other moves do.
/// </content>
public sealed partial class Igi2HumanPlayer
{
    private readonly CoupDeGrace _finisher = new();
    private IFinishableBody? _pendingFinish;

    /// <summary>Gets the player's finishes of bodies out cold.</summary>
    public CoupDeGrace Finisher => _finisher;

    // Takes a body out cold that was offered, on a fresh activate. True when a finish began.
    private bool TryFinish(IFinishableBody body)
    {
        if (body is not Soldiers.Igi2HumanSoldier soldier)
        {
            return false;
        }

        ActivatingTarget = soldier;
        IsActivating = true;
        _pendingFinish = body;
        Go(Igi2PlayerState.SilentKill);
        return true;
    }

    // The silent kill's slot entered for a finish: stood still and the view locked, then the finish runs it.
    private void EnterFinish(IFinishableBody body)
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
        _finisher.Begin(body, Position);
        BeginAttackerPoses(CloseCombatBlendKind.Finish);
        Locomotion.Current = (_, _) => RunFinish();
    }

    private void RunFinish()
    {
        ActionMenu.SetNoDrawTimeout(ActivationMenuHide);
        IFinishableBody? body = _finisher.Body;
        CoupDeGraceMoments moments = _finisher.Tick(1f / 30f);
        if (_finisher.Busy)
        {
            _attackerPoses?.PoseAttacker(CoupDeGrace.Take, _finisher.Progress);
        }

        if (moments.HasFlag(CoupDeGraceMoments.Killed) && body is Soldiers.Igi2HumanSoldier killed)
        {
            KilledByYou(killed);
        }

        if (Has(Igi2PlayerSignal.Dead))
        {
            _finisher.BreakOff();
        }

        if (_finisher.Busy)
        {
            return;
        }

        EndAttackerPoses();
        IsActivateLocked = false;
        EndTimedAction();
    }
}
