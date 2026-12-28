using OpenIGI.Core.Titles;
using OpenIGI.Engine.Events;

namespace OpenIGI.Game.Events;

/// <summary>A started mission is about to release its services, regardless of its outcome.</summary>
/// <param name="Title">The game that owns the mission.</param>
/// <param name="MissionId">The mission's id in its game's catalogue.</param>
/// <param name="PlaythroughId">Pairs this event with <see cref="MissionStarted"/> across restarts.</param>
public readonly record struct MissionUnloading(GameTitle Title, int MissionId, long PlaythroughId) : IGameEvent;
