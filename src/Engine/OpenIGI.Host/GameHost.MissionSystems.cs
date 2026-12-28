using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Audio;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.World;
using OpenIGI.Presentation;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Scripting.Runtime;

namespace OpenIGI.Host;

public sealed partial class GameHost
{
    /// <summary>Test-only outro forcing writes re-applied on every logic tick.</summary>
    private List<(string Name, string Value)> _testOutroTickWrites = [];

    /// <summary>The mission's terrain, its sounds and its score.</summary>
    private void MissionSounds(MissionLevelBuild b)
    {
        LoadedMission loaded = b.Loaded;
        bool promoted = b.Promoted;

        // The mission's terrain, first thing, because three separate passes below close over it and it
        // used to be assigned a thousand lines after the first of them. A cold start therefore built the
        // security cameras' sight trace and the lightmap bake's occlusion cast against whatever the
        // FIELD still held -- null, since the last mission's unload cleared it -- so a camera saw
        // through a hillside and a bake let the sun through one. Nothing between here and there reads
        // it, and the value depends on nothing but the argument.
        //
        // Terrain stays optional: Mission 14 is entirely inside placed building and tunnel models, whose
        // collision floors are enough to walk on even though its terrain files are not live data.

        // The mission's sounds and its score. Both routes into a mission come through here -- a cold
        // start and a backdrop being promoted -- and only the cold one passes the mission loader, so
        // the mount has to happen on this side or a promoted mission plays nothing at all.
        //
        // A cold start emptied the bank in StartMission, before the loader mounted into it. A PROMOTED
        // backdrop never went near StartMission, so without this the bank still holds the mission the
        // player last played -- and since the bank keeps the FIRST mount of a name, the mount below
        // cannot replace it. Every level ships its own sounds/game_music.wav, so what leaked through was
        // the previous level's score playing over the new one.
        //
        // Tearing the bank down costs a re-read of the menu archive and the common directory: 15 ms
        // warm, 23 ms cold for all 375 sounds, which is the same bill the cold path already pays and is
        // spent here under the going-in card rather than during play.
        if (promoted)
        {
            ResetSoundsForMission();
        }

        MountMissionSounds(loaded);
        _audioOut.Music?.Play(MusicPlayer.GameMusic);
    }

    /// <summary>The test captures' script writes, made over the objectives the game just built.</summary>
    private void MissionTestCaptures(MissionLevelBuild b)
    {
        // Test-only capture switch: exercise an authored outro through its real QVM gate rather than
        // injecting a scene. OPENIGI_TEST_OUTRO_WRITES is a comma list of script writes, e.g.
        // "EditVariable_199.nValue=1,AreaActivate_5.nActive=1"; the same writes are re-applied on
        // every logic tick while the run lasts, so gates the level scripts reset stay satisfied.
        string? testOutroWrites = Environment.GetEnvironmentVariable("OPENIGI_TEST_OUTRO_WRITES");
        _testOutroTickWrites = TestOutroWrites(testOutroWrites);
        if (_testOutroTickWrites.Count > 0)
        {
            foreach ((string assignmentName, string assignmentValue) in _testOutroTickWrites)
            {
                double parsed = double.Parse(assignmentValue, System.Globalization.CultureInfo.InvariantCulture);
                if (parsed != Math.Floor(parsed))
                {
                    _logger.Warning(
                        "Mission",
                        $"Test capture write {assignmentName}={assignmentValue} is not an integer; "
                            + $"script variables carry ints, so it truncates to {(int)parsed}.");
                }

                _logger.Information("Mission", $"Test capture write: {assignmentName}={assignmentValue}.");
                _loop.Variables.TryWrite(assignmentName, QvmValue.FromInt32((int)parsed));
            }

            Rigged?.BreakIntoOutro();
            _logger.Information("Mission", "Test capture outro forcing active.");
        }
    }

    /// <summary>Parses the test-only outro forcing list: "Var=Value,Var=Value".</summary>
    private static List<(string Name, string Value)> TestOutroWrites(string? spec)
    {
        if (string.IsNullOrWhiteSpace(spec))
        {
            return [];
        }

        List<(string, string)> writes = [];
        foreach (string part in spec.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            int equals = part.IndexOf('=');
            if (equals > 0)
            {
                writes.Add((part[..equals].Trim(), part[(equals + 1)..].Trim()));
            }
        }
        return writes;
    }

    /// <summary>The scene walk, the world renderer and the collision index; the vehicles on it, what can be destroyed, and the weather.</summary>
    private void MissionScene(MissionLevelBuild b)
    {
        // The step in the cut-scenes' place leaves the mission's text, whether or not its game has cut-scenes of its own.
        if (b.MissionText is null)
        {
            throw MissingSystem(MissionSystemNames.Cutscenes);
        }

        WorldBuildResult built = (b.PreparedWorld ?? throw MissingSystem(MissionSystemNames.Scene)).Result;
        _scene = built.Scene;

        IWorldPresenter world;
        if (b.Promoted)
        {
            world = _world ?? throw new InvalidOperationException(
                "A promoted mission must arrive with the backdrop's world renderer already built.");
            // Restore the materials before any gameplay pass captures the world.
            // Check what was actually built, even if r_menu_lite changed since then.
            if (world.DetailMaps is null)
            {
                world.ReloadTextures();
                world.DetailMaps = _detailMaps;
            }
        }
        else
        {
            if (built.UnresolvedCount > 0 || built.LightmappedCount > 0)
            {
                _logger.Information(
                    "World",
                    $"{built.Scene.Placements.Count} placement(s), {built.LightmappedCount} lightmapped, "
                        + $"{built.UnresolvedCount} unresolved.");
            }

            world = _presentation.Presenters.Create<WorldPresentationRequest, IWorldPresenter>(new WorldPresentationRequest(_device, _resources, _logger))
                ?? throw new InvalidOperationException(
                    "The title supplies no world presenter, so it cannot load a mission yet.");

            world.Materials = _materials;
            world.DetailMaps = _detailMaps;
            world.Lamps = _gi.Lamps;

            _world = world;
            EndStage("the scene walk, the world renderer and the collision index");
        }

        world.Spins = built.Spins;
        world.Visibility = built.Visibility;
    }

