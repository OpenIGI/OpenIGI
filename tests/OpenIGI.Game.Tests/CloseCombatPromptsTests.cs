using OpenIGI.Core.Numerics;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.CloseCombat.Front;
using OpenIGI.Game.Player;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>The close-combat prompts: every action open its own row with its own key, and nothing while there is nothing to press.</summary>
public sealed class CloseCombatPromptsTests
{
    private const float Step = 1f / 30f;
    private static readonly Foe Soldier = new(7, new Vector3d(100.0, 200.0, 0.0));

    /// <summary>A takedown offers its move on the use key, and the lethal choice on fire as a row of its own.</summary>
    [Fact]
    public void ATakedownOffersEachKeyItsOwnRow()
    {
        CloseCombatPrompt prompt = CloseCombatPrompts.Takedown(Soldier, CloseCombatMove.Choke, CloseCombatPrompts.Verb(CloseCombatMove.NeckSnap));

        Assert.Equal(
            [new CloseCombatPromptRow(PlayerAction.Activate, "Choke out"), new CloseCombatPromptRow(PlayerAction.Fire, "Snap neck")],
            prompt.Rows);
        Assert.True(prompt.AnchorUnits.Z > Soldier.Position.Z, "over his head");
        Assert.False(prompt.IsTimed);
    }

    /// <summary>A choke is pressed through: its row fills with the presses, and the neck break is offered once enough are in.</summary>
    [Fact]
    public void AChokeIsMashedAndOpensTheKill()
    {
        CloseCombatClock clock = new(CloseCombatMove.Choke);
        Assert.Null(CloseCombatPrompts.Hold(Soldier, clock));

        clock.Restore(CloseCombatPhase.Hold, 0.1f, presses: 1);
        CloseCombatPrompt early = CloseCombatPrompts.Hold(Soldier, clock)!.Value;
        CloseCombatPromptRow struggle = Assert.Single(early.Rows);
        Assert.Equal(CloseCombatPress.Mash, struggle.Press);
        Assert.Equal(clock.PressProgress, struggle.Progress);

        clock.Restore(CloseCombatPhase.Hold, 0.1f, presses: CloseCombatClock.KillAllowedPresses);
        CloseCombatPrompt late = CloseCombatPrompts.Hold(Soldier, clock)!.Value;
        Assert.Equal(new CloseCombatPromptRow(PlayerAction.Fire, "Snap neck"), late.Rows[1]);
    }

    /// <summary>A fight's window is one timed row on the key it wants, its ring the time left; between windows nothing is offered.</summary>
    [Fact]
    public void AFightsWindowIsTimed()
    {
        FrontFight fight = FrontFight.Attack(FrontFoe.Guard, low: false, lethal: false);
        Assert.Null(CloseCombatPrompts.Fight(Soldier, fight));

        for (int tick = 0; tick < 600 && fight.Wanted == FrontKey.None; tick++)
        {
            fight.Tick(Step, FrontKey.None);
        }

        CloseCombatPrompt prompt = CloseCombatPrompts.Fight(Soldier, fight)!.Value;
        CloseCombatPromptRow row = Assert.Single(prompt.Rows);
        Assert.Equal(PlayerAction.MoveUp, row.Key);
        Assert.Equal(CloseCombatPress.Timed, row.Press);
        Assert.InRange(row.Progress!.Value, 0f, 1f);
        Assert.True(prompt.IsTimed);

        float before = row.Progress.Value;
        fight.Tick(Step * 0.25f, FrontKey.None);
        if (CloseCombatPrompts.Fight(Soldier, fight) is { } later)
        {
            Assert.True(later.Rows[0].Progress < before, "the time left runs down");
        }
    }

    /// <summary>A blow coming in is answered on the right movement key.</summary>
    [Fact]
    public void ABlowComingInIsCounteredOnTheRightKey()
    {
        FrontFight fight = FrontFight.Incoming(FrontFoe.Guard, FrontSide.Front);
        fight.Tick(Step * 0.1f, FrontKey.None);

        CloseCombatPromptRow row = Assert.Single(CloseCombatPrompts.Fight(Soldier, fight)!.Value.Rows);
        Assert.Equal(new CloseCombatPromptRow(PlayerAction.MoveRight, "Counter", CloseCombatPress.Timed, row.Progress), row);
    }

    /// <summary>A body offers the drag on use and the finish on fire, either alone or both; the one in hand is dropped or dumped.</summary>
    [Fact]
    public void ABodyOffersWhatCanBeDoneWithIt()
    {
        Vector3d hips = new(5.0, 6.0, 0.0);

        Assert.Null(CloseCombatPrompts.Body(3, hips, drag: false, finish: false));
        Assert.Equal(
            [new CloseCombatPromptRow(PlayerAction.Activate, "Drag body"), new CloseCombatPromptRow(PlayerAction.Fire, "Finish off")],
            CloseCombatPrompts.Body(3, hips, drag: true, finish: true)!.Value.Rows);
        Assert.Equal(
            [new CloseCombatPromptRow(PlayerAction.Activate, "Drop body"), new CloseCombatPromptRow(PlayerAction.Fire, "Roll off")],
            CloseCombatPrompts.Dragging(3, hips, "Roll off").Rows);
        Assert.Single(CloseCombatPrompts.Dragging(3, hips, dump: null).Rows);
    }

    private sealed class Foe(int id, Vector3d position) : ICloseCombatTarget
    {
        public int Id { get; } = id;

        public Vector3d Position { get; } = position;

        public float Facing => 0f;

        public bool IsDown => false;

        public bool IsExempt => false;

        public bool PoseAllows => true;

        public bool FightsBack => true;

        public void Confront()
        {
        }

        public void Seize(CloseCombatMove move)
        {
        }

        public void Hold(in CloseCombatHold hold)
        {
        }

        public void Finish(CloseCombatOutcome outcome, CloseCombatMove move, Vector3d attacker)
        {
        }

        public void Free()
        {
        }
    }
}
