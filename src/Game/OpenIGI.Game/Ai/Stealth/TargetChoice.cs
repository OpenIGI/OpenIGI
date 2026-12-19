namespace OpenIGI.Game.Ai.Stealth;

/// <summary>
/// Whether a guard in a fight turns from the enemy he has onto another he sees: he keeps his own unless the other is nearer by a
/// margin that grows with how far off his own is, and an enemy right on top of him he never leaves. His own out of sight a
/// moment, he turns on whoever he does see. <b>Not retail.</b>
/// </summary>
public static class TargetChoice
{
    /// <summary>Gets whether he turns onto the other enemy.</summary>
    /// <param name="tuning">The tuning.</param>
    /// <param name="seesHisOwn">Whether he sees the enemy he fights now.</param>
    /// <param name="own">How far off his own enemy is, or was last seen, in world units.</param>
    /// <param name="other">How far off the other, whom he sees, is, in world units.</param>
    /// <param name="unseenTicks">How long his own has been out of his sight, in ticks.</param>
    /// <returns>Whether he turns.</returns>
    public static bool Switches(StealthTuning tuning, bool seesHisOwn, double own, double other, int unseenTicks)
    {
        ArgumentNullException.ThrowIfNull(tuning);
        if (!seesHisOwn)
        {
            return unseenTicks >= tuning.TargetSwitchLostTicks;
        }

        if (own <= tuning.TargetKeepWithin)
        {
            return false;
        }

        double margin = own <= tuning.TargetMidRange ? tuning.TargetNearMargin
            : own <= tuning.TargetFarRange ? tuning.TargetMidMargin
            : tuning.TargetFarMargin;
        return other < own - margin;
    }
}
