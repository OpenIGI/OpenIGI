using OpenIGI.Core.Numerics;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Player;

namespace OpenIGI.Game.Igi1.Ai;

/// <summary>
/// The player's own third-person body where it is a soldier's: whether it is shown, followed or climbing, the clip a
/// ladder, a keypad or a vault plays on it, and the rounds aimed at the player that are scored on its mesh.
/// </summary>
/// <remarks>
/// What draws it is the presentation's; this holds the state the follow and the traversal clips agree on, so the two can
/// hand the rig back and forth without either leaving an override behind.
/// </remarks>
internal sealed partial class SoldierPlayerBody
{
    /// <summary>Gets or sets the player's body, posed by the follow and the traversal clips.</summary>
    public SoldierView? View { get; set; }

    /// <summary>Gets or sets the player's third-person body's model and collision mesh, which rounds aimed at the player are scored on.</summary>
    public SoldierBodyModel? Model { get; set; }

    /// <summary>Gets or sets whether the body is being shown climbing a ladder.</summary>
    public bool Climbing { get; set; }

    /// <summary>Gets or sets whether the standing body is drawn.</summary>
    public bool Shown { get; set; }

    /// <summary>Gets or sets whether the third-person view is placing and animating the body.</summary>
    public bool Following { get; set; }

    /// <summary>Gets or sets the torso request the followed body last acted on.</summary>
    // The torso request the followed body last acted on. -1 is "none seen": PlayerCamera's counter
    // starts at zero and only ever climbs, so this forces a re-issue the first time the follow takes
    // the body and every time it takes it back off a ladder, a keypad or a death.
    public int UpperBodySequence { get; set; } = -1;

    /// <summary>Gets or sets whether the traversal clip's root height is kept out of the drawn body.</summary>
    public bool SuppressRootHeight { get; set; }

    /// <summary>Gets how long the body eases from its last clip back into walking, as the follow next takes it; nought for a cut.</summary>
    public float HandBackSeconds { get; private set; }

    /// <summary>Gets or sets the clip's root height as the traversal started.</summary>
    public double RootHeightAtStart { get; set; }

    /// <summary>Whether an animation is one of the wire-cutting clips.</summary>
    public static bool IsWireAnimation(int animation) =>
        animation == HumanLocomotionStates.For(42).AnimationId
        || animation == HumanLocomotionStates.For(43).AnimationId;

    /// <summary>Stops following the player — the view has gone back inside their head.</summary>
    /// <remarks>
    /// <para>
    /// <b>And gives the rig back.</b> The torso clip on bone 1 and the aim bend belong to the follow and
    /// to nothing else: while the player is on a ladder, at a keypad, cutting a wire or dead, an authored
    /// full-body clip owns the whole character, and a weapon stance left in its shoulders replaces the
    /// half of that clip above the waist. <see cref="SoldierView.StartLadderAnimation"/> and
    /// <see cref="SoldierView.Kill"/> release it too, so no ordering between this and them can leave the
    /// override behind — but doing it here as well is what makes the invariant a property of the follow
    /// rather than of a list of call sites.
    /// </para>
    /// <para>
    /// Cheap to repeat: this is called on every tick the follow is not running, and both releases return
    /// at once when there is nothing to release.
    /// </para>
    /// </remarks>
    public void HideFollowing()
    {
        if (!Following)
        {
            return;
        }

        Following = false;
        UpperBodySequence = -1;
        View?.ReleaseUpperBody();
    }

    /// <summary>Starts a traversal clip -- a ladder, a fence, a keypad -- on the player's body.</summary>
    public void StartTraversalAnimation(
        SoldierView view,
        int animation,
        bool loops,
        bool backwards,
        bool paused,
        bool suppressRootHeight,
        float blendSeconds = 0f)
    {
        bool continuingSearch = Climbing && InteractionClips.ContinuesSearch(view.CurrentAnimation, animation);
        Climbing = true;
        HandBackSeconds = 0f;
        SuppressRootHeight = suppressRootHeight;
        view.StartLadderAnimation(animation, loops, backwards, paused, blendSeconds);
        // The loop starts at the end of the opening reach. Rebasing here drops the camera by 120 units.
        if (!continuingSearch)
        {
            RootHeightAtStart = view.RootSample.Z;
        }
    }

    /// <summary>Gets the interaction task position adjusted by the clip's visible root-height change.</summary>
    /// <remarks>
    /// The body renderer adds the current root Z above the task, while the third-person camera normally
    /// follows the task itself. Following the delta from the clip's entry height keeps an airborne vault
    /// framed without treating the standing pelvis height as an extra metre of world elevation.
    /// </remarks>
    public Vector3d InteractionCameraFeet(Vector3d taskPosition)
    {
        if (View is not { } view || SuppressRootHeight)
        {
            return taskPosition;
        }

        return new Vector3d(
            taskPosition.X,
            taskPosition.Y,
            taskPosition.Z + view.RootSample.Z - RootHeightAtStart);
    }

