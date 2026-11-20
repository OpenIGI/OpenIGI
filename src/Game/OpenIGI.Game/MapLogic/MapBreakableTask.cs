using OpenIGI.Core.Numerics;
using OpenIGI.Game.Weapons;

namespace OpenIGI.Game.MapLogic;

/// <summary>What struck a <see cref="MapBreakableTask"/>, which says how much of the blow counts.</summary>
public enum MapHit
{
    /// <summary>A round.</summary>
    Round = 0,

    /// <summary>A blow from a knife or the like, which counts twice.</summary>
    Blow = 1,

    /// <summary>A blast.</summary>
    Blast = 2,

    /// <summary>Poison or gas, which counts a tenth.</summary>
    Poison = 3,
}

/// <summary>What a <see cref="MapBreakableTask"/> is made of, which says how it breaks.</summary>
public enum MapMaterial
{
    /// <summary>Glass: it shatters.</summary>
    Glass = 0,

    /// <summary>Wood.</summary>
    Wood = 1,

    /// <summary>Metal.</summary>
    Metal = 2,

    /// <summary>Flesh.</summary>
    Flesh = 3,

    /// <summary>Concrete or cinder block.</summary>
    Concrete = 4,

    /// <summary>Ceiling tile.</summary>
    CeilingTile = 5,

    /// <summary>A computer or other electronics.</summary>
    Computer = 6,

    /// <summary>Glass that does not break.</summary>
    UnbreakableGlass = 7,

    /// <summary>Rock.</summary>
    Rock = 8,
}

/// <summary>
/// A model that breaks when hurt enough: rounds, blows and blasts take its <c>Health</c> down, and at nought it sends
/// <c>OnBreak</c> and is gone -- glass shatters, anything else is simply taken away, and what it blocked is open. <c>Break</c>
/// breaks it outright. One with no health breaks only when told.
/// </summary>
/// <remarks>
/// As the original game's breakable takes damage: a blow (a knife's) counts twice, and breaks one flagged to break at a blow
/// outright; poison counts a tenth; glass that does not break takes nothing. Blasts reach it as they reach a body, by how far
/// it stands from them. Damage is in points of a hundred, a body's whole health.
/// <para>
/// Breaking, it sounds and throws its pieces as the original's <c>CBreakable::Die</c> does: one of its material's break sounds,
/// at a pitch of 95 to 124 (or just 100, five times in thirty) and a little louder the harder it was struck, heard to 1250
/// inches; and its <c>Shard models</c> thrown from anywhere in its box (<see cref="MapShards"/>), toward whoever broke it at
/// 200 inches a second when its break is <c>Directed</c>.
/// </para>
/// </remarks>
public sealed class MapBreakableTask : MapTask, IExplosionHitTarget
{
    private const double MetresPerInch = 0.0254;

    // How far off its break is heard, in inches: attenuation 0.8, silent at a thousand over that.
    private const double BreakSilentInches = 1250;

    // How fast a directed break throws its pieces toward whoever broke it, in inches a second.
    private const double DirectedInchesPerSecond = 200;

    private float _health;
    private Vector3d? _from;

    /// <summary>Gets what it is made of.</summary>
    public MapMaterial Material => (MapMaterial)Whole("Material");

    /// <summary>Gets how much it takes to break it; nought or less, it breaks only when told.</summary>
    public float Health => Real("Health");

    /// <summary>Gets a value indicating whether a blow from a knife breaks it outright.</summary>
    public bool BreaksAtABlow => Flag("Breaks at a blow");

    /// <summary>Gets how much it has left.</summary>
    public float HealthLeft => _health;

    /// <summary>Gets a value indicating whether it is broken.</summary>
    public bool IsBroken { get; private set; }

    /// <inheritdoc/>
    public override void Start()
    {
        bool wasBroken = IsBroken;
        base.Start();
        _health = Health;
        IsBroken = false;
        if (wasBroken)
        {
            Logic?.World.Restore(this);
        }
    }

    /// <summary>Takes a blow the title landed on it.</summary>
    /// <param name="amount">How much, in points of a hundred.</param>
    /// <param name="activator">The body that struck it, or <c>-1</c>.</param>
    /// <param name="hit">What struck it.</param>
    /// <param name="from">Where the blow came from, in level units; or <see langword="null"/> for the body that struck it.</param>
    public void TakeDamage(float amount, int activator, MapHit hit = MapHit.Round, Vector3d? from = null)
    {
        if (IsBroken || IsKilled || Health <= 0 || Material == MapMaterial.UnbreakableGlass || amount <= 0)
        {
            return;
        }

        _from = from ?? Logic?.World.Bodies.Where(b => b.Id == activator).Select(static b => (Vector3d?)b.Eye).FirstOrDefault();

        amount = hit switch
        {
            MapHit.Blow when BreaksAtABlow && activator >= 0 => _health * 2,
            MapHit.Blow => amount * 2,
            MapHit.Poison => amount * 0.1f,
            _ => amount,
        };

        _health -= amount;
        if (_health <= 0)
        {
            Break(activator);
        }
    }

    /// <inheritdoc/>
    public void ExplosionHit(in ExplosionHit hit)
    {
        float dose = ExplosionDamage.Dose((float)(Position - hit.Position).Length, 0f, hit.FullRange, hit.FalloffRange, hit.Damage);
        TakeDamage(dose * 100f, -1, MapHit.Blast, hit.Position);
    }

    /// <inheritdoc/>
    protected override void Advance(MapLogicLevel logic)
    {
    }

    /// <inheritdoc/>
    protected override bool OnInput(string input, string parameter, int activator)
    {
        if (!input.Equals("Break", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        Break(activator);
        return true;
    }

    /// <inheritdoc/>
    protected override void OnKilled()
    {
        if (!IsBroken)
        {
            IsBroken = true;
            Logic?.World.Remove(this, shatters: false);
        }
    }

    private void Break(int activator)
    {
        if (IsBroken)
        {
            return;
        }

        IsBroken = true;
        if (Logic is { } logic)
        {
            Scatter(logic);
        }

        Fire("OnBreak", activator);
        Logic?.World.Remove(this, shatters: Material == MapMaterial.Glass);
    }

    // Its break sound, and its pieces thrown from its box.
    private void Scatter(MapLogicLevel logic)
    {
        Random random = logic.Shards.Random;
        double inch = logic.World.UnitsPerMetre * MetresPerInch;
        Vector3d middle = Position + Triple("Middle");
        string[] sounds = Words("Break sounds");
        if (sounds.Length > 0)
        {
            int roll = random.Next(30);
            int pitch = roll is >= 3 and <= 7 ? 100 : roll + 95;
            float volume = (float)Math.Min(1.0, 0.85 + (random.NextDouble() * 0.15) + (Math.Abs((int)_health) / 100.0));
            logic.World.Sound(sounds[random.Next(sounds.Length)], middle, volume, pitch / 100f, BreakSilentInches * inch);
        }

        string[] models = Words("Shard models");
        if (models.Length == 0)
        {
            return;
        }

        Vector3d away = _from is { } from ? from - middle : default;
        Vector3d velocity = Flag("Directed") && away.Length > 1e-9 ? away.Normalized() * (DirectedInchesPerSecond * inch) : default;
        logic.Shards.Burst(models, middle, Triple("Size"), velocity, (MapShardKind)Whole("Shard kind"), Words("Landing sounds"), logic.World.UnitsPerMetre);
    }

    private string[] Words(string name) => Declared(name, string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
}
