using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.World;

/// <summary>One authored <c>EditCamera</c> knot of a cutscene, as the scene reads it at load.</summary>
internal sealed record EditCameraShot(
    Vector3d Position,
    float Alpha,
    float Beta,
    float Gamma,
    float FieldOfView,
    float Duration,
    int LinkTaskId,
    bool UpdateLink,
    int TargetTaskId,
    bool UpdateTarget,
    bool SmoothToNext,
    float TimeOfDay,
    string Filter,
    float Noise,
    Vector3f FilterColor,
    float Shake,
    Vector3d LinkOrigin,
    Matrix3f LinkOriginOrientation)
{
    /// <summary>Gets the knot as the shared camera path reads it.</summary>
    public CutsceneKey Key => new(Position, Alpha, Beta, Gamma, FieldOfView, Duration, SmoothToNext, TimeOfDay, Noise, Shake);

    // Channels that can change the camera's world position, including the offset applied by camera shake.
    internal bool HasSamePathAs(EditCameraShot other) =>
        Position == other.Position && Duration == other.Duration && SmoothToNext == other.SmoothToNext &&
        Shake == other.Shake && LinkTaskId == other.LinkTaskId && UpdateLink == other.UpdateLink &&
        LinkOrigin == other.LinkOrigin && LinkOriginOrientation == other.LinkOriginOrientation;
}
