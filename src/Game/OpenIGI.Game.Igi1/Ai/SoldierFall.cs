using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Weapons;

namespace OpenIGI.Game.Igi1.Ai;

/// <summary>A soldier falling dead, as its renderer needs it to draw the corpse: where the body lies and how it came down.</summary>
/// <param name="View">The soldier.</param>
/// <param name="Origin">Where the body's root lies, set down on the ground.</param>
/// <param name="Bone">The bone the killing round or blast struck.</param>
/// <param name="Travel">Which way the round came, origin to end.</param>
/// <param name="Category">The killing weapon's category.</param>
/// <param name="Velocity">What the body was already doing: its clip's root motion this tick, out of body space.</param>
/// <param name="DroppedWeapon">Whether it let go of a weapon, which is no longer drawn in its hand.</param>
/// <param name="Heading">
/// Which way the body faced while it was alive, or <see langword="null"/> for the way it faces now. The
/// original turns a body to the round before its canned fall (<c>0x45DAA0</c>); a simulated corpse starts
/// from where it really was, or it snaps round the instant it dies.
/// </param>
/// <param name="Struck">
/// Where the killing round met the body, in world units, or <see langword="null"/> when there is no such
/// point. The struck bone the hit reports is coarse — a round into the upper back can come back as the
/// pelvis — and pushing the hips of a standing man forwards sits him down backwards.
/// </param>
/// <param name="Held">
/// What hands it was in when it went down, if any. A body killed or put out in someone's hands comes down from the pose it was held
/// in, holding that pose as its tone goes rather than following a death clip; see <see cref="HeldFall"/>.
/// </param>
public readonly record struct SoldierFall(
    SoldierView View,
    Vector3d Origin,
    int Bone,
    Vector3d Travel,
    WeaponCategory Category,
    Vector3d Velocity,
    bool DroppedWeapon,
    Matrix3f? Heading = null,
    Vector3d? Struck = null,
    HeldFall Held = HeldFall.None)
{
    /// <summary>The pose before the death clip replaced the live animation and its upper-body layers.</summary>
    public BonePose? LivingPose { get; init; }

    internal static SoldierFall Capture(
        SoldierView view, double ground, bool droppedWeapon, int bone = -1, Vector3d travel = default,
        WeaponCategory category = WeaponCategory.Gun, Vector3d? struck = null, HeldFall held = HeldFall.None)
    {
        Vector3f motion = view.RootMotion();
        Vector3d velocity = SoldierDeathFall.RotateAboutZ(
            new Vector3d(motion.X, motion.Y, motion.Z), SoldierSimulation.FacingOf(view.Orientation));
        Vector3d root = new(view.Position.X, view.Position.Y, ground + view.RootSample.Z);
        return new SoldierFall(view, root, bone, travel, category, velocity, droppedWeapon, view.Orientation, struck, held)
        {
            LivingPose = view.UnrotatedPose(),
        };
    }
}

/// <summary>What hands a soldier was in when it went down, which sets how its body comes down.</summary>
public enum HeldFall
{
    /// <summary>In none: an ordinary death, the round or the blast's.</summary>
    None,

    /// <summary>Killed in someone's hands: it slumps from the pose it was held in with a dead man's tone.</summary>
    Killed,

    /// <summary>Put out cold in someone's hands: it slumps from the pose it was held in, stiffer than a dead man.</summary>
    KnockedOut,
}
