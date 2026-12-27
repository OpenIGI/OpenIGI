using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Numerics;
using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Engine.Audio;
using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Vfs;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.World;
using OpenIGI.Host.Audio;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;
using OpenIGI.Scripting.Runtime;

namespace OpenIGI.Host;

public sealed partial class GameHost
{
    /// <summary>The host's side of <see cref="IHostedMission"/>: the picture, the sound, the files, the menus and the log of a title's mission.</summary>
    /// <param name="host">The host.</param>
    private sealed class MissionHostServices(GameHost host) : IMissionHostServices
    {
        private readonly IgiRandom _lampDamage = new((uint)Random.Shared.Next());

        public bool IsLampFrameRemoved(WorldPlacement placement) =>
            host._gi.LampSwitchboard?.IsFrameRemoved(placement) == true && !GraphicsPresetRegistry.Default.IsVanillaLook;

        public void ShootLamp(WorldPlacement placement, WorldRayHit contact, Vector3f travel)
        {
            if (host._gi.LampSwitchboard is not { } board
                || !board.TryShoot(GraphicsPresetRegistry.Default.Look, placement, contact, _lampDamage, out LampHit hit)
                || hit.FlickerOnly)
            {
                return;
            }

            // The material already plays the bullet impact. Only the final shatter adds a sound.
            if (hit.Destroyed)
            {
                PlayDefinition($"glass_crush_{1 + _lampDamage.NextBounded(3)}", contact.Position, 100);
            }

            if (CombatEffectCVars.ImpactParticles.Value > 0f)
            {
                host._effects.Particles?.SpawnLampGlass(hit, host._gi.LightFixtures[hit.Index].Position,
                    travel.ToVector3d(), host._mission.EffectWalls);
            }
        }

        public void SpawnImpactBurst(in WorldRayHit hit)
        {
            if (host._effects.Particles is { } bursts
                && CombatEffectCVars.ImpactParticles.Value is > 0f and var intensity)
            {
                string material = host._mission.Materials is { } names
                    && names.TryGet(hit.Material, out GameMaterial struck)
                    ? struck.Name
                    : string.Empty;
                bursts.SpawnBurst(
                    hit.Position,
                    hit.Normal,
                    ImpactParticleRenderer.KindOf(material),
                    intensity);
            }
        }

        /// <summary>Gets or sets the frame loop's state for the pass being run.</summary>
        public FrameLoopState State { get; set; } = null!;

        public bool PlayerMode => host._playerMode;

        public Vector3d? FreeCameraPosition => host._camera?.Position;

        public WorldScene? Scene => host._scene;


        // Its spawn column follows the eye, so it is handed the position the last frame drew from -- one frame stale
        // is nothing to a column forty metres across, and the tick has no camera of its own.
        public void StepWeather()
        {
            host._storm?.Tick(host._stormEyeMetres);
            host._blizzard?.Tick(host._stormEyeMetres);
        }


        public void SoundVehicles(IEnumerable<VehicleSoundSource> engines, IEnumerable<VehicleGunSound> guns)
        {
            host.NoteSnowVehicles(engines);
            if (host._audioOut.Sounds is not { } vehicleSoundSystem)
            {
                return;
            }

            host._vehicleSounds ??= new VehicleSoundPlayer(vehicleSoundSystem, new Random(0x49474931));
            host._vehicleSounds.Tick(
                engines,
                guns,
                host._audioOut.Device.Listener.Position * OpenIGI.Engine.Audio.SoundSystem.UnitsPerMetre);
        }

        public IOpenIgiLogger Logger => host._logger;

        public OpenIGI.Input.InputState ViewInput => host.ViewInput;

        public bool FailedMenu => host._session.FailedMenu;

        public bool ComputerOpen => host._tickInput.Computer.Open;

        public OpenIGI.Game.Player.TitlePlayerInput TickInput => host._tickInput;

        public bool MissionComputer => host.UsesMissionComputer;

        public bool MapComputerEnabled => host.MapComputerAvailable();

        public (int Width, int Height) ComputerDisplay => (host._tickInput.Computer.DisplayWidth, host._tickInput.Computer.DisplayHeight);

        public OpenIGI.Game.Computer.ComputerPointerInput TakeComputerInput() => host._tickInput.Computer.Pointer;

        public void ComputerChanged(bool open) => host.MissionComputerChanged(open);

        public OpenIGI.Game.Computer.IComputerSaves? ComputerSaves => host.ComputerSaves;

        public bool TickTitlePlayer() => host.TickTitlePlayer();

        public void CheatWeaponsGranted() => host.ShowCheatWeapons();





        public void PresentPlayerImpacts() => host.PresentPlayerImpacts();




        public void StepWorldEffects() => host.StepWorldEffects();

        public void StepScreen() => host._hud?.Tick();

        // Test-only outro forcing: re-apply the env-specified gate writes every tick so gates whose variables the level
        // scripts reset stay satisfied while the scene plays.
        public void ApplyTestWrites()
        {
            foreach ((string writeName, string writeValue) in host._testOutroTickWrites)
            {
                host._loop.Variables.TryWrite(
                    writeName,
                    QvmValue.FromInt32((int)double.Parse(writeValue, System.Globalization.CultureInfo.InvariantCulture)));
            }
        }

        public void FollowCorpse(Vector3d centre) => host.Viewpoint?.FollowDeathView(host.Spectated()?.Position ?? centre);

