using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;
using OpenIGI.Rendering;

namespace OpenIGI.Host.Lighting;

/// <summary>The torches the level's people carry lit, handed to the renderer as beams among its local lights.</summary>
/// <remarks>
/// <b>Not retail.</b> They exist only where the player's own flashlight does (<see cref="PlayerFlashlight.FlashlightAvailable"/>):
/// under vanilla nothing is drawn of them. Only the nearest few to the eye are lit, and none past where a beam could be made out.
/// </remarks>
internal sealed class CarriedTorchLights
{
    // The most torches lit in a frame, and how far from the eye one is still worth lighting, in metres.
    private const int Most = 8;
    private const double FarthestMetres = 90.0;

    // How much farther than its beam is of use to its carrier the light is let reach before its falloff ends it, in metres.
    private const float ReachMetres = 24f;

    // The lens as a source, in metres: what gives the beam's shadows their edge.
    private const float LensMetres = 0.03f;

    private readonly List<HandTorch> _torches = [];

    /// <summary>Writes this frame's torches after the lights already chosen.</summary>
    /// <param name="bodies">Who carries them, or <see langword="null"/> with nobody in the level.</param>
    /// <param name="eye">The eye the frame is drawn from, whose view space the renderer works in.</param>
    /// <param name="lights">Where they are written.</param>
    /// <returns>How many were written.</returns>
    public int Write(Game.Ai.ISoldierBodies? bodies, in Camera3D eye, Span<DeferredLocalLight> lights)
    {
        float intensity = FlashlightCVars.CarriedTorchIntensity.Value;
        if (bodies is null || lights.IsEmpty || intensity <= 0f || !PlayerFlashlight.FlashlightAvailable)
        {
            return 0;
        }

        _torches.Clear();
        bodies.Torches(_torches);
        if (_torches.Count == 0)
        {
            return 0;
        }

        Vector3d from = eye.Position;
        _torches.Sort((a, b) => (a.Lens - from).LengthSquared.CompareTo((b.Lens - from).LengthSquared));

        Matrix3f worldToView = eye.Orientation.Transposed();
        Vector3f colour = ColourTemperature.ToLinearRgb(FlashlightCVars.FlashlightKelvin.Value);
        float halfAngle = FlashlightCVars.CarriedTorchAngle.Value;
        int written = 0;
        foreach (HandTorch torch in _torches)
        {
            Vector3d away = torch.Lens - from;
            if (written >= Math.Min(Most, lights.Length) || away.LengthSquared > FarthestMetres * FarthestMetres)
            {
                break;
            }

            lights[written++] = new DeferredLocalLight(
                worldToView.Transform(away.ToVector3f()),
                ReachMetres,
                colour,
                intensity,
                DeferredLocalLight.Beam(worldToView.Transform(torch.Aim), halfAngle),
                LensMetres);
        }

        return written;
    }
}
