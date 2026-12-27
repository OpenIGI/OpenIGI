namespace OpenIGI.Presentation.Igi1;

/// <summary>One gun's rendered-frame clock for its attached flames (0x4778E0).</summary>
/// <remarks>
/// A round advances the gun's serial even when a second simulation tick runs before the next
/// picture. Observe it once per picture, including while culled. Only a visible attachment
/// starts the alternating sequence. Multiple views of the same frame see the same phase.
/// </remarks>
internal sealed class GunFlame
{
    private int _sequence;
    private ulong? _lastShot;
    private ulong? _flashStart;

    public void Observe(ulong frame, int sequence)
    {
        if (sequence == _sequence)
        {
            return;
        }

        // If a whole eligible window passed without a draw, the old burst is over.
        if (_lastShot is { } last && frame - last > 2)
        {
            _flashStart = null;
        }

        _sequence = sequence;
        _lastShot = frame;
    }

    public bool Visible(ulong frame)
    {
        if (_lastShot is not { } last || frame - last > 1)
        {
            _flashStart = null;
            return false;
        }

        _flashStart ??= frame;
        return ((frame - _flashStart.Value) & 1) == 0;
    }
}
