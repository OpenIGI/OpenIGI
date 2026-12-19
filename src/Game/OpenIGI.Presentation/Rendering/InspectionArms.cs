using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Animation.Ik;
using OpenIGI.Game.Player.Aim;
using OpenIGI.Game.World;

namespace OpenIGI.Presentation.Rendering;

/// <summary>Poses the gloves and reaches back from the moving wrists to the player's shoulders.</summary>
public static class InspectionArms
{
    /// <summary>Applies release and regrip in model space before solving both sleeves.</summary>
    public static BonePose Solve(BonePose pose, Camera3D eye, Camera3D inspected, Vector3d origin, Matrix3f orientation,
        int leftWrist, int rightWrist, Vector3f spread = default, InspectionHands hands = default, bool anchorTorso = false)
    {
        ArgumentNullException.ThrowIfNull(pose);
        Vector3f[] points = pose.Positions.ToArray();
        Matrix3f[] turns = pose.Rotations.ToArray();
        if (hands != default)
        {
            Vector3f angles = hands.Angles;
            RotateBranch(leftWrist, Matrix3f.RotationZ(angles.Z) * Matrix3f.RotationY(angles.Y) * Matrix3f.RotationX(angles.X));
            Extend(leftWrist, hands.Open, false);
            Extend(rightWrist, hands.Index, true);
        }

        Reach(leftWrist, (hands.Travel * (float)WorldUnits.PerMetre) - spread);
        Reach(rightWrist, spread);
        // IGI2 weights the tops of the sleeves to the common shoulder parent. Keep that
        // geometry in the original eye frame while the two wrist chains move independently.
        if (anchorTorso && points.Length > 0)
        {
            points[0] = Fixed(points[0]);
            turns[0] = orientation.Transposed() * inspected.Orientation.Transposed() * eye.Orientation * orientation * turns[0];
        }

        return BonePose.FromBones(turns, points, pose.Parents);

        // IGI1 stores a finger chain contiguously, IGI2 interleaves all five chains by joint.
        // Walk parents so a knuckle rotates its own descendants only.
        void RotateBranch(int joint, Matrix3f rotation)
        {
            if ((uint)joint >= (uint)points.Length || rotation == Matrix3f.Identity)
            {
                return;
            }

            Vector3f pivot = points[joint];
            for (int i = joint; i < points.Length; i++)
            {
                int ancestor = i;
                while (ancestor > joint)
                {
                    ancestor = pose.Parents[ancestor];
                }

                if (ancestor == joint)
                {
                    points[i] = pivot + RigOffset.Multiply(rotation, points[i] - pivot);
                    turns[i] = rotation * turns[i];
                }
            }
        }

        void Extend(int wrist, float weight, bool indexOnly)
        {
            if (weight <= 0 || (uint)wrist >= (uint)points.Length)
            {
                return;
            }

            int finger = 0;
            for (int baseJoint = wrist + 1; baseJoint < points.Length; baseJoint++)
            {
                if (pose.Parents[baseJoint] != wrist)
                {
                    continue;
                }

                // Both rigs list the index first and thumb last. Leave the thumb braced.
                if (++finger > (indexOnly ? 1 : 4))
                {
                    break;
                }

                int joint = baseJoint;
                for (int child = joint + 1; child < points.Length; child++)
                {
                    if (pose.Parents[child] != joint)
                    {
                        continue;
                    }

                    Vector3f segment = points[child] - points[joint];
                    Vector3f previous = points[joint] - points[pose.Parents[joint]];
                    AxisTurn straight = AxisTurn.Between(segment, previous);
                    float bend = MathF.Min(straight.Angle, joint == baseJoint ? .55f : 1.1f);
                    RotateBranch(joint, BonePose.TurnAbout(straight.Axis, bend * weight * (1.05f - (.07f * finger))));
                    joint = child;
                }
            }
        }

        // A shoulder that stayed in its original place, expressed in the new frame of the gloves.
        Vector3f Fixed(Vector3f local)
        {
            Vector3d world = origin + orientation.Transposed().Transform(new Vector3d(local.X, local.Y, local.Z));
            Vector3d view = eye.Orientation.Transposed().Transform(world - (eye.Position * WorldUnits.PerMetre));
            Vector3d moved = (inspected.Position * WorldUnits.PerMetre) + inspected.Orientation.Transform(view);
            return orientation.Transform(moved - origin).ToVector3f();
        }

        void Reach(int hand, Vector3f travel)
        {
            if ((uint)hand >= (uint)pose.BoneCount || pose.Parents[hand] < 0 || pose.Parents[pose.Parents[hand]] < 0)
            {
                return;
            }

            int elbow = pose.Parents[hand];
            int shoulder = pose.Parents[elbow];
            if (travel.LengthSquared > 0)
            {
                for (int i = hand; i < points.Length; i++)
                {
                    int ancestor = i;
                    while (ancestor > hand)
                    {
                        ancestor = pose.Parents[ancestor];
                    }

                    if (ancestor == hand)
                    {
                        points[i] += travel;
                    }
                }
            }

            Vector3f wrist = points[hand];
            Vector3f mid = points[elbow];
            Vector3f root = points[shoulder];
            // Keep the elbows below the wrists as they move inwards. A captured idle
            // pole alone can swing a sleeve up across the eye on a deep turn.
            Vector3f down = orientation.Transform(-inspected.Orientation.Row2);
            float motion = (Fixed(wrist - travel) - wrist).Length;
            // Add an outward bias under load. A nearly straight arm otherwise has two
            // plausible bend planes and can flip across the centre of the view.
            Vector3f outside = orientation.Transform(inspected.Orientation.Row1) * (hand == leftWrist ? -1f : 1f);
            Vector3f pole = Fixed(mid) - wrist + ((down + (outside * .36f)) * motion);
            Vector3f shoulderTarget = Fixed(root) + (down * MathF.Min(motion * .75f, (float)WorldUnits.PerMetre * .1f));
            float soften = 1 - (.09f * MathF.Min(1, motion / ((float)WorldUnits.PerMetre * .14f)));
            TwoBoneSolution reach = TwoBoneIk.Solve(wrist, mid + travel, root + travel, shoulderTarget, pole, soften);
            Align(elbow, wrist - travel - mid, wrist - reach.Middle);
            Align(shoulder, mid - root, reach.Middle - reach.End);
            points[elbow] = reach.Middle;
            points[shoulder] = reach.End;
        }

        void Align(int joint, Vector3f from, Vector3f to)
        {
            AxisTurn turn = AxisTurn.Between(from, to);
            turns[joint] = BonePose.TurnAbout(turn.Axis, turn.Angle) * turns[joint];
        }
    }
}
