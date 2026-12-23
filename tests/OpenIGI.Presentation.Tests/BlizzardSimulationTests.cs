using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;
using Xunit;

namespace OpenIGI.Presentation.Tests;

/// <summary>Holds the blizzard to being weather: repeatable, within its budget, carried by the air, and driven by its dial.</summary>
public sealed class BlizzardSimulationTests
{
    private static readonly Vector3d Eye = new(1000.0, -2000.0, 10.0);

    private static readonly BlizzardLight Light = new(Vector3f.UnitZ, new Vector3f(1f, 1f, 1f), new Vector3f(0.5f, 0.5f, 0.5f), 1f, 0f);

    private static BlizzardSimulation Run(BlizzardSettings settings, int ticks, Vector3d? eye = null)
    {
        BlizzardSimulation simulation = new();
        for (int i = 0; i < ticks; i++)
        {
            simulation.Tick(eye ?? Eye, settings, ground: 0.0, groundCast: null, unitsPerMetre: 1.0);
        }

        return simulation;
    }

    [Fact]
    public void EveryMeshFitsASixteenBitIndexBuffer()
    {
        Assert.True(BlizzardRenderer.MaximumNearFlakes * 4 <= ushort.MaxValue + 1);
        Assert.True(BlizzardRenderer.MaximumFarFlakes * 4 <= ushort.MaxValue + 1);
        Assert.True(BlizzardRenderer.MaximumDrifts * 4 <= ushort.MaxValue + 1);
    }

    [Fact]
    public void AFullBlizzardFitsItsBudget()
    {
        BlizzardSettings storm = new() { Intensity = 1f };
        Assert.True(storm.NearFlakeCount() <= BlizzardRenderer.MaximumNearFlakes, "the close column outgrows its mesh");
        Assert.True(storm.FarFlakeCount() <= BlizzardRenderer.MaximumFarFlakes, "the far box outgrows its mesh");
        Assert.True(storm.DriftCountNow() <= BlizzardRenderer.MaximumDrifts);
    }

    [Fact]
    public void TheSameSecondsGiveTheSameSnow()
    {
        BlizzardSettings settings = new();
        BlizzardSimulation first = Run(settings, 90);
        BlizzardSimulation second = Run(settings, 90);

        Assert.Equal(first.NearActive, second.NearActive);
        Assert.Equal(first.FarActive, second.FarActive);
        for (int i = 0; i < first.NearActive; i++)
        {
            Assert.Equal(first.Near[i].Position, second.Near[i].Position);
        }
    }

    [Fact]
    public void TheDialTakesTheSnowFromStillAirToAGale()
    {
        BlizzardSimulation still = Run(new BlizzardSettings { Intensity = 0f }, 90);
        BlizzardSimulation light = Run(new BlizzardSettings { Intensity = 0.3f }, 90);
        BlizzardSimulation storm = Run(new BlizzardSettings { Intensity = 1f }, 90);

        Assert.Equal(0, still.NearActive);
        Assert.True(storm.NearActive > light.NearActive, "a blizzard should hold more snow than a light fall");
        Assert.True(storm.FarActive > light.FarActive);
        Assert.Equal(0, light.DriftsActive);
        Assert.True(storm.DriftsActive > 0, "a full blizzard should blow snow through the air");

        static float Speed((float X, float Y, float Z) w) => MathF.Sqrt((w.X * w.X) + (w.Y * w.Y));
        Assert.True(Speed(storm.Wind) > Speed(light.Wind) * 2f, "the gale should grow with the dial");
    }

    [Fact]
    public void WindChangesDoNotMoveTheEddiesRetroactively()
    {
        Vector3d travel = new(1234.5, 432.1, 0.0);
        Vector3f calm = BlizzardSimulation.AirAt(default, Eye, 2f, 0.5f, 600f, travel);
        Vector3f gust = BlizzardSimulation.AirAt((9f, -3f, 0f), Eye, 2f, 0.5f, 600f, travel);
        Assert.Equal(calm.X + 9f, gust.X, 4);
        Assert.Equal(calm.Y - 3f, gust.Y, 4);
        Assert.Equal(calm.Z, gust.Z, 4);
    }

    [Fact]
    public void FineGroundKeepsTheOpenSideOfADoorwayClearOfTheCoarseRoof()
    {
        BlizzardSimulation snow = new();
        snow.SetShelter(ShelterHeightField.FromHeights(
            Enumerable.Repeat(14f, 64).ToArray(), 8, 8, Eye.X - 4.0, Eye.Y - 4.0, 1.0));
        snow.NearGround = ShelterHeightField.FromHeights(
            Enumerable.Repeat(7f, 4096).ToArray(), 64, 64, Eye.X - 4.0, Eye.Y - 4.0, 0.125);
        snow.Tick(Eye, new BlizzardSettings(), 0.0, null, 1.0);
        Assert.All(snow.Near.Take(snow.NearActive), flake => Assert.False(flake.Hidden));
    }