        public void FollowTeammate(Vector3d eye, float yaw, float pitch) => host.Viewpoint?.FollowTeammateView(eye, yaw, pitch);

        public OpenIGI.Input.InputState Input => host._window.Input;

        public OpenIGI.Game.Config.PlayerProfile? InputProfile => host._configuration.Active;

        public IGroundHeightField? Ground => host._mission.Ground;

        public bool IsInteractionViewActive => host.Viewpoint?.IsInteractionViewActive == true;

        public void BeginInteractionView(Vector3d origin, float facing, WorldRayCast? walls) =>
            host.Viewpoint?.BeginInteractionView(origin, facing, walls);

        public void FollowInteractionView(Vector3d origin) => host.Viewpoint?.FollowInteractionView(origin);

        public void TickInteractionView() => host.Viewpoint?.TickInteractionView();

        public void ResetInteractionView() => host.Viewpoint?.ResetInteractionView();

        public bool BodyFollowAllowed =>
            host._playerMode
            && !host._session.FailedMenu
            && !host._computerOpen
            && !host._entry.IsCameraActive
            && !host._menuFlow.OverShowcase;

        public void CloseTick() => host._outcome.Settle(State);

        public GameLoop Game => host._loop;

        public VirtualFileSystem FileSystem => host._fileSystem;

        public OpenIGI.Engine.Resources.ResourceRegistry Resources => host._resources;

        public TerrainData? Terrain => host._mission.Terrain;

        public void EndStage(string what) => host.EndStage(what);



        public void WeaponDropped(LoadedMission loaded, GunPickup pickup) => host.WorldView?.WeaponDropped(loaded, pickup);

        public void WeaponRemoved(GunPickup pickup) => host.WorldView?.WeaponRemoved(pickup);

        public void LevelWasReset()
        {
            host._effects.Clear();
            host._gi.LampSwitchboard?.Reset();
        }

        public void TerrainRowRead(int? row) => host._mission.TerrainMaterialRow = row;

        public SoundSystem? SoundOutput => host._audioOut.Sounds;


        public void PlayDefinition(string name, Vector3d? positionInUnits = null, int priority = 0) =>
            host._audioOut.Sounds?.PlayDefinition(name, positionInUnits, priority: priority);



        public void BeginDeathCamera(Vector3d position, float facing, WorldRayCast walls) =>
            host.Viewpoint?.BeginDeathView(position, facing, walls);

        /// <inheritdoc/>
        public void EndDeathCamera() => host.Viewpoint?.ResetDeathView();

        // The level scripts' difficulty is the mission's (a replay's or a race's first), as the AI's is: read from the profile, a
        // run checked on another machine played its scripts at that machine's difficulty.
        public int ScriptDifficulty => (int)host.EffectiveDifficulty();

        public AiDifficulty Difficulty => host.EffectiveDifficulty();

        public string DifficultySource => host.DifficultySource;

        public string GamePath => host._gamePath;

        public OpenIGI.Core.Threading.IWorkScheduler Work => host._work;

        public bool PlayCutscenes => host.PlaysCutscenes;

        public int ActiveProfileIndex => host._configuration.ActiveIndex;

        public IReadOnlyList<OpenIGI.Core.Content.ModReference> PlayedMods => host._titleRuntime.Mods;

        public void RestartMission() => host._restartMission?.Invoke();

        public void SaveReadOntoLevel() => host.SaveReadOntoLevel();

        public QvmValue? HostNative(string name, OpenIGI.Scripting.Expressions.ScriptArguments arguments)
        {
        if (name == GameMusicNatives.EnableNative)
        {
            if (host._audioOut.Music is not null)
            {
                host._audioOut.Music.Enabled = true;
            }
            return QvmValue.FromInt32(1);
        }
        if (name == GameMusicNatives.DisableNative)
        {
            if (host._audioOut.Music is not null)
            {
                host._audioOut.Music.Enabled = false;
            }
            return QvmValue.FromInt32(1);
        }
            return null;
        }

        public void CutsceneSound(CutsceneSoundEvent sound) => host._cutsceneSounds.Set(sound);

        public void StopCutsceneSounds() => host._cutsceneSounds.StopAll();

        public bool IsRaining => host._rainFalls;

        public bool IsSnowLying => host._snowPrints is { IsActive: true } && host._snowCover.DepthMetres > 0.01f;

        public bool ImpactEffectsWanted => CombatEffectCVars.ImpactEffects.Value;

        public bool BloodWanted => host._configuration.Active?.BloodEnabled ?? true;

        public bool IsKeyDown(OpenIGI.Input.KeyCode key) => host._window.Input.Keyboard.IsDown(key);

        public void PlayDefinition(string name, Vector3d positionInUnits, int priority) =>
            host._audioOut.Sounds?.PlayDefinition(name, positionInUnits, priority: priority);

        public void GlassShatter(WorldPlacement placement, Vector3d atUnits) =>
            host._effects.Particles?.SpawnGlassShatter(placement, atUnits);

        public bool BombBlast(Vector3d atUnits, float radiusUnits, OpenIGI.Game.Physics.RagdollWorld? debrisWorld) =>
            host._effects.StartBomb(atUnits, radiusUnits, host._earCamera?.Position, host._scene, host._world as IShatterableWorld, debrisWorld);
    }
}
