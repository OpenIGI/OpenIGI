using System.Buffers.Binary;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.Animation;

namespace OpenIGI.Game.Ai.Stealth;

/// <summary>
/// One guard as the display and a co-op client see him: how far onto the player he is, where his head turns, how he peeks
/// from his cover and how he starts at what takes him aback.
/// </summary>
/// <param name="GuardId">His runtime id, the same on every machine.</param>
/// <param name="Tier">His tier.</param>
/// <param name="Awareness">How far he is to seeing the player, nought to one; one in a fight with the player in sight.</param>
/// <param name="HeadTurn">How far his head is turned from his body, radians (<see cref="GuardMind.HeadTurn"/>).</param>
/// <param name="Peek">How he peeks from his cover (<see cref="GuardMind.Peek"/>), for his body to show it.</param>
/// <param name="Reaction">How he starts at what took him aback (<see cref="GuardMind.ReactionAt"/>), for his body to show it.</param>
/// <param name="TrunkTurn">How much of <paramref name="HeadTurn"/> his trunk carries, radians (<see cref="BodyLook.Trunk"/>).</param>
/// <param name="HeadNod">How far his head is tipped, radians, positive up (<see cref="BodyLook.Nod"/>).</param>
/// <param name="Gesture">The gesture he makes (<see cref="GuardMind.GestureAt"/>), for his body to show it.</param>
/// <param name="GunUp">Whether he carries his gun up at his shoulder (<see cref="GuardMind.GunUp"/>).</param>
/// <param name="Torch">Whether his torch is lit (<see cref="GuardMind.TorchOn"/>).</param>
public readonly record struct StealthGuardReadout(
    int GuardId,
    StealthTier Tier,
    float Awareness,
    float HeadTurn,
    BodyPeek Peek = default,
    BodyReaction Reaction = default,
    float TrunkTurn = 0f,
    float HeadNod = 0f,
    BodyGesture Gesture = default,
    bool GunUp = false,
    bool Torch = false)
{
    /// <summary>Gets his look as his body shows it (<see cref="GuardMind.Look"/>).</summary>
    public BodyLook Look => new(HeadTurn, TrunkTurn, HeadNod);
}

/// <summary>
/// What the modern mind shows of itself, one tick's worth: the base's alert, where the player was last known, and every guard
/// with anything on the player, his head turned, peeking from cover or taken aback. The server fills it and every co-op client is sent it (<see cref="Write"/>,
/// <see cref="Read"/>), so a client's display reads the same as the host's. <b>Not retail.</b>
/// </summary>
/// <remarks>Kept and refilled; filling it allocates nothing once its list has grown to the level's size.</remarks>
public sealed class StealthReadout
{
    /// <summary>The most bytes it is ever sent in: some two hundred and fifty guards.</summary>
    public const int MaxBytes = 3072;

    // Each guard's bytes: id, tier (with how he carries his gun), awareness, head turn, peek, his start and its side, his trunk's
    // turn, his head's nod, and his gesture and its side.
    private const int GuardBytes = 4 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1;
    private const int HeaderBytes = 1 + 1 + 1 + 12 + 2 + 2;
    private const byte Version = 7;

    // The tier's byte carries, in its top bit, whether his gun is up at his shoulder, and in the next whether his torch is lit.
    private const byte GunUpBit = 0x80;
    private const byte TorchBit = 0x40;

    // The turns of a look sent in hundredths of a radian, each a signed byte: a glance's sixty degrees fits.
    private const float HeadTurnScale = 100f;

    // A peek sent in one byte: its kind in the top two bits, how far out in the six below.
    private const int PeekKindShift = 6;
    private const float PeekAmountScale = 63f;

    // A start sent in two bytes: its kind in the top three bits of one, how far in in the five below; its side a signed byte.
    private const int ReactionKindShift = 5;
    private const float ReactionAmountScale = 31f;
    private const float ReactionSideScale = 127f;

    // A gesture sent as a start is: its kind in the top three bits of one byte, how far in in the five below; its side a signed byte.
    private const int GestureKindShift = 5;
    private const float GestureAmountScale = 31f;

    private readonly List<StealthGuardReadout> _guards = [];

    /// <summary>Gets or sets the base's alert.</summary>
    public BaseAlert Alert { get; set; }

