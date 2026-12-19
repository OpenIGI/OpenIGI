namespace OpenIGI.Game.Ai;

/// <summary>Which mind the level's guards think with (<see cref="GameplayCVars.AiModel"/>).</summary>
public enum AiModel
{
    /// <summary>The original's: each guard's own behaviour script decides, exactly as the game shipped.</summary>
    Classic,

    /// <summary>
    /// The remaster's stealth mind: a detection meter, suspicion, search from where the player was last seen, bodies and radio
    /// checks, and squad tactics. The original's scripts still run a guard who suspects nothing. <b>Not retail.</b>
    /// </summary>
    Modern,
}
