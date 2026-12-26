using System.Security.Cryptography;
using OpenIGI.Core.Numerics;
using OpenIGI.Presentation.Igi1.World;
using Xunit;

namespace OpenIGI.Game.Igi1.Tests;

public sealed class MinimiBeltTests
{
    private static readonly Vector3f Seated = new(0, .1425f, -.1115f);
    private static readonly Vector3f Gravity = new(0, 0, -9.81f);

    [Fact]
    public void OneShotAdvancesOnePitchEvenWhenRenderedRepeatedly()
    {
        MinimiBelt belt = new(default);
        belt.Advance(0, 17, 3, false, Seated, Matrix3f.Identity, Gravity);
        Assert.Equal(3, belt.Visible);
        Assert.False(belt.BoxLoaded);
        Vector3f inlet = belt.Position(0);
        belt.Advance(.02, 18, 2, false, Seated, Matrix3f.Identity, Gravity);
        belt.Advance(.05, 18, 2, false, Seated, Matrix3f.Identity, Gravity);
        Vector3f midway = belt.Position(0);
        Assert.InRange(midway.X - inlet.X, .004f, .008f);
        belt.Advance(.05, 18, 2, false, Seated, Matrix3f.Identity, Gravity);
        Assert.Equal(midway, belt.Position(0));
        belt.Advance(.10, 18, 2, false, Seated, Matrix3f.Identity, Gravity);
        Assert.Equal(2, belt.Visible);
        Assert.Equal(inlet, belt.Position(0));
        belt.Advance(.12, 19, 1, false, Seated, Matrix3f.Identity, Gravity);
        belt.Advance(.22, 19, 1, false, Seated, Matrix3f.Identity, Gravity);
        Assert.Equal(1, belt.Visible);
        Assert.Equal(inlet, belt.RoundPose(0).TransformPoint(inlet));
        belt.Advance(.23, 20, 0, false, Seated, Matrix3f.Identity, Gravity);
        belt.Advance(.32, 20, 0, false, Seated, Matrix3f.Identity, Gravity);
        Assert.Equal(0, belt.Visible);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void ReleaseFollowsBoxThenThreadsAndSettles(int fps)
    {
        MinimiBelt belt = new(default);
        belt.Advance(0, 0, 55, false, Seated, Matrix3f.Identity, Gravity);
        Vector3f inlet = belt.Position(0);
        for (int i = 1; i <= 2 * fps; i++)
        {
            double time = (double)i / fps;
            float drop = Math.Clamp((float)(.8 - Math.Abs(time - .8)), 0, .3f);
            Vector3f box = Seated - (Vector3f.UnitZ * drop);
            belt.Advance(time, 0, 55, true, box, Matrix3f.Identity, Gravity);
            Assert.Equal(MinimiBelt.Count, belt.Visible);
            if (i == fps)
            {
                Assert.True(belt.Detached);
                Assert.True(belt.Position(0).Z < inlet.Z - .24f);
                Assert.InRange(MathF.Abs(belt.Position(8).Z + .335f), 0, .001f);
            }

            for (int j = 0; j + 1 < belt.Visible; j++)
            {
                float length = Vector3f.Distance(belt.Position(j), belt.Position(j + 1));
                Assert.InRange(length, .008f, .018f);
                Assert.True(float.IsFinite(belt.LinkPose(j).M14));
            }
        }

        Assert.False(belt.Detached);
        Assert.Equal(inlet, belt.Position(0));
    }

    [Fact]
    public void CancelAndTimeDiscontinuityClearLooseState()
    {
        MinimiBelt belt = new(default);
        belt.Advance(0, 0, 0, true, Seated, Matrix3f.Identity, Gravity);
        Assert.Equal(0, belt.Visible);
        belt.Advance(.1, 0, 0, true, Seated - (.3f * Vector3f.UnitZ), Matrix3f.Identity, Gravity, 20);
        Assert.True(belt.Detached);
        Assert.True(belt.BoxLoaded);
        belt.Advance(.12, 0, 0, false, Seated, Matrix3f.Identity, Gravity);
        Assert.False(belt.Detached);
        Assert.Equal(0, belt.Visible);
        belt.Advance(2, 55, 10, false, Seated, Matrix3f.Identity, Gravity);
        Assert.Equal(MinimiBelt.Count, belt.Visible);
        Assert.Equal(new Vector3f(-.019f, .1425f, .038f), belt.Position(0));
    }

    [Fact]
    public void ShortReloadOnlyShowsAvailableRounds()
    {
        MinimiBelt belt = new(default);
        belt.Advance(0, 0, 2, true, Seated, Matrix3f.Identity, Gravity, 3);
        Vector3f dropped = Seated - (.3f * Vector3f.UnitZ);
        belt.Advance(.1, 0, 2, true, dropped, Matrix3f.Identity, Gravity, 3);
        Assert.False(belt.BoxLoaded);
        Assert.Equal(5, belt.Visible);
        Assert.InRange(belt.Position(4).Z, -.336f, -.334f);
    }

    [Theory]
    [InlineData(3, true)]
    [InlineData(2, false)]
    [InlineData(int.MaxValue, false)]
    [InlineData(600000, false)]
    public void RangesRequireMatchingMeshAndWholeTriangles(int start, bool valid)
    {
        using MemoryStream stream = new();
        using BinaryWriter writer = new(stream);
        writer.Write("BLT1"u8);
        writer.Write(SHA256.HashData("mesh"u8));
        writer.Write(start);
        writer.Write(3);
        writer.Write(3);
        writer.Write(3);
        writer.Write(9);
        byte[] bytes = stream.ToArray();
        Assert.Equal(valid, BeltRanges.Read(bytes, "mesh"u8, 54, 9).HasValue);
        Assert.Null(BeltRanges.Read(bytes, "other"u8, 54, 9));
        Assert.Null(BeltRanges.Read(bytes, "mesh"u8, 53, 9));
        Assert.Null(BeltRanges.Read(bytes, "mesh"u8, 54, 6));
    }
}
