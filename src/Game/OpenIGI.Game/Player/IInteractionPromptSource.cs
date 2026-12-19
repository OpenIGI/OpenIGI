namespace OpenIGI.Game.Player;

/// <summary>Where the host finds what the player could work now, for the prompt that stands at the thing.</summary>
public interface IInteractionPromptSource
{
    /// <summary>Gets what the player's interaction is offering this frame.</summary>
    /// <param name="tickBlend">How far the frame is between ticks.</param>
    /// <returns>The offer, or <see langword="null"/> when there is none.</returns>
    InteractionPromptTarget? InteractionPrompt(float tickBlend);
}
