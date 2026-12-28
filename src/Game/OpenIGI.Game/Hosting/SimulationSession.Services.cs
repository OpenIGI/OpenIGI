using OpenIGI.Core.Content;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Audio;
using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Vfs;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Computer;
using OpenIGI.Game.Config;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using OpenIGI.Scripting.Expressions;
using OpenIGI.Scripting.Runtime;

namespace OpenIGI.Game.Hosting;

public sealed partial class SimulationSession
{
    // Commands are already sampled. No application input or presentation callback is needed to tick.
    private sealed class Services(SimulationSession session) : IMissionHostServices, IPlayerCommandSource
    {
        public GameLoop Game => session.Loop;
        public VirtualFileSystem FileSystem => session.Resources.FileSystem;
        public ResourceRegistry Resources => session.Resources;
        public IOpenIgiLogger Logger => session._logger;
        public string GamePath => session.GamePath;
        public AiDifficulty Difficulty => session._settings.Difficulty;
        public int ScriptDifficulty => (int)Difficulty;
        public string DifficultySource => "from session settings";
        public bool PlayCutscenes => session._settings.PlayCutscenes;
        public int ActiveProfileIndex => session._settings.ProfileIndex;
        public IReadOnlyList<ModReference> PlayedMods => session.Package.Runtime.Mods;
        public TerrainData? Terrain => session.World.Terrain;
        public WorldScene? Scene => session._build?.Scene;
        public IGroundHeightField? Ground => session.World.Ground;
        public void TerrainRowRead(int? row) => session.World.TerrainMaterialRow = row;
        public bool PlayerMode => session.Player is not null || session.World.HasOwnPlayer;
        public bool BodyFollowAllowed => PlayerMode && !ComputerOpen;
        public bool FailedMenu => false;
        public PlayerProfile? InputProfile => session._settings.Profile;
        public TitlePlayerInput TickInput { get; set; }
        public bool ComputerOpen => TickInput.Computer.Open;
        public bool MapComputerEnabled => session._lifecycle.MapComputerAvailable;
        public (int Width, int Height) ComputerDisplay => (TickInput.Computer.DisplayWidth, TickInput.Computer.DisplayHeight);
        public ComputerPointerInput TakeComputerInput() => TickInput.Computer.Pointer;
        public bool ImpactEffectsWanted => false;
        public bool BloodWanted => false;
        public bool IsRaining => false;
        public SoundSystem? SoundOutput => null;
        public MissionSoundCatalog? SoundCatalog { get; set; }
        public void RestartMission() => session._restart = true;
        public void CloseTick() => session.CloseTick();

        public bool TickTitlePlayer() => session._lifecycle.TickPlayer(this);
        public TitlePlayerInput ReadCommand(ITitlePlayer player) => TickInput;

        public QvmValue? HostNative(string name, ScriptArguments arguments) =>
            GameMusicNatives.TryInvoke(name, arguments, music: null);
    }
}
