using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Audio;
using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Tasks;
using OpenIGI.Engine.Vfs;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Igi2.Ai;
using OpenIGI.Game.Igi2.Ai.Runtime;
using OpenIGI.Game.Igi2.Audio;
using OpenIGI.Game.Igi2.Collision;
using OpenIGI.Game.Igi2.Flow;
using OpenIGI.Game.Igi2.Player;
using OpenIGI.Game.Igi2.Scripting;
using OpenIGI.Game.Igi2.Soldiers;
using OpenIGI.Game.Igi2.Systems;
using OpenIGI.Game.Player;
using OpenIGI.Scripting.Qvm;
using OpenIGI.Scripting.Runtime;
using OpenIGI.TestSupport;
using Xunit;
using static OpenIGI.Game.Igi2.Tests.Igi2PlayerFakes;
using static OpenIGI.Scripting.Qvm.QvmExpression;

namespace OpenIGI.Game.Igi2.Tests;

/// <summary>Sound tasks keep the same lifetime when a voice is absent, stolen or still playing.</summary>
public sealed class Igi2SoundLifetimeTests
{
    [Theory]
    [InlineData(null)]
    [InlineData(false)]
    [InlineData(true)]
    public void Ambience_draws_the_next_gap_on_the_same_tick_for_every_output(bool? voicePlaying)
    {
        Igi2Sounds sounds = Sounds(voicePlaying);
        IgiRandom random = new(7u);
        Igi2AmbientAreaTask area = new() { Audio = sounds, Random = random, Listener = new Listener(), SoundDefs = "line" };
        TaskTree tree = new(new TaskTypeRegistry());
        Igi2LevelRun level = new(tree.Root, new NativeRegistry(), new Igi2ScriptFunctions());
        area.Prepare();
        area.Run(level);
        Igi2Sound voice = Assert.Single(sounds.Playing);
        var afterSelection = random.State;

        // 75 ms spans three 30 Hz steps. SoundDefSound tests for completion before advancing the clock.
        for (int tick = 0; tick < 3; tick++)
        {
            sounds.Run();
            area.Run(level);
            Assert.True(voice.IsAlive);
            Assert.Equal(afterSelection, random.State);
        }

        sounds.Run();
        Assert.True(voice.HasPlayedOut);
        Assert.Empty(sounds.Playing);
        area.Run(level);
        Assert.NotEqual(afterSelection, random.State);
        area.Run(level);
        Assert.NotSame(voice, Assert.Single(sounds.Playing));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(false)]
    [InlineData(true)]
    public void A_squad_waits_for_the_line_then_resumes_after_releasing_the_reference(bool? voicePlaying)
    {
        Igi2Sounds sounds = Sounds(voicePlaying);
        Igi2AiWorld world = new();
        Igi2AiSquad squad = new(world, new Igi2AiSquadTask());
        Igi2HumanSoldier body = new(new Igi2NoWeaponControl(), new FakeAnimation(), new FakeSurroundings());
        body.Create();
        Igi2HumanAi member = new(world, new Igi2HumanAiTask(), body);
        squad.BuildTeam([member]);
        Igi2Sound voice = Assert.IsType<Igi2Sound>(sounds.New("line", default));
        Assert.True(squad.AddSoundToPlayingList(voice, member));
        CountingAction action = new() { SwitchStateSound = voice };
        squad.Push(action, new Igi2AiSquadChange());

        for (int tick = 0; tick < 3; tick++)
        {
            sounds.Run();
            squad.Run();
            Assert.Same(voice, action.SwitchStateSound);
            Assert.Equal(0, action.Runs);
        }

        sounds.Run();
        squad.Run();
        Assert.Null(action.SwitchStateSound);
        Assert.Equal(0, action.Runs);
        squad.Run();
        Assert.Equal(1, action.Runs);
    }

    [Fact]
    public void A_loop_waits_for_deletion_and_an_explicit_one_shot_uses_the_same_sample_length()
    {
        Igi2Sounds sounds = Sounds(null);
        Igi2Sound loop = Assert.IsType<Igi2Sound>(sounds.New("line", default, looping: true));
        Igi2Sound once = Assert.IsType<Igi2Sound>(sounds.New("loop", default, looping: false));
        for (int tick = 0; tick < 60; tick++)
        {
            sounds.Run();
        }

        Assert.True(once.HasPlayedOut);
        Assert.Same(loop, Assert.Single(sounds.Playing));
        Assert.True(loop.IsAlive);
        loop.Delete();
        Assert.False(loop.IsAlive);
        Assert.Empty(sounds.Playing);
    }

