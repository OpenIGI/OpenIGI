using OpenIGI.Game.Player;
using OpenIGI.Game.Player.Aim;
using OpenIGI.Game.Weapons;

namespace OpenIGI.Game.Igi1.Player;

/// <summary>
/// The player's three optical machines — the MP5's toggled sight, the Dragunov's held scope and the
/// binoculars — and the per-tick choice of which one answers the alternate-fire action.
/// </summary>
internal sealed class PlayerOptics
{
    private readonly Mp5SightZoom _sightZoom = new();
    private readonly SteppedScope _stepped = new();
    private WeaponType? _steppedWeapon;
    private SightZoomFrame _fullZoom;
    private readonly DragunovScope _dragunovScope = new();
    private readonly BinocularsView _binocularsView = new();

    /// <summary>Gets whether the Dragunov's scope is open.</summary>
    internal bool IsSniperScoped => _dragunovScope.IsScoped || _stepped.IsScoped;

    internal string? ScopeClickSound => _stepped.ClickSound;

    /// <summary>Gets the binocular overlay's machine.</summary>
    internal BinocularsView Binoculars => _binocularsView;

    /// <summary>Closes all three machines.</summary>
    internal void Reset()
    {
        _binocularsView.Reset();
        _sightZoom.Reset();
        _dragunovScope.Reset();
        _stepped.Reset();
        _steppedWeapon = null;
    }

    /// <summary>Ticks the optics and writes the zoom they answer into both of the view's FOV tangents.</summary>
    /// <param name="weapons">The weapon machine, or <see langword="null"/> before the player has one.</param>
    /// <param name="view">The first-person rig.</param>
    /// <param name="input">The player's input state this tick.</param>
    /// <param name="modernAim">Whether the Dragunov uses discrete magnification stops.</param>
    internal void Tick(PlayerWeapons? weapons, HumanView view, PlayerInputState input, bool modernAim)
    {
        // Two machines share the alternate-fire action and the weapon in hand picks which one
        // answers: the MP5's toggled sight, or the Dragunov's held scope. The idle one is still
        // ticked with the current weapon so its own weapon-change reset fires; its answer is a
        // default frame and is discarded.
        WeaponType? heldWeapon = weapons?.InHand?.Weapon;
        bool ready = weapons?.IsWeaponReady ?? true;
        bool dragunov = heldWeapon is not null
            && string.Equals(heldWeapon.Weapon.TypeName, DragunovScope.TaskType, StringComparison.Ordinal);

        WeaponType? steppedWeapon = modernAim && dragunov && heldWeapon!.Weapon.Values.Count > 0 ? heldWeapon : null;
        if (!ReferenceEquals(_steppedWeapon, steppedWeapon))
        {
            _stepped.Reset();
            _dragunovScope.Reset();
            _steppedWeapon = steppedWeapon;
            if (steppedWeapon is not null)
            {
                _fullZoom = DragunovScope.FullZoom(steppedWeapon.Weapon.Values[0]);
            }
        }

        SightZoomFrame zoom;
        if (steppedWeapon is not null)
        {
            _sightZoom.Reset();
            zoom = _stepped.Tick(input, ready, _fullZoom);
        }
        else if (dragunov)
        {
            _ = _sightZoom.Tick(heldWeapon, false, view.TanX, view.ViewModelTanX);
            zoom = _dragunovScope.Tick(
                heldWeapon,
                input.Current.IsSet(PlayerInputSlot.AlternateFire),
                input.Previous.IsSet(PlayerInputSlot.AlternateFire),
                input.Current.IsSet(PlayerInputSlot.ZoomIn),
                input.Current.IsSet(PlayerInputSlot.ZoomOut),
                view.TanX,
                view.ViewModelTanX,
                ready);
        }
        else
        {
            _ = _dragunovScope.Tick(heldWeapon, false, false, false, false, view.TanX, view.ViewModelTanX);
            bool binocular = heldWeapon?.Category == WeaponCategory.Binocular;
            if (!binocular && _binocularsView.HasOpticsState)
            {
                // Binoculars are not ticked once the weapon swap has selected another weapon.
                // Clear their latch and restore the camera before MP5/other sight zoom is applied.
                _binocularsView.Reset();
                view.TanX = HumanView.DefaultTanX;
                view.ViewModelTanX = HumanView.DefaultViewModelTanX;
            }

            zoom = binocular
                ? _binocularsView.Tick(
                    heldWeapon,
                    weapons?.ConsumeBinocularToggle() == true,
                    input.IsSet(PlayerInputSlot.ZoomIn),
                    input.IsSet(PlayerInputSlot.ZoomOut),
                    view.TanX,
                    view.ViewModelTanX,
                    input.Current.IsSet(PlayerInputSlot.AlternateFire),
                    input.Previous.IsSet(PlayerInputSlot.AlternateFire))
                : _sightZoom.Tick(
                    heldWeapon,
                    input.IsRisingEdge(PlayerInputSlot.AlternateFire),
                    view.TanX,
                    view.ViewModelTanX,
                    ready);
        }

        view.TanX = zoom.TanX;
        view.ViewModelTanX = zoom.ViewModelTanX;
    }
}
