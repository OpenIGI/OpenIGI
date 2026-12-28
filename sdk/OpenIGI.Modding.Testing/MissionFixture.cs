using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Titles;
using OpenIGI.Engine.Tasks;
using OpenIGI.Engine.Titles;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Igi1;
using OpenIGI.Game.Igi2;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using OpenIGI.TestSupport;

namespace OpenIGI.Modding.Testing;

/// <summary>Starts a mission with the same gameplay package, service registrations and lifecycle as a running game.</summary>
public static class MissionFixture
{
    /// <summary>Starts either game with an optional mod. Dispose the session to exercise mission cleanup.</summary>
    /// <param name="title">The title whose installation and gameplay rules to use.</param>
    /// <param name="missionId">The mission's script identifier.</param>
    /// <param name="mods">The mod to apply through the game's module registration.</param>
    /// <param name="difficulty">The player's and guards' difficulty.</param>
    /// <param name="root">A game data directory. Defaults to the title's test installation.</param>
    /// <param name="logger">The optional test logger.</param>
    /// <returns>A live simulation. Call <see cref="SimulationSession.Step()"/> once per tick.</returns>
    public static SimulationSession Start(
        GameTitle title, int missionId, ModHarness? mods = null, AiDifficulty difficulty = AiDifficulty.Normal,
        string? root = null, IOpenIgiLogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(title);
        SimulationPackage package = title.Id switch
        {
            "igi1" => new Igi1Runtime().CreatePackage(),
            "igi2" => new Igi2Runtime().CreatePackage(),
            _ => throw new ArgumentException($"No gameplay package for {title.Id}.", nameof(title)),
        };
        if (mods is not null)
        {
            package = package with { Runtime = mods.Extend(package.Runtime) };
        }

        ServiceCatalog seed = new();
        seed.Provide<ITitleDataLocator>(new ModSession.InstalledGames());
        SimulationSettings settings = new() { Difficulty = difficulty, Services = seed };
        SimulationSession session = new(package, root ?? GameDataSource.For(title.Id).RequireRoot(), settings, logger);
        try
        {
            session.StartMission(missionId);
            return session;
        }
        catch
        {
            session.Dispose();
            throw;
        }
    }

    /// <summary>Opens a Project I.G.I. mission and exposes the scene and navigation data used by the running level.</summary>
    /// <param name="missionId">The mission's script identifier.</param>
    /// <param name="root">The optional game data directory.</param>
    /// <returns>The live mission and its test helpers.</returns>
    public static Igi1Mission Igi1(int missionId, string? root = null)
    {
        SimulationSession session = Start(GameTitle.Igi1, missionId, root: root);
        LoadedMission loaded = session.Mission!;
        return new Igi1Mission(
            session.Loop, session.Resources.FileSystem, session.Resources, loaded, (LevelTask)session.World.LevelRoot!,
            session.Prepared!.Result.Scene, Path.Combine(session.GamePath, loaded.Descriptor.MissionDirectory),
            session.NavigationGraphs ?? new Dictionary<int, Formats.Ai.GraphFile>()) { Simulation = session };
    }

    /// <summary>Starts an I.G.I. 2 mission and exposes the player selected during activation.</summary>
    /// <param name="missionId">The mission's script identifier.</param>
    /// <param name="mods">The optional mod under test.</param>
    /// <param name="difficulty">The player's and guards' difficulty.</param>
    /// <param name="root">The optional game data directory.</param>
    /// <param name="logger">The optional test logger.</param>
    /// <returns>The live mission and its test helpers.</returns>
    public static Igi2Mission Igi2(
        int missionId, ModHarness? mods = null, AiDifficulty difficulty = AiDifficulty.Normal, string? root = null, IOpenIgiLogger? logger = null)
    {
        SimulationSession session = Start(GameTitle.Igi2, missionId, mods, difficulty, root, logger);
        PreparedWorld prepared = session.Prepared!;
        GuestTitle guest = GuestTitle.FromSession(session.Package.Runtime, session.Loop, session.Resources, session.Title);
        TitlePlayerRequest request = new(prepared.Request, prepared.Result, session.Title.Services, difficulty, Natives: session.Loop.Natives);
        return new Igi2Mission(guest, session.Mission!, (LevelTask)session.World.LevelRoot!, prepared.Result, request)
        {
            Simulation = session,
        };
    }
}
