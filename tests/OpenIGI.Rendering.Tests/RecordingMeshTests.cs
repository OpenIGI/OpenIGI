using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Rendering.Headless;
using Xunit;

namespace OpenIGI.Rendering.Tests;

public sealed class RecordingMeshTests
{
    [Fact]
    public void Non_recording_uploads_validate_handles_and_ranges_without_copying_geometry()
    {
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        MeshHandle fixedMesh = device.CreateMesh([At(1)], [0]);
        MeshHandle animated = device.CreateAnimatedMesh([At(1), At(2)], [0, 1, 1]);
        MeshHandle storage = device.CreateMeshStorage(65536, 65536);

        device.UpdateAnimatedMesh(animated, [At(3)]);
        device.UploadMeshRange(storage, 65535, [At(3)], 65535, [0]);
        Assert.Empty(device.Meshes);
        Assert.Empty(device.PreviousPoseStreams);
        Assert.Empty(device.AnimatedMeshThreadIds);
        Assert.Equal(1, device.AnimatedMeshUpdates[animated.Id]);
        Assert.Equal(1, device.MeshRangeUploads[storage.Id]);

        Assert.Throws<ArgumentException>(() => device.UpdateAnimatedMesh(fixedMesh, [At(2)]));
        Assert.Throws<ArgumentException>(() => device.UpdateAnimatedMesh(animated, [At(1), At(2), At(3)]));
        Assert.Throws<ArgumentException>(() => device.UploadMeshRange(animated, 0, [At(2)], 0, [0]));
        Assert.Throws<ArgumentException>(() => device.UploadMeshRange(storage, int.MaxValue, [At(2)], 0, [0]));
        Assert.Throws<ArgumentException>(() => device.UploadMeshRange(storage, 0, [At(2)], 65536, [0]));

        device.DestroyMesh(animated);
        device.DestroyMesh(storage);
        Assert.Empty(device.AnimatedMeshUpdates);
        Assert.Empty(device.MeshRangeUploads);
        Assert.Empty(device.MeshStorageCapacities);
        Assert.Throws<ArgumentException>(() => device.UpdateAnimatedMesh(animated, [At(1)]));
        Assert.Throws<ArgumentException>(() => device.UploadMeshRange(storage, 0, [At(2)], 0, [0]));
    }

    [Fact]
    public void Mesh_capture_can_keep_pose_snapshots_without_recording_draws()
    {
        using RecordingGraphicsDevice device = new() { IsRecording = false, CaptureMeshData = true };
        MeshHandle mesh = device.CreateAnimatedMesh([At(1), At(2)], [0, 1, 1]);
        Vertex3D[] initial = device.Meshes[mesh.Id].Vertices;
        device.UpdateAnimatedMesh(mesh, [At(3)]);
        device.UpdateAnimatedMesh(mesh, [At(4)]);
        device.DrawMesh(mesh, 0, 3, Matrix4f.Identity, TextureHandle.None, TextureHandle.None, BlendMode.Opaque);

        Assert.Empty(device.MeshDraws);
        Assert.Equal(1f, initial[0].Position.X);
        Assert.Equal(3f, device.PreviousPoseStreams[mesh.Id][0].Position.X);
        Assert.Equal(4f, device.Meshes[mesh.Id].Vertices[0].Position.X);
        Assert.Equal(2f, device.Meshes[mesh.Id].Vertices[1].Position.X);

        device.DestroyMesh(mesh);
        Assert.Empty(device.PreviousPoseStreams);
        Assert.Empty(device.Meshes);
    }

    [Fact]
    public void Recording_draws_later_does_not_require_previously_discarded_mesh_data()
    {
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        MeshHandle mesh = device.CreateAnimatedMesh([At(1)], [0, 0, 0]);
        device.IsRecording = true;
        device.UpdateAnimatedMesh(mesh, [At(2)]);
        device.DrawMesh(mesh, 0, 3, Matrix4f.Identity, TextureHandle.None, TextureHandle.None, BlendMode.Opaque);

        Assert.Equal(mesh, Assert.Single(device.MeshDraws).Mesh);
        Assert.Single(device.AnimatedMeshThreadIds);
        Assert.Empty(device.Meshes);
        MeshHandle storage = device.CreateMeshStorage(3, 3);
        device.UploadMeshRange(storage, 2, [At(5)], 1, [2]);
        Assert.Equal(5f, device.Meshes[storage.Id].Vertices[2].Position.X);
        Assert.Equal((ushort)2, device.Meshes[storage.Id].Indices[1]);
    }

    private static Vertex3D At(float x) => new(new Vector3f(x, 0, 0), Vector3f.UnitZ, 0, 0);
}
