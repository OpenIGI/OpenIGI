using OpenIGI.Game.CloseCombat.Animation;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>The marks a motion take carries: read in order, spans closed, and kinds this build does not know skipped.</summary>
public sealed class MotionLibraryEventTests
{
    /// <summary>A take's marks read back as written, and an unknown kind is left out rather than failing the file.</summary>
    [Fact]
    public void ATakesMarksAreRead()
    {
        string bone = "[0,0,0,0,0,0,1]";
        string[] names =
        [
            "Pelvis", "Spine", "Spine1", "Spine2", "Neck", "Head",
            "L_Clavicle", "L_UpperArm", "L_Forearm", "L_Hand", "R_Clavicle", "R_UpperArm", "R_Forearm", "R_Hand",
            "L_Thigh", "L_Calf", "L_Foot", "L_Toe0", "R_Thigh", "R_Calf", "R_Foot", "R_Toe0",
            "Neck1", "HeadNub", "L_Finger2", "L_Finger21", "L_Finger22", "L_Finger2Nub", "R_Finger2", "R_Finger21", "R_Finger22",
            "R_Finger2Nub", "L_Toe0Nub", "R_Toe0Nub",
        ];
        string frame = "{" + string.Join(",", names.Select(name => $"\"{name}\":{bone}")) + "}";
        const string Events = """
            [{"kind": "hit", "at": 0.5},
             {"kind": "window", "at": 0.6, "end": 0.9, "side": "low"},
             {"kind": "fail", "at": 0.9, "variant": 3},
             {"kind": "somethingnew", "at": 0.95}]
            """;
        string json = "{\"stand\": " + frame + ", \"takes\": {\"chain\": {\"duration\": 1.25, \"attacker\": [" + frame + ", " + frame
            + "], \"events\": " + Events + "}}}";
        string path = Path.Combine(Path.GetTempPath(), $"motion-events-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, json);
        try
        {
            MotionLibrary library = Assert.IsType<MotionLibrary>(MotionLibrary.Load(path));
            Assert.True(library.TryGet("chain", out MotionTake? take));

            Assert.Equal(3, take.Events.Count);
            Assert.Equal(new MotionEvent(MotionEventKind.Hit, 0.5f, 0.5f, MotionWindowSide.None, 0), take.Events[0]);
            MotionEvent window = Assert.NotNull(take.First(MotionEventKind.Window));
            Assert.Equal(MotionWindowSide.Low, window.Side);
            Assert.True(window.Spans(0.75f));
            Assert.False(window.Spans(0.95f));
            Assert.Equal(3, take.First(MotionEventKind.Fail)?.Variant);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