    /// <summary>Gets or sets a value indicating whether the base knows where the player last was.</summary>
    public bool HasLastKnown { get; set; }

    /// <summary>Gets or sets where the player was last known, in world units, while <see cref="HasLastKnown"/>.</summary>
    public Vector3d LastKnown { get; set; }

    /// <summary>Gets or sets how long ago, in ticks, the player was there.</summary>
    public int LastKnownAge { get; set; }

    /// <summary>Gets the guards with anything on the player, their heads turned or peeking from cover, in ascending id order.</summary>
    public IReadOnlyList<StealthGuardReadout> Guards => _guards;

    /// <summary>Empties it, calm, for a fresh fill.</summary>
    public void Clear()
    {
        _guards.Clear();
        Alert = BaseAlert.Calm;
        HasLastKnown = false;
        LastKnown = default;
        LastKnownAge = 0;
    }

    /// <summary>Adds a guard; once all are added, <see cref="Seal"/> puts them in order.</summary>
    /// <param name="guard">The guard.</param>
    public void Add(in StealthGuardReadout guard) => _guards.Add(guard);

    /// <summary>Puts the guards added in ascending id order, as <see cref="TryGet"/> looks them up.</summary>
    public void Seal() => _guards.Sort(static (a, b) => a.GuardId.CompareTo(b.GuardId));

    /// <summary>Finds a guard by id.</summary>
    /// <param name="guardId">His runtime id.</param>
    /// <param name="guard">The guard, when listed.</param>
    /// <returns>Whether he is listed: a guard not listed is unaware, with his head straight.</returns>
    public bool TryGet(int guardId, out StealthGuardReadout guard)
    {
        int lo = 0, hi = _guards.Count - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) >>> 1;
            int at = _guards[mid].GuardId;
            if (at == guardId)
            {
                guard = _guards[mid];
                return true;
            }

