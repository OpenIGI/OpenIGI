using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game.Animation;

namespace OpenIGI.Game.Tests;

/// <summary>A person made of sticks, for the poses built in code to be tested on: hips, two legs, a spine to the neck, a head with an eye, two arms.</summary>
internal static class StickFigure
{
    /// <summary>A metre, in world units.</summary>
    public const float Metre = 4096f;

    public const int Pelvis = 0;
    public const int LeftKnee = 2;
    public const int LeftFoot = 3;
    public const int RightKnee = 5;
    public const int RightFoot = 6;
    public const int Spine = 7;
    public const int Head = 10;
    public const int Eye = 11;

    /// <summary>The body's axes, unturned: right along X, ahead along Y, up along Z.</summary>
    public static readonly BodyFrame Unrotated = new(new Vector3f(1f, 0f, 0f), new Vector3f(0f, 1f, 0f), new Vector3f(0f, 0f, 1f), Metre);

    /// <summary>The stick person standing, the hips 0.95 m up over its ground at nought, and its rig as the finder reads it.</summary>
    /// <returns>The pose and the rig.</returns>
    public static (BonePose Pose, HumanRig Rig) Standing()
    {
        (int Parent, float X, float Y, float Z)[] bones =
        [
            (-1, 0f, 0f, 0f),
            (0, -0.1f, 0f, -0.05f), (1, 0f, 0f, -0.43f), (2, 0f, 0f, -0.43f),
            (0, 0.1f, 0f, -0.05f), (4, 0f, 0f, -0.43f), (5, 0f, 0f, -0.43f),
            (0, 0f, 0f, 0.1f), (7, 0f, 0f, 0.25f), (8, 0f, 0f, 0.25f),
            (9, 0f, 0f, 0.12f), (10, 0f, 0.08f, 0.08f),
            (9, -0.2f, 0f, -0.02f), (12, -0.28f, 0f, 0f), (13, -0.25f, 0f, 0f),
            (9, 0.2f, 0f, -0.02f), (15, 0.28f, 0f, 0f), (16, 0.25f, 0f, 0f),
        ];
        BoneSkeleton skeleton = BoneSkeleton.Create(
            [.. bones.Select(static b => b.Parent)],
            [.. bones.Select(static b => new Vector3f(b.X, b.Y, b.Z) * Metre)]);
        Quaternion32[] still = [.. Enumerable.Repeat(Quaternion32.Identity, skeleton.BoneCount)];
        BonePose pose = BonePose.Evaluate(skeleton, still, new Vector3f(0f, 0f, 0.95f * Metre));
        return (pose, HumanRigFinder.Find(skeleton)!);
    }

    /// <summary>How far a bone has turned from one pose to another, radians.</summary>
    /// <param name="before">The first pose.</param>
    /// <param name="after">The second.</param>
    /// <param name="bone">The bone.</param>
    /// <returns>The angle.</returns>
    public static float TurnOf(BonePose before, BonePose after, int bone)
    {
        Matrix3f turn = after.Rotations[bone] * before.Rotations[bone].Transposed();
        return MathF.Acos(Math.Clamp((turn.M11 + turn.M22 + turn.M33 - 1f) * 0.5f, -1f, 1f));
    }
}
