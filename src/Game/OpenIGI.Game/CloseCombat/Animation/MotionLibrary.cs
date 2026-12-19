using System.Text.Json;
using OpenIGI.Core.Configuration;
using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.CloseCombat.Animation;

/// <summary>A body bone the motion takes carry, by the biped's own naming.</summary>
public enum MotionBone
{
    /// <summary>The hips.</summary>
    Pelvis,

    /// <summary>The spine's lowest joint.</summary>
    Spine,

    /// <summary>The spine's middle joint.</summary>
    Spine1,

    /// <summary>The spine's top joint, the chest.</summary>
    Spine2,

    /// <summary>The neck, which the collarbones hang from.</summary>
    Neck,

    /// <summary>The head.</summary>
    Head,

    /// <summary>The left collarbone.</summary>
    LeftClavicle,

    /// <summary>The left upper arm.</summary>
    LeftUpperArm,

    /// <summary>The left forearm.</summary>
    LeftForearm,

    /// <summary>The left hand.</summary>
    LeftHand,

    /// <summary>The right collarbone.</summary>
    RightClavicle,

    /// <summary>The right upper arm.</summary>
    RightUpperArm,

    /// <summary>The right forearm.</summary>
    RightForearm,

    /// <summary>The right hand.</summary>
    RightHand,

    /// <summary>The left thigh.</summary>
    LeftThigh,

    /// <summary>The left shin.</summary>
    LeftCalf,

    /// <summary>The left foot.</summary>
    LeftFoot,

    /// <summary>The left toes.</summary>
    LeftToe,

    /// <summary>The right thigh.</summary>
    RightThigh,

    /// <summary>The right shin.</summary>
    RightCalf,

    /// <summary>The right foot.</summary>
    RightFoot,

    /// <summary>The right toes.</summary>
    RightToe,

    /// <summary>The neck's upper joint.</summary>
    Neck1,

    /// <summary>The top of the head.</summary>
    HeadEnd,

    /// <summary>The left hand's middle finger, its first joint.</summary>
    LeftFinger,

    /// <summary>The left middle finger's second joint.</summary>
    LeftFinger1,

    /// <summary>The left middle finger's third joint.</summary>
    LeftFinger2,

    /// <summary>The left middle finger's tip.</summary>
    LeftFingerEnd,

    /// <summary>The right hand's middle finger, its first joint.</summary>
    RightFinger,

    /// <summary>The right middle finger's second joint.</summary>
    RightFinger1,

    /// <summary>The right middle finger's third joint.</summary>
    RightFinger2,

    /// <summary>The right middle finger's tip.</summary>
    RightFingerEnd,

    /// <summary>The left toes' tip.</summary>
    LeftToeEnd,

    /// <summary>The right toes' tip.</summary>
    RightToeEnd,
}

/// <summary>One moment of a body in a motion take: each bone's world place, in metres, and world turn, in the attacker's frame.</summary>
public sealed class MotionFrame
{
    private readonly Vector3f[] _positions;
    private readonly Quaternion32[] _rotations;

    /// <summary>Initializes a new instance of the <see cref="MotionFrame"/> class.</summary>
    /// <param name="positions">Each bone's place, by <see cref="MotionBone"/>.</param>
    /// <param name="rotations">Each bone's turn, by <see cref="MotionBone"/>.</param>
    public MotionFrame(Vector3f[] positions, Quaternion32[] rotations)
    {
        _positions = positions;
        _rotations = rotations;
    }

    /// <summary>Gets a bone's place, in metres.</summary>
    /// <param name="bone">The bone.</param>
    /// <returns>The place.</returns>
    public Vector3f Position(MotionBone bone) => _positions[(int)bone];

    /// <summary>Gets a bone's world turn.</summary>
    /// <param name="bone">The bone.</param>
    /// <returns>The turn.</returns>
    public Quaternion32 Rotation(MotionBone bone) => _rotations[(int)bone];