    [Fact]
    public void StillAirHasNoBlownSheets()
    {
        BlizzardSettings settings = new() { WindScale = 0f };
        Assert.Equal(0, settings.DriftCountNow());
        Assert.Equal(Vector3f.Zero, settings.MeanWind());
        Assert.True(settings.NearFlakeCount() > 0);
    }

    [Fact]
    public void AHighRoofNeverPushesFlakesOutOfTheirBox()
    {
        BlizzardSettings settings = new();
        BlizzardSimulation snow = new()
        {
            NearGround = ShelterHeightField.FromHeights(
                Enumerable.Repeat(18f, 64).ToArray(), 8, 8, Eye.X - 4.0, Eye.Y - 4.0, 1.0),
        };
        snow.Tick(Eye, settings, 0.0, null, 1.0);
        BlizzardSimulation.Box box = BlizzardSimulation.NearBox(Eye, settings);
        for (int i = 0; i < snow.NearActive; i++)
        {
            Assert.True(snow.Near[i].Hidden);
            Assert.InRange(snow.Near[i].Position.Z, box.Bottom, box.Bottom + box.Height);
        }
    }

    [Fact]
    public void FlakesLandOnTheRaisedSurfaceAndDoNotCollectInACeilingBand()
    {
        BlizzardSettings settings = new() { WindScale = 0f, TurbulenceScale = 0f };
        BlizzardSimulation snow = new() { CoverDepth = 0.3f };
        Vector3d eye = new(0.0, 0.0, 1.6);
        snow.Tick(eye, settings, 0.0, null, 1.0);
        for (int i = 0; i < snow.NearActive; i++)
        {
            snow.Near[i].Position = new Vector3d(0.0, 0.0, 0.28);
        }

        snow.Tick(eye, settings, 0.0, null, 1.0);
        int lower = 0;
        for (int i = 0; i < snow.NearActive; i++)
        {
            ref BlizzardFlake flake = ref snow.Near[i];
            Assert.InRange(flake.Position.Z, 0.3, 2.9);
            Assert.Equal(flake.Position, flake.Previous);
            lower += flake.Position.Z < 1.6 ? 1 : 0;
        }

        Assert.InRange(lower, snow.NearActive / 3, snow.NearActive * 2 / 3);
    }

    [Fact]
    public void AGaleDoesNotEmptyTheColumn()
    {
        // The flakes wrap round the column rather than being born into it and dying out of it, so a wind that
        // carries them out of one side faster than any spawn could refill it leaves the density as it was.
        BlizzardSettings settings = new() { Intensity = 1f, WindScale = 2f };
        BlizzardSimulation storm = Run(settings, 300);
        BlizzardSimulation.Box box = BlizzardSimulation.NearBox(Eye, settings);

        int inside = 0;
        for (int i = 0; i < storm.NearActive; i++)
        {
            Vector3d p = storm.Near[i].Position;
            if (Math.Abs(p.X - box.CentreX) <= box.HalfWidth + 1e-6
                && Math.Abs(p.Y - box.CentreY) <= box.HalfWidth + 1e-6
                && p.Z >= box.Bottom - 1e-6
                && p.Z <= box.Bottom + box.Height + 1e-6)
            {
                inside++;
            }
        }

        Assert.Equal(storm.NearActive, inside);
    }

    [Fact]
    public void AFlakeKeepsItsSlotForLife()
    {
        // Each slot is where that flake's vertices are drawn from frame to frame, so a slot that suddenly held
        // another flake would be read as one flake leaping across the view. A tick moves a flake no further than
        // its own flight, unless it was put elsewhere -- and then it is flagged as having no motion to report.
        BlizzardSettings settings = new() { Intensity = 1f };
        BlizzardSimulation snow = Run(settings, 30);
        for (int tick = 0; tick < 60; tick++)
        {
            snow.Tick(Eye, settings, 0.0, null, 1.0);
            for (int i = 0; i < snow.NearActive; i++)
            {
                ref BlizzardFlake flake = ref snow.Near[i];
                double step = Distance(flake.Position, flake.Previous);
                Assert.True(step < 1.5, $"flake {i} jumped {step} m in a tick");
            }
        }
    }

