namespace OpenIGI.Game.Ai;

/// <summary>Describes how a game creates a guard script and edits an existing guard's orders.</summary>
/// <param name="Version">The QVM version for new scripts.</param>
/// <param name="UsesSquads">Whether patrol events are passed to a squad.</param>
public sealed record GuardScriptFormat(int Version, bool UsesSquads)
{
    /// <summary>Gets the optional starting script for a guard with no orders.</summary>
    public ReadOnlyMemory<byte>? StandingGuard { get; init; }

    /// <summary>Writes a new guard's orders using the game's initial handlers when available.</summary>
    /// <param name="orders">The orders to write.</param>
    /// <returns>The compiled script.</returns>
    public byte[] Create(AiGuardOrders orders)
    {
        ArgumentNullException.ThrowIfNull(orders);
        return StandingGuard is { } template && Edit(template, orders) is { } written
            ? written
            : AiGuardScript.Build(orders, this);
    }

    /// <summary>Edits only the order handlers and retains the original script's version and unrelated code.</summary>
    /// <param name="script">The mission's own script.</param>
    /// <param name="orders">The new orders.</param>
    /// <returns>The edited script, or null if the requested change could not be verified.</returns>
    public byte[]? Edit(ReadOnlyMemory<byte> script, AiGuardOrders orders) => AiGuardScriptEdit.Apply(script, orders, UsesSquads);
}
