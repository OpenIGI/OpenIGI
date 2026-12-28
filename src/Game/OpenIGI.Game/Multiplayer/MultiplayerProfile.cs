using OpenIGI.Core.Titles;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Multiplayer;

/// <summary>The choices offered when joining or hosting a room in one game.</summary>
public sealed class MultiplayerProfile
{
    /// <summary>Initializes a new instance of the <see cref="MultiplayerProfile"/> class.</summary>
    /// <param name="looks">The models a player can wear in this game.</param>
    /// <param name="hostModes">The modes offered in the menu, default first.</param>
    public MultiplayerProfile(PlayerLooks looks, IReadOnlyList<string> hostModes)
    {
        ArgumentNullException.ThrowIfNull(looks);
        ArgumentNullException.ThrowIfNull(hostModes);
        ArgumentOutOfRangeException.ThrowIfZero(hostModes.Count);
        Looks = looks;
        HostModes = hostModes;
    }

    /// <summary>Gets the model catalogue, including the player's saved choice.</summary>
    public PlayerLooks Looks { get; }

    /// <summary>Gets the modes offered in this game's host menu.</summary>
    public IReadOnlyList<string> HostModes { get; }

    /// <summary>Gets the modes for a special map type. The first entry is the map's default.</summary>
    public Func<MissionDescriptor, IReadOnlyList<string>?>? MapModes { get; init; }

    /// <summary>Resolves a mode before preparation can remove mission tasks from an arena.</summary>
    /// <param name="mission">The selected map.</param>
    /// <param name="requested">The room, operator or command-line mode.</param>
    /// <returns>The mode this map plays, or <see langword="null"/> when it cannot play that mode.</returns>
    public string? ResolveMode(MissionDescriptor mission, string? requested)
    {
        ArgumentNullException.ThrowIfNull(mission);
        IReadOnlyList<string> modes = MapModes?.Invoke(mission) ?? HostModes;
        // The default game is cooperative on a campaign level and objective-based on a match map.
        if (string.IsNullOrEmpty(requested) || MatchModes.Named(requested) is MatchModes.Coop or MatchModes.Objective)
        {
            return modes[0];
        }

        return modes.FirstOrDefault(mode => mode.Equals(requested, StringComparison.OrdinalIgnoreCase));
    }
}
