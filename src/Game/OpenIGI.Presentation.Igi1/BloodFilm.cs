using OpenIGI.Core.Graphics;

namespace OpenIGI.Presentation.Igi1;

// A thin viscous film on a height field. Each cell stores millimetres of liquid,
// including the film retained by the surface. The source is measured in ml.
internal sealed class BloodFilm
{
    internal const int Side = 49;
    internal const int Centre = Side * Side / 2;
    internal const int TextureSize = 128;
    internal const float Spacing = 0.025f;
    private const float MlPerMillimetre = Spacing * Spacing * 1000;
    private readonly float[] _bed = new float[Side * Side];
    private readonly float[] _depth = new float[Side * Side];
    private readonly float[] _delta = new float[Side * Side];
    private readonly List<(int Cell, float Remaining, int Delay)> _sources = [];
    private int _ticks;
    internal int Revision { get; private set; }
    internal float SuppliedMl { get; private set; }
    internal float DepositedMl => _depth.Sum() * MlPerMillimetre;
    internal float Depth(int index) => _depth[index];

    internal BloodFilm() => Array.Fill(_bed, float.NaN);

    internal void SetFloor(int i, float metres) => _bed[i] = metres * 1000;

    internal bool Feed(int cell, float ml, int delay = 0)
    {
        if (!float.IsFinite(_bed[cell]))
        {
            return false;
        }

        ml = Math.Min(ml, 450 - SuppliedMl);
        if (ml > 0)
        {
            SuppliedMl += ml;
            _sources.Add((cell, ml, delay));
            _ticks = 240;
        }

        return true;
    }

    internal void Tick()
    {
        if (_ticks == 0)
        {
            return;
        }

        _ticks--;
        for (int i = _sources.Count - 1; i >= 0; i--)
        {
            var (cell, remaining, delay) = _sources[i];
            if (delay > 0)
            {
                _sources[i] = (cell, remaining, delay - 1);
                continue;
            }


            float ml = remaining < 0.02f || _ticks == 0 ? remaining : remaining * 0.044f;
            _depth[cell] += ml / MlPerMillimetre;
            if (ml >= remaining)
            {
                _sources.RemoveAt(i);
            }
            else
            {
                _sources[i] = (cell, remaining - ml, 0);
            }
        }

        // Three conservative flux steps per 30 Hz game tick. Transfer from the
        // same snapshot in every direction so scan order cannot bias the flow.
        for (int step = 0; step < 3; step++)
        {
            for (int i = 0; i < _depth.Length; i++)
            {
                float h = _depth[i];
                if (h <= 0.14f)
                {
                    continue;
                }

                // Lubrication approximation: g h^3 / (3 nu) times dt / dx^2.
                // Convert h from mm to metres. Limit the outgoing fraction for
                // a deep source and retain the last thin coating on rough ground.
                const float nu = 4e-6f;
                const float mobility = 9.81e-9f / (3 * nu * 90 * Spacing * Spacing);
                float rate = Math.Min(0.15f, mobility * h * h * h);
                float available = h - 0.14f;
                int x = i % Side;
                if (x > 0)
                {
                    Move(i, i - 1, rate, available);
                }

                if (x + 1 < Side)
                {
                    Move(i, i + 1, rate, available);
                }

                if (i >= Side)
                {
                    Row(i, i - Side, x, rate, available);
                }

                if (i < _depth.Length - Side)
                {
                    Row(i, i + Side, x, rate, available);
                }
            }

            for (int i = 0; i < _depth.Length; i++)
            {
                _depth[i] += _delta[i];
                _delta[i] = 0;
            }
        }

        Revision++;
    }

    private void Row(int i, int j, int x, float rate, float available)
    {
        Move(i, j, rate, available);
        if (x > 0 && float.IsFinite(_bed[j]) && float.IsFinite(_bed[i - 1]))
        {
            Move(i, j - 1, rate * 0.5f, available);
        }

        if (x + 1 < Side && float.IsFinite(_bed[j]) && float.IsFinite(_bed[i + 1]))
        {
            Move(i, j + 1, rate * 0.5f, available);
        }
    }

    private void Move(int i, int j, float rate, float available)
    {
        float head = (_bed[i] - _bed[j]) + (_depth[i] - _depth[j]);
        if (head > 0) // also rejects missing floor (NaN)
        {
            float transfer = Math.Min(head, available) * rate;
            _delta[i] -= transfer;
            _delta[j] += transfer;
        }
    }

    // Sample depth at the texture resolution. A little sub-cell variation
    // breaks up the contact line without changing the amount in the solver.
    internal void Paint(Span<Bgra32> pixels)
    {
        pixels.Clear();
        for (int y = 1; y < TextureSize - 1; y++)
        {
            for (int x = 1; x < TextureSize - 1; x++)
            {
                float u = x * (Side - 1f) / (TextureSize - 1);
                float v = y * (Side - 1f) / (TextureSize - 1);
                int i = ((int)v * Side) + (int)u;
                float top = float.Lerp(_depth[i], _depth[i + 1], u % 1);
                float bottom = float.Lerp(_depth[i + Side], _depth[i + Side + 1], u % 1);
                float h = float.Lerp(top, bottom, v % 1);
                if (h > 0.005f)
                {
                    pixels[(y * TextureSize) + x] = BloodStains.Film(h, bottom - top, x, y);
                }
            }
        }
    }
}