    /// <summary>Gets the frame's landmarks, as the contact solve reads them, in metres.</summary>
    /// <returns>The landmarks.</returns>
    public ContactPose Landmarks() => new(
        Position(MotionBone.Pelvis), Position(MotionBone.Spine2), Position(MotionBone.Neck), Position(MotionBone.Head),
        Position(MotionBone.LeftUpperArm), Position(MotionBone.RightUpperArm), Position(MotionBone.LeftHand), Position(MotionBone.RightHand),
        Position(MotionBone.LeftThigh), Position(MotionBone.RightThigh), Position(MotionBone.LeftFoot), Position(MotionBone.RightFoot));

    /// <summary>Blends two frames.</summary>
    /// <param name="from">The first.</param>
    /// <param name="to">The second.</param>
    /// <param name="amount">How far towards the second, 0 to 1.</param>
    /// <returns>The blend.</returns>
    public static MotionFrame Lerp(MotionFrame from, MotionFrame to, float amount)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        int count = from._positions.Length;
        Vector3f[] positions = new Vector3f[count];
        Quaternion32[] rotations = new Quaternion32[count];
        for (int i = 0; i < count; i++)
        {
            positions[i] = from._positions[i] + ((to._positions[i] - from._positions[i]) * amount);
            Quaternion32 a = from._rotations[i];
            Quaternion32 b = to._rotations[i];
            float sign = Quaternion32.Dot(a, b) < 0f ? -1f : 1f;
            rotations[i] = new Quaternion32(
                a.X + (((b.X * sign) - a.X) * amount),
                a.Y + (((b.Y * sign) - a.Y) * amount),
                a.Z + (((b.Z * sign) - a.Z) * amount),
                a.W + (((b.W * sign) - a.W) * amount)).Normalized();
        }

        return new MotionFrame(positions, rotations);
    }
}

/// <summary>What a mark on a take means to the move playing it.</summary>
public enum MotionEventKind
{
    /// <summary>A blow lands, or a hold bites.</summary>
    Hit,

    /// <summary>The move is past turning back: what follows plays out.</summary>
    Commit,

    /// <summary>A span in which the right key carries the move on; a wrong key or none fails it.</summary>
    Window,

    /// <summary>A span in which presses of the attack key are counted.</summary>
    Presses,

    /// <summary>A span the world is slowed through, where the game allows it.</summary>
    Slow,

    /// <summary>Where the take fails to, if its window went unanswered.</summary>
    Fail,

    /// <summary>The attacker has their own control back.</summary>
    Control,

    /// <summary>The victim is let go of.</summary>
    Release,

    /// <summary>A chained take may be followed on from here.</summary>
    End,

    /// <summary>The take's finish lands.</summary>
    Finish,
}

/// <summary>Which answer a <see cref="MotionEventKind.Window"/> wants.</summary>
public enum MotionWindowSide
{
    /// <summary>None: the mark is no window.</summary>
    None,

    /// <summary>The attack key, aimed high.</summary>
    High,

    /// <summary>The attack key, aimed low.</summary>
    Low,

    /// <summary>The counter key, against a blow coming in.</summary>
    Counter,
}

/// <summary>A mark on a take, as fractions of it.</summary>
/// <param name="Kind">What it means.</param>
/// <param name="At">Where it is, or where its span opens, 0 to 1.</param>
/// <param name="End">Where its span closes; the same as <paramref name="At"/> for a single mark.</param>
/// <param name="Side">Which answer a window wants.</param>
/// <param name="Variant">Which fail take a fail mark leads to.</param>
public readonly record struct MotionEvent(MotionEventKind Kind, float At, float End, MotionWindowSide Side, int Variant)
{
    /// <summary>Gets whether a time through the take is inside the mark's span.</summary>
    /// <param name="time">How far through, 0 to 1.</param>
    /// <returns>Whether it is.</returns>
    public bool Spans(float time) => time >= At && time <= End;
}

