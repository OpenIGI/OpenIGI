using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.MapLogic;

/// <summary>What a breakable's pieces are made of, which is the sound each makes as it lands; and how they are drawn.</summary>
[Flags]
public enum MapShardKind
{
    /// <summary>Nothing that sounds.</summary>
    None = 0,

    /// <summary>Glass: see-through, and it chinks.</summary>
    Glass = 1,

    /// <summary>Metal.</summary>
    Metal = 2,

    /// <summary>Flesh.</summary>
    Flesh = 4,

    /// <summary>Wood.</summary>
    Wood = 8,

    /// <summary>Some pieces trail smoke.</summary>
    Smoke = 16,

    /// <summary>See-through whatever they are made of.</summary>
    Translucent = 32,

    /// <summary>Concrete or rock.</summary>
    Concrete = 64,
}

/// <summary>A piece a breakable threw: where it is and how it is turned this tick and the last, and how much of it shows.</summary>
public sealed class MapShard
{
    internal MapShard(string model, Vector3d position, Vector3d velocity, Vector3d spin, bool spins, double dies, float opacity, IReadOnlyList<string> landing)
    {
        Landing = landing;
        Model = model;
        Position = PreviousPosition = position;
        Velocity = velocity;
        Spin = spin;
        Spins = spins;
        Falls = true;
        Collides = true;
        Dies = dies;
        Opacity = PreviousOpacity = BaseOpacity = opacity;
    }

    /// <summary>Gets the model it is drawn with.</summary>
    public string Model { get; }

    /// <summary>Gets where it is, in level units.</summary>
    public Vector3d Position { get; internal set; }

    /// <summary>Gets where it was a tick ago.</summary>
    public Vector3d PreviousPosition { get; internal set; }

    /// <summary>Gets how it is turned: pitch, yaw and roll, in degrees.</summary>
    public Vector3d Angles { get; internal set; }

    /// <summary>Gets how it was turned a tick ago.</summary>
    public Vector3d PreviousAngles { get; internal set; }

    /// <summary>Gets how much of it shows, nought to one.</summary>
    public float Opacity { get; internal set; }

    /// <summary>Gets how much of it showed a tick ago.</summary>
    public float PreviousOpacity { get; internal set; }

    /// <summary>Gets how much of it shows before it fades: a half for glass.</summary>
    public float BaseOpacity { get; }

    internal Vector3d Velocity { get; set; }

    internal Vector3d Spin { get; }

    internal bool Spins { get; set; }

    internal bool Falls { get; set; }

    internal bool Collides { get; set; }

    internal double Dies { get; }

    // The sounds it may make landing, one picked each time; none for a piece that lands quietly.
    internal IReadOnlyList<string> Landing { get; }

    /// <summary>Gets how a piece is turned for a set of angles, as the original turns a model.</summary>
    /// <param name="angles">Pitch, yaw and roll, in degrees.</param>
    /// <returns>The turn.</returns>
    public static Matrix3f Turn(Vector3d angles) =>
        Matrix3f.RotationZ((float)(angles.Y * Math.PI / 180))
        * Matrix3f.RotationY((float)(angles.X * Math.PI / 180))
        * Matrix3f.RotationX((float)(angles.Z * Math.PI / 180));
}

/// <summary>
/// The pieces a level's breakables have thrown, flying, tumbling, bouncing and settling, then fading away -- as Half-Life's
/// engine throws a break's model pieces and its client moves them.
/// </summary>
/// <remarks>
/// <para>
/// A break throws pieces from anywhere in its box (<c>R_BreakModel</c>): as many as its faces' area over 432 square inches
/// unless told, a hundred at most; each a piece of its model at random, given the break's velocity and up to a hundred
/// inches a second more each way across and upward; four in five tumbling at up to 256 degrees a second about each axis;
/// glass and see-through ones at half their colour. Each lives the break's life and up to a second more.
/// </para>
/// <para>
/// Each moves (<c>HUD_TempEntUpdate</c>) under half the level's gravity (800 inches a second squared), along a line traced
/// through the solids. Meeting one it stops at the face, bounces off it with half its speed and its angles cut by a tenth,
/// its yaw turned back; landing on a floor no faster than three frames of full gravity it lies there flat, still and done.
/// One landing in six makes its material's sound, louder the faster it fell. When its life is out it fades over two seconds.
/// </para>
/// <para>
/// The client moves the pieces each frame it draws; here each tick is cut into three, about the frame a hundred-frame client
/// moved them in, so they bounce and settle as they did there. Lengths are kept in the level's units: a Half-Life inch is
/// 0.0254 metres.
/// </para>
/// </remarks>
public sealed class MapShards
{
    /// <summary>How many pieces a break throws when it is not told: its faces' area over this, in square inches.</summary>
    public const double AreaPerPiece = 432;

