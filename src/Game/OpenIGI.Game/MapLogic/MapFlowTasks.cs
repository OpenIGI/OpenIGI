using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;

namespace OpenIGI.Game.MapLogic;

/// <summary>
/// Passes on what it is told: any input but the ones every task takes fires its <c>OnTrigger</c> outputs, each after its own
/// delay -- so one relay can switch a thing on now and off ten seconds later. A once-only relay stops after its first.
/// </summary>
public sealed class MapRelayTask : MapTask
{
    /// <summary>Gets a value indicating whether it passes on once and then stops.</summary>
    public bool Once => Flag("Once");

    /// <inheritdoc/>
    protected override void Advance(MapLogicLevel logic)
    {
    }

    /// <inheritdoc/>
    protected override bool OnInput(string input, string parameter, int activator)
    {
        if (input.ToLowerInvariant() is "enable" or "disable" or "toggle" or "kill")
        {
            return false;
        }

        if (IsEnabled)
        {
            Fire(MapOutput.OnTrigger, activator);
            if (Once)
            {
                Receive("Kill", string.Empty, activator);
            }
        }

        return true;
    }
}

/// <summary>Fires its <c>OnTimer</c> outputs every <c>Interval</c> seconds while it is enabled; <c>Use</c> switches it.</summary>
public sealed class MapTimerTask : MapTask
{
    private long _next = -1;

    /// <summary>Gets the seconds between firings.</summary>
    public float Interval => Math.Max(0.05f, Real("Interval", 1f));

    /// <inheritdoc/>
    public override void Start()
    {
        base.Start();
        _next = -1;
    }

    /// <inheritdoc/>
    protected override void Advance(MapLogicLevel logic)
    {
        if (!IsEnabled)
        {
            _next = -1;
            return;
        }

        long interval = (long)Math.Round(Interval * 1000.0);
        if (_next < 0)
        {
            _next = logic.Now + interval;
        }
        else if (logic.Now >= _next)
        {
            Fire("OnTimer", -1);
            _next += interval;
        }
    }

    /// <inheritdoc/>
    protected override bool OnInput(string input, string parameter, int activator) => MapHurtTask.Switch(this, input);
}

/// <summary>
/// Says the level is open to the sky: it is lit by its sun though it brings no ground of its own, as a map made for another
/// game is. A level with no ground and none of these is underground, and lit without a sun.
/// </summary>
public sealed class MapSkyTask : MapTask
{
    /// <inheritdoc/>
    protected override void Advance(MapLogicLevel logic)
    {
    }
}

/// <summary>A point of a mover's path: the mover travels to it, waits, fires its outputs as <c>OnPass</c>, and goes on to <c>Next</c>.</summary>
public sealed class MapPathPointTask : MapTask
{
    /// <summary>Gets the name of the point after it, or empty for the end of the path.</summary>
    public string Next => DeclaredTaskValues.TextTrimmed(this, "Next");

    /// <summary>Gets the speed a mover takes from here on, in level units a second; nought keeps its own.</summary>
    public float Speed => Real("Speed");

    /// <summary>Gets the seconds a mover waits here.</summary>
    public float Wait => Real("Wait");

    /// <inheritdoc/>
    protected override void Advance(MapLogicLevel logic)
    {
    }

    /// <summary>Tells the point a mover passed it.</summary>
    /// <param name="activator">The body that set the mover going, or <c>-1</c>.</param>
    internal void Passed(int activator) => Fire("OnPass", activator);
}

/// <summary>
/// A climb line: from <c>Foot</c> to <c>Head</c>, relative to its position, which bodies face along its orientation to climb.
/// The title reads it as the level comes up and climbs it as it climbs its own ladders.
/// </summary>
public sealed class MapLadderTask : MapTask
{
    /// <summary>Gets the bottom of the climb line, relative to its position, in level units.</summary>
    public Vector3d Foot => Triple("Foot");

    /// <summary>Gets the top of the climb line, relative to its position.</summary>
    public Vector3d Head => Triple("Head");

    /// <summary>Gets how wide it is, in level units.</summary>
    public float Width => Real("Width", 40f);

    /// <summary>Gets the ladder as the title climbs one: its climb line from foot to head, turned as the task is.</summary>
    /// <returns>The placement, in level units.</returns>
    /// <remarks>
    /// The placement's origin is the foot, as a level's own ladder has it at its base: a body below the head and above the
    /// origin mounts it from the bottom, so an origin any higher would let a standing body mount it only as it jumped.
    /// </remarks>
    public World.LadderPlacement Placement()
    {
        Vector3d foot = Position + Foot, head = Position + Head;
        return new World.LadderPlacement(foot, head, foot, head, Orientation);
    }

    /// <inheritdoc/>
    protected override void Advance(MapLogicLevel logic)
    {
    }
}