/// <summary>A motion take: the attacker's frames, and the victim's in the same frame when the take has one.</summary>
/// <param name="Duration">How long the take runs, in seconds.</param>
/// <param name="Attacker">The attacker's frames.</param>
/// <param name="Victim">The victim's frames, or <see langword="null"/>.</param>
/// <param name="Events">The take's marks, in order.</param>
/// <param name="Stand">The body its frames were made on, standing at ease: what the take is matched to a skeleton's own stand by.</param>
public sealed record MotionTake(float Duration, MotionFrame[] Attacker, MotionFrame[]? Victim, IReadOnlyList<MotionEvent> Events, MotionFrame Stand)
{
    /// <summary>Gets the first mark of a kind, or <see langword="null"/>.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The mark.</returns>
    public MotionEvent? First(MotionEventKind kind)
    {
        foreach (MotionEvent mark in Events)
        {
            if (mark.Kind == kind)
            {
                return mark;
            }
        }

        return null;
    }

    /// <summary>Samples a body at a time through the take.</summary>
    /// <param name="actor">Which body.</param>
    /// <param name="time">How far through, 0 to 1.</param>
    /// <returns>The frame, or <see langword="null"/> for a victim the take has none of.</returns>
    public MotionFrame? Sample(ContactActor actor, float time)
    {
        MotionFrame[]? frames = actor == ContactActor.Victim ? Victim : Attacker;
        if (frames is not { Length: > 0 })
        {
            return null;
        }

        float at = Math.Clamp(time, 0f, 1f) * (frames.Length - 1);
        int first = Math.Min((int)at, frames.Length - 1);
        int second = Math.Min(first + 1, frames.Length - 1);
        return MotionFrame.Lerp(frames[first], frames[second], at - first);
    }
}

/// <summary>
/// The moves' full motion: every bone of both bodies, frame by frame, which the clip builder retargets onto a skeleton in place of
/// the contact landmarks alone. The game's own takes (<see cref="BuiltInResource"/>) are always there; a file the player keeps in
/// their own folder (<see cref="FileName"/>) adds the takes the game has none of its own for. A take known to neither is shown by
/// its landmarks.
/// </summary>
public sealed class MotionLibrary
{
    /// <summary>The file, under the user's folder.</summary>
    public const string FileName = "placeholders/motion.json";

    /// <summary>The game's own takes, embedded in the assembly.</summary>
    public const string BuiltInResource = "OpenIGI.Game.CloseCombat.motion.json";

    private static readonly Lazy<MotionLibrary?> Loaded = new(static () => Merge(
        Load(Path.Combine(SettingsPaths.GetUserDirectory(), FileName)),
        Read(typeof(MotionLibrary).Assembly.GetManifestResourceStream(BuiltInResource))));

    private static readonly string[] Names =
    [
        "Pelvis", "Spine", "Spine1", "Spine2", "Neck", "Head",
        "L_Clavicle", "L_UpperArm", "L_Forearm", "L_Hand", "R_Clavicle", "R_UpperArm", "R_Forearm", "R_Hand",
        "L_Thigh", "L_Calf", "L_Foot", "L_Toe0", "R_Thigh", "R_Calf", "R_Foot", "R_Toe0",
        "Neck1", "HeadNub", "L_Finger2", "L_Finger21", "L_Finger22", "L_Finger2Nub", "R_Finger2", "R_Finger21", "R_Finger22",
        "R_Finger2Nub", "L_Toe0Nub", "R_Toe0Nub",
    ];

    private readonly Dictionary<string, MotionTake> _takes;

    private MotionLibrary(Dictionary<string, MotionTake> takes)
    {
        _takes = takes;
    }

    /// <summary>Gets the motion: the game's own takes over the player's, or <see langword="null"/> when there are neither.</summary>
    public static MotionLibrary? Current => Loaded.Value;

    /// <summary>Gets two sets of takes as one, the second's taking the place of the first's of the same name.</summary>
    /// <param name="under">The first set, or <see langword="null"/>.</param>
    /// <param name="over">The second set, or <see langword="null"/>.</param>
    /// <returns>The set, or <see langword="null"/> when both are.</returns>
    public static MotionLibrary? Merge(MotionLibrary? under, MotionLibrary? over)
    {
        if (under is null || over is null)
        {
            return over ?? under;
        }

        Dictionary<string, MotionTake> takes = new(under._takes, StringComparer.Ordinal);
        foreach ((string name, MotionTake take) in over._takes)
        {
            takes[name] = take;
        }

        return new MotionLibrary(takes);
    }

