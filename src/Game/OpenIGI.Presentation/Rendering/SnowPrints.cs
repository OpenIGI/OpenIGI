using OpenIGI.Core.Numerics;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Rendering;

/// <summary>
/// The tracks pressed into the lying snow: boots, bodies and wheels, laid into the height map the snow is
/// shaded through, remembered across the level, and filled in again by the falling snow.
/// </summary>
/// <remarks>
/// <para>
/// <b>Nothing is drawn here.</b> The map is handed to the device, and the shading reads it wherever the snow
/// cover lies -- looking down into each print, lighting its walls and letting the sun throw a shadow into it.
/// The prints are part of the one snow surface the whole level is shaded with, so there is no patch round the
/// player and no edge to see.
/// </para>
/// <para>
/// <b>A print is kept where it was made.</b> Every press is remembered by where it is in the world, so when the
/// map's window has moved on and comes back -- the player walking back along their own trail -- the prints are
/// laid into it again. A print fades with the snow that fills it; only one that has filled in is forgotten.
/// </para>
/// <para>
/// <b>The snow a shape displaces does not vanish:</b> some of it is pushed out to the side and raised into a
/// low rim. That rim is what makes a print in snow read as a print rather than a dark smudge -- the light
/// catches its lip on one side and the hollow throws a shadow on the other.
/// </para>
/// </remarks>
public sealed class SnowPrints : IFootprintSink
{
    /// <summary>The most presses remembered at once; past it the oldest, the most filled in, go.</summary>
    public const int MaximumMarks = 16384;

    /// <summary>The deepest a print goes, in metres, where the snow is only shaded and not built.</summary>
    /// <remarks>As deep as the shading can look into a print from any angle; the built snow goes to the ground.</remarks>
    public const float ShadedDeepestMetres = 0.12f;

    /// <summary>How much of the snow a press packs down rather than pushes aside: the floor of a print is not bare ground.</summary>
    public const float PackedShare = 0.85f;

    // A leg dragged through snow deeper than this ploughs a trench between the steps, not a hole a step: as wide
    // as two legs and the swing between them, a U with its floor most of the way down, and the snow it shoves out
    // heaped in a lumpy bank half its depth high along both sides.
    private const float WadeFromMetres = 0.12f;
    private const float WadeHalfWidth = 0.3f;
    private const float WadeBankWidth = 0.45f;

    // How much of a trench's half-width its sloping side takes, the rest its floor.
    private const float TrenchWallShare = 0.85f;

    // How far a trench's edge wanders either side of its line, and over what length it wanders, in metres.
    private const double RaggedMetres = 0.05;
    private const double RaggedLengthMetres = 0.3;

    /// <summary>How often the falling snow is let into the prints, a second.</summary>
    public const float SettlesPerSecond = 4f;

    // A boot's hole is wider and longer than the sole: the foot goes in at an angle and comes out dragging.
    private const float BootHalfLength = 0.16f;

    // How much of the snow's depth a boot packs down, of what can be packed at all: a step in snow a hand deep leaves
    // a soft dent with snow still under the sole. Pressed the whole way, each print was a steep pit to the ground,
    // narrower than the surface can hold smoothly.
    private const float BootShare = 0.6f;
    private const float BootHalfWidth = 0.065f;
    private const float BodyHalfLength = 0.85f;
    private const float BodyHalfWidth = 0.24f;

    // A press made again this close to one already kept is that one, pressed again.
    private const double SameMarkMetres = 0.02;

    // A mark this shallow has filled in and is forgotten.
    private const float FilledMetres = 0.002f;

    private readonly SnowPrintField _field = new();
    private readonly SnowFootprints _footprints = new();
    private readonly List<(int LowX, int LowY, int HighX, int HighY)> _exposed = [];
    private readonly Mark[] _marks = new Mark[MaximumMarks];
    private int _markCount;
    private float _sinceSettle;

    /// <summary>Gets or sets whether tracks are being pressed and kept.</summary>
    public bool Enabled { get; set; }

    /// <summary>Gets or sets how deep the snow lies, in metres; a print goes no deeper.</summary>
    public float DepthMetres { get; set; }

    /// <summary>Gets or sets the deepest a print goes, in metres.</summary>
    /// <remarks>
    /// <see cref="ShadedDeepestMetres"/> while the snow is only shaded; the full depth of the snow, less what a press
    /// packs, once the snow is built as a surface of its own and a print can be a hole a leg goes into.
    /// </remarks>
    public float DeepestMetres { get; set; } = ShadedDeepestMetres;

