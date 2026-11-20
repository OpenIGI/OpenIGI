namespace OpenIGI.Game.MapLogic;

/// <summary>Which bodies a map-logic volume answers to.</summary>
[Flags]
public enum MapActivators
{
    /// <summary>Bodies a person plays.</summary>
    Players = 1,

    /// <summary>Bodies the game plays: soldiers.</summary>
    Others = 2,

    /// <summary>Every body.</summary>
    Everyone = Players | Others,
}

/// <summary>
/// A volume that fires when bodies come into it: <c>OnStartTouch</c> as each comes in, <c>OnEndTouch</c> as each leaves, and
/// <c>OnTrigger</c> whenever one is in and it is ready -- again after <c>Wait</c> seconds, or never again for a wait below nought.
/// </summary>
public sealed class MapTriggerTask : MapTask
{
    private readonly HashSet<int> _touching = [];
    private long _readyAt;

    /// <summary>Gets the seconds it waits before it fires again; below nought, it fires once.</summary>
    public float Wait => Real("Wait", 0.2f);

    /// <summary>Gets the bodies it answers to.</summary>
    public MapActivators Activators => Whole("Activators") is int value and > 0 ? (MapActivators)value : MapActivators.Players;

    /// <inheritdoc/>
    public override void Start()
    {
        base.Start();
        _touching.Clear();
        _readyAt = 0;
    }

    /// <inheritdoc/>
    protected override void Advance(MapLogicLevel logic)
    {
        HashSet<int> now = [];
        int first = -1;
        foreach (MapBody body in BodiesIn(logic))
        {
            if (!Answers(body))
            {
                continue;
            }

            now.Add(body.Id);
            first = first < 0 ? body.Id : first;
            if (IsEnabled && _touching.Add(body.Id))
            {
                Fire("OnStartTouch", body.Id);
            }
        }

        foreach (int gone in _touching.Where(id => !now.Contains(id)).ToArray())
        {
            _touching.Remove(gone);
            Fire("OnEndTouch", gone);
        }

        if (!IsEnabled || first < 0 || logic.Now < _readyAt)
        {
            return;
        }

        Fire(MapOutput.OnTrigger, first);
        if (Wait < 0)
        {
            IsEnabled = false;
        }
        else
        {
            _readyAt = logic.Now + (long)Math.Round(Wait * 1000.0);
        }
    }

    private bool Answers(MapBody body) => (Activators & (body.IsPlayer ? MapActivators.Players : MapActivators.Others)) != 0;
}

/// <summary>A volume that hurts every body in it, so much a second, while it is enabled; <c>Use</c> switches it.</summary>
public sealed class MapHurtTask : MapTask
{
    /// <summary>Gets how much it hurts a second.</summary>
    public float DamagePerSecond => Real("Damage per second", 10f);

    /// <summary>Gets how it hurts.</summary>
    public MapDamageKind Kind => (MapDamageKind)Whole("Kind");

    /// <inheritdoc/>
    protected override void Advance(MapLogicLevel logic)
    {
        if (!IsEnabled || logic.DeltaSeconds <= 0)
        {
            return;
        }

        float amount = (float)(DamagePerSecond * logic.DeltaSeconds);
        foreach (MapBody body in BodiesIn(logic).ToArray())
        {
            logic.World.Damage(body.Id, amount, Kind);
        }
    }

    /// <inheritdoc/>
    protected override bool OnInput(string input, string parameter, int activator) => Switch(this, input);

    // Use switches a volume on and off, as the original games' do.
    internal static bool Switch(MapTask task, string input)
    {
        if (!input.Equals(MapOutput.Use, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        task.Receive("Toggle", string.Empty, -1);
        return true;
    }
}

/// <summary>A volume that pushes every body in it while it is enabled; <c>Use</c> switches it, and a once-only push stops after its first.</summary>
public sealed class MapPushTask : MapTask
{
    /// <summary>Gets the velocity it gives, in level units a second.</summary>
    public Core.Numerics.Vector3d Velocity => Triple("Velocity");

    /// <summary>Gets a value indicating whether it pushes once and then stops.</summary>
    public bool Once => Flag("Once");

    /// <inheritdoc/>
    protected override void Advance(MapLogicLevel logic)
    {
        if (!IsEnabled)
        {
            return;
        }

        bool pushed = false;
        foreach (MapBody body in BodiesIn(logic).ToArray())
        {
            logic.World.Push(body.Id, Velocity);
            pushed = true;
        }

        if (pushed && Once)
        {
            IsEnabled = false;
        }
    }

    /// <inheritdoc/>
    protected override bool OnInput(string input, string parameter, int activator) => MapHurtTask.Switch(this, input);
}
