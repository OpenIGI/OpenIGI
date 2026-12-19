using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.Player;
using OpenIGI.Game.Player.Aim;
using OpenIGI.Game.Weapons;

namespace OpenIGI.Presentation.Rendering;

/// <summary>Support wrist travel in rig metres, rotation in radians and independent finger extension weights.</summary>
public readonly record struct InspectionHands(Vector3f Travel, Vector3f Angles, float Open, float Index)
{
    internal InspectionHands Scale(float amount) => new(Travel * amount, Angles * amount, Open * amount, Index * amount);
}

/// <summary>Foreground transform and the outward travel of each garrote hand in metres.</summary>
public readonly record struct InspectionFrame(Camera3D Eye, float Spread, InspectionHands Hands = default);

/// <summary>A local, performance over the equipped rig. It never advances a weapon clip or changes aim.</summary>
public sealed class WeaponInspection
{
    // Eye space, in centimetres and degrees. The pivot stays in the grip area while the barrel swings across the screen.
    private readonly record struct Pose(float Right, float Up, float Forward, float Yaw, float Lift, float Roll, float Spread = 0)
    {
        public static Pose Mix(Pose a, Pose b, float t)
        {
            float Blend(float x, float y) => x + ((y - x) * t);
            return new(Blend(a.Right, b.Right), Blend(a.Up, b.Up), Blend(a.Forward, b.Forward),
                Blend(a.Yaw, b.Yaw), Blend(a.Lift, b.Lift), Blend(a.Roll, b.Roll), Blend(a.Spread, b.Spread));
        }
    }

    private readonly record struct Take(float Seconds, Pose Present, Pose Turn, Pose Check, float PivotX = .115f, float Depth = .42f);

    private InspectableWeapon? _item;
    private Take _take;
    private int _start;
    private Pose _pose;
    private bool _lowering;
    private InspectionHands _hands;
    private Gesture _gesture;
    private InspectableWeapon? _previous;
    private bool _alternate;
    private int _repeats;

    // Normalized markers for the grip release, second face, regrip and return.
    private readonly record struct Gesture(float Present, float Turn, float Check, InspectionHands Support);

    /// <summary>Gets whether the foreground rig is being inspected.</summary>
    public bool Active => _item.HasValue;

    /// <summary>Immediately releases the rig to gameplay, discarding any unfinished motion.</summary>
    public void Reset()
    {
        _item = null;
        _pose = default;
        _hands = default;
        _repeats = 0;
        _lowering = false;
    }

