using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Audio;
using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Time;
using OpenIGI.Engine.Vfs;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.World;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Game.Igi1.Tests;

/// <summary>A soldier's script and animation sounds: an attached one moves with its owner (<c>0x51B4F0</c>).</summary>
public sealed class ScriptSoundTests
{
    [RequiresGameDataFact]
    public void AnAttachedSoundFollowsItsSoldierAndAnUnattachedOneStays()
    {
        VirtualFileSystem fileSystem = new();
        fileSystem.RegisterDevice(new LocalFileDevice(GameData.RequireRoot()));
        fileSystem.SetAlias(VirtualFileSystem.MissionAlias, "LOCAL:missions/location0/level1/");
        SoundBank bank = new(fileSystem, null);
        bank.MountDirectory("LOCAL:common/sounds");
        GameLoop loop = new(new ManualTimeSource());
        OpenIGI.Game.Flow.Igi1LevelTaskTypes.Register(loop.Types);
        OpenIGI.Game.Igi1.Igi1TaskTypes.Register(loop.Types);
        SoundDefinitionRegistry definitions = new();
        definitions.Register(loop.Natives);
        definitions.LoadForMission(new ResourceRegistry(fileSystem), loop.Natives);
        RecordingAudioDevice device = new();
        SoundSystem sounds = new(device, bank, fileSystem, null) { Definitions = definitions };
        Igi1MissionAudio audio = new(new MissionWorld(), new Host(loop, sounds));

        Vector3d soldier = Vector3d.Zero;
        audio.PlayScriptSound("ai_death_1", soldier, () => soldier);
        audio.PlayScriptSound("ai_death_1", soldier, null);
        Assert.Equal(2, device.Played.Count);

        soldier = new Vector3d(4096 * 3, 0, 0);
        audio.UpdateScriptSoundPositions();

        Assert.Equal(3.0, Assert.NotNull(device.Current(device.Played[0].Voice)).Position.X, 6);
        Assert.Equal(0.0, Assert.NotNull(device.Current(device.Played[1].Voice)).Position.X, 6);
    }

    [RequiresGameDataFact]
    public void AVoiceCompletesOnTheSameTickAndDrawsTheSameRandomNumbersWithoutAnOutputDevice()
    {
        VirtualFileSystem files = new();
        files.RegisterDevice(new LocalFileDevice(GameData.RequireRoot()));
        files.SetAlias(VirtualFileSystem.MissionAlias, "LOCAL:missions/location0/level1/");
        GameLoop loop = new(new ManualTimeSource());
        Game.Flow.Igi1LevelTaskTypes.Register(loop.Types);
        Igi1TaskTypes.Register(loop.Types);
        MissionSoundCatalog catalog = MissionSoundCatalog.Load(files, new ResourceRegistry(files), loop.Natives, NullLogger.Instance);
        RecordingAudioDevice device = new();
        using SoundSystem output = new(device, catalog.Bank, files, null) { Definitions = catalog.Definitions };

        var silent = Run(new Host(loop, null, catalog));
        Assert.Empty(device.Played);
        var audible = Run(new Host(loop, output));
        Assert.NotEmpty(device.Played);
        Assert.Equal(audible, silent);

        (int HeldTicks, (uint A, uint B, uint C) State) Run(Host host)
        {
            MissionWorld mission = new();
            Igi1MissionAudio audio = new(mission, host);
            const string name = "ai_death_1";
            Assert.True(audio.IsPlayableSound(name));
            Assert.InRange(audio.SoundSeconds(name), 0.01, 10.0);
            Igi1AmbientAreaTask task = (Igi1AmbientAreaTask)loop.Tasks.New(loop.Tasks.Root, loop.Types.Get(Igi1AmbientAreaTask.TypeName));
            task.Size = new Vector3d(1, 1, 1);
            task.SoundDef = name;
            mission.Ambience = AmbientAreaRegistry.Build(task, mission.SoundRandom);
            PlacedAmbientArea area = Assert.Single(mission.Ambience.Areas);
            LevelUpdateWalker walker = new(loop.Tasks.Root);
            mission.Ambience.AttachTo(walker, static () => Vector3d.Zero, audio.IsPlayableSound, audio.SoundSeconds);
            // A dynamically created area runs alongside the authored one outside the task walk.
            mission.Ambience.Add(new InteractionSoundEvent(task, InteractionSound.AreaStarted, name,
                new Vector3d(20_000, 0, 0), Matrix3f.Identity, task.Size));

            int held = 0;
            do
            {
                walker.Tick();
                audio.TickAmbience(Vector3d.Zero);
                held++;
            }
            while (area.HasVoice && held < 320);

            Assert.InRange(held, 2, 319);
            task.Ambience = null;
            return (held, mission.SoundRandom.State);
        }
    }

    private sealed class Host(GameLoop game, SoundSystem? sounds, MissionSoundCatalog? catalog = null) : IMissionSoundHost
    {
        public GameLoop Game { get; } = game;

        public IOpenIgiLogger Logger => NullLogger.Instance;

        public bool IsRaining => false;

        public SoundSystem? SoundOutput { get; } = sounds;

        public MissionSoundCatalog? SoundCatalog { get; } = catalog;
    }
}
