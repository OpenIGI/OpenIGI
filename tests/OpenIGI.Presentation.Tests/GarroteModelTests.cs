using OpenIGI.Core.Numerics;
using Xunit;

namespace OpenIGI.Presentation.Tests;

public sealed class GarroteModelTests
{
    [Fact]
    public void TheEmbeddedMeshesHaveColoursNormalsAndValidIndices()
    {
        GarroteModel model = GarroteModel.Read();
        foreach (GarroteModel.Part part in new[] { model.Grip, model.Arc })
        {
            Assert.NotEmpty(part.Indices);
            Assert.Equal(0, part.Indices.Length % 3);
            Assert.True(part.Indices.Max() < part.Vertices.Length);
            Assert.True(part.Vertices.Select(v => v.Colour).Distinct().Count() >= 3);
            Assert.All(part.Vertices, v => Assert.InRange(v.Normal.Length, 0.999f, 1.001f));
        }

        Assert.Equal(-0.5f, model.Arc.Vertices.Min(v => v.Position.X));
        Assert.Equal(0.5f, model.Arc.Vertices.Max(v => v.Position.X));
    }

    [Fact]
    public void TheGripFrameDoesNotShearWhenTheHandsTilt()
    {
        foreach (Vector3f span in new[] { Vector3f.UnitX, Vector3f.UnitZ, -Vector3f.UnitZ, new Vector3f(0.02f, 0.1f, 1f) })
        {
            Matrix3f frame = GarroteRenderer.Frame(span.Normalized(), Vector3f.UnitZ);
            Assert.Equal(1f, frame.Row2.Length, 5);
            Assert.Equal(1f, frame.Row3.Length, 5);
            Assert.Equal(0f, Vector3f.Dot(frame.Row1, frame.Row3), 5);
        }
    }
}