    /// <summary>Samples the current frame. An unavailable or different item always interrupts the old take.</summary>
    /// <param name="eye">Unmodified world eye.</param>
    /// <param name="available">The current idle item, or null when an action owns the hands.</param>
    /// <param name="pressed">A fresh inspection key press.</param>
    /// <param name="milliseconds">The presentation clock, including synthetic time during lockstep captures.</param>
    /// <param name="held">Keep examining the item while the bound key is down.</param>
    /// <returns>The view transform for the foreground pass alone, or null to draw normally.</returns>
    public InspectionFrame? Update(in Camera3D eye, InspectableWeapon? available, bool pressed, int milliseconds, bool held = false)
    {
        if (_item != available)
        {
            Reset();
        }

        if (available is not { } item)
        {
            return null;
        }

        if (pressed && !Active)
        {
            _item = item;
            string id = ModelId(item);
            _take = For(item.Category, id);
            if (item.CloseRig)
            {
                _take = FrameCloseRig(_take, item.Category, id);
            }

            _alternate = _previous == item && !_alternate;
            _previous = item;
            _gesture = Choreograph(item.Category, id);
            if (_alternate && item.Category != WeaponCategory.Garrote)
            {
                // On a second look, lead with the reverse face and finish at the original presentation.
                _take = _take with { Present = _take.Turn, Turn = _take.Present, Check = Pose.Mix(_take.Present, _take.Check, .32f) };
            }

            _start = milliseconds;
        }
        else if (!Active)
        {
            return null;
        }

        float t = unchecked(milliseconds - _start) / (_lowering ? 240f : _take.Seconds * 1000f);
        bool wire = item.Category == WeaponCategory.Garrote;
        bool returning = false;
        if (!_lowering)
        {
            // Complete each return arc before resuming the inspection. Release never skips a pose.
            float length = wire ? 1 : _gesture.Check - _gesture.Present + .16f;
            float boundary = wire ? 1 : _gesture.Check;
            t -= _repeats * length;
            if (held && t >= boundary)
            {
                int count = 1 + (int)((t - boundary) / length);
                _repeats += count;
                t -= count * length;
            }

            returning = !wire && _repeats > 0 && t < _gesture.Present;
        }

        if (t is < 0 or >= 1)
        {
            Reset();
            return null;
        }

        Pose pose;
        InspectionHands hands;
        if (_lowering)
        {
            pose = Pose.Mix(_pose, default, Ease(t));
            hands = _hands.Scale(1 - Ease(t));
        }
        else if (wire)
        {
            pose = Stretch(t);
            // The support wrist trails the first tug and rises slightly on the second.
            // Both grips are located from the solved palms by the renderer.
            float lag = pose.Spread - Stretch(MathF.Max(0, t - .012f)).Spread;
            float load = pose.Spread / .052f;
            hands = new(new(lag, -.012f * load, .009f * load), new(.08f * load, -.06f * load, 0), 0, 0);
        }
        else if (returning)
        {
            float blend = Ease(Math.Clamp(1 - ((_gesture.Present - t) / .16f), 0, 1));
            pose = Pose.Mix(_take.Check, _take.Present, blend);
            hands = HandPose(_gesture.Present).Scale(blend);
        }
        else
        {
            pose = Sample(t);
            hands = HandPose(t);
        }

        if (pressed && t > 0 && !_lowering)
        {
            _lowering = true;
            _start = milliseconds;
            _pose = pose;
            _hands = hands;
        }

        // Compose once, outside skinning. The gloves, magazine, independent moving parts and both
        // ends of the deforming garrote all receive exactly the same transform after interpolation.
        const float Degrees = MathF.PI / 180;
        Matrix3f turn = Matrix3f.RotationZ(pose.Roll * Degrees) * Matrix3f.RotationX(-pose.Lift * Degrees)
            * Matrix3f.RotationY(pose.Yaw * Degrees);
        Vector3f pivot = new(_take.PivotX, -.11f, _take.Depth);
        Vector3f shift = pivot - RigOffset.Multiply(turn, pivot) + (new Vector3f(pose.Right, pose.Up, pose.Forward) * .01f);
        Matrix3f orientation = turn * eye.Orientation;
        return new InspectionFrame(new Camera3D(eye.Position - orientation.Transform(new Vector3d(shift.X, shift.Y, shift.Z)), orientation), pose.Spread, hands);
    }

    private static float Ease(float t) => t * t * (3 - (2 * t));

    // Each pull has a slow gathering motion, a short tug, then a smaller recoil.
    // The second catches slightly higher and stays taut longer before returning to ready.
    private static readonly (float At, Pose Value)[] Pulls =
    [
        (0, default),
        (.16f, new(0, 6, 2, 0, 0, -1, -.052f)),
        (.24f, new(0, 8, 0, 0, 0, 1, .031f)),
        (.29f, new(0, 7.6f, .6f, 0, 0, .6f, .024f)),
        (.44f, new(0, 6.7f, 2, 0, 0, 0, -.046f)),
        (.52f, new(0, 9.2f, -.3f, 0, 0, -1, .035f)),
        (.58f, new(0, 8.6f, .4f, 0, 0, -.7f, .028f)),
        (.73f, new(0, 8, .8f, 0, 0, 0, .026f)),
        (.85f, new(0, 5, 1, 0, 0, 0, -.012f)),
        (1, default),
    ];

