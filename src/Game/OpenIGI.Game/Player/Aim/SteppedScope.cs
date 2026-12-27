using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Player.Aim;

/// <summary>Modern aiming's three scope stops and the travel between them.</summary>
public sealed class SteppedScope
{
    /// <summary>The local mechanical click registered by the audio host.</summary>
    public const string ZoomInSound = "remaster.scope.in";

    /// <summary>The shorter release as the ring turns back.</summary>
    public const string ZoomOutSound = "remaster.scope.out";

    private const int LastLevel = 3;
    private const int TravelTicks = 5;
    private int _level;
    private int _elapsed;
    private static readonly SightZoomFrame Home = new(HumanView.DefaultTanX, HumanView.DefaultViewModelTanX);
    private SightZoomFrame _from = Home;
    private SightZoomFrame _target = Home;
    private SightZoomFrame _current = Home;

    /// <summary>Keep the overlay up through the return to normal field of view.</summary>
    public bool IsScoped => _level != 0 || _current != Home;

    /// <summary>Mechanical cue for the direction of travel, or null between presses.</summary>
    public string? ClickSound { get; private set; }

    /// <summary>Cancel travel immediately on a weapon change or forced exit.</summary>
    public void Reset()
    {
        _level = _elapsed = 0;
        _from = _current = _target = Home;
        ClickSound = null;
    }

    /// <summary>Advance one simulation tick, measuring travel in doublings of magnification.</summary>
    /// <param name="input">The current and previous control frames.</param>
    /// <param name="ready">Whether the weapon accepts scope input.</param>
    /// <param name="fullZoom">The view reached by holding the original scope to its limit.</param>
    /// <returns>The world and weapon projections for this tick.</returns>
    public SightZoomFrame Tick(PlayerInputState input, bool ready, SightZoomFrame fullZoom)
    {
        ArgumentNullException.ThrowIfNull(input);
        ClickSound = null;
        if (ready && !input.IsFrozen)
        {
            int next = _level;
            if (input.IsRisingEdge(PlayerInputSlot.AlternateFire))
            {
                next = (_level + 1) % (LastLevel + 1);
            }
            else if (_level > 0)
            {
                if (input.IsRisingEdge(PlayerInputSlot.ZoomOut))
                {
                    next--;
                }
                else if (input.IsRisingEdge(PlayerInputSlot.ZoomIn))
                {
                    next = Math.Min(LastLevel, _level + 1);
                }
            }

            if (next != _level)
            {
                _from = _current;
                _elapsed = 0;
                ClickSound = next > _level ? ZoomInSound : ZoomOutSound;
                _level = next;
                // Equal ratios make each press enlarge the target by the same factor.
                _target = next switch
                {
                    0 => Home,
                    LastLevel => fullZoom,
                    _ => Interpolate(Home, fullZoom, next / (float)LastLevel),
                };
            }
        }

        // Ease the magnification ratio from the visible view, then land exactly on the chosen stop.
        if (_current != _target)
        {
            float t = AimDownSights.Shape(++_elapsed / (float)TravelTicks);
            _current = _elapsed >= TravelTicks ? _target : Interpolate(_from, _target, t);
        }

        return _current;
    }

    private static SightZoomFrame Interpolate(SightZoomFrame from, SightZoomFrame to, float t) => new(
        from.TanX * SimMathF.Pow(to.TanX / from.TanX, t),
        from.ViewModelTanX * SimMathF.Pow(to.ViewModelTanX / from.ViewModelTanX, t));
}
