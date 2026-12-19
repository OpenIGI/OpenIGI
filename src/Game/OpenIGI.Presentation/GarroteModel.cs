using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;

namespace OpenIGI.Presentation;

// Two indexed surfaces baked by assets/props/garrote/export.py. The two
// instances of the first surface share one GPU buffer.
internal sealed record GarroteModel(float ArcHeight, GarroteModel.Part Grip, GarroteModel.Part Arc)
{
    internal sealed record Part(Vertex3D[] Vertices, ushort[] Indices);

    internal static GarroteModel Read()
    {
        using Stream stream = typeof(GarroteModel).Assembly.GetManifestResourceStream("OpenIGI.Presentation.garrote.bin")
            ?? throw new InvalidDataException("Missing garrote art.");
        using BinaryReader reader = new(stream);
        if (!reader.ReadBytes(4).AsSpan().SequenceEqual("IGP1"u8))
        {
            throw new InvalidDataException("Unrecognised prop mesh.");
        }

        return new GarroteModel(reader.ReadSingle(), ReadPart(reader), ReadPart(reader));
    }

    private static Part ReadPart(BinaryReader reader)
    {
        Vertex3D[] vertices = new Vertex3D[reader.ReadUInt16()];
        ushort[] indices = new ushort[reader.ReadInt32()];
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3f p = new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
            Vector3f n = new(reader.ReadSByte(), reader.ReadSByte(), reader.ReadSByte());
            Bgra32 tint = Bgra32.FromRgb(reader.ReadByte(), reader.ReadByte(), reader.ReadByte());
            vertices[i] = new Vertex3D(p, n.Normalized(), 0f, 0f, colour: tint);
        }

        for (int i = 0; i < indices.Length; i++)
        {
            indices[i] = reader.ReadUInt16();
        }

        return new Part(vertices, indices);
    }
}
