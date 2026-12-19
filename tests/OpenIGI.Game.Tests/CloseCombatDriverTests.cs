using OpenIGI.Core.Numerics;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>The driver that runs a move on a target, and the drag that pulls a body.</summary>
public sealed class CloseCombatDriverTests
{
    private const double Metre = 4096.0;

    /// <summary>Of two soldiers in reach and behind, the one the attacker faces is offered.</summary>
    [Fact]
    public void TheTargetFacedIsOffered()
    {
        // The attacker stands at the origin facing +Y (facing 0); both victims face +Y too, so the attacker is behind both.
        FakeTarget ahead = new(1, new Vector3d(0.0, 0.8 * Metre, 0.0));
        FakeTarget aside = new(2, new Vector3d(0.6 * Metre, 0.6 * Metre, 0.0));
        CloseCombatDriver driver = new();

        CloseCombatOffer? offer = driver.Offer(Attacker(), 0f, held: null, [aside, ahead], (_, _) => true);

        Assert.NotNull(offer);
        Assert.Same(ahead, offer.Value.Target);
        Assert.Equal(CloseCombatMove.Choke, offer.Value.Move);
        Assert.Equal(CloseCombatMove.NeckSnap, offer.Value.LethalMove);
    }

    /// <summary>A move draws the victim into the hold, makes its noise once, and puts the victim down once.</summary>
    [Fact]
    public void AMoveRunsToItsOutcome()
    {
        FakeTarget victim = new(7, new Vector3d(0.0, 0.9 * Metre, 0.0));
        CloseCombatDriver driver = new();
        int noises = 0;
        driver.Noise = (_, _) => noises++;
        CloseCombatOffer offer = driver.Offer(Attacker(), 0f, WeaponCategory.Garrote, [victim], (_, _) => true)!.Value;

        driver.Begin(offer, lethal: false);
        for (int tick = 0; tick < 600 && driver.Clock is not null; tick++)
        {
            driver.Tick(1f / 30f, Vector3d.Zero, 0f);
        }

        Assert.Equal(CloseCombatMove.Garrote, victim.SeizedBy);
        Assert.Equal(CloseCombatOutcome.Dead, victim.Outcome);
        Assert.Equal(1, victim.Finishes);
        Assert.Equal(1, noises);
        Assert.False(driver.Busy);

        // Held where the hold puts it, in front of the attacker.
        Assert.Equal(CloseCombatDriver.HoldMetres * Metre, victim.Held.Y, 1.0);
    }

    /// <summary>A move broken off before the limp lets the victim go, unharmed.</summary>
    [Fact]
    public void ABrokenMoveFreesTheVictim()
    {
        FakeTarget victim = new(3, new Vector3d(0.0, 0.9 * Metre, 0.0));
        CloseCombatDriver driver = new();
        driver.Begin(new CloseCombatOffer(victim, CloseCombatMove.Choke, CloseCombatMove.NeckSnap), lethal: false);
        driver.Tick(0.5f, Vector3d.Zero, 0f);

        driver.BreakOff();

        Assert.True(victim.Freed);
        Assert.Equal(0, victim.Finishes);
        Assert.Null(driver.Clock);
    }

    /// <summary>The nearest wrist or ankle in reach is the one taken hold of.</summary>
    [Fact]
    public void TheNearerEndIsGripped()
    {
        FakeBody body = new(head: new Vector3d(0.0, 0.5 * Metre, 0.0), feet: new Vector3d(0.0, 2.2 * Metre, 0.0));
        BodyDrag drag = new();

        var offer = drag.Offer(Vector3d.Zero, [body]);

        Assert.NotNull(offer);
        Assert.Equal(BodyGrip.RightHand, offer.Value.Grip);
    }

    /// <summary>A limb with a wall between it and the dragger is passed over for the next nearest.</summary>
    [Fact]
    public void AWalledLimbIsPassedOver()
    {
        FakeBody body = new(head: new Vector3d(0.0, 0.5 * Metre, 0.0), feet: new Vector3d(0.0, -Metre, 0.0));
        BodyDrag drag = new();

        // Anything looked along from the head end is walled off.
        var offer = drag.Offer(Vector3d.Zero, [body], (Vector3d origin, Vector3d end, out WorldRayHit hit) =>
        {
            hit = default;
            return origin.Y > 0.0;
        });

        Assert.NotNull(offer);
        Assert.Equal(BodyGrip.RightFoot, offer.Value.Grip);
    }

