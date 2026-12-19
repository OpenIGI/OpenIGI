using OpenIGI.Core.Numerics;
using OpenIGI.Game.CloseCombat;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>Finishing off a body out cold.</summary>
public sealed class CoupDeGraceTests
{
    private static readonly double Metre = WorldUnits.FromMetres(1.0);

    /// <summary>Only a body out cold, in reach and faced is offered.</summary>
    [Fact]
    public void OnlyABodyOutColdInReachAndFacedIsOffered()
    {
        CoupDeGrace finisher = new();
        Body faced = new(1, new Vector3d(0.0, 1.0 * Metre, 0.0));
        Body dead = new(2, new Vector3d(0.0, 0.8 * Metre, 0.0)) { IsOut = false };
        Body far = new(3, new Vector3d(0.0, 2.0 * Metre, 0.0));
        Body aside = new(4, new Vector3d(0.6 * Metre, 0.6 * Metre, 0.0));

        Assert.Same(faced, finisher.Offer(Vector3d.Zero, 0f, [dead, far, aside, faced]));
        Assert.Null(finisher.Offer(Vector3d.Zero, 0f, [dead, far, aside]));
    }

    /// <summary>The blow lands once, at its fraction of the take, and the finisher is held to the take's end.</summary>
    [Fact]
    public void TheBlowLandsAtItsMoment()
    {
        CoupDeGrace finisher = new();
        Body body = new(1, new Vector3d(0.0, Metre, 0.0));
        finisher.Begin(body, Vector3d.Zero);

        float killedAt = -1f;
        int ticks = 0;
        while (finisher.Busy && ticks++ < 200)
        {
            if (finisher.Tick(1f / 30f).HasFlag(CoupDeGraceMoments.Killed))
            {
                killedAt = finisher.Progress;
            }
        }

        Assert.False(body.IsOut);
        Assert.Equal(1, body.Finishes);
        Assert.InRange(killedAt, CoupDeGrace.KillFraction, CoupDeGrace.KillFraction + (1f / 30f / CoupDeGrace.Seconds));
        Assert.InRange(ticks / 30f, CoupDeGrace.Seconds - 0.05f, CoupDeGrace.Seconds + 0.05f);
    }

    private sealed class Body(int id, Vector3d hips) : IFinishableBody
    {
        public int Id { get; } = id;

        public Vector3d Hips { get; } = hips;

        public bool IsOut { get; set; } = true;

        public int Finishes { get; private set; }

        public void FinishOff(Vector3d attacker)
        {
            IsOut = false;
            Finishes++;
        }
    }
}
