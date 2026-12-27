using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;
using OpenIGI.Presentation.Rendering;
using Xunit;

namespace OpenIGI.Presentation.Tests;

/// <summary>Quantitative checks on the diffuser fragments in the impact pool.</summary>
public sealed class LampGlassTests
{
    private static readonly LampHit Hit = new(0, new(0.13, 0, 2.955), -Vector3d.UnitZ, Vector3d.UnitX, 0.6, 0.08, true);

    [Fact]
    public void FullFractureAccountsForGlassAreaAndChipStaysLocal()
    {
        ImpactParticle[] whole = Pieces(Hit);
        ImpactParticle[] chips = Pieces(Hit with { Destroyed = false });
        Assert.InRange(whole.Length, 8, 120);
        Assert.InRange(chips.Length, 1, 16);
        Assert.Equal(1.2 * 0.16, whole.Sum(Area), precision: 4);
        Assert.Equal(0.072 * 0.072, chips.Sum(Area), precision: 5);
        Assert.All(chips, p => Assert.True((p.Position / WorldScene.UnitsPerMetre - Hit.Point).Length < 0.055));
        Assert.All(whole, p => Assert.True(p.Velocity.Z < 0 && p.GlassSpin.Length > 0));
    }

    [Fact]
    public void LargePanelsKeepSmallShardsAndABoundedParticleCount()
    {
        ImpactParticle[] shards = Pieces(Hit with { HalfLength = 1.8, HalfWidth = 0.6 });
        Assert.InRange(shards.Length, 1, 160);
        const double limit = 0.12 * WorldScene.UnitsPerMetre;
        Assert.All(shards, p =>
        {
            Assert.True((p.GlassA - p.GlassB).Length < limit);
            Assert.True((p.GlassB - p.GlassC).Length < limit);
            Assert.True((p.GlassC - p.GlassA).Length < limit);
        });
        Assert.Contains(shards, p => p.Position.X < -WorldScene.UnitsPerMetre);
        Assert.Contains(shards, p => p.Position.X > WorldScene.UnitsPerMetre);
    }

    [Fact]
    public void SpinPreservesShapeAndSweepReboundsThenSettles()
    {
        ImpactParticle p = Pieces(Hit)[0];
        double area = Area(p);
        Vector3d original = p.GlassA;
        LampGlass.Advance(ref p, null);
        Assert.NotEqual(original, p.GlassA);
        Assert.Equal(area, Area(p), precision: 8);
        p.PreviousPosition = new Vector3d(0, 0, 100);
        p.Position = new Vector3d(0, 0, -300);
        p.Velocity = new Vector3f(0, 0, -400);
        LampGlass.Advance(ref p, Floor);
        Assert.True(p.Position.Z > 0);
        Assert.InRange(p.Velocity.Z, 1f, 150f);
        Assert.False(p.Settled);
        p.PreviousPosition = p.Position;
        p.Position = new Vector3d(0, 0, -30);
        p.Velocity = new Vector3f(0, 0, -40);
        LampGlass.Advance(ref p, Floor);
        Assert.True(p.Settled);
        Assert.Equal(Vector3f.Zero, p.Velocity);
        Assert.Equal(0d, p.GlassA.Z, precision: 6);
        Assert.Equal(area, Area(p), precision: 8);

        static bool Floor(Vector3d from, Vector3d to, out WorldRayHit hit)
        {
            hit = new WorldRayHit(default, Vector3f.UnitZ, from.Z);
            return from.Z > 0 && to.Z <= 0;
        }
    }

    private static ImpactParticle[] Pieces(LampHit hit) =>
        LampGlass.Fracture(hit, new Vector3d(0, 0, 3), Vector3d.UnitZ, new IgiRandom(47)).ToArray();

    private static double Area(ImpactParticle p) =>
        Vector3d.Cross(p.GlassB - p.GlassA, p.GlassC - p.GlassA).Length / (2 * WorldScene.UnitsPerMetre * WorldScene.UnitsPerMetre);
}
