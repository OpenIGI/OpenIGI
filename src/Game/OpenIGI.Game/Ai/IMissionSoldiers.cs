using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Ai;

/// <summary>Builds a title's soldier simulation, including its local collision rig, without a graphics device.</summary>
public interface IMissionSoldiers
{
    /// <summary>Gets the mission's current roster, independent of any attached views.</summary>
    ISoldierRoster? Roster { get; }

    /// <summary>Prepares actors for this level without publishing them to the live mission.</summary>
    ISoldierRoster PrepareSoldiers(
        LoadedMission mission,
        GameTask root,
        IGroundHeightField? ground,
        WorldRayCast? cast,
        IOpenIgiLogger logger);

    /// <summary>Creates an isolated roster for a cosmetic preview without starting any actors.</summary>
    ISoldierRoster CreateLookPreview(IOpenIgiLogger logger, Func<int, LoadedMission?> borrow);

    /// <summary>Transfers a newly prepared or promoted roster to this level.</summary>
    void AdoptRoster(ISoldierRoster roster);

    /// <summary>Sets the fraction of the last tick the firing player's input observed, or null for a full tick.</summary>
    float? ShotViewBlend { set; }

    /// <summary>Samples the session's night fraction for the upcoming simulation tick.</summary>
    void SetNightfall(float fraction);
}
