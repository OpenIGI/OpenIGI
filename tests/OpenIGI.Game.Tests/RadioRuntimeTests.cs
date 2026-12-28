using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Saves;
using OpenIGI.Game.World;
using OpenIGI.Scripting.Qvm;
using OpenIGI.Scripting.Runtime;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>A <c>Radio</c>'s own update, <c>0x43AF90</c>.</summary>
public sealed class RadioRuntimeTests
{
    [Fact]
    public void ARadioTalksOnlyWhenSilentAndWaitsBetweenSounds()
    {
        (RadioRuntime radio, _, IgiRandom expected) = CreateRadio("1");
        FakeSounds sounds = new();

        // Its first update finds the countdown at 0 and talks at once: one rand(4) for the slot, one rand(150).
        radio.Tick(sounds);
        Assert.True(radio.IsOn);
        string first = $"chatter{expected.NextBounded(RadioRuntime.SoundSlots)}";
        int gap = (int)expected.NextBounded(RadioRuntime.SoundGapTicks) + RadioRuntime.SoundGapTicks;
        Assert.Equal([first], sounds.Played);
        Assert.Equal(gap, radio.Countdown);

        // Its sample is 1.65 seconds long, so it holds the countdown for 50 ticks.
        sounds.Playing = true;
        for (int tick = 0; tick < 50; tick++)
        {
            radio.Tick(sounds);
        }

        Assert.Equal(gap, radio.Countdown);

        // Once it ends, the countdown runs, and only at 0 does the radio talk again.
        sounds.Playing = false;
        for (int tick = 0; tick < gap; tick++)
        {
            radio.Tick(sounds);
        }

        Assert.Equal(0, radio.Countdown);
        Assert.Single(sounds.Played);
        radio.Tick(sounds);
        Assert.Equal(2, sounds.Played.Count);
    }

    [Fact]
    public void Missing_failed_and_stalled_playback_keep_the_same_gap_and_mission_random_stream()
    {
        IgiRandom silent = new(7u);
        IgiRandom failed = new(7u);
        IgiRandom stalled = new(7u);
        RadioRuntime a = CreateRadio("1", silent).Radio;
        RadioRuntime b = CreateRadio("1", failed).Radio;
        RadioRuntime c = CreateRadio("1", stalled).Radio;
        FakeSounds missing = new() { Failed = true };
        FakeSounds held = new() { Playing = true };
        for (int tick = 0; tick < 900; tick++)
        {
            a.Tick(null);
            b.Tick(missing);
            c.Tick(held);
            Assert.Equal((a.Countdown, silent.State), (b.Countdown, failed.State));
            Assert.Equal((a.Countdown, silent.State), (c.Countdown, stalled.State));
        }

        Assert.True(held.Played.Count >= 3);
        Assert.Equal(missing.Played, held.Played);
    }

    [Fact]
    public void A_save_or_level_reset_restores_the_sample_clock_without_reusing_an_output_voice()
    {
        RadioRuntime radio = CreateRadio("1").Radio;
        FakeSounds output = new() { Playing = true };
        SaveContext save = new() { Version = 1, States = new RadioStates(radio) };
        string Script() => Assert.IsType<string>(SaveScript.Create(radio.Task, save.Info(1, 0), save));
        string idle = Script();
        Assert.DoesNotContain("RadioTiming", idle, StringComparison.Ordinal);
        radio.Tick(output);
        for (int tick = 0; tick < 20; tick++)
        {
            radio.Tick(output);
        }

        int gap = radio.Countdown;
        radio.MarkLevelStart();
        string talking = Script();
        Assert.Contains("RadioTiming", talking, StringComparison.Ordinal);
        radio.ResetToLevelStart();
        Assert.Equal(1, output.Silenced);
        CheckRemaining();

        List<string> misread = [];
        Assert.True(SaveScript.Load(talking, radio.Task, save, misread).IsValid);
        Assert.Empty(misread);
        Assert.Equal(talking, Script());
        CheckRemaining();

        radio.ResetToLevelStart();
        Assert.True(SaveScript.Load(idle, radio.Task, save, misread).IsValid);
        Assert.Empty(misread);
        Assert.Equal(idle, Script());
        radio.Tick(null);
        Assert.InRange(radio.Countdown, 150, 299);

        void CheckRemaining()
        {
            for (int tick = 0; tick < 30; tick++)
            {
                radio.Tick(null);
                Assert.Equal(gap, radio.Countdown);
            }

            radio.Tick(null);
            Assert.Equal(gap - 1, radio.Countdown);
        }
    }