    /// <summary>A body is pulled to the dragger's hands, and let go of at the put-down's control point.</summary>
    [Fact]
    public void ADraggedBodyFollowsAndIsLetGo()
    {
        FakeBody body = new(head: new Vector3d(0.0, 0.5 * Metre, 0.0), feet: new Vector3d(0.0, 2.2 * Metre, 0.0));
        BodyDrag drag = new();
        drag.Begin(body, BodyGrip.RightHand);

        // Not pulled while stooping, before the hands close on it; pulled once they have.
        drag.Tick(1f / 30f, new Vector3d(Metre, 0.0, 0.0), 0f);
        Assert.NotEqual(BodyDrag.Anchor(new Vector3d(Metre, 0.0, 0.0), 0f), body.Anchor);
        drag.Tick(BodyDrag.PickUpSeconds * BodyDrag.GripFraction, new Vector3d(Metre, 0.0, 0.0), 0f);
        Assert.Equal(BodyDrag.Anchor(new Vector3d(Metre, 0.0, 0.0), 0f), body.Anchor);

        drag.Release();
        for (int tick = 0; tick < 60 && drag.Active; tick++)
        {
            drag.Tick(1f / 30f, Vector3d.Zero, 0f);
        }

        Assert.False(drag.Active);
        Assert.True(body.Dropped);
    }

    /// <summary>Let go, the body drops at the control point; the straightening plays on standing still and stops as the dragger walks.</summary>
    [Fact]
    public void TheStraighteningPlaysOnUntilTheDraggerWalks()
    {
        FakeBody body = new(head: new Vector3d(0.0, 0.5 * Metre, 0.0), feet: new Vector3d(0.0, 2.2 * Metre, 0.0));
        BodyDrag drag = new();
        drag.Continue(body, BodyGrip.RightHand);
        drag.Release();

        drag.Tick(BodyDrag.PutDownSeconds * BodyDrag.PutDownControlFraction, Vector3d.Zero, 0f);
        Assert.True(body.Dropped);
        Assert.False(drag.Active);
        Assert.False(drag.HoldsDraggerStill);
        Assert.Equal(BodyDragStage.PutDown, drag.Stage);

        drag.Tick(1f / 30f, Vector3d.Zero, 0f);
        Assert.Equal(BodyDragStage.PutDown, drag.Stage);

        drag.Tick(1f / 30f, new Vector3d(0.1 * Metre, 0.0, 0.0), 0f);
        Assert.Null(drag.Stage);
    }

    /// <summary>A garroted body is dragged straight on: no stooping, held by the head where any drag holds its body, wherever the dragger walks.</summary>
    [Fact]
    public void AGarrotedBodyIsDraggedOnWhereItWasHeld()
    {
        Assert.True(CloseCombatMove.Garrote.EndsInDrag());
        Assert.False(CloseCombatMove.Choke.EndsInDrag());

        FakeBody body = new(head: new Vector3d(0.0, 0.4 * Metre, 0.0), feet: new Vector3d(0.0, 2.0 * Metre, 0.0));
        BodyDrag drag = new();
        drag.Continue(body, BodyGrip.Head);

        // Taken over standing: the kill ends in the hold, not the walk.
        Assert.Equal(BodyDragStage.Holding, drag.Stage);
        Assert.False(drag.HoldsDraggerStill);

        // Walked a metre along x and turned a quarter: the head is held at hand height and reach ahead, in the new frame.
        Vector3d dragger = new(Metre, 0.0, 0.0);
        drag.Tick(1f / 30f, dragger, MathF.PI / 2f);
        Assert.Equal(dragger.X - (BodyDrag.ReachMetres * Metre), body.Anchor.X, 1.0);
        Assert.Equal(0.0, body.Anchor.Y, 1.0);
        Assert.Equal(BodyDrag.HandHeightMetres * Metre, body.Anchor.Z, 1.0);
    }

