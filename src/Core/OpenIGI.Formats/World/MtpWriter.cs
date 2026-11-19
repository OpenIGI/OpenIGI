using System.Buffers.Binary;
using System.Text;
using OpenIGI.Core;
using OpenIGI.Core.Numerics;

namespace OpenIGI.Formats.World;

/// <summary>What a <c>.mtp</c> pack holds: its name tables, its material table and its instances.</summary>
/// <param name="AnimationSets">The animation set names (<c>BANM</c>).</param>
/// <param name="Sounds">The sound names (<c>SNDS</c>).</param>
/// <param name="Volumes">The volume model names (<c>SVOL</c>).</param>
/// <param name="Models">The model names (<c>MODS</c>); their order is the model id space.</param>
/// <param name="Textures">The texture names (<c>TEXF</c>); their order is the texture id space.</param>
/// <param name="Palettes">The palette names (<c>PALF</c>).</param>
/// <param name="Materials">The material table (<c>GTT </c>), one entry a texture.</param>
/// <param name="Instances">The instances (<c>VNAM</c> and <c>INST</c>).</param>
/// <param name="HasVolumeTable">
/// Whether the pack carries a <c>SVOL</c> chunk at all: every level pack does, but the never-opened <c>pc/common/common.mtp</c>
/// is of an older layout without one.
/// </param>
public sealed record MtpContents(
    IReadOnlyList<string> AnimationSets,
    IReadOnlyList<string> Sounds,
    IReadOnlyList<string> Volumes,
    IReadOnlyList<string> Models,
    IReadOnlyList<string> Textures,
    IReadOnlyList<string> Palettes,
    IReadOnlyList<MtpMaterial> Materials,
    IReadOnlyList<MtpInstance> Instances,
    bool HasVolumeTable = true)
{
    /// <summary>Gets a pack's contents, to write it again or to edit it.</summary>
    /// <param name="pack">The pack.</param>
    /// <returns>Its contents.</returns>
    public static MtpContents From(MtpPack pack)
    {
        ArgumentNullException.ThrowIfNull(pack);
        return new MtpContents(pack.AnimationSetNames, pack.SoundNames, pack.VolumeNames, pack.ModelNames, pack.TextureNames,
            pack.PaletteNames, pack.Materials, pack.Instances, pack.File.TryFindChunk(MtpTags.VolumeNames, out _));
    }

    /// <summary>Gets a level pack of models each drawn by one instance of its own name, as every retail level pack is laid out.</summary>
    /// <param name="models">Each model's name and the texture each of its material slots draws.</param>
    /// <param name="textures">The texture names; a model's slots index them.</param>
    /// <returns>The contents, with the identity material table and no palette.</returns>
    public static MtpContents ForModels(IReadOnlyList<(string Name, IReadOnlyList<int> SlotTextures)> models, IReadOnlyList<string> textures)
    {
        ArgumentNullException.ThrowIfNull(models);
        ArgumentNullException.ThrowIfNull(textures);
        MtpMaterial[] materials = [.. textures.Select(static (_, i) => new MtpMaterial(new PackId((uint)i), PackId.None))];
        MtpInstance[] instances = [.. models.Select(static (m, i) => new MtpInstance(m.Name, new PackId((uint)i), m.SlotTextures.ToArray()))];
        return new MtpContents([], [], [], [.. models.Select(static m => m.Name)], textures, [], materials, instances);
    }
}

/// <summary>Writes a <c>.mtp</c> pack: the counterpart to <see cref="MtpFile"/> and <see cref="MtpPack"/>.</summary>
/// <remarks>
/// <para>
/// An EA IFF-85 <c>FORM</c> of type <c>MTP </c>, chunk sizes BIG-endian and every payload integer little-endian, chunks in
/// retail order (<c>BANM SNDS SVOL MODS VNAM INST TEXF PALF GTT </c>), each padded to four.
/// </para>
/// <para>
/// A name table is a count and a pool of NUL-terminated names; <c>VNAM</c>'s pool is preceded by the running sums of
/// <c>4 + 4 × slots</c> over the instances, which the original ignores and retail writes. The pool is padded to four
/// inside the chunk's own size.
/// </para>
/// </remarks>
public static class MtpWriter
{
    /// <summary>The most models or textures a level pack can address below the common pack's id space.</summary>
    public const int MaxEntries = (int)PackId.CommonBase;

