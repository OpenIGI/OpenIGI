using OpenIGI.Rendering.Rhi.Push;
using OpenIGI.TestSupport.Rhi;
using Xunit;

namespace OpenIGI.Rendering.Rhi.Tests;

/// <summary>Where the per-instance push ring puts each block.</summary>
public sealed class RhiInstancePushRingTests
{
    [Fact]
    public void Blocks_are_packed_one_after_another_by_default()
    {
        using RecordingRhiDevice device = new();
        using RhiInstancePushRing ring = new(device, buffer => Group(device, buffer), blockBytes: 128);

        Assert.Equal([0u, 1u, 2u], [ring.Write(new byte[128]).Slot, ring.Write(new byte[128]).Slot, ring.Write(new byte[128]).Slot]);
    }

    [Fact]
    public void Blocks_bound_by_offset_each_start_on_the_offset_alignment()
    {
        // Issue #70: a backend that hands each draw its block by dynamic offset needs every block where an offset may land.
        using RecordingRhiDevice device = new();
        using RhiInstancePushRing ring = new(device, buffer => Group(device, buffer), blockBytes: 128, slotAlignmentBytes: 256);

        for (int i = 0; i < 5; i++)
        {
            uint slot = ring.Write(new byte[128]).Slot;
            Assert.Equal(0u, slot * (uint)ring.Stride % 256u);
            Assert.Equal((uint)(i * 2), slot);
        }

        ring.Reset();
        Assert.Equal(0u, ring.Write(new byte[128]).Slot);
    }

    private static IRhiBindGroup Group(RecordingRhiDevice device, IRhiBuffer buffer) => device.CreateBindGroup(new RhiBindGroupDescriptor(
        device.CreateBindGroupLayout(new RhiBindGroupLayoutDescriptor(
            [new RhiBindGroupLayoutEntry(0, RhiBindingType.ReadOnlyStorageBuffer, RhiShaderStages.Vertex)],
            "push.instances")),
        [RhiBindGroupEntry.Of(0, buffer, 0, buffer.SizeInBytes)],
        "push.instances"));
}