    [Fact]
    public void TheDragBlendsFromTheLastAnimatedPose()
    {
        Vector3d held = new(0, 0.6 * Metre, 0.4 * Metre);
        FakeBody body = new(head: held, feet: new Vector3d(0, 2 * Metre, 0));
        BodyDrag drag = new();
        drag.Continue(body, BodyGrip.Head, held);
        drag.Tick(0.1f, Vector3d.Zero, 0f);
        Vector3d anchor = BodyDrag.Anchor(Vector3d.Zero, 0f);
        Assert.InRange(Vector3d.Distance(Vector3d.Lerp(held, anchor, 0.5), body.Anchor), 0.0, 1.0);
        drag.Tick(0.1f, Vector3d.Zero, 0f);
        Assert.InRange(Vector3d.Distance(anchor, body.Anchor), 0.0, 1.0);
    }

    /// <summary>Standing still with a body settles into holding it; walking or turning drags it again.</summary>
    [Fact]
    public void StandingStillHoldsTheBodyAndWalkingDragsIt()
    {
        FakeBody body = new(head: new Vector3d(0.0, 0.5 * Metre, 0.0), feet: new Vector3d(0.0, 2.2 * Metre, 0.0));
        BodyDrag drag = new();
        drag.Continue(body, BodyGrip.Head);
        drag.Tick(1f / 30f, Vector3d.Zero, 0f);
        Assert.Equal(BodyDragStage.Holding, drag.Stage);

        Vector3d stepped = new(0.05 * Metre, 0.0, 0.0);
        drag.Tick(1f / 30f, stepped, 0f);
        Assert.Equal(BodyDragStage.Dragging, drag.Stage);
        Assert.True(drag.IsHauling);

        for (int tick = 0; tick * (1f / 30f) <= BodyDrag.SettleSeconds; tick++)
        {
            drag.Tick(1f / 30f, stepped, 0f);
        }

        Assert.Equal(BodyDragStage.Holding, drag.Stage);

        drag.Tick(1f / 30f, stepped, 0.2f);
        Assert.Equal(BodyDragStage.Dragging, drag.Stage);
    }

    /// <summary>A dragger's walk is capped at the drag speed and their turn at the drag turn.</summary>
    [Fact]
    public void DraggingSlowsTheWalkAndTheTurn()
    {
        (Vector3d step, float turn) = BodyDrag.Limit(new Vector3d(Metre, 0.0, 0.0), 1f, 1f / 30f);

        Assert.Equal(BodyDrag.SpeedMetresPerSecond * Metre / 30.0, step.Length, 1.0);
        Assert.Equal(BodyDrag.TurnRadiansPerSecond / 30f, turn, 4);
    }

    private static CloseCombatAttacker Attacker() => new(Vector3d.Zero, FreeOnFeet: true, HandsFree: true);

    private sealed class FakeTarget(int id, Vector3d position) : ICloseCombatTarget
    {
        public int Id { get; } = id;

        public Vector3d Position { get; private set; } = position;

        public float Facing => 0f;

        public bool IsDown => Outcome is not null;

        public bool IsExempt => false;

        public bool PoseAllows => true;

        public CloseCombatMove? SeizedBy { get; private set; }

        public CloseCombatOutcome? Outcome { get; private set; }

        public int Finishes { get; private set; }

        public bool Freed { get; private set; }

        public Vector3d Held { get; private set; }

        public void Seize(CloseCombatMove move) => SeizedBy = move;

        public void Hold(in CloseCombatHold hold)
        {
            Held = hold.Position;
            Position = hold.Position;
        }

        public void Finish(CloseCombatOutcome outcome, CloseCombatMove move, Vector3d attacker)
        {
            Outcome = outcome;
            Finishes++;
        }

        public void Free() => Freed = true;
    }

    private sealed class FakeBody(Vector3d head, Vector3d feet) : IDraggableBody
    {
        public int Id => 1;

        public Vector3d Hips => (Head + Feet) * 0.5;

        public Vector3d Head { get; } = head;

        public Vector3d Feet { get; } = feet;

        // The wrists lie at its head end, the ankles at its feet.
        public Vector3d GripPoint(BodyGrip grip) => grip is BodyGrip.LeftFoot or BodyGrip.RightFoot ? Feet : Head;

        public bool CanBeDragged => !Gripped;

        public bool Gripped { get; private set; }

        public bool Dropped { get; private set; }

        public Vector3d Anchor { get; private set; }

        public void Grab(BodyGrip grip) => Gripped = true;

        public void Pull(Vector3d anchor) => Anchor = anchor;

        public void Drop()
        {
            Dropped = true;
            Gripped = false;
        }
    }
}