    /// <summary>The destructibles and the cutscenes handed to the world renderer, and the weather fresh for the mission.</summary>
    private void MissionSceneView(MissionLevelBuild b)
    {
        LoadedMission loaded = b.Loaded;
        LevelTask levelRoot = b.LevelRoot;
        WorldScene scene = b.Scene ?? throw MissingSystem(MissionSystemNames.Scene);
        IWorldPresenter world = _world ?? throw MissingSystem(MissionSystemNames.Scene);

        world.Objects = _mission.Placements;

        // Weather is a gameplay effect, not part of the backdrop picture: it is read fresh for every mission --
        // cold start or promoted -- straight from the level's own objects.qvm (its RainEffect task), and whatever
        // the previous mission left is dropped first. The same scene's geometry also provides the roofs it stops under.
        _levelWeather = LevelWeather.Read(levelRoot);
        _storm?.Dispose();
        _storm = new StormRenderer(_device, _logger);
        _blizzard?.Dispose();
        _blizzard = new BlizzardRenderer(_device, _logger);
        _snowPrints ??= new SnowPrints();
        _snowPrints.Clear();
        BuildShelterField(scene, loaded);
        StartTerrainRaster();

        // The storm falls where the level says rain falls -- it is the same weather, drawn better -- so
        // it inherits the vanilla renderer's reading of the RainEffect task rather than parsing it a
        // second time, and shelters under the same roofs.
        _storm.SetShelter(_shelterField);
        _blizzard.SetShelter(_shelterField);
        // MissionPicture resolves precipitation once both loading paths know whether the level has outdoors.
    }

    // The layout of an arena's map: a mod's or the game's own content first, then the layouts shipped beside the game;
    // null for a map nobody laid out, which is played from the level's own start.
    /// <summary>Whether a mission's map can be played as an arena: whether it has a multiplayer layout.</summary>
    /// <param name="mission">The mission.</param>
    /// <returns>Whether a layout for it is in the content (a mod's or the game's) or shipped beside the game.</returns>
    /// <remarks>
    /// Only a laid-out map offers the versus modes -- its spawns, sites and bounds placed by hand -- so a server never starts a
    /// match on one played from the level's own start. Co-op plays every mission.
    /// </remarks>
    public bool HasArena(int mission) => Content.SessionContent.HasArena(_fileSystem, ActiveTitle.Id, mission);

    /// <summary>Gets the missions whose maps can be played as arenas, in campaign order, with their names.</summary>
    public IReadOnlyList<(int Id, string Name)> ArenaMissionList => [.. MissionList.Where(m => HasArena(m.Id))];

    private Game.Multiplayer.Modes.MpLayout? ArenaLayout(string title, string map) =>
        Content.SessionContent.ArenaLayout(_fileSystem, title, map, _logger);

    /// <summary>The soldiers' meshes and textures.</summary>
    private void MissionSoldiers(MissionLevelBuild b)
    {
        LoadedMission loaded = b.Loaded;
        if (_soldiers is null && !_options.SimulationOnly)
        {
            _soldiers = _presentation.Presenters.Create<SoldierPresentationRequest, ISoldierBodies>(
                new SoldierPresentationRequest(
                    _device,
                    _resources,
                    _logger,
                    _mission.MagicObjects,
                    _detailMaps,
                    () => _world?.Shading.Sun,
                    // The original's levels of detail only when asked for, as the world's models give theirs up.
                    () => ActiveModelLod()) { Roster = ActorRoster });
            _soldiers?.Present(loaded);
        }

        EndStage("the soldiers' meshes and textures");
    }

    /// <summary>The doors, elevators, pickups and world interactions handed to the world renderer.</summary>
    private void MissionInteractionsView(MissionLevelBuild b)
    {
        IWorldPresenter world = _world!;

        // Never handed over after the move to the host, which left the renderer's interaction-driven
        // transforms dead: a gun's stand did not turn with the gun it holds.
        world.Objects = _mission.Placements;
        world.Variants = _mission.PlacementVariants;

        EndStage("the doors, elevators and world interactions");
    }

    /// <summary>The security cameras and the rotating objects handed to the world renderer, and the cameras' status lights.</summary>
    private void MissionCamerasView(MissionLevelBuild b)
    {
        IWorldPresenter world = _world!;

        if (b.Loaded is { } loaded)
        {
            WorldView?.LoadLamps(WorldObjects(loaded), _fileSystem);
        }

        world.Objects = _mission.Placements;
    }

    /// <summary>The alarm speakers the game's brains left, handed to the world renderer.</summary>
    private void MissionAlarmsView(MissionLevelBuild b)
    {
        if (ActorRoster is not null)
        {
            _world!.Objects = _mission.Placements;
        }
    }
}
