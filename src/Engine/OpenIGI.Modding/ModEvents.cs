using OpenIGI.Engine.Events;

namespace OpenIGI.Modding;

/// <summary>The game's events, for a mod to be told of: one of <c>OpenIGI.Game.Events</c>, as each happens in play.</summary>
/// <remarks>
/// Handlers run synchronously in subscription order. Use <see cref="Game.Events.MissionStarted"/> and
/// <see cref="Game.Events.MissionUnloading"/> to own resources for one playthrough, including missions abandoned
/// without a <see cref="Game.Events.MissionEnded"/> outcome.
/// </remarks>
public sealed class ModEvents
{
    private readonly Func<ModContentModule> _module;

    internal ModEvents(Func<ModContentModule> module) => _module = module;

    /// <summary>Asks to be told of one kind of event in every level the game plays.</summary>
    /// <typeparam name="TEvent">The kind.</typeparam>
    /// <param name="handler">What is told.</param>
    /// <returns>This group.</returns>
    public ModEvents On<TEvent>(Action<TEvent> handler)
        where TEvent : struct, IGameEvent
    {
        ArgumentNullException.ThrowIfNull(handler);
        _module().Registrations.Add(context =>
            context.Services.GetOrProvide(() => new GameEvents(context.Logger)).Subscribe((in TEvent gameEvent) => handler(gameEvent)));
        return this;
    }
}
