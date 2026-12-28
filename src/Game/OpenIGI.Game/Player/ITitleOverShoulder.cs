using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Player;

/// <summary>
/// A title's player the host may watch over the shoulder (<see cref="ThirdPersonCamera"/>), for a title that brings its own player
/// rather than a viewpoint of its own. <b>Not retail</b>: the remaster's third-person view.
/// </summary>
/// <remarks>
/// The title describes when the camera may leave the player's eye. Frame callbacks select which models
/// to display. Weapon simulation receives the crosshair ray in <see cref="TitlePlayerInput.Aim"/>.
/// </remarks>
public interface ITitleOverShoulder
{
    /// <summary>
    /// Gets a value indicating whether the player's own state lets the view leave the eye: walking in its first-person camera, alive,
    /// and nothing of the title's own holding the view. When not, the camera is cut back to the eye.
    /// </summary>
    bool AllowsOverShoulder { get; }

    /// <summary>
    /// Gets a value indicating whether the player has an optic up -- binoculars, a scope, a zoom -- which is a first-person act: the
    /// camera moves back to the eye for it, rather than cutting, and goes out again as it comes down.
    /// </summary>
    bool HasOpticUp { get; }

    /// <summary>Tells the player what the over-the-shoulder move left showing this frame.</summary>
    /// <param name="showsBody">Whether the camera is far enough from the eye for the body to be drawn.</param>
    /// <remarks>Where the crosshair points comes with the next tick's input (<see cref="TitlePlayerInput.Aim"/>), not from here.</remarks>
    void PresentOverShoulder(bool showsBody);
}