    private static Pose Stretch(float t)
    {
        for (int i = 1; i < Pulls.Length; i++)
        {
            if (t <= Pulls[i].At)
            {
                var a = Pulls[i - 1];
                var b = Pulls[i];
                return Pose.Mix(a.Value, b.Value, Ease((t - a.At) / (b.At - a.At)));
            }
        }

        return default;
    }

    // The IGI2 view models sit closer to the near plane. Keep the receiver and sleeves clear
    // of the camera and leave space above the prop for the inventory strip.
    private static Take FrameCloseRig(Take take, WeaponCategory category, string id)
    {
        (float depth, float drop, float left) = id switch
        {
            "LASERDESIGNATOR" or "THERMICAL" => (14, 5, 2),
            "UZIX2" or "DUALUZI" => (7, 0, 0),
            "RPG7" or "RPG_IR" or "RPG18" => (16, 1, 4),
            "FLASHBANG" or "SMOKEGRENADE" => (12, 4, 1),
            "MAC10" or "MP5SD" or "TYPE64SMG" or "SMG2" or "UZI" => (10, 0, 3),
            _ => category switch
            {
                WeaponCategory.Pistol => (8, 3, 0),
                WeaponCategory.Grenade => (7, 3, 0),
                WeaponCategory.Gun or WeaponCategory.Shotgun => (14, 0, 3),
                WeaponCategory.Medipack => (10, 3, 1),
                _ => (5, 0, 0),
            },
        };

        Pose Frame(Pose p) => p with { Forward = p.Forward + depth, Up = p.Up - drop, Right = p.Right - left };
        return take with { Present = Frame(take.Present), Turn = Frame(take.Turn), Check = Frame(take.Check) };
    }

    private static Gesture Choreograph(WeaponCategory category, string id)
    {
        // Rig axes are right, forward, up. The firing grip stays planted while the support
        // hand clears the furniture. Two-handed props keep contact with both handles.
        // The retail scripts put some SMGs in the pistol slot. Model-specific grips take priority.
        switch (id)
        {
            case "UZIX2" or "DUALUZI":
                return new(.25f, .62f, .80f, new(default, default, .08f, .08f));
            case "MINIMI" or "M2HB" or "RPG18" or "RPG7" or "RPG_IR" or "BARRET" or "BARRETTHERMO":
                return new(.31f, .65f, .79f, new(new(-.009f, -.022f, -.008f), new(-.03f, .035f, 0), .12f, .14f));
            case "DRAGUNOV" or "PSG1" or "PSG1SD" or "G11":
                return new(.25f, .61f, .8f, new(new(-.015f, .026f, -.012f), new(-.04f, .06f, .04f), .18f, .14f));
            case "MAC10" or "UZI" or "MP5" or "MP5SD" or "MP5A3" or "SMG2" or "TYPE64SMG":
                return new(.24f, .54f, .74f, new(new(-.034f, -.018f, -.038f), new(-.12f, .16f, .12f), .36f, .18f));
            case "LASERDESIGNATOR" or "THERMICAL" or "BINOCULARS" or "C4BOMB":
                return new(.29f, .62f, .76f, default);
        }

        return category switch
        {
            WeaponCategory.Garrote => default,
            WeaponCategory.Knife => new(.22f, .52f, .76f, new(default, default, 0, .08f)),
            WeaponCategory.Grenade => new(.32f, .59f, .83f, new(new(-.035f, .025f, -.035f), new(-.16f, .14f, .12f), .38f, .13f)),
            WeaponCategory.Pistol => new(.23f, .63f, .79f, new(new(-.085f, -.045f, -.095f), new(-.25f, .21f, .28f), .54f, .14f)),
            WeaponCategory.Medipack => new(.24f, .51f, .73f, new(new(-.018f, 0, -.015f), new(-.05f, 0, .06f), .12f, 0)),
            WeaponCategory.ProximityMine or WeaponCategory.Bomb or WeaponCategory.Binocular => new(.30f, .66f, .82f, default),
            WeaponCategory.Shotgun => new(.27f, .57f, .78f, new(new(-.024f, .048f, -.034f), new(-.08f, .12f, .05f), .30f, .19f)),
            _ => new(.23f, .59f, .77f, new(new(-.03f, -.026f, -.035f), new(-.13f, .17f, .12f), .42f, .23f)),
        };
    }

