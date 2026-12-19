namespace OpenIGI.Game.Ai.Stealth;

/// <summary>
/// How easily a human is made out, nought to one: the light he stands in, his stance and how he moves. <b>Not retail.</b>
/// </summary>
/// <remarks>
/// The shape follows I.G.I. 2's own (<c>Igi2VisibilityFactor</c>: light, then stance as a share, then movement added) with the
/// remaster's numbers: a square on the light so the dark hides well and half-light only somewhat, crouching to two thirds, and
/// a walk or a run making up some of what the dark took. A shot's flash lights its shooter fully for a second.
/// </remarks>
public static class TargetVisibility
{
    /// <summary>The light a level with no baked light is taken to give: dusk, enough to be seen, little to hide in.</summary>
    public const float NeutralLight = 0.6f;

    /// <summary>The least a human can be: even the darkest corner shows a shape close up.</summary>
    public const float Minimum = 0.08f;

    /// <summary>The light below which a human is as dark as he gets.</summary>
    public const float DarkLight = 0.1f;

    /// <summary>The light above which he is as lit as he gets.</summary>
    public const float FullLight = 0.6f;

    /// <summary>The share a crouch leaves.</summary>
    public const float CrouchShare = 0.65f;

    /// <summary>What a walk adds.</summary>
    public const float WalkBonus = 0.10f;

    /// <summary>What a run adds.</summary>
    public const float RunBonus = 0.25f;

    /// <summary>Gets how easily a human is made out.</summary>
    /// <param name="light">The light where he stands, nought (black) to one (full); <see cref="NeutralLight"/> where none is known.</param>
    /// <param name="crouched">Whether he is crouched.</param>
    /// <param name="gait">How he moves.</param>
    /// <param name="flash">Whether he has just fired a gun with a flash.</param>
    /// <returns>The visibility, from <see cref="Minimum"/> to one.</returns>
    public static float Of(float light, bool crouched, StealthGait gait, bool flash)
    {
        if (flash)
        {
            return 1f;
        }

        float lit = Math.Clamp((light - DarkLight) / (FullLight - DarkLight), 0f, 1f);
        float visibility = 0.15f + (0.85f * lit * lit);
        if (crouched)
        {
            visibility *= CrouchShare;
        }

        visibility += gait switch
        {
            StealthGait.Walking => WalkBonus,
            StealthGait.Running => RunBonus,
            _ => 0f,
        };

        return Math.Clamp(visibility, Minimum, 1f);
    }
}
