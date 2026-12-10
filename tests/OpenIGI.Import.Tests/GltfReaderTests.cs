using System.Buffers.Binary;
using System.Text;
using OpenIGI.Import.Scene;
using OpenIGI.Import.Sources;
using Xunit;

namespace OpenIGI.Import.Tests;

public sealed class GltfReaderTests
{
    [Fact]
    public void A_model_turns_from_y_up_to_z_up_and_keeps_its_winding()
    {
        // One triangle in glTF's frame facing up (+y): on the ground, its second corner toward the front (+z), lifted 2 by its node.
        float[] corners = [0, 0, 0, 0, 0, 1, 1, 0, 0];
        byte[] buffer = new byte[corners.Length * 4];
        for (int i = 0; i < corners.Length; i++)
        {
            BinaryPrimitives.WriteSingleLittleEndian(buffer.AsSpan(i * 4), corners[i]);
        }

        string json = $$"""
            {
              "asset": { "version": "2.0" },
              "scenes": [ { "nodes": [0] } ],
              "nodes": [ { "mesh": 0, "translation": [0, 2, 0] } ],
              "meshes": [ { "primitives": [ { "attributes": { "POSITION": 0 }, "material": 0 } ] } ],
              "materials": [ { "name": "rusty_metal", "pbrMetallicRoughness": { "baseColorFactor": [1, 0, 0, 1] } } ],
              "accessors": [ { "bufferView": 0, "componentType": 5126, "count": 3, "type": "VEC3" } ],
              "bufferViews": [ { "buffer": 0, "byteLength": {{buffer.Length}} } ],
              "buffers": [ { "byteLength": {{buffer.Length}}, "uri": "data:application/octet-stream;base64,{{Convert.ToBase64String(buffer)}}" } ]
            }
            """;

        ImportedScene scene = GltfReader.Read(Encoding.UTF8.GetBytes(json), "tri", scale: 2);

        ImportedMesh mesh = Assert.Single(scene.PropMeshes);
        ImportedTriangle triangle = Assert.Single(mesh.Triangles);
        Assert.Equal(SurfaceKind.Metal, scene.Materials[triangle.Material].Surface);

        // Lifted 2 glTF units, scaled 2: 4 m up; the front corner is toward +Y; x mirrors with the half turn.
        var a = mesh.Vertices[triangle.A].Position;
        var b = mesh.Vertices[triangle.B].Position;
        var c = mesh.Vertices[triangle.C].Position;
        Assert.Equal(4, a.Z, 5);
        Assert.Equal(2, b.Y, 5);
        Assert.Equal(-2, c.X, 5);

        // glTF's triangle faced up (+y); turned, it faces up (+z) still.
        var normal = OpenIGI.Core.Numerics.Vector3d.Cross(b - a, c - a);
        Assert.True(normal.Z > 0, $"The triangle faces {normal}.");
        Assert.Single(mesh.Collision);
    }
}