    /// <summary>The most pieces one break throws.</summary>
    public const int MostPieces = 100;

    /// <summary>How fast the pieces fly apart, at most, in inches a second (TE_BREAKMODEL's ten tens).</summary>
    public const double ScatterInchesPerSecond = 100;

    /// <summary>How long a piece lasts before it fades, in seconds (TE_BREAKMODEL's 25 tenths).</summary>
    public const double LifeSeconds = 2.5;

    /// <summary>The level's gravity, in inches a second squared: Half-Life's <c>sv_gravity</c>.</summary>
    public const double GravityInches = 800;

    /// <summary>How fast a piece fades once its life is out: all of it over two seconds.</summary>
    public const double FadePerSecond = 0.5;

    private const double MetresPerInch = 0.0254;
    private const int StepsPerTick = 3;

    // A piece stopped at a face stands this far off it, in inches, so its next line starts in the open.
    private const double ContactInches = 0.03125;

    private readonly List<MapShard> _shards = [];
    private Random _random = new(Seed);
    private double _now;

    private const int Seed = 0x5EED;

    /// <summary>Gets the pieces in the level.</summary>
    public IReadOnlyList<MapShard> Shards => _shards;

    /// <summary>Gets the stream the pieces and the break sounds draw from.</summary>
    public Random Random => _random;

    /// <summary>Throws a break's pieces.</summary>
    /// <param name="models">The pieces' models, one picked at random for each.</param>
    /// <param name="middle">The middle of the broken thing's box, in level units.</param>
    /// <param name="size">The box's size, in level units.</param>
    /// <param name="velocity">The velocity they all start with, in level units a second.</param>
    /// <param name="kind">What they are made of.</param>
    /// <param name="landing">The sounds their material makes as they land; none for none.</param>
    /// <param name="unitsPerMetre">How many level units make a metre.</param>
    /// <param name="count">How many, or nought for as many as the box's area makes.</param>
    /// <returns>How many it threw.</returns>
    public int Burst(
        IReadOnlyList<string> models,
        Vector3d middle,
        Vector3d size,
        Vector3d velocity,
        MapShardKind kind,
        IReadOnlyList<string> landing,
        double unitsPerMetre,
        int count = 0)
    {
        ArgumentNullException.ThrowIfNull(models);
        ArgumentNullException.ThrowIfNull(landing);
        if (models.Count == 0)
        {
            return 0;
        }

        double inch = unitsPerMetre * MetresPerInch;
        Vector3d inches = size / inch;
        if (count == 0)
        {
            count = (int)(((inches.X * inches.Y) + (inches.Y * inches.Z) + (inches.X * inches.Z)) / AreaPerPiece);
        }

        count = Math.Min(count, MostPieces);
        double scatter = ScatterInchesPerSecond * inch;
        bool seeThrough = (kind & (MapShardKind)0x4F) == MapShardKind.Glass || kind.HasFlag(MapShardKind.Translucent);
        for (int i = 0; i < count; i++)
        {
            Vector3d at = middle + new Vector3d(Between(-0.5, 0.5) * size.X, Between(-0.5, 0.5) * size.Y, Between(-0.5, 0.5) * size.Z);
            string model = models[_random.Next(models.Count)];
            bool spins = _random.Next(256) < 200;
            Vector3d spin = spins ? new Vector3d(Between(-256, 255), Between(-256, 255), Between(-256, 255)) : default;
            Vector3d moving = velocity + new Vector3d(Between(-scatter, scatter), Between(-scatter, scatter), Between(0, scatter));
            double dies = _now + LifeSeconds + Between(0, 1);
            _shards.Add(new MapShard(model, at, moving, spin, spins, dies, seeThrough ? 128f / 255f : 1f, landing));
        }

        return count;
    }

