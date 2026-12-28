using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.Ai;

/// <summary>The last two fixed-tick transforms and poses that a round can be asked to meet.</summary>
internal sealed class SoldierPoseHistory
{
    internal bool HasTick { get; private set; }

    internal Vector3d PreviousPosition { get; private set; }

    internal Vector3d Position { get; private set; }

    internal Matrix3f Orientation { get; private set; }

    internal float PreviousFacing { get; private set; }

    internal float Facing { get; private set; }

    internal BonePose? PreviousPose { get; private set; }

    internal BonePose? Pose { get; private set; }

    internal void Capture(Vector3d position, Matrix3f orientation, BonePose? pose)
    {
        float facing = SoldierSimulation.FacingOf(orientation);
        PreviousPosition = HasTick ? Position : position;
        PreviousFacing = HasTick ? Facing : facing;
        Position = position;
        Orientation = orientation;
        Facing = facing;
        PreviousPose = Pose;
        Pose = pose;
        HasTick = true;
    }

    internal (Vector3d Where, Matrix3f Orientation) Sample(float alpha) =>
        (PreviousPosition != Position ? Vector3d.Lerp(PreviousPosition, Position, alpha) : Position,
            Turn(Orientation, PreviousFacing, Facing, alpha));

    internal static Matrix3f Turn(Matrix3f current, float from, float to, float alpha) =>
        from == to ? current : Matrix3f.FromEngineEulerAngles(0f, 0f, Interpolation.LerpAngle(from, to, alpha));
}

public sealed partial class SoldierSimulation
{
    // One sample per tick, independent of how often the level is presented or whether a mesh uploaded.
    private void CaptureSoldierPoses()
    {
        foreach (SoldierModelGroup group in Roster)
        {
            bool skinned = group.Body.Model is { } model && World.MefSkinner.IsSkinned(model);
            foreach (SoldierAgent agent in group.Agents)
            {
                (Vector3d where, Matrix3f orientation) = TickPlacementOf(agent);
                agent.History.Capture(where, orientation, skinned ? agent.Ragdoll?.Pose() ?? agent.View.UnrotatedPose() : null);
            }
        }
    }