    [Fact]
    public void AnExplodedRadioCutsItsSoundAndShutsDownOnce()
    {
        (RadioRuntime radio, Action explode, _) = CreateRadio("1");
        FakeSounds sounds = new();
        radio.Tick(sounds);
        sounds.Playing = true;

        explode();
        radio.Tick(sounds);
        radio.Tick(sounds);

        Assert.False(radio.IsOn);
        Assert.Equal(1, sounds.Silenced);
        Assert.Equal("shutdown", sounds.Played[^1]);
        Assert.Equal(2, sounds.Played.Count);
    }

    [Fact]
    public void ARadioWithNoOnExpressionStaysOff()
    {
        (RadioRuntime radio, _, _) = CreateRadio(string.Empty);
        FakeSounds sounds = new();

        radio.Tick(sounds);

        Assert.False(radio.IsOn);
        Assert.Empty(sounds.Played);
    }

    private static (RadioRuntime Radio, Action Explode, IgiRandom Expected) CreateRadio(string onExpression, IgiRandom? random = null)
    {
        GameLoop loop = new();
        OpenIGI.Game.Flow.Igi1LevelTaskTypes.Register(loop.Types);
        QvmProgram script = QvmProgram.Read(QvmExpression.BuildProgram(
            QvmExpression.Call(
                "Task_DeclareParameters",
                QvmExpression.Text("Radio"),
                QvmExpression.Text("Position"), QvmExpression.Text("ObjectPos"),
                QvmExpression.Text("Radio sound 0"), QvmExpression.Text("String16"),
                QvmExpression.Text("Radio sound 1"), QvmExpression.Text("String16"),
                QvmExpression.Text("Radio sound 2"), QvmExpression.Text("String16"),
                QvmExpression.Text("Radio sound 3"), QvmExpression.Text("String16"),
                QvmExpression.Text("Shutdown sound"), QvmExpression.Text("String16"),
                QvmExpression.Text("On expression"), QvmExpression.Text("VarString")),
            QvmExpression.Call(
                "Task_New",
                QvmExpression.Int(3366),
                QvmExpression.Text("Radio"),
                QvmExpression.Text(string.Empty),
                QvmExpression.Real(1f), QvmExpression.Real(2f), QvmExpression.Real(3f),
                QvmExpression.Text("chatter0"),
                QvmExpression.Text("chatter1"),
                QvmExpression.Text("chatter2"),
                QvmExpression.Text("chatter3"),
                QvmExpression.Text("shutdown"),
                QvmExpression.Text(onExpression))));
        Assert.Equal(QvmError.None, new QvmInterpreter(script, loop.Natives).Run());

        DeclaredTask task = Assert.IsAssignableFrom<DeclaredTask>(loop.Tasks.FromId(3366));
        bool exploded = false;
        loop.Variables.BindBool(task, "isExploded", () => exploded, _ => { });
        RadioRuntime radio = RadioRuntime.Create(
            task, new LevelExpressionRuntime(loop.Variables), loop.Variables, random ?? new IgiRandom(7u));
        radio.SoundSeconds = static _ => 1.65;
        return (radio, () => exploded = true, new IgiRandom(7u));
    }

    private sealed class RadioStates(RadioRuntime radio) : ISaveStates
    {
        private readonly SavedStateGroup _group = new([radio]);

        public ISavedState? StateOf(GameTask task) => ReferenceEquals(task, radio.Task) ? _group : null;
    }

    private sealed class FakeSounds : IRadioSoundPlayer
    {
        public List<string> Played { get; } = [];

        public bool Playing { get; set; }

        public bool Failed { get; init; }

        public int Silenced { get; private set; }

        public object? Play(string sound, Vector3d positionUnits)
        {
            Played.Add(sound);
            return Failed ? null : sound;
        }

        public bool IsPlaying(object voice) => Playing;

        public void Silence(object voice) => Silenced++;
    }
}