    private InspectionHands HandPose(float t)
    {
        float a = _gesture.Present;
        float b = _gesture.Turn;
        float c = _gesture.Check;
        float Ramp(float start, float end) => Ease(Math.Clamp((t - start) / (end - start), 0, 1));
        // Uncurl before leaving the grip. Trail the outbound turn, then close after contact.
        float reach = Ramp(.06f, a) * (1 - Ramp(b, c - .035f));
        float sweep = Ramp(a, b) * (1 - Ramp(b, c - .035f));
        InspectionHands target = _gesture.Support;
        Vector3f arc = new(0, -target.Travel.Y * .85f, target.Travel.Z * .32f);
        Vector3f twist = new(.09f, -.15f, 0);
        float twistWeight = target.Angles == default ? 0 : sweep * target.Open;
        return new((target.Travel * reach) + (arc * sweep), (target.Angles * reach) + (twist * twistWeight),
            target.Open * Ramp(.025f, a * .78f) * (1 - Ramp(b + .04f, c)), target.Index * Ramp(.035f, a) * (1 - Ramp(b, c)));
    }

    private Pose Sample(float t)
    {
        float a = _gesture.Present;
        float b = _gesture.Turn;
        float c = _gesture.Check;
        Pose dip = new(0, -1.6f, 1, 2, -4, -3);
        if (t < .055f)
        {
            return Pose.Mix(default, dip, Ease(t / .055f));
        }

        if (t < a)
        {
            return Pose.Mix(dip, _take.Present, Ease((t - .055f) / (a - .055f)));
        }

        if (t < b)
        {
            float u = (t - a) / (b - a);
            float arc = MathF.Sin(MathF.PI * u);
            arc *= arc;
            Pose face = Pose.Mix(_take.Present, _take.Turn, Ease(u * u));
            return face with { Up = face.Up + (arc * 1.6f), Forward = face.Forward - (arc * 1.5f), Roll = face.Roll + (arc * 6) };
        }

        return t < c ? Pose.Mix(_take.Turn, _take.Check, Ease((t - b) / (c - b)))
            : Pose.Mix(_take.Check, default, Ease((t - c) / (1 - c)));
    }

    private static string ModelId(InspectableWeapon item)
    {
        string id = (item.Id ?? string.Empty).ToUpperInvariant();
        if (id.StartsWith("WEAPON_ID_", StringComparison.Ordinal))
        {
            id = id[10..];
        }

        return id;
    }

    private static Take For(WeaponCategory category, string id)
    {
        // Models with exceptional lengths, firing grips or silhouettes get their own arcs.
        return id switch
        {
            "UZIX2" or "DUALUZI" => new(3.55f, new(-3, 6, 3, 11, 12, 14), new(3, 6, 3, -11, 12, -14), new(0, 7, 2, 0, 8, 0), 0),
            "DESERTEAGLE" => new(3.45f, new(-12, 8, 5, -54, 7, -12), new(-10, 8, 4, -28, 17, 26), new(-8, 7, 4, -40, 6, 10)),
            "M16A2" => new(3.9f, new(-11, 10, 9, -44, 4, -16), new(-9, 11, 6, -34, -6, 32), new(-9, 9, 7, -32, 4, 14)),
            "JACKHAMMER" => new(3.85f, new(-10, 10, 8, -43, 9, -18), new(-11, 8, 7, -25, 3, 24), new(-8, 7, 5, -31, 5, 14)),
            "FLASHBANG" or "SMOKEGRENADE" => new(2.7f, new(-10, 6, 5, -29, 27, -16), new(-7, 8, 5, 17, 33, 22), new(-7, 6, 3, -7, 18, 8), .11f, .29f),
            "LASERDESIGNATOR" or "THERMICAL" => new(3.2f, new(-6, 8, 5, -21, 7, -15), new(-7, 9, 4, 17, 12, 14), new(-6, 7, 3, 5, 6, 5)),
            "MAC10" or "UZI" or "MP5" or "MP5SD" or "MP5A3" or "SMG2" or "TYPE64SMG" => Firearm(id),
            "COLT" or "MAKAROV" => new(3.12f, new(-10, 9, 4, -35, 18, -16), new(-8, 8, 3, -18, 8, 31), new(-9, 7, 3, -26, 10, 15), .11f, .34f),
            "SOCOM" => new(3.48f, new(-10, 10, 5, -42, 9, -17), new(-8, 8, 5, -23, 16, 29), new(-8, 7, 4, -30, 8, 11)),
            "AUG" or "G36" or "HK104" => new(3.7f, new(-9, 9, 8, -39, 5, -13), new(-10, 10, 7, -21, 4, 25), new(-8, 8, 6, -33, 3, 10)),
            "RPG18" or "RPG7" or "RPG_IR" => new(4.2f, new(-11, 9, 11, -34, 3, -7), new(-11, 9, 10, -26, 2, 19), new(-9, 8, 9, -29, 0, 9)),
            _ => ByCategory(category, id),
        };
    }

