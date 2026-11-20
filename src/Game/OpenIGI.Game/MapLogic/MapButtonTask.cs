using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.MapLogic;

/// <summary>How a <see cref="MapButtonTask"/> is pressed.</summary>
[Flags]
public enum MapPress
{
    /// <summary>By a body looking at it and pressing the use key.</summary>
    UseKey = 1,

    /// <summary>By a body walking into it.</summary>
    Touch = 2,
}

/// <summary>
/// Something a body presses: by the use key, looking at it within reach, or by walking into it. Pressed, it sends
/// <c>OnPressed</c> and <c>OnTrigger</c>, moves its model by <c>Travel</c>, and is ready again after <c>Wait</c> seconds (never
/// again for a wait below nought). One that toggles stays in until pressed again, and sends <c>OnUnpressed</c> as it comes out.
/// </summary>
/// <remarks>Inputs of its own: <c>Lock</c>, <c>Unlock</c>, and <c>Press</c> or <c>Use</c>, which press it as a body would.</remarks>
public sealed class MapButtonTask : MapTask
{
    // How far a body reaches to press a button, in metres.
    private const double ReachMetres = 1.6;

    private long _readyAt;
    private bool _in;
    private bool _locked;
    private double _travelPhase;
    private bool _wasTouched;

    /// <summary>Gets how long it takes to be ready again, in seconds; below nought, it is pressed once.</summary>
    public float Wait => Real("Wait", 1f);

    /// <summary>Gets a value indicating whether it stays in until pressed again.</summary>
    public bool Toggles => Flag("Toggle");

    /// <summary>Gets how it is pressed.</summary>
    public MapPress PressedBy => Whole("Pressed by") is int value and > 0 ? (MapPress)value : MapPress.UseKey;

    /// <summary>Gets how far its model moves in as it is pressed, in level units.</summary>
    public Vector3d Travel => Triple("Travel");

    /// <summary>Gets how fast its model moves, in level units a second.</summary>
    public float TravelSpeed => Math.Max(0.001f, Real("Travel speed", 40f));

    /// <summary>Gets a value indicating whether it is in now.</summary>
    public bool IsIn => _in;

    /// <summary>Gets a value indicating whether it is locked now.</summary>
    public bool IsLocked => _locked;

    /// <inheritdoc/>
    public override void Start()
    {
        base.Start();
        _readyAt = 0;
        _in = false;
        _locked = Flag("Locked");
        _travelPhase = 0;
        _wasTouched = false;
    }

    /// <inheritdoc/>
    protected override void Advance(MapLogicLevel logic)
    {
        int presser = -1;
        bool touched = false;
        double reach = ReachMetres * logic.World.UnitsPerMetre;
        foreach (MapBody body in logic.World.Bodies)
        {
            if ((PressedBy & MapPress.Touch) != 0 && Volume.Touches(Position, body.Feet, body.Height, body.Radius))
            {
                touched = true;
                presser = presser < 0 && !_wasTouched ? body.Id : presser;
            }

            if ((PressedBy & MapPress.UseKey) != 0 && body.IsUsing && Volume.Hit(Position, body.Eye, body.Look, reach) is not null)
            {
                presser = presser < 0 ? body.Id : presser;
            }
        }

        _wasTouched = touched;
        if (presser >= 0)
        {
            Press(logic, presser);
        }

        // Out again once it is ready, unless it toggles.
        if (_in && !Toggles && Wait >= 0 && logic.Now >= _readyAt)
        {
            _in = false;
        }

        StepTravel(logic);
    }

    /// <inheritdoc/>
    protected override bool OnInput(string input, string parameter, int activator)
    {
        switch (input.ToLowerInvariant())
        {
            case "lock":
                _locked = true;
                return true;
            case "unlock":
                _locked = false;
                return true;
            case "press":
            case "use":
                if (Logic is { } logic)
                {
                    Press(logic, activator);
                }

                return true;
            default:
                return false;
        }
    }

    private void Press(MapLogicLevel logic, int body)
    {
        if (_locked || !IsEnabled || logic.Now < _readyAt)
        {
            return;
        }

        if (Toggles && _in)
        {
            _in = false;
            Fire("OnUnpressed", body);
        }
        else
        {
            _in = true;
            Fire("OnPressed", body);
            Fire(MapOutput.OnTrigger, body);
        }

        _readyAt = Wait < 0 ? long.MaxValue : logic.Now + (long)Math.Round(Math.Max(Wait, 0.1f) * 1000.0);
    }

    // Its model slides in by its travel as it is pressed and out as it is let go.
    private void StepTravel(MapLogicLevel logic)
    {
        double length = Travel.Length;
        if (length <= 0)
        {
            return;
        }

        double target = _in ? 1 : 0;
        if (_travelPhase == target)
        {
            return;
        }

        double step = TravelSpeed * logic.DeltaSeconds / length;
        _travelPhase = target > _travelPhase ? Math.Min(target, _travelPhase + step) : Math.Max(target, _travelPhase - step);
        logic.Place(this, Position + (Travel * _travelPhase), Orientation);
    }
}