    /// <summary>Moves every piece through a tick.</summary>
    /// <param name="seconds">How long the tick is.</param>
    /// <param name="world">The level the pieces meet, and sound in.</param>
    /// <param name="landed">Called with a piece that landed loud enough to be heard: the sound, how loud and how fast it plays.</param>
    public void Step(double seconds, IMapWorld world, Action<MapShard, string, float, float>? landed = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        foreach (MapShard shard in _shards)
        {
            shard.PreviousPosition = shard.Position;
            shard.PreviousAngles = shard.Angles;
            shard.PreviousOpacity = shard.Opacity;
        }

        if (seconds <= 0 || _shards.Count == 0)
        {
            return;
        }

        double inch = world.UnitsPerMetre * MetresPerInch;
        double step = seconds / StepsPerTick;
        for (int s = 0; s < StepsPerTick; s++)
        {
            _now += step;
            for (int i = _shards.Count - 1; i >= 0; i--)
            {
                if (!Move(_shards[i], step, inch, world, landed))
                {
                    _shards.RemoveAt(i);
                }
            }
        }
    }

    /// <summary>Takes every piece away, for the level starting again.</summary>
    public void Clear()
    {
        _shards.Clear();
        _random = new Random(Seed);
        _now = 0;
    }

    // One frame of a piece's flight; false when it has faded away.
    private bool Move(MapShard shard, double step, double inch, IMapWorld world, Action<MapShard, string, float, float>? landed)
    {
        double life = shard.Dies - _now;
        if (life < 0)
        {
            shard.Opacity = (float)(shard.BaseOpacity * (1 + (life * FadePerSecond)));
            if (shard.Opacity <= 0)
            {
                return false;
            }
        }

        Vector3d from = shard.Position;
        shard.Position = from + (shard.Velocity * step);
        if (shard.Spins)
        {
            shard.Angles += shard.Spin * step;
        }

        double gravity = GravityInches * inch;
        if (shard.Collides && world.Trace(from, shard.Position, out Vector3d point, out Vector3d normal))
        {
            shard.Position = point + (normal * (ContactInches * inch));
            double damp = 1;
            if (shard.Falls)
            {
                damp *= 0.5;
                double fall = shard.Velocity.Z;
                if (normal.Z > 0.9 && fall <= 0 && fall >= -3 * step * gravity)
                {
                    // Down on a floor and barely falling: it lies there.
                    damp = 0;
                    shard.Spins = shard.Falls = shard.Collides = false;
                    shard.Angles = new Vector3d(0, shard.Angles.Y, 0);
                }
            }

            Land(shard, damp, inch, landed);
            if (damp != 0)
            {
                shard.Velocity -= normal * (2 * Vector3d.Dot(shard.Velocity, normal));
                shard.Angles = new Vector3d(shard.Angles.X, -shard.Angles.Y, shard.Angles.Z);
            }

            if (damp != 1)
            {
                shard.Velocity *= damp;
                shard.Angles *= 0.9;
            }
        }

        if (shard.Falls)
        {
            shard.Velocity -= new Vector3d(0, 0, step * gravity * 0.5);
        }

        return true;
    }

    // The sound of a piece landing: one landing in six, at its material's sound, louder the faster it fell.
    private void Land(MapShard shard, double damp, double inch, Action<MapShard, string, float, float>? landed)
    {
        if (shard.Landing.Count == 0 || landed is null)
        {
            return;
        }

        int fall = (int)Math.Abs(shard.Velocity.Z / inch);
        if (_random.Next(6) != 0 || damp <= 0)
        {
            return;
        }

        float volume = (float)(Math.Min(1.0, fall / 450.0) * 0.8);
        int pitch = _random.Next(4) != 0 ? 100 : _random.Next(90, 125);
        landed(shard, shard.Landing[_random.Next(shard.Landing.Count)], volume, pitch / 100f);
    }

    private double Between(double low, double high) => low + (_random.NextDouble() * (high - low));
}