            if (at < guardId)
            {
                lo = mid + 1;
            }
            else
            {
                hi = mid - 1;
            }
        }

        guard = default;
        return false;
    }

    /// <summary>Writes it as a co-op server sends it: at most <see cref="MaxBytes"/>, the guards past that left off.</summary>
    /// <returns>The bytes; empty for a calm base with nothing to show.</returns>
    public byte[] Write()
    {
        if (Alert == BaseAlert.Calm && !HasLastKnown && _guards.Count == 0)
        {
            return [];
        }

        int count = Math.Min(_guards.Count, (MaxBytes - HeaderBytes) / GuardBytes);
        byte[] bytes = new byte[HeaderBytes + (count * GuardBytes)];
        Span<byte> span = bytes;
        span[0] = Version;
        span[1] = (byte)Alert;
        span[2] = HasLastKnown ? (byte)1 : (byte)0;
        BinaryPrimitives.WriteInt32LittleEndian(span[3..], Units(LastKnown.X));
        BinaryPrimitives.WriteInt32LittleEndian(span[7..], Units(LastKnown.Y));
        BinaryPrimitives.WriteInt32LittleEndian(span[11..], Units(LastKnown.Z));
        BinaryPrimitives.WriteUInt16LittleEndian(span[15..], (ushort)Math.Clamp(LastKnownAge, 0, ushort.MaxValue));
        BinaryPrimitives.WriteUInt16LittleEndian(span[17..], (ushort)count);
        int at = HeaderBytes;
        for (int i = 0; i < count; i++)
        {
            StealthGuardReadout guard = _guards[i];
            BinaryPrimitives.WriteInt32LittleEndian(span[at..], guard.GuardId);
            span[at + 4] = (byte)((byte)guard.Tier | (guard.GunUp ? GunUpBit : 0) | (guard.Torch ? TorchBit : 0));
            span[at + 5] = (byte)Math.Clamp((int)MathF.Round(guard.Awareness * 255f), 0, 255);
            span[at + 6] = unchecked((byte)(sbyte)Math.Clamp((int)MathF.Round(guard.HeadTurn * HeadTurnScale), sbyte.MinValue, sbyte.MaxValue));
            span[at + 7] = (byte)(((int)guard.Peek.Kind << PeekKindShift) | Math.Clamp((int)MathF.Round(guard.Peek.Amount * PeekAmountScale), 0, (int)PeekAmountScale));
            span[at + 8] = (byte)(((int)guard.Reaction.Kind << ReactionKindShift) | Math.Clamp((int)MathF.Round(guard.Reaction.Amount * ReactionAmountScale), 0, (int)ReactionAmountScale));
            span[at + 9] = unchecked((byte)(sbyte)Math.Clamp((int)MathF.Round(guard.Reaction.Side * ReactionSideScale), -(int)ReactionSideScale, (int)ReactionSideScale));
            span[at + 10] = unchecked((byte)(sbyte)Math.Clamp((int)MathF.Round(guard.TrunkTurn * HeadTurnScale), sbyte.MinValue, sbyte.MaxValue));
            span[at + 11] = unchecked((byte)(sbyte)Math.Clamp((int)MathF.Round(guard.HeadNod * HeadTurnScale), sbyte.MinValue, sbyte.MaxValue));
            span[at + 12] = (byte)(((int)guard.Gesture.Kind << GestureKindShift) | Math.Clamp((int)MathF.Round(guard.Gesture.Amount * GestureAmountScale), 0, (int)GestureAmountScale));
            span[at + 13] = unchecked((byte)(sbyte)Math.Clamp((int)MathF.Round(guard.Gesture.Side * ReactionSideScale), -(int)ReactionSideScale, (int)ReactionSideScale));
            at += GuardBytes;
        }

        return bytes;
    }

    /// <summary>Reads what a co-op server sent into it, in place of what it held.</summary>
    /// <param name="bytes">The bytes; empty for a calm base with nothing to show.</param>
    /// <returns>Whether they read whole; on <see langword="false"/> it is left calm and empty.</returns>
    public bool Read(ReadOnlySpan<byte> bytes)
    {
        Clear();
        if (bytes.IsEmpty)
        {
            return true;
        }

        if (bytes.Length < HeaderBytes || bytes[0] != Version || bytes[1] > (byte)BaseAlert.Alarm)
        {
            return false;
        }

        int count = BinaryPrimitives.ReadUInt16LittleEndian(bytes[17..]);
        if (bytes.Length != HeaderBytes + (count * GuardBytes))
        {
            return false;
        }

        Alert = (BaseAlert)bytes[1];
        HasLastKnown = bytes[2] != 0;
        LastKnown = new Vector3d(
            BinaryPrimitives.ReadInt32LittleEndian(bytes[3..]),
            BinaryPrimitives.ReadInt32LittleEndian(bytes[7..]),
            BinaryPrimitives.ReadInt32LittleEndian(bytes[11..]));
        LastKnownAge = BinaryPrimitives.ReadUInt16LittleEndian(bytes[15..]);
        int at = HeaderBytes;
        for (int i = 0; i < count; i++)
        {
            byte tier = (byte)(bytes[at + 4] & ~(GunUpBit | TorchBit));
            int peek = bytes[at + 7];
            int reaction = bytes[at + 8];
            int gesture = bytes[at + 12];
            if (tier > (byte)StealthTier.Combat || (gesture >> GestureKindShift) > (int)GestureKind.Stretch)
            {
                Clear();
                return false;
            }

            _guards.Add(new StealthGuardReadout(
                BinaryPrimitives.ReadInt32LittleEndian(bytes[at..]),
                (StealthTier)tier,
                bytes[at + 5] / 255f,
                (sbyte)bytes[at + 6] / HeadTurnScale,
                new BodyPeek((PeekKind)(peek >> PeekKindShift), (peek & (int)PeekAmountScale) / PeekAmountScale),
                new BodyReaction(
                    (ReactionKind)(reaction >> ReactionKindShift),
                    (reaction & (int)ReactionAmountScale) / ReactionAmountScale,
                    (sbyte)bytes[at + 9] / ReactionSideScale),
                (sbyte)bytes[at + 10] / HeadTurnScale,
                (sbyte)bytes[at + 11] / HeadTurnScale,
                new BodyGesture(
                    (GestureKind)(gesture >> GestureKindShift),
                    (gesture & (int)GestureAmountScale) / GestureAmountScale,
                    (sbyte)bytes[at + 13] / ReactionSideScale),
                (bytes[at + 4] & GunUpBit) != 0,
                (bytes[at + 4] & TorchBit) != 0));
            at += GuardBytes;
        }

        return true;
    }

    private static int Units(double value) => (int)Math.Clamp(Math.Round(value), int.MinValue, int.MaxValue);
}
