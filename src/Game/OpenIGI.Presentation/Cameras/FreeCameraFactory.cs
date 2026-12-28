using OpenIGI.Game.World;

namespace OpenIGI.Presentation.Cameras;

/// <summary>
/// Places the free camera so a mission opens looking at the level rather than at the inside of whichever
/// object happens to sit at the origin.
/// </summary>
public static class FreeCameraFactory
{
    /// <summary>Builds a free camera backed off the centre of what the scene placed, looking slightly down.</summary>
    /// <param name="scene">The built scene whose placements decide the centre.</param>
    /// <param name="yaw">The yaw the camera opens at.</param>
    /// <param name="pitch">The pitch the camera opens at.</param>
    /// <param name="height">An extra height added above the ground.</param>
    /// <returns>A free camera positioned over the level.</returns>
    public static FreeCamera Create(WorldScene scene, float yaw, float pitch, float height) =>
        new(SceneOpening.Position(scene, height), yaw, pitch);
}