    [Fact]
    public void AFlakeSettlesAtItsOwnPaceInStillAir()
    {
        BlizzardSettings calm = new()
        {
            Intensity = 1f,
            WindScale = 0f,
            TurbulenceScale = 0f,
        };
        BlizzardSimulation snow = Run(calm, 90);
        for (int i = 0; i < snow.NearActive; i++)
        {
            ref BlizzardFlake flake = ref snow.Near[i];
            Assert.Equal(-flake.Terminal, flake.Velocity.Z, 2);
            Assert.Equal(0f, flake.Velocity.X, 3);
        }
    }

    [Fact]
    public void TheEddiesNeitherGatherNorScatterTheSnow()
    {
        // A curl has no sources and no sinks: the eddies stir the snow without piling it up anywhere. Taken from
        // differenced potentials the field is divergence-free only to the differencing's error, so the measure is
        // how the divergence compares with how fast the field shears, summed over many points.
        const float H = 0.01f;
        (float X, float Y, float Z) still = (0f, 0f, 0f);
        float divergence = 0f;
        float shear = 0f;
        for (int sample = 0; sample < 64; sample++)
        {
            Vector3d at = new(sample * 0.73, sample * -1.31, sample * 0.29);
            Vector3f dx = (Air(at.X + H, at.Y, at.Z) - Air(at.X - H, at.Y, at.Z)) * (0.5f / H);
            Vector3f dy = (Air(at.X, at.Y + H, at.Z) - Air(at.X, at.Y - H, at.Z)) * (0.5f / H);
            Vector3f dz = (Air(at.X, at.Y, at.Z + H) - Air(at.X, at.Y, at.Z - H)) * (0.5f / H);
            divergence += MathF.Abs(dx.X + dy.Y + dz.Z);
            shear += dx.Length + dy.Length + dz.Length;
        }

        Assert.True(divergence < shear * 0.1f, $"the eddies diverge by {divergence} against a shear of {shear}");

        Vector3f Air(double x, double y, double z) =>
            BlizzardSimulation.AirAt(still, new Vector3d(x, y, z), turbulence: 1f, eddyScale: 1f, eddyTime: 0f);
    }

    [Fact]
    public void FlakesStayAboveTheGroundTheyLandOn()
    {
        BlizzardSimulation storm = Run(new BlizzardSettings { Intensity = 1f }, 150, new Vector3d(0.0, 0.0, 1.6));
        for (int i = 0; i < storm.NearActive; i++)
        {
            Assert.True(storm.Near[i].Position.Z >= 0.0, $"flake {i} fell through the ground");
        }

        for (int i = 0; i < storm.FarActive; i++)
        {
            Assert.True(storm.Far[i].Position.Z >= 0.0, $"far flake {i} fell through the ground");
        }
    }

    [Fact]
    public void AFlakeIsDrawnFromItsOwnSlotAndCollapsedWhenItWasPutThere()
    {
        BlizzardSettings settings = new() { Intensity = 1f };
        BlizzardSimulation snow = Run(settings, 2);
        Vertex3D[] vertices = new Vertex3D[BlizzardRenderer.MaximumNearFlakes * 4];

        // Every flake has just been placed, so the first frame draws every one as a point.
        BlizzardGeometry.BuildNear(vertices, snow.Near, snow.NearActive, settings, Eye, 1f, Light);
        for (int i = 0; i < snow.NearActive * 4; i += 4)
        {
            Assert.Equal(vertices[i].Position, vertices[i + 1].Position);
        }

        // A few frames on, a flake in the middle of the column is drawn whole round its own position.
        for (int frame = 0; frame < 3; frame++)
        {
            BlizzardGeometry.BuildNear(vertices, snow.Near, snow.NearActive, settings, Eye, 1f, Light);
        }

        int whole = 0;
        for (int i = 0; i < snow.NearActive; i++)
        {
            Vertex3D first = vertices[i * 4];
            Vertex3D second = vertices[(i * 4) + 1];
            if (first.Position != second.Position)
            {
                whole++;
                Vector3d p = snow.Near[i].Position;
                Vector3f centre = (first.Position + second.Position) * 0.5f;
                Assert.True(
                    Distance(p, new Vector3d(Eye.X + centre.X, Eye.Y + centre.Y, Eye.Z + centre.Z)) < 0.05,
                    $"flake {i} is drawn away from where it is");
            }
        }

        Assert.True(whole > snow.NearActive / 2, "most of the column should be drawn whole");
    }

    private static double Distance(Vector3d a, Vector3d b)
    {
        double dx = a.X - b.X;
        double dy = a.Y - b.Y;
        double dz = a.Z - b.Z;
        return Math.Sqrt((dx * dx) + (dy * dy) + (dz * dz));
    }
}
