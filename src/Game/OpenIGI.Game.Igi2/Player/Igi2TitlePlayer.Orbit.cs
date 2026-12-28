using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.Igi2.Humans;
using OpenIGI.Game.Player;

namespace OpenIGI.Game.Igi2.Player;

/// <content>
/// The orbit round the player's working body (camera mode 3: a ladder, a wire, a timed action) and its dead one (mode 5): the
/// shared <see cref="HumanOrbitCamera"/> turns on recorded ticks and previews pending mouse input between them.
/// I.G.I. 2 chooses the starting view and keeps the eye clear of nearby surfaces. The remaster keeps its
/// direct mouse response instead of the original's six-degree turn limit.
/// </content>
public sealed partial class Igi2TitlePlayer : ITitleOrbitView
{
    private readonly HumanOrbitCamera _orbit = new();

    // The camera mode the orbit was taken for, or 0 while it does not have the view.
    private int _orbitMode;

    /// <inheritdoc/>
    /// <remarks>
    /// As <see cref="EyePosition"/> ranks it: a cutscene's camera and the map outrank it, and another game's player standing in
    /// has its own.
    /// </remarks>
    public bool IsOrbiting => Level?.CutsceneView is null && !IsMapShown
        && (ActingStandIn is null ? IsOrbitView : ActingStandIn is ITitleOrbitView { IsOrbiting: true });

    // Whether the orbit stands in for the player's eyes, the camera modes that watch the body.
    private bool IsOrbitView => _orbit.IsActive && Human.CameraMode is 3 or 5;

    /// <inheritdoc/>
    public Camera3D PreviewOrbit(float tickBlend, float mouseX, float mouseY, float sensitivity, bool invertMouse) =>
        ActingStandIn is ITitleOrbitView standIn
            ? standIn.PreviewOrbit(tickBlend, mouseX, mouseY, sensitivity, invertMouse)
            : _orbit.Preview(tickBlend, mouseX, mouseY, MouseLookSettings.FromSensitivity(sensitivity, invertMouse));

    // The orbit's tick, as the level's has left the body: taken as a mode that watches the body begins, given back as it ends.
    private void RunOrbit(in TitlePlayerInput input)
    {
        int mode = Human.CameraMode;
        if (mode is not (3 or 5))
        {
            _orbitMode = 0;
            _orbit.Reset();
            return;
        }

        // Human_GetHumanCameraInfoHandler supplies the animated root to the death camera (igi2 0x580CA0).
        // A climb keeps the remaster's stable eye-height target so the view does not rock with each rung.
        Vector3d middle = Human.HeldRootPosition();
        Vector3d look = mode == 5 ? middle : Igi2Human.EyesAt(Human.Position, Igi2HumanPose.Standing);
        if (mode != _orbitMode)
        {
            _orbitMode = mode;
            Matrix3f facing = Human.Orientation;
            double heading = SimMath.Atan2(-facing.M12, facing.M22);
            _orbit.Begin(look, death: mode == 5, EyeWorld.FindOrbit(look, heading));
        }

        _orbit.LookSettings = MouseLookSettings.FromSensitivity(input.MouseSensitivity, input.InvertMouse);
        _orbit.Tick(look, middle, input.MouseX, input.MouseY);
    }
}
