using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;
using OpenIGI.Game.Player;
using Xunit;

namespace OpenIGI.Presentation.Tests;

/// <summary>The human camera's orbit both games watch their player from: modes 3 and 5 (<c>camera/humancamera.c</c>).</summary>
public sealed class HumanOrbitCameraTests
{
    private static readonly Vector3d Feet = new(0.0, 0.0, 0.0);
    private static readonly Vector3d Eye = new(0.0, 0.0, 6703.44);

    /// <summary>The camera stands at the target distance from its first frame (<c>0x4834D0</c> reads +276).</summary>
    [Fact]
    public void ItStartsAtTheTargetDistanceBehindTheBody()
    {
        HumanOrbitCamera camera = new();
        camera.Begin(Eye, Feet, facing: 0f, walls: null, death: false);

        // Facing zero looks along +Y; the camera is 2.5 m back, down -Y, level with the eye.
        Vector3d eye = camera.Camera.Position * HumanOrbitCamera.UnitsPerMetre;
        Assert.Equal(0.0, eye.X, 3);
        Assert.Equal(-HumanOrbitCamera.TargetDistanceInUnits, eye.Y, 3);
        Assert.Equal(Eye.Z, eye.Z, 3);
    }

    /// <summary>
    /// Mouse right turns the ladder view right (<c>0x483390</c>: yaw -= dx), swinging the camera out to the body's left;
    /// the death orbit turns the other way (<c>0x483D80</c>: yaw += dx).
    /// </summary>
    [Theory]
    [InlineData(false, -1.0)]
    [InlineData(true, 1.0)]
    public void MouseRightSwingsTheLadderCameraLeftAndTheDeathCameraRight(bool death, double side)
    {
        HumanOrbitCamera camera = new();
        camera.Begin(Eye, Feet, facing: 0f, walls: null, death);
        camera.Control(mouseDeltaX: 100f, mouseDeltaY: 0f);

        // Facing zero looks along +Y from a camera down -Y; turned, the camera leaves the Y axis.
        Assert.Equal(side, Math.Sign(camera.Camera.Position.X));
    }

    /// <summary>A wall between the eye and the camera pulls it in only when it hides the whole body (<c>0x483A00</c>).</summary>
    [Fact]
    public void ItPullsInOnlyWhenTheBodyIsHidden()
    {
        // A wall at y = -6000 across everything at the eye's height and above.
        WorldRayCast highWall = (Vector3d from, Vector3d end, out WorldRayHit hit) =>
            Cross(from, end, -6000.0, minZ: 4000.0, out hit);
        HumanOrbitCamera seen = new();
        seen.Begin(Eye, Feet, facing: 0f, highWall, death: false);
        Assert.Equal(-HumanOrbitCamera.TargetDistanceInUnits, seen.Camera.Position.Y * HumanOrbitCamera.UnitsPerMetre, 3);

        // The same wall reaching the ground hides every point around the body: 204.8 short of it.
        WorldRayCast fullWall = (Vector3d from, Vector3d end, out WorldRayHit hit) =>
            Cross(from, end, -6000.0, minZ: double.MinValue, out hit);
        HumanOrbitCamera hidden = new();
        hidden.Begin(Eye, Feet, facing: 0f, fullWall, death: false);
        Assert.Equal(-(6000.0 - HumanOrbitCamera.KeepOffInUnits), hidden.Camera.Position.Y * HumanOrbitCamera.UnitsPerMetre, 3);
    }

    /// <summary>
    /// Mode 5 grows its target back toward 10240 while its four lines are clear, and a facing surface pulls distance and
    /// target to 1.05 times its depth, never under a metre (<c>0x483EC0</c>).
    /// </summary>
    [Fact]
    public void TheDeathCameraCollidesItsFrameAndEasesBackOut()
    {
        HumanOrbitCamera camera = new();
        camera.Begin(Eye, Feet, facing: 0f, walls: null, death: true);
        for (int tick = 0; tick < 40; tick++)
        {
            camera.Tick(Eye, Feet);
        }

        Assert.Equal(HumanOrbitCamera.TargetDistanceInUnits, camera.TargetDistance, 3);
        Assert.Equal(HumanOrbitCamera.TargetDistanceInUnits, camera.Distance, 3);

        // A wall 8000 behind, facing the camera's lines.
        WorldRayCast wall = (Vector3d from, Vector3d end, out WorldRayHit hit) =>
            Cross(from, end, -8000.0, minZ: double.MinValue, out hit);
        HumanOrbitCamera blocked = new();
        blocked.Begin(Eye, Feet, facing: 0f, wall, death: true);
        for (int tick = 0; tick < 40; tick++)
        {
            blocked.Tick(Eye, Feet);
        }

        Assert.True(blocked.TargetDistance < HumanOrbitCamera.TargetDistanceInUnits);
        Assert.True(blocked.TargetDistance >= HumanOrbitCamera.DeathNearestInUnits);
    }

