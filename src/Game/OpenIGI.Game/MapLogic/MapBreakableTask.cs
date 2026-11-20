namespace OpenIGI.Game.MapLogic;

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
/// A model that breaks when hurt enough: rounds and blasts the title lands on it take its <c>Health</c> down, and at nought it
/// sends <c>OnBreak</c> and is gone -- glass shatters, anything else is simply taken away. <c>Break</c> breaks it outright.
/// One with no health breaks only when told.
/// </summary>
public sealed class MapBreakableTask : MapTask
{
    private float _health;

    /// <summary>Gets what it is made of.</summary>
    public MapMaterial Material => (MapMaterial)Whole("Material");

    /// <summary>Gets how much it takes to break it; nought or less, it breaks only when told.</summary>
    public float Health => Real("Health");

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
    /// <param name="amount">How much.</param>
    /// <param name="activator">The body that struck it, or <c>-1</c>.</param>
    public void TakeDamage(float amount, int activator)
    {
        if (IsBroken || IsKilled || Health <= 0 || Material == MapMaterial.UnbreakableGlass || amount <= 0)
        {
            return;
        }

        _health -= amount;
        if (_health <= 0)
        {
            Break(activator);
        }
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
