using OpenIGI.Core.Numerics;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.CloseCombat.Front;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>Soldiers squaring up in arm's reach, and the fight they start and end.</summary>
public sealed class FrontMeleeTests
{
    private static readonly double Metre = WorldUnits.FromMetres(1.0);

    /// <summary>A soldier in reach swings once its clock reaches the swing, and one out of reach never does.</summary>
    [Fact]
    public void ASoldierInReachSwingsAfterItsClock()
    {
        FrontMelee melee = new();
        Foe near = new(1, new Vector3d(0.0, 1.0 * Metre, 0.0));
        Foe far = new(2, new Vector3d(0.0, 3.0 * Metre, 0.0));
        ICloseCombatTarget? swung = null;
        int ticks = 0;
        for (; ticks < 200 && swung is null; ticks++)
        {
            swung = melee.Tick(1f / 30f, Vector3d.Zero, [near, far]);
        }

        Assert.Same(near, swung);
        Assert.InRange(ticks / 30f, FrontMelee.SwingSeconds - 0.05f, FrontMelee.SwingSeconds + 0.05f);
        Assert.Equal(FrontSide.Front, FrontMelee.SideOf(Vector3d.Zero, 0f, near.Position));
        Assert.Equal(FrontSide.Right, FrontMelee.SideOf(Vector3d.Zero, 0f, new Vector3d(Metre, 0.0, 0.0)));
    }

    /// <summary>A fight on a foe takes it on keeping what it holds, and an answered chain finishes it where the fight ends.</summary>
    [Fact]
    public void AnAnsweredFightFinishesItsFoe()
    {
        FrontFightDriver driver = new() { AnswersItself = true };
        Foe foe = new(3, new Vector3d(0.0, 1.0 * Metre, 0.0));
        Assert.Same(foe, driver.Offer(Vector3d.Zero, 0f, [foe], (_, _) => true));

        driver.Attack(foe, lethal: false);
        Assert.True(foe.Confronted);
        for (int tick = 0; tick < 600 && driver.Busy; tick++)
        {
            driver.Tick(1f / 30f, FrontKey.None, Vector3d.Zero, 0f);
        }

        Assert.False(driver.Busy);
        Assert.Equal(CloseCombatOutcome.Unconscious, foe.Outcome);
        Assert.Equal("cc_attack_high_finish", foe.LastTake);
    }

    private sealed class Foe(int id, Vector3d position) : ICloseCombatTarget
    {
        public int Id { get; } = id;

        public Vector3d Position { get; } = position;

        public float Facing => MathF.PI;

        public bool IsDown => Outcome is not null;

        public bool IsExempt => false;

        public bool PoseAllows => true;

        public bool FightsBack => true;

        public bool Confronted { get; private set; }

        public CloseCombatOutcome? Outcome { get; private set; }

        public string? LastTake { get; private set; }

        public void Confront() => Confronted = true;

        public void Seize(CloseCombatMove move)
        {
        }

        public void Hold(in CloseCombatHold hold) => LastTake = hold.Take;

        public void Finish(CloseCombatOutcome outcome, CloseCombatMove move, Vector3d attacker) => Outcome = outcome;

        public void Free()
        {
        }
    }
}