    [Fact]
    public void A_sound_group_ends_with_the_last_child_unless_a_child_loops()
    {
        Igi2Sounds sounds = Sounds(null);
        Igi2Sound finite = Assert.IsType<Igi2Sound>(sounds.New("finite", default));
        Igi2Sound persistent = Assert.IsType<Igi2Sound>(sounds.New("persistent", default));
        for (int tick = 0; tick < 3; tick++)
        {
            sounds.Run();
            Assert.True(finite.IsAlive);
        }

        sounds.Run();
        Assert.True(finite.HasPlayedOut);
        Assert.Same(persistent, Assert.Single(sounds.Playing));
    }

    [RequiresTitleDataFact("igi2")]
    public void A_guest_player_uses_sample_lengths_without_a_device_and_the_host_does_not_advance_them_twice()
    {
        Igi2GuestContent content = Igi2GuestContent.Load(GameDataSource.Igi2.RequireRoot(), []);
        Igi2GuestLevel guest = Igi2GuestLevel.Open(content);
        Igi2CollisionWorld world = new([], null);
        Igi2TitlePlayer player = guest.AddPlayer(world, new(default, 0f, AiDifficulty.Normal));
        Igi2HostedLevel hosted = guest.Start(new(world, new IgiRandom(7u), AiDifficulty.Normal, new HumanPlayerTask()));
        try
        {
            // The common script's roots are groups. Resolve a real child through the same lookup as gameplay.
            const string name = "grenade_bnc_1";
            Assert.NotNull(player.Sounds.SampleLengths);
            double duration = player.Sounds.SampleLengths["GRENADE_BNC_1"];
            Assert.True(duration > 0);
            Igi2Sound cue = Assert.IsType<Igi2Sound>(player.Sounds.New(name, default));
            Assert.Equal(duration, cue.Playback.Duration);
            player.Sounds.Run();
            Assert.Equal(1f / Igi2Sounds.Frequency, cue.Seconds);
            hosted.Tick();
            Assert.Equal(1f / Igi2Sounds.Frequency, cue.Seconds);
        }
        finally
        {
            hosted.Leave();
        }
    }

    [Fact]
    public void A_borrowed_click_does_not_create_a_gameplay_task()
    {
        Igi2Sounds sounds = Sounds(true);
        Assert.Null(sounds.New("borrowed", default));
        Assert.Empty(sounds.Playing);
    }

    private static Igi2Sounds Sounds(bool? voicePlaying)
    {
        MemoryFileDevice device = new();
        device.Add("audio/sounds.qvm", BuildProgram(
            Define("line", 0), Define("loop", 1),
            Call(Igi2SoundDefinitions.DefineGroupNative, Text("finite"), Define("tail", 0), Define("click", 0, "CLICK")),
            Call(Igi2SoundDefinitions.DefineGroupNative, Text("persistent"), Define("head", 0), Define("bed", 1))));
        VirtualFileSystem files = new();
        files.RegisterDevice(device);
        Igi2SoundDefinitions definitions = new();
        Assert.Equal(8, definitions.Load(new ResourceRegistry(files), ["LOCAL:audio"]));
        return new Igi2Sounds(definitions, voicePlaying is { } held ? new Output(held) : null)
        {
            SampleLengths = new Dictionary<string, double> { ["SAMPLE"] = 0.075, ["CLICK"] = 0.01 },
        };

        static QvmExpression Define(string name, int loop, string sample = "SAMPLE") => Call(Igi2SoundDefinitions.DefineSoundNative,
            [Text(name), Text(sample), Real(0f), Real(0f), Real(0f), Real(1f), Real(1f), Real(50f), Int(-1), Int(-1), Int(-1), Real(-1f), Int(loop)]);
    }

    private sealed class Listener : IIgi2Listener
    {
        public Vector3d Position => default;
        public bool IsInside => false;
    }

    private sealed class Output(bool playing) : ITitleAudio
    {
        public void UseDefinitions(ISoundDefinitionLookup definitions, IReadOnlyList<string> bankDirectories) { }
        public bool CanBorrow(string definition) => definition == "borrowed";
        public ITitleVoice Play(string definition, Vector3d? positionInUnits, bool? looping = null) => new Voice(playing);
    }

    private sealed class Voice(bool playing) : ITitleVoice
    {
        public bool IsPlaying => playing;
        public void MoveTo(Vector3d positionInUnits) { }
        public void Silence() { }
    }

    private sealed class CountingAction : Igi2AiSquadAction
    {
        public int Runs { get; private set; }
        public override Igi2AiSquadActionKind Kind => Igi2AiSquadActionKind.Idle;
        public override bool Init(Igi2AiSquad squad, Igi2AiSquadChange change) => true;
        public override bool Run(Igi2AiSquad squad)
        {
            Runs++;
            return true;
        }
    }
}
