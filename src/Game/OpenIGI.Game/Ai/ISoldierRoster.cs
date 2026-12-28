using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Ai;

/// <summary>Queries on the level's actors. Loading a view never changes membership or hit detection.</summary>
public interface ISoldierRoster : IDisposable
{
    /// <summary>
    /// Names the soldier under a crosshair ray by tracing its <b>skinned collision mesh</b> — the same
    /// geometry a round is scored against, so the readout hits exactly where a shot would.
    /// </summary>
    /// <param name="originUnits">The eye, in world units.</param>
    /// <param name="direction">The look direction; need not be unit length.</param>
    /// <param name="reachUnits">How far to look, in world units.</param>
    /// <param name="name">Receives the struck soldier's model instance name.</param>
    /// <param name="distanceUnits">Receives how far along the ray it sits.</param>
    /// <param name="feetUnits">Receives the struck soldier's feet position, in world units.</param>
    /// <param name="zone">Receives the hit zone the round would score, or <c>-1</c> when none.</param>
    /// <returns><see langword="false"/> when the crosshair is not on a soldier's body.</returns>
    bool TryPick(
        Vector3d originUnits,
        Vector3d direction,
        double reachUnits,
        out string name,
        out double distanceUnits,
        out Vector3d feetUnits,
        out int zone);

    /// <summary>Copies every soldier's state into a list, group by group and member by member.</summary>
    /// <param name="into">The list, which is filled in stable roster order.</param>
    void Snapshot(List<SoldierSnapshot> into);

    /// <summary>Gets where the soldiers the map computer marks stand.</summary>
    /// <returns>Their feet, in world units.</returns>
    IReadOnlyList<Vector3d> MapContacts();

    /// <summary>Logs a summary of the soldiers' brains, as the game closes.</summary>
    void LogAiSummary();

    /// <summary>Gathers the torches the soldiers carry lit this frame.</summary>
    /// <param name="into">The list they are added to.</param>
    void Torches(List<HandTorch> into);

    /// <summary>Every soldier where it stands at this moment.</summary>
    /// <returns>The soldiers, dead and alive.</returns>
    IEnumerable<HumanOccupant> LiveOccupants();

    /// <summary>Projects the contacts the binoculars mark this frame.</summary>
    /// <param name="camera">The presented eye the contacts are projected through.</param>
    /// <param name="horizontalTangent">The optics' horizontal half-angle tangent (the zoom).</param>
    /// <param name="screenWidth">The back buffer width in pixels.</param>
    /// <param name="screenHeight">The back buffer height in pixels.</param>
    /// <param name="tick">The millisecond tick driving slot lifetime and the entry pulse.</param>
    /// <param name="maxDetectionMetres">The furthest a contact may be and still be marked, in metres of forward distance.</param>
    /// <param name="simulationTick">The fixed simulation tick line-of-sight results are cached on.</param>
    /// <returns>The marked contacts.</returns>
    IReadOnlyList<EnemyOverlayBox> BinocularTargets(
        Camera3D camera,
        float horizontalTangent,
        int screenWidth,
        int screenHeight,
        int tick,
        float maxDetectionMetres,
        int simulationTick);

    /// <summary>Names the detection state of the soldier under a ray, toward a target eye.</summary>
    /// <param name="originUnits">The ray origin in engine units.</param>
    /// <param name="direction">The ray direction; need not be normalised.</param>
    /// <param name="reachUnits">How far to look, in units.</param>
    /// <param name="enemyEyeUnits">The eye the guards actually test against, in units.</param>
    /// <param name="info">The formatted detection line, empty when no soldier is under the ray.</param>
    /// <returns><see langword="true"/> when a soldier was under the ray and had a brain to ask.</returns>
    bool TryDetectionInfo(Vector3d originUnits, Vector3d direction, double reachUnits, Vector3d enemyEyeUnits, out string info);
}
