using System.Buffers.Binary;
using System.Security.Cryptography;
using OpenIGI.Core.Numerics;

namespace OpenIGI.Presentation.Igi1.World;

// The optional BLT1 companion identifies contiguous groups in the existing static
// model. A different mesh (even from another override layer) keeps its static belt.
internal readonly record struct BeltRanges(int Start, int Round, int Link, int BoxStart, int BoxEnd)
{
    internal int End => Start + (MinimiBelt.Count * Round) + ((MinimiBelt.Count - 1) * Link);

    internal static BeltRanges? Read(ReadOnlySpan<byte> data, ReadOnlySpan<byte> mesh, int bodyCount, int boxCount)
    {
        if (data.Length != 56 || !data[..4].SequenceEqual("BLT1"u8)
            || !data[4..36].SequenceEqual(SHA256.HashData(mesh)))
        {
            return null;
        }

        Span<int> fields = stackalloc int[5];
        for (int i = 0; i < fields.Length; i++)
        {
            int value = BinaryPrimitives.ReadInt32LittleEndian(data[(36 + (i * 4))..]);
            if (value is < 3 or > 600000 || value % 3 != 0)
            {
                return null;
            }

            fields[i] = value;
        }

        BeltRanges ranges = new(fields[0], fields[1], fields[2], fields[3], fields[4]);
        return ranges.End <= bodyCount && ranges.BoxStart < ranges.BoxEnd && ranges.BoxEnd <= boxCount ? ranges : null;
    }
}

// Positions are in the primary attachment's local metres. The chain is integrated
// independently of the feed phase so a shot never resets the swinging links.
internal sealed class MinimiBelt(BeltRanges ranges)
{
    internal const int Count = 9;
    internal const string Body = "107_01_1";
    internal const string Box = "107_03_1";
    private const float Step = 1f / 180f;
    private const float Pitch = 0.0122f;
    private static readonly Vector3f[] Rest =
    [
        new(-.019f, .1425f, .038f), new(-.031f, .1425f, .037f), new(-.042f, .1425f, .032f),
        new(-.050f, .1425f, .022f), new(-.053f, .1425f, .010f), new(-.052f, .1425f, -.002f),
        new(-.047f, .1425f, -.013f), new(-.042f, .1425f, -.024f), new(-.041f, .1425f, -.035f),
    ];
    private readonly Vector3f[] _points = new Vector3f[Count];
    private readonly Vector3f[] _previous = new Vector3f[Count];
    private double _time = double.NaN;
    private double _shotTime = double.NegativeInfinity;
    private int _sequence;
    private Vector3f _anchor;
    private float _slack;
    private bool _loose;
    private bool _swapped;
    private float _remainder;
    private float _phase;
    private Vector3f _forward;

    internal BeltRanges Ranges => ranges;
    internal int Visible { get; private set; }
    internal bool Detached => _loose;
    internal bool BoxLoaded { get; private set; }

