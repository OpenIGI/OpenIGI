using OpenIGI.Game.World;
using OpenIGI.Net;

namespace OpenIGI.Game.Igi1.World;

public sealed partial class Igi1LampDamage
{
    // A standalone fitting leaves the world only once per round. Remember the first snapshot without
    // it so a remote shot can trace against the frame visible at the shooter's interpolation time.
    private readonly Dictionary<WorldPlacement, long> _removedAt = new(ReferenceEqualityComparer.Instance);

    internal double? TraceTick { get; set; }

    internal void RecordFrameLosses(long tick)
    {
        if (_removedAt.Count != _removedFrames.Count)
        {
            foreach (WorldPlacement placement in _removedFrames)
            {
                _removedAt.TryAdd(placement, tick);
            }
        }
    }

    internal bool IsRemovedForTrace(WorldPlacement placement) =>
        TraceTick is { } moment
            ? _removedAt.TryGetValue(placement, out long tick) && tick <= moment
            : IsFrameRemoved(placement);

    // An optional trailer on the reliable level message. Pristine levels have no trailer, preserving
    // the old packet exactly. Scene indices identify authored meshes even if fixture order differs.
    internal void WriteLevel(BitWriter writer)
    {
        if (Conditions.Count == 0)
        {
            return;
        }

        writer.WriteVarUInt((uint)Conditions.Count);
        (uint a, uint b, uint c) = _random.State;
        writer.WriteBits(a, 32);
        writer.WriteBits(b, 32);
        writer.WriteBits(c, 32);
        foreach (LampCondition lamp in Conditions)
        {
            writer.WriteVarUInt((uint)_placementByFixture[lamp.Index]);
            writer.WriteBits(lamp.Destroyed ? 0u : (uint)_remaining[lamp.Index], 2);
        }
    }

    internal void ReadLevel(ref BitReader reader)
    {
        if (reader.IsOverflowed)
        {
            return;
        }

        // A final incomplete byte is padding from the preceding pickup list.
        if (reader.BitsRemaining < 8)
        {
            if (Conditions.Count != 0)
            {
                ResetToLevelStart(null);
            }

            return;
        }

        uint count = reader.ReadVarUInt();
        var random = (reader.ReadBits(32), reader.ReadBits(32), reader.ReadBits(32));
        if (reader.IsOverflowed || count > reader.BitsRemaining / 10)
        {
            return;
        }

        List<(int Index, int Remaining)> changes = [];
        for (int i = 0; i < count; i++)
        {
            int placement = (int)reader.ReadVarUInt();
            int remaining = (int)reader.ReadBits(2);
            if (reader.IsOverflowed)
            {
                return;
            }

            if (_fixtureByPlacement.TryGetValue(placement, out int index))
            {
                changes.Add((index, remaining == 0 ? Shattered : remaining));
            }
        }

        Restore(random, changes);
    }
}
