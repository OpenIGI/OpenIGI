using OpenIGI.Core.Numerics;
using OpenIGI.Game.Player;
using OpenIGI.Game.Weapons;

namespace OpenIGI.Game.Igi1.Player;

/// <summary>
/// Throwing an empty magazine to draw a guard (<see cref="PlayerAction.ThrowDistraction"/>), for the modern enemy AI's ears
/// alone: it flies from the eye along the view and lands where it first strikes something, which the mission hears.
/// <b>Not retail.</b>
/// </summary>
public sealed partial class PlayerCamera
{
    // A second and a half between throws.
    private const int DistractionCooldownTicks = 45;

    // A little lift on the throw, so it arcs rather than flies flat: a tenth of its speed upward.
    private const float DistractionLift = 0.1f;

    private int _distractionCooldown;

    /// <summary>Gets or sets whether the throw key throws: only where the modern AI listens for what lands.</summary>
    public bool CanThrowDistractions { get; set; }

    /// <summary>Gets the magazines in flight, and where they landed on the last tick.</summary>
    public ThrownObjects Distractions { get; } = new();

    // The throw key, freshly pressed and off its cooldown: a magazine thrown from the eye along the view.
    private void TickDistraction()
    {
        Distractions.Tick(GrenadeWalls);
        if (_distractionCooldown > 0)
        {
            _distractionCooldown--;
        }

        if (!CanThrowDistractions || _distractionCooldown > 0 || !_input.IsRisingEdge(PlayerInputSlot.ThrowDistraction))
        {
            return;
        }

        Matrix3f view = Camera.Orientation;
        float speed = ThrownObjects.ThrowSpeedPerTick;
        Vector3f velocity = new(view.M31 * speed, view.M32 * speed, (view.M33 + DistractionLift) * speed);
        if (Distractions.Throw(Body.Eye, velocity))
        {
            _distractionCooldown = DistractionCooldownTicks;
        }
    }
}