    /// <summary>
    /// A frame between ticks draws the orbit turned by the mouse the next tick will be given, without turning the orbit
    /// itself; the tick given that mouse then stands exactly where the frame drew it, so nothing snaps back.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void APreviewTurnsTheFrameAsTheNextTickWillAndLeavesTheOrbitAlone(bool death)
    {
        MouseLookSettings look = MouseLookSettings.FromSensitivity(0.6f, invertPitch: false);
        Vector3d raised = new(Eye.X, Eye.Y, Eye.Z + 512.0);
        HumanOrbitCamera camera = new() { LookSettings = look };
        camera.Begin(Eye, Feet, facing: 0.3f, walls: null, death);
        camera.Tick(raised, Feet);
        Camera3D before = camera.Camera;

        Camera3D drawn = camera.Preview(1f, mouseDeltaX: 140f, mouseDeltaY: -60f, look);
        Assert.Equal(before.Position, camera.Camera.Position);
        Assert.NotEqual(before.Position, drawn.Position);

        camera.Control(140f, -60f);
        Assert.Equal(drawn.Position, camera.Camera.Position);
        Assert.Equal(drawn.Orientation, camera.Camera.Orientation);
    }

    /// <summary>Between two ticks the preview orbits the look point as it is drawn there, a share of the way along.</summary>
    [Fact]
    public void APreviewFollowsTheLookPointBetweenTicks()
    {
        Vector3d raised = new(Eye.X, Eye.Y, Eye.Z + 1000.0);
        HumanOrbitCamera camera = new();
        camera.Begin(Eye, Feet, facing: 0f, walls: null, death: false);
        camera.Tick(Eye, Feet);
        camera.Tick(raised, Feet);

        double z = camera.Preview(0.25f, 0f, 0f, MouseLookSettings.Default).Position.Z * HumanOrbitCamera.UnitsPerMetre;
        Assert.Equal(Eye.Z + 250.0, z, 3);
    }

    // A plane y = wallY, facing +Y, blocking a segment that crosses it at a height of at least minZ.
    /// <summary>
    /// A wall met at a slant keeps the camera far enough off that its near plane's corners stay in front of it: a narrow
    /// shaft's wall, met that way at the original's 204.8, was cut through by the near plane and showed what lay behind.
    /// </summary>
    [Fact]
    public void A_wall_met_at_a_slant_keeps_the_near_planes_corners_in_front_of_it()
    {
        // The wall 4x + y = -6000, its face toward the body: the camera's line down -Y meets it at y = -6000, at a slant.
        Vector3d normal = new Vector3d(4, 1, 0).Normalized();
        WorldRayCast slanted = (Vector3d from, Vector3d end, out WorldRayHit hit) =>
        {
            double a = (4 * from.X) + from.Y + 6000, b = (4 * end.X) + end.Y + 6000;
            hit = default;
            if (a * b > 0.0 || a == b)
            {
                return false;
            }

            Vector3d at = from + ((end - from) * (a / (a - b)));
            hit = new WorldRayHit(at, new Vector3f((float)normal.X, (float)normal.Y, 0f), Vector3d.Distance(from, at));
            return true;
        };

        HumanOrbitCamera camera = new();
        camera.Begin(Eye, Feet, facing: 0f, slanted, death: false);

        Vector3d eye = camera.Camera.Position * HumanOrbitCamera.UnitsPerMetre;
        double off = ((4 * eye.X) + eye.Y + 6000) / Math.Sqrt(17);
        double cos = 1 / Math.Sqrt(17), sin = 4 / Math.Sqrt(17);
        double corners = HumanOrbitCamera.NearPlaneInUnits * ((HumanOrbitCamera.NearCornerReach * sin) - cos);
        Assert.True(off >= corners, $"{off} off the wall, the near plane's corners reach {corners}");
        Assert.True(eye.Y < 0 && eye.Y > -6000);
    }

    private static bool Cross(Vector3d from, Vector3d end, double wallY, double minZ, out WorldRayHit hit)
    {
        hit = default;
        if ((from.Y - wallY) * (end.Y - wallY) > 0.0 || from.Y == end.Y)
        {
            return false;
        }

        double t = (wallY - from.Y) / (end.Y - from.Y);
        Vector3d at = from + ((end - from) * t);
        if (at.Z < minZ)
        {
            return false;
        }

        hit = new WorldRayHit(at, new Vector3f(0f, 1f, 0f), Vector3d.Distance(from, at));
        return true;
    }
}