    internal void Advance(double time, int sequence, int rounds, bool reloading, Vector3f boxOrigin,
        Matrix3f boxRotation, Vector3f gravity, int reserve = 0)
    {
        // The box outlet moves with bone 52, including the tilt just before it drops.
        Matrix3f boxToGun = boxRotation.Transposed();
        Vector3f anchor = boxOrigin + boxToGun.Transform(new Vector3f(-.041f, 0, .0765f));
        _forward = boxToGun.Transform(Vector3f.UnitY);
        float distance = Vector3f.Distance(anchor, Rest[^1]);
        double elapsed = time - _time;
        if (!(elapsed is >= 0 and <= .25))
        {
            Rest.CopyTo(_points, 0);
            Rest.CopyTo(_previous, 0);
            _sequence = sequence;
            _shotTime = double.NegativeInfinity;
            _remainder = _slack = 0f;
            _swapped = _loose = false;
            _anchor = anchor;
            elapsed = 0;
        }

        _time = time;
        if (sequence != _sequence)
        {
            _sequence = sequence;
            _shotTime = time;
            for (int i = 1; i < Count - 1; i++)
            {
                // Impulse travels out of the tray. Verlet velocity is position minus previous.
                _previous[i] -= new Vector3f(-.26f, -.096f, .23f) * (Step * (1f - (i / (float)Count)));
            }
        }

        if (!reloading)
        {
            _swapped = _loose = false;
        }
        else if (distance > .15f)
        {
            _swapped = _loose = true;
        }
        else if (_swapped)
        {
            _loose = distance > .036f;
        }
        else if (distance > .012f)
        {
            _loose = true;
        }

        // A fresh box arrives before the weapon state commits its ammo transfer.
        int available = Math.Max(0, rounds) + (_swapped ? Math.Clamp(reserve, 0, Count + 1) : 0);
        BoxLoaded = available > Count;
        float age = (float)(time - _shotTime);
        _phase = Math.Clamp(1f - (age / .066f), 0f, 1f);
        Visible = Math.Min(Count, available) + (_phase > 0 ? 1 : 0);

        _remainder += (float)elapsed;
        while (_remainder >= Step)
        {
            _remainder -= Step;
            float blend = elapsed > 0 ? Math.Clamp(1f - (_remainder / (float)elapsed), 0f, 1f) : 1f;
            Integrate(Vector3f.Lerp(_anchor, anchor, blend), boxRotation, gravity);
        }

        _anchor = anchor;
    }

    private void Integrate(Vector3f anchor, Matrix3f boxRotation, Vector3f gravity)
    {
        _slack = Math.Clamp(_slack + (Step * (_loose ? 14f : -3.1f)), 0f, 1f);
        Vector3f delta = anchor - Rest[^1];
        Vector3f up = boxRotation.Transposed().Transform(Vector3f.UnitZ);
        Vector3f left = boxRotation.Transposed().Transform(-Vector3f.UnitX);
        for (int i = 0; i < Count - 1; i++)
        {
            Vector3f p = _points[i];
            Vector3f velocity = (p - _previous[i]) * (.91f + (.027f * _slack));
            _previous[i] = p;
            float fraction = i / (float)(Count - 1);
            Vector3f guide = Rest[i] + (delta * fraction);
            // The first link clears the side of the feed lips before falling.
            Vector3f spring = ((guide - p) * (1300f * (1f - _slack)))
                + (left * (_slack * (1f - _slack) * 42f));
            if (_swapped)
            {
                // The returning clip presents the leading end before the box locks.
                Vector3f raised = anchor + (left * (.012f * (1 - fraction))) + (up * (.092f * (1 - fraction)));
                spring += (raised - p) * (1450f * _slack);
            }
            else if (_loose)
            {
                // The feed pawl releases to the outside of the box.
                spring += left * (14f * (1f - fraction));
            }
            _points[i] = p + velocity + ((gravity + spring) * (Step * Step));
        }

        _points[^1] = anchor;
        for (int pass = 0; pass < 14; pass++)
        {
            if (_slack > 0)
            {
                SeparateRounds(anchor, left);
            }

            for (int i = Count - 2; i >= 0; i--)
            {
                // Limit the bend of two successive links. A loose belt must roll over
                // the lip of the box rather than folding cartridges through each other.
                if (i + 2 < Count)
                {
                    Vector3f bend = _points[i] - _points[i + 2];
                    const float MinimumSpan = Pitch * 1.74f;
                    if (bend.LengthSquared < MinimumSpan * MinimumSpan)
                    {
                        Vector3f push = (bend.NormalizedOr(left) * MinimumSpan) - bend;
                        _points[i] += push * (i == Count - 3 ? 1f : .5f);
                        if (i != Count - 3)
                        {
                            _points[i + 2] -= push * .5f;
                        }
                    }
                }

                Vector3f span = _points[i] - _points[i + 1];
                Vector3f correction = span - (span.NormalizedOr(-Vector3f.UnitX) * Pitch);
                float share = i == Count - 2 ? 1f : .5f;
                _points[i] -= correction * share;
                _points[i + 1] += correction * (1f - share);

                // Keep the loose end outside the receiver and above the lid until
                // it clears the outer edge. The box can then swing under the gun.
                if (_slack > 0)
                {
                    Vector3f relative = _points[i] - anchor;
                    float height = Vector3f.Dot(relative, up);
                    if (height < .005f && Vector3f.Dot(relative, left) < .031f)
                    {
                        _points[i] += up * (.005f - height);
                    }
                }

                if (_points[i].Z > -.048f && _points[i].X > -.030f && (i > 0 || _slack > .2f))
                {
                    _points[i] = new Vector3f(-.030f, _points[i].Y, _points[i].Z);
                }
            }

            if (_slack < 1f)
            {
                float thread = 1 - _slack;
                _points[0] = Vector3f.Lerp(_points[0], Rest[0], thread * thread * thread * thread);
            }
        }
    }