    /// <summary>Finds a take.</summary>
    /// <param name="name">Its name, as the choreography names the contact sheets.</param>
    /// <param name="take">Receives the take.</param>
    /// <returns>Whether there is one.</returns>
    public bool TryGet(string name, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out MotionTake? take) => _takes.TryGetValue(name, out take);

    /// <summary>Reads a motion file.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The motion, or <see langword="null"/> when the file is not there or will not read.</returns>
    public static MotionLibrary? Load(string path)
    {
        try
        {
            return File.Exists(path) ? Parse(File.ReadAllBytes(path)) : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Reads a set of takes from a stream, and closes it.</summary>
    /// <param name="stream">The stream, or <see langword="null"/>.</param>
    /// <returns>The takes, or <see langword="null"/> when there is no stream or it will not read.</returns>
    public static MotionLibrary? Read(Stream? stream)
    {
        if (stream is null)
        {
            return null;
        }

        using (stream)
        {
            using MemoryStream bytes = new();
            stream.CopyTo(bytes);
            return Parse(bytes.ToArray());
        }
    }

    // A file's takes, each matched by the file's stand; null for a file that will not read.
    private static MotionLibrary? Parse(byte[] json)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;
            MotionFrame stand = Frame(root.GetProperty("stand"));
            Dictionary<string, MotionTake> takes = new(StringComparer.Ordinal);
            foreach (JsonProperty take in root.GetProperty("takes").EnumerateObject())
            {
                MotionFrame[]? victim = take.Value.TryGetProperty("victim", out JsonElement v) ? Frames(v) : null;
                MotionEvent[] events = take.Value.TryGetProperty("events", out JsonElement e) && e.ValueKind == JsonValueKind.Array
                    ? [.. e.EnumerateArray().Select(Event).OfType<MotionEvent>()]
                    : [];
                takes[take.Name] = new MotionTake(
                    (float)take.Value.GetProperty("duration").GetDouble(), Frames(take.Value.GetProperty("attacker")), victim, events, stand);
            }

            return new MotionLibrary(takes);
        }
        catch (Exception error) when (error is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return null;
        }
    }

    private static MotionFrame[] Frames(JsonElement frames) => [.. frames.EnumerateArray().Select(Frame)];

    // One mark, or null for a kind this build does not know (a newer file read by an older game).
    private static MotionEvent? Event(JsonElement mark)
    {
        if (mark.ValueKind != JsonValueKind.Object || !mark.TryGetProperty("kind", out JsonElement kindText)
            || !Enum.TryParse(kindText.GetString(), ignoreCase: true, out MotionEventKind kind))
        {
            return null;
        }

        float at = (float)mark.GetProperty("at").GetDouble();
        float end = mark.TryGetProperty("end", out JsonElement e) ? (float)e.GetDouble() : at;
        MotionWindowSide side = mark.TryGetProperty("side", out JsonElement s) && Enum.TryParse(s.GetString(), ignoreCase: true, out MotionWindowSide parsed)
            ? parsed
            : MotionWindowSide.None;
        int variant = mark.TryGetProperty("variant", out JsonElement n) ? n.GetInt32() : 0;
        return new MotionEvent(kind, at, end, side, variant);
    }

    private static MotionFrame Frame(JsonElement frame)
    {
        Vector3f[] positions = new Vector3f[Names.Length];
        Quaternion32[] rotations = new Quaternion32[Names.Length];
        for (int i = 0; i < Names.Length; i++)
        {
            JsonElement bone = frame.GetProperty(Names[i]);
            positions[i] = new Vector3f(Number(bone, 0), Number(bone, 1), Number(bone, 2));
            rotations[i] = new Quaternion32(Number(bone, 3), Number(bone, 4), Number(bone, 5), Number(bone, 6)).Normalized();
        }

        return new MotionFrame(positions, rotations);
    }

    private static float Number(JsonElement array, int index) => (float)array[index].GetDouble();
}
