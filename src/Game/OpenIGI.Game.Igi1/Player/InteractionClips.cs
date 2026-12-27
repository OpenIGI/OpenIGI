namespace OpenIGI.Game.Igi1.Player;

/// <summary>The whole-body clips Project I.G.I.'s player works things by hand with, in the human animation set.</summary>
/// <remarks>Shared interaction clips from the state table at <c>0x538870</c>.</remarks>
public static class InteractionClips
{
    /// <summary>Closing the cabinet drawer.</summary>
    public const int CabinetEnd = 83;

    /// <summary>Opening the cabinet drawer.</summary>
    public const int Cabinet = 84;

    /// <summary>Searching the open drawer.</summary>
    public const int CabinetLoop = 85;

    internal static bool ContinuesSearch(int previous, int next) =>
        (previous, next) is (Cabinet, CabinetLoop) or (CabinetLoop, CabinetEnd);

    /// <summary>Kneeling to pick a lock.</summary>
    public const int PickLock = 89;

    /// <summary>Working a computer.</summary>
    public const int Terminal = 90;

    /// <summary>The soldiers' close-combat blow, their state 9's clip (the table at <c>0x53ED10</c>).</summary>
    public const int Strike = 70;
}
