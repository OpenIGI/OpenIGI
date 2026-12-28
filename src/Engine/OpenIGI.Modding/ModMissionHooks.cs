using OpenIGI.Game.Level;

namespace OpenIGI.Modding;

/// <summary>Mission setup steps that both games expose to mods.</summary>
public static class ModMissionHooks
{
    /// <summary>Runs a system before the title sets up guard AI for a playable mission.</summary>
    /// <param name="builder">The mod being configured.</param>
    /// <param name="name">A unique system name, preferably prefixed with the mod id.</param>
    /// <param name="build">The work to do with the level's tasks and services.</param>
    /// <returns>The same builder.</returns>
    /// <remarks>
    /// The title chooses the setup step. For work that needs a title's own build type, use
    /// <see cref="IModBuilder.LevelSystems{TBuild}"/> instead. A setup callback can run before a later step fails.
    /// Wait for <see cref="Game.Events.MissionStarted"/> before opening resources that need a matching cleanup.
    /// </remarks>
    public static IModBuilder BeforeAI(this IModBuilder builder, string name, Action<LevelBuild> build)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.LevelSystems<LevelBuild>().BeforeAI(name, build);
        return builder;
    }
}