    /// <summary>Takes the hand-back's blend, once: the follow eases into walking by it on the tick it takes the body back.</summary>
    /// <returns>The blend, in seconds.</returns>
    public float TakeHandBack()
    {
        float seconds = HandBackSeconds;
        HandBackSeconds = 0f;
        return seconds;
    }

    /// <summary>Stops showing the climbing body — the player has left the ladder.</summary>
    /// <param name="handBackSeconds">How long the body eases back into walking from its clip, as the follow next takes it.</param>
    public void HideClimbing(float handBackSeconds = 0f)
    {
        HandBackSeconds = Climbing ? handBackSeconds : 0f;
        Climbing = false;
        RootHeightAtStart = 0.0;
    }

    /// <summary>Scores a guard's round on the <b>player's own body</b> — its skinned collision mesh.</summary>
    /// <param name="origin">Where the round starts, in world units.</param>
    /// <param name="end">Where it stops.</param>
    /// <param name="playerFeetUnits">The player's feet, in world units.</param>
    /// <param name="playerYaw">Which way the player faces, in radians.</param>
    /// <param name="hit">The contact, when there is one.</param>
    /// <returns><see langword="false"/> when the round misses the player's body, or no body is loaded.</returns>
    /// <remarks>
    /// The original resolves a shot at the player exactly as at a soldier — against the human's skinned
    /// collision mesh — so a round through a limb scores that limb (×0.5–0.75), not the torso. The port
    /// had cast at a 0.55 m cylinder and scored every hit as the trunk, which made the player both a
    /// fatter target and one that took maximum damage from every round. This poses the player's own
    /// (otherwise idle) third-person body at the live position and heading and traces the real mesh.
    /// </remarks>
    public bool TryHitPlayerBody(
        Vector3d origin, Vector3d end, Vector3d playerFeetUnits, float playerYaw, out HumanHit hit)
    {
        hit = default;
        if (View is not { } view || Model?.CollisionMesh is not { } mesh)
        {
            return false;
        }

        view.PlaceAt(playerFeetUnits, CastFacing(view, playerYaw));
        Matrix3f m = view.Orientation;
        Vector3f facing = new(m.M12, m.M22, m.M32);
        return HumanHitTest.TryCastMesh(
            origin, end, playerFeetUnits, facing, mesh, view.Pose(), CastRootHeight(view), out hit);
    }

    // The body turned as it is drawn: a body's heading is a gamma and the look a yaw, and they run opposite ways
    // (Igi1MissionTick.FollowPlayerBody, PartnerBody.Of). Turned by the yaw itself, the body rounds are scored on was the
    // drawn one mirrored: the trunk on the centre line still met, the head -- forward and to one side over the gun --
    // some 30 cm from where it was drawn, so a round through the drawn head met nothing.
    private static Matrix3f BodyFacing(float playerYaw) => Matrix3f.FromEngineEulerAngles(0f, 0f, -playerYaw);

    // A body in a whole-body clip -- on a ladder, at a computer, a lock, a wire -- is met as it is drawn: turned as the clip
    // has it, not as the player looks, and without the clip's root height where the drawing leaves it out. A ladder's feet
    // are the climb's own root, so lifted by the clip's root height the body rounds were scored on hung a body's height
    // over the one on the rungs, turned wherever the climber looked: a round through the drawn climber met nothing.
    private Matrix3f CastFacing(SoldierView view, float playerYaw) => Climbing ? view.Orientation : BodyFacing(playerYaw);

    private double CastRootHeight(SoldierView view) => Climbing && SuppressRootHeight ? 0.0 : view.RootSample.Z;

    /// <summary>Every face of the player's own body a round's line crosses, nearest first.</summary>
    /// <param name="origin">Where the round starts, in world units.</param>
    /// <param name="end">Where it stops.</param>
    /// <param name="playerFeetUnits">The player's feet, in world units.</param>
    /// <param name="playerYaw">Which way the player faces, in radians.</param>
    /// <param name="crossings">The crossings, entries and exits, in order along the ray.</param>
    /// <returns><see langword="false"/> when no body is loaded; an empty list when the round misses it.</returns>
    /// <remarks>
    /// <see cref="TryHitPlayerBody"/>'s cast, carried on through the body: a round that penetrates it meets its
    /// exit, and may meet another part behind (<c>0x47B750</c>).
    /// </remarks>
    public bool TryCastPlayerBody(
        Vector3d origin,
        Vector3d end,
        Vector3d playerFeetUnits,
        float playerYaw,
        out IReadOnlyList<HumanBodyCrossing> crossings)
    {
        crossings = [];
        if (View is not { } view || Model?.CollisionMesh is not { } mesh)
        {
            return false;
        }

        view.PlaceAt(playerFeetUnits, CastFacing(view, playerYaw));
        Matrix3f m = view.Orientation;
        Vector3f facing = new(m.M12, m.M22, m.M32);
        crossings = HumanHitTest.CastMeshCrossings(
            origin, end, playerFeetUnits, facing, mesh, view.Pose(), CastRootHeight(view));
        return true;
    }
}
