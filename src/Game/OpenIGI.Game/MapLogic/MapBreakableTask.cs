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
/// </remarks>
public sealed class MapBreakableTask : MapTask, IExplosionHitTarget
{
    private float _health;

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
    public void TakeDamage(float amount, int activator, MapHit hit = MapHit.Round)
    {
        if (IsBroken || IsKilled || Health <= 0 || Material == MapMaterial.UnbreakableGlass || amount <= 0)
        {
            return;
        }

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
        TakeDamage(dose * 100f, -1, MapHit.Blast);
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
        Fire("OnBreak", activator);
        Logic?.World.Remove(this, shatters: Material == MapMaterial.Glass);
    }
}
