using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Audio;
using OpenIGI.Engine.Flow;

namespace OpenIGI.Game.Hosting;

/// <summary>What a title's cries and impact sounds are played through.</summary>
public interface IMissionSoundHost
{
    /// <summary>Gets the running game, whose clock the impact sounds' quiet windows are timed on.</summary>
    GameLoop Game { get; }

    /// <summary>Gets the log.</summary>
    IOpenIgiLogger Logger { get; }

    /// <summary>Gets a value indicating whether the level's weather is on, which wets every footstep.</summary>
    bool IsRaining { get; }

    /// <summary>Gets a value indicating whether the remastered snow lies deep enough to be heard underfoot.</summary>
    /// <remarks>
    /// What a step <em>sounds</em> like and nothing more: the distance a guard hears it from stays the ground's own,
    /// so the snow changes nothing anyone in the level can notice but the player.
    /// </remarks>
    bool IsSnowLying => false;

    /// <summary>Gets the logical sound data used to schedule ambience, independently of playback.</summary>
    MissionSoundCatalog? SoundCatalog => null;

    /// <summary>Gets where sounds play, or <see langword="null"/> for silence.</summary>
    SoundSystem? SoundOutput { get; }
}
