using OpenIGI.Core.Titles;
using OpenIGI.Engine.Events;

namespace OpenIGI.Game.Events;

/// <summary>A playable mission has finished loading and is ready to run.</summary>
/// <param name="Title">The game that owns the mission.</param>
/// <param name="MissionId">The mission's id in its game's catalogue.</param>
/// <param name="PlaythroughId">Pairs this event with <see cref="MissionUnloading"/> across restarts.</param>
public readonly record struct MissionStarted(GameTitle Title, int MissionId, long PlaythroughId) : IGameEvent;
