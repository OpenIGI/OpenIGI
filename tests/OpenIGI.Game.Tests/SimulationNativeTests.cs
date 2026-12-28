using OpenIGI.Audio;
using OpenIGI.Engine.Audio;
using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Vfs;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.World;
using OpenIGI.Scripting.Qvm;
using OpenIGI.Scripting.Runtime;
using Xunit;
using static OpenIGI.Scripting.Qvm.QvmExpression;

namespace OpenIGI.Game.Tests;

public sealed class SimulationNativeTests
{
    [Fact]
    public void A_preview_script_writes_only_its_private_catalogue_and_selection_until_adoption()
    {
        GameLoop loop = new();
        MissionRegistry preview = new();
        GameMissionState previewChoice = new();
        MissionRegistry live = new();
        GameMissionState liveChoice = new();
        SimulationTitle.RegisterNatives(loop, preview, previewChoice);
        Run(loop, Define(7), Call(GameMissionState.SetMissionNative, Int(7)));

        Assert.Equal(7, Assert.Single(preview.Missions).Id);
        Assert.Equal(7, previewChoice.PendingMissionId);
        Assert.Empty(live.Missions);
        Assert.Equal(0, liveChoice.PendingMissionId);

        SimulationTitle.RegisterNatives(loop, live, liveChoice);
        Run(loop, Define(9), Call(GameMissionState.SetMissionNative, Int(9)));
        Assert.Equal(9, Assert.Single(live.Missions).Id);
        Assert.Equal(9, liveChoice.PendingMissionId);
        Assert.Equal(7, Assert.Single(preview.Missions).Id);
        Assert.Equal(7, previewChoice.PendingMissionId);

        static QvmExpression Define(int id) => Call(
            MissionRegistry.DefineMissionNative, Int(id), Text("name"), Text("description"), Text("tag"), Int(0),
            Text("level"), Text("common"), Text("level"), Text("common"), Text("models"), Text("briefing"));
    }

    [Fact]
    public void Music_natives_return_the_same_script_result_before_and_after_the_audio_player_is_bound()
    {
        using NullAudioDevice device = new();
        VirtualFileSystem files = new();
        SoundBank bank = new(files, null);
        MusicPlayer music = new(new SoundSystem(device, bank, files, null)) { Enabled = true, Volume = 1f };
        GameLoop loop = new();
        MissionRegistry catalogue = new();
        GameMissionState choice = new();
        SimulationTitle.RegisterNatives(loop, catalogue, choice);
        Invoke(Call(GameMusicNatives.EnableNative));
        Invoke(Call(GameMusicNatives.DisableNative));
        Invoke(Call(GameMusicNatives.SetVolumeNative, Real(0.25f)));
        Assert.True(music.Enabled);
        Assert.Equal(1f, music.Volume);

        SimulationTitle.RegisterNatives(loop, catalogue, choice, music);
        Invoke(Call(GameMusicNatives.DisableNative));
        Assert.False(music.Enabled);
        Invoke(Call(GameMusicNatives.SetVolumeNative, Real(0.25f)));
        Assert.Equal(0.25f, music.Volume);
        Invoke(Call(GameMusicNatives.EnableNative));
        Assert.True(music.Enabled);

        void Invoke(QvmExpression command)
        {
            Run(loop, Call(GameMissionState.SetMissionNative, Int(0)), Call(GameMissionState.SetMissionNative, command));
            Assert.Equal(1, choice.PendingMissionId);
        }
    }

    private static void Run(GameLoop loop, params QvmExpression[] statements)
    {
        QvmProgram script = QvmProgram.Read(BuildProgram(statements));
        Assert.Equal(QvmError.None, new QvmInterpreter(script, loop.Natives).Run());
    }
}