    /// <summary>Gets or sets the share of a print the falling snow fills back in a second.</summary>
    public float RefillPerSecond { get; set; }

    /// <summary>Gets the height map the shading reads.</summary>
    public SnowPrintField Field => _field;

    /// <summary>Gets the stride tracker that turns where everyone is into the prints they leave.</summary>
    public SnowFootprints Footprints => _footprints;

    /// <summary>Gets how many presses are remembered.</summary>
    public int Marks => _markCount;

    /// <summary>Gets whether there is anything for the shading to read.</summary>
    public bool IsActive => Enabled && _field.IsPlaced && DepthMetres > 0.002f;

    /// <summary>Keeps the map under the eye and lets the falling snow into the prints.</summary>
    /// <param name="eyeMetres">The eye, in world metres.</param>
    /// <param name="seconds">How long since the last update.</param>
    public void Update(Vector3d eyeMetres, float seconds)
    {
        if (!Enabled)
        {
            return;
        }

        if (_field.Centre(eyeMetres.X, eyeMetres.Y, eyeMetres.Z, _exposed))
        {
            foreach ((int lowX, int lowY, int highX, int highY) in _exposed)
            {
                Restamp(lowX, lowY, highX, highY);
            }
        }

        _sinceSettle += Math.Clamp(seconds, 0f, 0.5f);
        if (_sinceSettle >= 1f / SettlesPerSecond)
        {
            Settle(_sinceSettle);
            _sinceSettle = 0f;
        }
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Nothing where the snow is deep enough to wade: there the legs plough one trench (<see cref="Wade"/>) and a
    /// boot pressed into its floor besides would be a narrow pit sunk below it.
    /// </remarks>
    public void Boot(Vector3d atMetres, float heading)
    {
        if (DepthMetres >= WadeFromMetres)
        {
            return;
        }

        Press(new Mark(atMetres.X, atMetres.Y, atMetres.Z, heading, BootHalfLength, BootHalfWidth, PrintDepth(BootShare), 0.07f, Shape.Boot));
    }

    /// <inheritdoc/>
    public void Body(Vector3d atMetres, float heading) =>
        Press(new Mark(atMetres.X, atMetres.Y, atMetres.Z, heading, BodyHalfLength, BodyHalfWidth, PrintDepth(0.7f), 0.12f, Shape.Capsule));

    /// <inheritdoc/>
    public void Roll(Vector3d fromMetres, Vector3d toMetres, float halfWidth)
    {
        double dx = toMetres.X - fromMetres.X;
        double dy = toMetres.Y - fromMetres.Y;
        float half = (float)(Math.Sqrt((dx * dx) + (dy * dy)) * 0.5);
        Press(new Mark(
            (fromMetres.X + toMetres.X) * 0.5,
            (fromMetres.Y + toMetres.Y) * 0.5,
            toMetres.Z,
            MathF.Atan2((float)dy, (float)dx),
            half + halfWidth,
            halfWidth,
            PrintDepth(0.85f),
            0.1f,
            Shape.Box));
    }

    /// <summary>A body wading through deep snow from one place to the next: the trench its legs plough between steps.</summary>
    /// <param name="fromMetres">Where it was, in world metres, at its feet.</param>
    /// <param name="toMetres">Where it is now.</param>
    /// <remarks>Nothing while the snow is shallower than a shin: there each step is its own print.</remarks>
    public void Wade(Vector3d fromMetres, Vector3d toMetres)
    {
        if (DepthMetres < WadeFromMetres)
        {
            return;
        }

        double dx = toMetres.X - fromMetres.X;
        double dy = toMetres.Y - fromMetres.Y;
        float half = (float)(Math.Sqrt((dx * dx) + (dy * dy)) * 0.5);
        Press(new Mark(
            (fromMetres.X + toMetres.X) * 0.5,
            (fromMetres.Y + toMetres.Y) * 0.5,
            toMetres.Z,
            MathF.Atan2((float)dy, (float)dx),
            half + WadeHalfWidth,
            WadeHalfWidth,
            PrintDepth(0.85f),
            WadeBankWidth,
            Shape.Trench));
    }

    /// <summary>Forgets every track, as changing level does.</summary>
    public void Clear()
    {
        _field.Clear();
        _footprints.Clear();
        _markCount = 0;
        _sinceSettle = 0f;
    }

    // How deep a press of a given share goes into the snow lying now.
    private float PrintDepth(float share) => MathF.Min(MathF.Max(DepthMetres, 0f) * PackedShare, DeepestMetres) * share;

    private void Press(in Mark mark)
    {
        if (!Enabled || !(mark.Depth > FilledMetres))
        {
            return;
        }

        Remember(mark);
        Stamp(mark);
    }

    // Lets the falling snow into every print by the share it fills in the time given.
    private void Settle(float seconds)
    {
        float keep = 1f - Math.Clamp(seconds * RefillPerSecond, 0f, 1f);
        if (keep >= 1f)
        {
            return;
        }

        _field.Settle(keep);

        int kept = 0;
        for (int i = 0; i < _markCount; i++)
        {
            Mark mark = _marks[i];
            float depth = mark.Depth * keep;
            if (depth >= FilledMetres)
            {
                _marks[kept++] = mark with { Depth = depth };
            }
        }

        _markCount = kept;
    }

    // Keeps a press, unless it is one already kept made again; past the limit the oldest goes.
    private void Remember(in Mark mark)
    {
        for (int i = _markCount - 1; i >= Math.Max(0, _markCount - 64); i--)
        {
            Mark kept = _marks[i];
            if (Math.Abs(kept.X - mark.X) < SameMarkMetres
                && Math.Abs(kept.Y - mark.Y) < SameMarkMetres
                && kept.HalfLength == mark.HalfLength
                && kept.HalfWidth == mark.HalfWidth)
            {
                _marks[i] = kept with { Depth = MathF.Max(kept.Depth, mark.Depth), Heading = mark.Heading };
                return;
            }
        }

        if (_markCount == _marks.Length)
        {
            Array.Copy(_marks, 1, _marks, 0, _marks.Length - 1);
            _markCount--;
        }

        _marks[_markCount++] = mark;
    }

    // Lays the remembered presses that reach into a block of world cells that has just come into the window.
    private void Restamp(int lowX, int lowY, int highX, int highY)
    {
        double left = lowX * (double)SnowPrintField.CellMetres;
        double right = (highX + 1) * (double)SnowPrintField.CellMetres;
        double bottom = lowY * (double)SnowPrintField.CellMetres;
        double top = (highY + 1) * (double)SnowPrintField.CellMetres;
        for (int i = 0; i < _markCount; i++)
        {
            Mark m = _marks[i];
            double reach = m.HalfLength + m.RimWidth;
            if (m.X + reach >= left && m.X - reach <= right && m.Y + reach >= bottom && m.Y - reach <= top)
            {
                Stamp(m);
            }
        }
    }

    // Lays one press into the cells it covers: pressed down inside, its walls sloping a little, and a low rim of
    // pushed-out snow round it that peaks a third of the way out and falls away to nothing.
    private void Stamp(in Mark m)
    {
        float cell = SnowPrintField.CellMetres;
        float cos = MathF.Cos(m.Heading);
        float sin = MathF.Sin(m.Heading);
        double reach = m.HalfLength + m.RimWidth + cell + RaggedMetres;
        int lowX = SnowPrintField.CellOf(m.X - reach);
        int highX = SnowPrintField.CellOf(m.X + reach);
        int lowY = SnowPrintField.CellOf(m.Y - reach);
        int highY = SnowPrintField.CellOf(m.Y + reach);
        // Snow crumbles in at the edge rather than standing as a cut wall: the press deepens over a couple of cells,
        // and a deep one's wall leans back by half its depth, as loose snow stands.
        float wall = MathF.Min(m.HalfWidth * 0.7f, MathF.Max(cell * 2f, m.Depth * 0.5f));
        bool trench = m.Shape == Shape.Trench;
        if (trench)
        {
            // A trench is a trough, not a cut: its sides slope the whole way down to the middle of its floor.
            wall = m.HalfWidth * TrenchWallShare;
        }

        for (int cy = lowY; cy <= highY; cy++)
        {
            for (int cx = lowX; cx <= highX; cx++)
            {
                if (!_field.Holds(cx, cy))
                {
                    continue;
                }

                float dx = (float)(((cx + 0.5) * cell) - m.X);
                float dy = (float)(((cy + 0.5) * cell) - m.Y);
                float along = (dx * cos) + (dy * sin);
                float across = (-dx * sin) + (dy * cos);
                double wx = (cx + 0.5) * cell;
                double wy = (cy + 0.5) * cell;
                float outside = m.Shape switch
                {
                    Shape.Boot => BootDistance(along, across, m.HalfLength, m.HalfWidth),
                    Shape.Capsule => CapsuleDistance(along, across, m.HalfLength, m.HalfWidth),
                    Shape.Trench => CapsuleDistance(along, across, m.HalfLength, m.HalfWidth)
                        + (float)(((SnowNoise.Layered(wx / RaggedLengthMetres, wy / RaggedLengthMetres) * 2.0) - 1.0) * RaggedMetres),
                    _ => BoxDistance(along, across, m.HalfLength, m.HalfWidth),
                };

                float now = _field.HeightAt(cx, cy);
                if (outside <= 0f)
                {
                    float inner = Math.Clamp(-outside / wall, 0f, 1f);
                    float pressed = -m.Depth * (0.2f + (0.8f * inner * inner * (3f - (2f * inner))));
                    if (trench)
                    {
                        // Trodden, not cut: a rounded floor, lumped by the legs that ploughed it.
                        float lumps = (float)SnowNoise.Layered(wx / 0.18, wy / 0.18);
                        pressed = -m.Depth * (0.08f + (0.92f * inner * inner * (3f - (2f * inner)))) * (0.9f + (0.2f * lumps));
                    }
                    // Deeper than what is there, or into a rim that another print raised.
                    if (pressed < now || now > 0f)
                    {
                        _field.Write(cx, cy, now > 0f ? pressed : MathF.Min(now, pressed), m.Z);
                    }
                }
                else if (outside < m.RimWidth && now >= 0f)
                {
                    // Heaped only on untrodden snow: across a trench's back end it would wall off the trench behind.
                    float t = outside / m.RimWidth;
                    float ridge = MathF.Sin(MathF.PI * MathF.Sqrt(t)) * m.Depth * 0.3f;
                    if (trench)
                    {
                        // Heaped, not ruled: a broad rounded bank that slumps and swells along its length.
                        float swell = (float)SnowNoise.Layered((wx / 0.45) + 31.0, (wy / 0.45) - 17.0);
                        ridge = MathF.Sin(MathF.PI * MathF.Pow(t, 0.75f)) * m.Depth * (0.28f + (0.17f * swell));
                    }

                    if (ridge > now)
                    {
                        _field.Write(cx, cy, ridge, m.Z);
                    }
                }
            }
        }
    }

    // A boot's sole: a rounded heel, a waist, and the broad ball of the foot towards the toe -- toe along +along.
    private static float BootDistance(float along, float across, float halfLength, float halfWidth)
    {
        float heelRadius = halfWidth * 0.8f;
        float heel = Circle(along + halfLength - heelRadius, across, heelRadius);
        float ballRadius = halfWidth;
        float ball = CapsuleDistance(along - (halfLength * 0.35f), across, halfLength * 0.65f, ballRadius);
        float waist = CapsuleDistance(along + (halfLength * 0.25f), across, halfLength * 0.4f, halfWidth * 0.72f);
        // Joined smoothly, so the three parts read as one sole: a hard join left a crease down the floor of the
        // print where the parts met, which the shading drew as a fold.
        float blend = halfWidth * 0.6f;
        return SmoothMin(heel, SmoothMin(ball, waist, blend), blend);

        static float Circle(float x, float y, float r) => MathF.Sqrt((x * x) + (y * y)) - r;
    }

    // The nearer of two distances, rounded over where they meet by up to the given width.
    private static float SmoothMin(float a, float b, float width)
    {
        float h = Math.Clamp(0.5f + (0.5f * (b - a) / width), 0f, 1f);
        return (b * (1f - h)) + (a * h) - (width * h * (1f - h));
    }

    private static float CapsuleDistance(float along, float across, float halfLength, float halfWidth)
    {
        float spine = MathF.Max(0f, halfLength - halfWidth);
        float a = MathF.Max(MathF.Abs(along) - spine, 0f);
        return MathF.Sqrt((a * a) + (across * across)) - halfWidth;
    }

    private static float BoxDistance(float along, float across, float halfLength, float halfWidth)
    {
        float a = MathF.Abs(along) - halfLength;
        float b = MathF.Abs(across) - halfWidth;
        float outsideA = MathF.Max(a, 0f);
        float outsideB = MathF.Max(b, 0f);
        return MathF.Sqrt((outsideA * outsideA) + (outsideB * outsideB)) + MathF.Min(MathF.Max(a, b), 0f);
    }

    // One press as it was made, in world metres, its depth fading as the snow fills it.
    private readonly record struct Mark(
        double X,
        double Y,
        double Z,
        float Heading,
        float HalfLength,
        float HalfWidth,
        float Depth,
        float RimWidth,
        Shape Shape);

    // What a press is shaped like.
    private enum Shape : byte
    {
        Boot,
        Capsule,
        Box,
        Trench,
    }
}