    /// <summary>Returns the body's transform in metres, including its ground support and animation root.</summary>
    internal (Vector3d Where, Matrix3f Orientation) TickPlacementOf(SoldierAgent agent)
    {
        SoldierView soldier = agent.View;

        // A simulated corpse carries its own placement. Its pose is built in world space relative to the
        // origin frozen at the moment it died, with the body's heading folded into the root bone's own
        // rotation, so it is drawn there with no turn applied. Reporting the same pair every tick is
        // also what makes the between-tick blend a no-op for it -- the motion is all in the pose.
        if (agent.Ragdoll is { } corpse)
        {
            return (corpse.Origin / WorldScene.UnitsPerMetre, Matrix3f.Identity);
        }

        // Lend has already placed this pose in its shared scene. A second
        // ground probe or the agent's old standing height separates the two
        // bodies. BorrowPose keeps the pose's own vertical root separately.
        if (soldier.IsPoseBorrowed)
        {
            Vector3d origin = soldier.Position + new Vector3d(0, 0, soldier.RootSample.Z);
            return (origin / WorldScene.UnitsPerMetre, soldier.Orientation);
        }

        // A dormant cinematic actor may still have an AI row and therefore a brain object, but its
        // authored staging wins while its conditional scene is active.  Letting the generic brain
        // branch below ground it simply reintroduced the seated-actor lift avoided at construction.
        if (agent.IsCutsceneActor)
        {
            if (Cutscenes?.TryGetAttachedDrawTransform(
                soldier.Soldier, out Vector3d attached, out Matrix3f attachedOrientation) == true)
            {
                // Human_SetParent derives Human+1904 from the actor's already-staged Human+32. For a
                // seated actor that position is the model/pelvis origin, not gameplay feet. The probe's
                // Mission 1 trace fixes Jones at local (47.574,-2649.593,-866.474) inside heli 1502;
                // Human_AttachedMovement then consumes only the per-tick root DELTA into that local
                // offset. Adding the absolute Human+1300 sample here commits it a second time, lifting
                // Jones into the cabin roof until only his legs survive the depth test.
                return (attached, attachedOrientation);
            }

            // A graph inside a placed model parents the actor to that model instead (0x462390 -> 0x463310): mission 9's
            // intro office holds Anya where she was placed, so she keeps the staging below.
            // An actor with an AI graph is grounded on it every tick like any soldier, and 0x462390 then
            // sets Human+32 to that ground plus the clip's root-bone height (0x48A340). Mission 8's intro
            // guards were drawn at their authored origin or, once their idle clip moved them, at their
            // feet -- 3336 stood waist-deep in the ground beside the second truck.
            // Only once the brain HAS stood it there: before its first tick the position is still the authored
            // model origin, which for a set-dressed actor already sits a root height above the floor -- mission
            // 4's Anya at 1.98 m -- and adding the root height again stood her a whole hip-height up.
            if (!agent.HasCutsceneGameplayMovement
                && Brains.TryGetValue(soldier, out Igi1HumanAi? stagedBrain) && stagedBrain.HasGraph && stagedBrain.HasGroundQuery
                && !stagedBrain.GraphInParentFrame && stagedBrain.StoodOnGraph)
            {
                // The graph branch takes its height from the graph, which the brain has already applied.
                return (new Vector3d(
                    soldier.Position.X / WorldScene.UnitsPerMetre,
                    soldier.Position.Y / WorldScene.UnitsPerMetre,
                    (soldier.Position.Z + soldier.RootSample.Z) / WorldScene.UnitsPerMetre), soldier.Orientation);
            }

            if (agent.HasCutsceneGameplayMovement)
            {
                double groundedZ = SnapToGround(soldier.Position.X, soldier.Position.Y, soldier.Position.Z);
                return (new Vector3d(
                    soldier.Position.X / WorldScene.UnitsPerMetre,
                    soldier.Position.Y / WorldScene.UnitsPerMetre,
                    (groundedZ + soldier.RootSample.Z) / WorldScene.UnitsPerMetre), soldier.Orientation);
            }

            if (agent.HasCutsceneRootMotion)
            {
                return (soldier.Position / WorldScene.UnitsPerMetre, soldier.Orientation);
            }
            // The authored model origin is already staged (Anya HQ, vehicle briefing sets).
            // Adding an absolute root sample here lifts the whole set-relative performance.
            return (agent.Position, soldier.Orientation);
        }

        // A soldier with a brain is drawn where its AI put it, lifted by the CLIP'S OWN ROOT HEIGHT.
        // That is the original's Human+1300 (see SoldierView.RootSample): every retail skeleton's
        // bone 0 rest translation is zero, so the pose puts the pelvis at the object origin and the
        // feet a metre below it, and the root track's Z is what bridges the two. Only the Z is taken:
        // the horizontal part of the root track is what MOVES the body — the mover consumes the same
        // track's per-tick delta — so adding it again would run the model a stride ahead of its feet.
        if (Brains.TryGetValue(soldier, out Igi1HumanAi? brain) && brain.HasGroundQuery)
        {
            // Snap the feet to whatever the collision puts under them, exactly as the static-soldier
            // SoldierSimulation.Stand() does. A level often authors a soldier a little below its floor; the query only
            // pulls UP onto a floor within the half-metre probe, so a soldier already on its floor
            // does not move.
            //
            // NOT a soldier its graph stands: 0x462390 takes an AI's height from the graph and casts no ray
            // at all, which the brain has already applied. Mission 12's castle guard sits on a crate edge in
            // clip 4 with his graph node on the floor; the snap found the crate half a metre up and drew him
            // floating over it, where the original draws him at node plus root height.
            double groundedZ = brain.HasGraph && brain.StoodOnGraph && !brain.GraphInParentFrame
                ? soldier.Position.Z
                : SnapToGround(soldier.Position.X, soldier.Position.Y, soldier.Position.Z);
            return (new Vector3d(
                soldier.Position.X / WorldScene.UnitsPerMetre,
                soldier.Position.Y / WorldScene.UnitsPerMetre,
                (groundedZ + soldier.RootSample.Z) / WorldScene.UnitsPerMetre), soldier.Orientation);
        }

        if (Brains.ContainsKey(soldier))
        {
            return (new Vector3d(
                soldier.Position.X / WorldScene.UnitsPerMetre,
                soldier.Position.Y / WorldScene.UnitsPerMetre,
                agent.Position.Z), soldier.Orientation);
        }

        return (agent.Position, soldier.Orientation);
    }
}
