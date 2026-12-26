using OpenIGI.Core.Numerics;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Igi1.World;

/// <summary>Resample feet at fixed ages, independent of how many frames were drawn between ticks.</summary>
internal sealed class GrassTrail
{
    private readonly (int Tick, Vector3d Feet)[] _history = new (int, Vector3d)[128];
    private int _head;
    private int _count;
    private int _rate;

    internal GrassMotion Sample(Vector3d? feet, Vector3d camera, int tick, int rate, float blend)
    {
        double now = tick - 1.0 + blend;
        float phase = (float)((now * 1.35 / rate) % Math.Tau);
        if (feet is not { } position)
        {
            _count = 0;
            var absent = new Vector3f(0, 0, -1000);
            return new GrassMotion(absent, absent, absent, phase);
        }

        var last = _history[_head];
        double elapsed = (tick - last.Tick) / (double)rate;
        // Never sweep a path across a teleport, a time reset or a long gap indoors.
        if (rate != _rate || elapsed < 0 || elapsed > 0.25 || (position - last.Feet).Length > 0.45 + (12 * elapsed))
        {
            _count = 0;
        }

        _rate = rate;
        if (_count == 0 || tick != last.Tick)
        {
            _head = (_head + 1) % _history.Length;
            _count = Math.Min(_history.Length, _count + 1);
        }

        _history[_head] = (tick, position);
        return new GrassMotion(At(now), At(now - (rate * 0.18)), At(now - (rate * 0.56)), phase);

        Vector3f At(double time)
        {
            var newer = _history[_head];
            for (int i = 1; i < _count; ++i)
            {
                var older = _history[(_head + _history.Length - i) % _history.Length];
                if (time >= older.Tick)
                {
                    double weight = (time - older.Tick) / (newer.Tick - older.Tick);
                    return ((older.Feet - camera) + ((newer.Feet - older.Feet) * weight)).ToVector3f();
                }

                newer = older;
            }

            return (newer.Feet - camera).ToVector3f();
        }
    }
}
