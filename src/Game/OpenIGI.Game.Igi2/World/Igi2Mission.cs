using OpenIGI.Core.Configuration;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Titles;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Igi2.Player;
using OpenIGI.Game.Level;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi2.World;

/// <summary>Coordinates the sequel's level and player. Its player advances the authored task walk once per tick.</summary>
public sealed class Igi2Mission : IHostedMission, ITitleCommands
{
    private readonly IMissionTickHost _ticks;
    private readonly IMissionSetupHost _setup;
    private readonly IMissionSoundHost _sounds;
    private readonly Igi2Gameplay _gameplay = new();
    private IServiceCatalog? _levelServices;

    /// <summary>Connects a session to its fixed tick and level services.</summary>
    /// <param name="services">The services of the active simulation.</param>
    public Igi2Mission(IMissionHostServices services)
    {
        ArgumentNullException.ThrowIfNull(services);
        _ticks = services;
        _setup = services;
        _sounds = services;
    }

    /// <inheritdoc/>
    public MissionState World { get; } = new();

    /// <inheritdoc/>
    public IReadOnlyList<TitleInputBinding> InputBindings => _gameplay.InputBindings;

    /// <inheritdoc/>
    public ITitlePlayer? CreatePlayer(in TitlePlayerRequest request) =>
        _gameplay.CreatePlayerWithSounds(request, _sounds.SoundCatalog?.Bank);

    /// <inheritdoc/>
    public void Register(ConsoleSystem console, IOpenIgiLogger logger) => _gameplay.Register(console, logger);

    /// <inheritdoc/>
    public void AddMissionSystems(LevelSystems<MissionLevelBuild> systems)
    {
        ArgumentNullException.ThrowIfNull(systems);
        systems.InsertBefore(MissionSystemNames.TestCaptures, new LevelSystem<MissionLevelBuild>(MissionSystemNames.Cutscenes, build =>
        {
            _levelServices = build.Services;
            World.LevelRoot = build.LevelRoot;
            build.MissionText = new MissionStringResolver(_setup.Resources, new MenuStringTable(_setup.Resources));
        }));
    }

    /// <inheritdoc/>
    public void ReleaseRuntimes()
    {
        if (_levelServices is { } services)
        {
            _levelServices = null;
            Igi2MissionSetup.Release(services);
        }

        _gameplay.ReleasePlayer();
        World.ReleaseRuntimes();
    }

    /// <inheritdoc/>
    public void Advance()
    {
        World.PlayerTicked = false;
        World.InteractionsTickedByPlayer = false;
        _ticks.StepWeather();
        bool standing = _ticks.TickTitlePlayer();
        bool walking = standing && _ticks.PlayerMode && World.Scenes?.IsPlaying != true;
        if (!walking || World.PlayerTicked || World.IsPlayerDead)
        {
            _ticks.StepWorldEffects();
        }

        _ticks.StepScreen();
        _ticks.ApplyTestWrites();
        World.Spins?.Advance();
        _ticks.CloseTick();
    }
}