    private static Take ByCategory(WeaponCategory category, string id) => category switch
    {
        WeaponCategory.Garrote => new(2.45f, default, default, default, 0, .35f),
        WeaponCategory.Knife => new(2.6f, new(-11, 11, 3, -31, 21, 25), new(-9, 8, 3, 7, 10, -39), new(-8, 8, 0, -10, 19, -16)),
        WeaponCategory.Grenade => new(2.85f, new(-11, 10, 7, -31, 31, 14), new(-10, 9, 7, 9, 36, -16), new(-8, 8, 3, -15, 25, -8), .11f, .26f),
        WeaponCategory.ProximityMine => new(3.1f, new(0, 13, 6, -12, 4, -5), new(1, 10, 5, 14, 18, -15), new(0, 10, 4, 3, 9, 4), 0, .35f),
        WeaponCategory.Medipack => new(2.8f, new(-6, 8, 0, -13, 16, -12), new(-4, 7, 1, 9, -11, 24), new(-7, 8, 0, -7, 1, 12)),
        WeaponCategory.Bomb or WeaponCategory.Binocular => new(3.3f, new(-2, 7, 3, -14, -12, 9), new(2, 8, 3, 12, 12, -14), new(0, 6, 1, 0, 6, 4), 0),
        WeaponCategory.Pistol => new(3f, new(-11, 9, 3, -38, 12, -9), new(-11, 9, 4, -20, 12, 38), new(-9, 8, 1, -31, 5, 24), .11f, .34f),
        WeaponCategory.Shotgun => new(3.75f, new(-10, 10, 7, -39, 5, -12), new(-9, 11, 6, -25, -2, 29), new(-7, 9, 5, -29, 4, 19)),
        _ => Firearm(id),
    };

    private static Take Firearm(string id) => id switch
    {
        "MAC10" or "UZI" or "MP5" or "MP5SD" or "MP5A3" or "SMG2" or "TYPE64SMG" =>
            new(3.2f, new(-9, 8, 5, -42, 7, -11), new(-9, 7, 3, -21, 8, 32), new(-7, 7, 3, -29, 2, 17)),
        "DRAGUNOV" or "PSG1" or "PSG1SD" or "BARRET" or "BARRETTHERMO" or "G11" =>
            new(4.05f, new(-9, 8, 9, -38, 5, -9), new(-10, 8, 6, -21, -6, 26), new(-7, 7, 5, -30, -3, 18)),
        "MINIMI" or "M2HB" =>
            new(4.25f, new(-7, 7, 9, -32, 4, -7), new(-9, 7, 7, -19, 5, 22), new(-6, 6, 7, -26, 1, 13)),
        _ => new(3.6f, new(-10, 9, 9, -49, 7, -9), new(-12, 8, 5, -24, 8, 35), new(-9, 8, 6, -38, 1, 17)),
    };
}
