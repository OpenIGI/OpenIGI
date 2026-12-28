using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Audio;
using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Vfs;
using OpenIGI.Game.World;
using OpenIGI.Scripting.Runtime;

namespace OpenIGI.Game.Hosting;

/// <summary>Mission sound names and sample lengths used by gameplay even when no device is open.</summary>
/// <param name="Bank">The samples available to this level.</param>
/// <param name="Definitions">The level's scripted names and loop flags.</param>
public sealed record MissionSoundCatalog(SoundBank Bank, ISoundDefinitionLookup Definitions)
{
    /// <summary>Prepares a silent session's catalog after the mission alias is active.</summary>
    public static MissionSoundCatalog Load(
        VirtualFileSystem files, ResourceRegistry resources, NativeRegistry natives, IOpenIgiLogger logger) =>
        Load(new SoundBank(files, logger), resources, natives, logger);

    /// <summary>Mounts mission data on an existing bank, preserving the first occurrence of each sample.</summary>
    public static MissionSoundCatalog Load(
        SoundBank bank, ResourceRegistry resources, NativeRegistry natives, IOpenIgiLogger logger)
    {
        ArgumentNullException.ThrowIfNull(bank);
        bank.MountDirectory(MissionLoader.CommonSoundDirectory);
        bank.MountDirectory(MissionLoader.MissionSoundDirectory);

        // A promoted preview carries its own game loop. Bind to the namespace actually running this level.
        SoundDefinitionRegistry definitions = new(logger);
        definitions.Register(natives);
        definitions.LoadForMission(resources, natives);
        return new MissionSoundCatalog(bank, definitions);
    }
}