    /// <summary>Writes a pack.</summary>
    /// <param name="contents">What it holds.</param>
    /// <returns>The <c>.mtp</c> bytes.</returns>
    /// <exception cref="ArgumentException">A table is longer than a pack can address, or the material table does not match the textures.</exception>
    public static byte[] Write(MtpContents contents)
    {
        ArgumentNullException.ThrowIfNull(contents);
        if (contents.Models.Count > MaxEntries || contents.Textures.Count > MaxEntries)
        {
            throw new ArgumentException($"A level pack addresses at most {MaxEntries} models and textures.", nameof(contents));
        }

        List<(FourCc Tag, byte[] Payload)> chunks =
        [
            (MtpTags.AnimationSetNames, Names(contents.AnimationSets)),
            (MtpTags.SoundNames, Names(contents.Sounds)),
        ];
        if (contents.HasVolumeTable)
        {
            chunks.Add((MtpTags.VolumeNames, Names(contents.Volumes)));
        }

        chunks.AddRange(
        [
            (MtpTags.ModelNames, Names(contents.Models)),
            (MtpTags.InstanceNames, InstanceNames(contents.Instances)),
            (MtpTags.Instances, Instances(contents.Instances)),
            (MtpTags.TextureNames, Names(contents.Textures)),
            (MtpTags.PaletteNames, Names(contents.Palettes)),
            (MtpTags.MaterialTable, Materials(contents.Materials)),
        ]);

        int size = 4 + chunks.Sum(static c => MtpFile.ChunkHeaderSize + IgiMath.AlignUp(c.Payload.Length, 4));
        byte[] file = new byte[8 + size];
        Span<byte> span = file;
        MtpTags.Form.WriteTo(span);
        BinaryPrimitives.WriteUInt32BigEndian(span[4..], (uint)size);
        MtpTags.Mtp.WriteTo(span[8..]);
        int offset = MtpFile.HeaderSize;
        foreach ((FourCc tag, byte[] payload) in chunks)
        {
            tag.WriteTo(span[offset..]);
            BinaryPrimitives.WriteUInt32BigEndian(span[(offset + 4)..], (uint)payload.Length);
            payload.CopyTo(span[(offset + MtpFile.ChunkHeaderSize)..]);
            offset += MtpFile.ChunkHeaderSize + IgiMath.AlignUp(payload.Length, 4);
        }

        return file;
    }

    private static byte[] Names(IReadOnlyList<string> names)
    {
        byte[] pool = Pool(names);
        byte[] payload = new byte[4 + pool.Length];
        BinaryPrimitives.WriteUInt32LittleEndian(payload, (uint)names.Count);
        pool.CopyTo(payload, 4);
        return payload;
    }

    private static byte[] InstanceNames(IReadOnlyList<MtpInstance> instances)
    {
        byte[] pool = Pool([.. instances.Select(static i => i.Name)]);
        byte[] payload = new byte[4 + (4 * instances.Count) + pool.Length];
        Span<byte> span = payload;
        BinaryPrimitives.WriteUInt32LittleEndian(span, (uint)instances.Count);
        uint sum = 0;
        for (int i = 0; i < instances.Count; i++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(span[(4 + (4 * i))..], sum);
            sum += (uint)(4 + (4 * instances[i].SlotCount));
        }

        pool.CopyTo(span[(4 + (4 * instances.Count))..]);
        return payload;
    }

    private static byte[] Instances(IReadOnlyList<MtpInstance> instances)
    {
        byte[] payload = new byte[instances.Sum(static i => 8 + (4 * i.SlotCount))];
        Span<byte> span = payload;
        int offset = 0;
        foreach (MtpInstance instance in instances)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(span[offset..], instance.Model.Value);
            BinaryPrimitives.WriteUInt32LittleEndian(span[(offset + 4)..], (uint)instance.SlotCount);
            offset += 8;
            foreach (int slot in instance.MaterialIndices.Span)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(span[offset..], (uint)slot);
                offset += 4;
            }
        }

        return payload;
    }

    private static byte[] Materials(IReadOnlyList<MtpMaterial> materials)
    {
        byte[] payload = new byte[4 + (materials.Count * MtpMaterial.Size)];
        Span<byte> span = payload;
        BinaryPrimitives.WriteUInt32LittleEndian(span, (uint)materials.Count);
        for (int i = 0; i < materials.Count; i++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(span[(4 + (i * MtpMaterial.Size))..], materials[i].Texture.Value);
            BinaryPrimitives.WriteUInt32LittleEndian(span[(8 + (i * MtpMaterial.Size))..], materials[i].Palette.Value);
        }

        return payload;
    }

    private static byte[] Pool(IReadOnlyList<string> names)
    {
        int length = names.Sum(static n => Encoding.Latin1.GetByteCount(n) + 1);
        byte[] pool = new byte[IgiMath.AlignUp(length, 4)];
        int at = 0;
        foreach (string name in names)
        {
            at += Encoding.Latin1.GetBytes(name, pool.AsSpan(at));
            at++;
        }

        return pool;
    }
}