    private void SeparateRounds(Vector3f anchor, Vector3f left)
    {
        // The long axes stay parallel in the links. Resolve contact in their
        // cross-section, including non-neighbours when the free end curls back.
        const float Diameter = .0112f;
        Vector3f axis = Vector3f.Lerp(Vector3f.UnitY, _forward, _slack).NormalizedOr(Vector3f.UnitY);
        for (int i = 0; i < Count - 1; i++)
        {
            _points[i] -= axis * (Vector3f.Dot(_points[i] - anchor, axis) * _slack);
            for (int j = i + 3; j < Count; j++)
            {
                Vector3f gap = _points[i] - _points[j];
                gap -= axis * Vector3f.Dot(gap, axis);
                if (gap.LengthSquared < Diameter * Diameter)
                {
                    Vector3f push = (gap.NormalizedOr(left) * Diameter) - gap;
                    _points[i] += push * (j == Count - 1 ? 1f : .5f);
                    if (j != Count - 1)
                    {
                        _points[j] -= push * .5f;
                    }
                }
            }
        }
    }

    internal Matrix4f RoundPose(int index)
    {
        // Tilt the rounds with the box on release, without spinning their heads as the chain folds.
        Vector3f forward = Vector3f.Lerp(Vector3f.UnitY, _forward, _slack);
        Vector3f right = Vector3f.Cross(forward, Vector3f.UnitZ).NormalizedOr(Vector3f.UnitX);
        Vector3f up = Vector3f.Cross(right, forward).NormalizedOr(Vector3f.UnitZ);
        Matrix3f rotation = Matrix3f.FromRows(right, forward.NormalizedOr(Vector3f.UnitY), up).Transposed();
        return Matrix4f.CreateRigid(rotation, Position(index) - rotation.Transposed().Transform(Rest[0]));
    }

    internal Matrix4f LinkPose(int index)
    {
        Vector3f a = Position(index);
        Vector3f b = Position(index + 1);
        Vector3f original = Rest[1] - Rest[0];
        Matrix3f from = Basis(original, Vector3f.UnitY);
        Matrix3f to = Basis(b - a, Vector3f.Lerp(Vector3f.UnitY, _forward, _slack));
        Matrix3f rotation = to.Transposed() * from;
        Vector3f pivot = (Rest[0] + Rest[1]) * .5f;
        return Matrix4f.CreateRigid(rotation, ((a + b) * .5f) - rotation.Transposed().Transform(pivot));
    }

    private static Matrix3f Basis(Vector3f span, Vector3f forward)
    {
        Vector3f x = span.NormalizedOr(-Vector3f.UnitX);
        Vector3f z = Vector3f.Cross(x, forward).NormalizedOr(Vector3f.UnitZ);
        return Matrix3f.FromRows(x, Vector3f.Cross(z, x), z);
    }

    internal Vector3f Position(int index)
    {
        // A short remnant has already left the box when the feed opens. Slide
        // it down the free chain as the old box comes away, and reverse on insertion.
        float sample = index - (_phase > 0 ? 1f - _phase : 0f) + (_slack * Math.Max(0, Count - Visible));
        int i = (int)MathF.Floor(sample);
        if (i < 0)
        {
            return _points[0] - (Vector3f.UnitX * (Pitch * sample));
        }

        if (i >= Count - 1)
        {
            return _points[^1] - (Vector3f.UnitZ * (Pitch * (sample - (Count - 1))));
        }

        return Vector3f.Lerp(_points[i], _points[i + 1], sample - i);
    }
}
