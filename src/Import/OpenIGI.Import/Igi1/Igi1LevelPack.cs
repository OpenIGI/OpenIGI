using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Ilff;
using OpenIGI.Formats.World;
using OpenIGI.Import.Equivalents;
using OpenIGI.Import.Scene;

namespace OpenIGI.Import.Igi1;

/// <summary>A level pack with models added: its texture-and-model table, its models archive and its textures archive, written anew.</summary>
/// <param name="Pack">The level's <c>.mtp</c>.</param>
/// <param name="Models">Its <c>models/&lt;pack&gt;.res</c>.</param>
/// <param name="Textures">Its <c>textures/&lt;pack&gt;.res</c>.</param>
/// <param name="ModelNames">The models added, by the names an object's <c>Model</c> takes; all placed at one object's origin.</param>
/// <param name="Min">The lowest corner of what was added, in metres about its origin.</param>
/// <param name="Max">The highest corner.</param>
public sealed record Igi1AddedModels(byte[] Pack, byte[] Models, byte[] Textures, IReadOnlyList<string> ModelNames, Vector3d Min, Vector3d Max);

/// <summary>
/// Adding models to a Project I.G.I. level's own pack: the pack's models and textures kept, new ones after them, so everything the
/// level already draws still resolves and an object may name the new ones.
/// </summary>
public static class Igi1LevelPack
{
    /// <summary>Adds a shape (a scene's first prop mesh, in its own frame about its origin, in metres) to a level's pack, as models one object places.</summary>
    /// <param name="pack">The level's <c>.mtp</c>.</param>
    /// <param name="models">Its models archive.</param>
    /// <param name="textures">Its textures archive.</param>
    /// <param name="scene">The scene holding the shape (its first prop mesh), its materials and textures.</param>
    /// <param name="prefix">What the new names start with; unique in the pack, and short (an object's <c>Model</c> holds 15 characters).</param>
    /// <param name="surfaces">The game materials surfaces are built as.</param>
    /// <param name="options">How it is built.</param>
    /// <param name="standIns">The pack's own textures standing in for scene textures, by scene texture; none to encode every one.</param>
    /// <returns>The pack's files, written anew, and the new models' names.</returns>
    /// <exception cref="ArgumentException">The scene has no shape, or the names would be too long.</exception>
    public static Igi1AddedModels Add(
        ReadOnlyMemory<byte> pack,
        ReadOnlyMemory<byte> models,
        ReadOnlyMemory<byte> textures,
        ImportedScene scene,
        string prefix,
        Igi1SurfaceMaterials surfaces,
        Igi1ImportOptions options,
        IReadOnlyDictionary<int, Igi1StandIn>? standIns = null)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrEmpty(prefix);
        if (scene.PropMeshes.Count == 0)
        {
            throw new ArgumentException("The scene has no shape to add.", nameof(scene));
        }

        if (prefix.Length > 10)
        {
            throw new ArgumentException("A prefix of more than ten characters leaves a model name longer than an object can name.", nameof(prefix));
        }

        scene.Props.Clear();
        scene.Props.Add(new ImportedProp(0, Vector3d.Zero, Matrix3f.Identity));
        Igi1ModelPacker packer = new Igi1ModelPacker(scene, new Igi1WorldFrame(Vector3d.Zero), surfaces, options, propPrefix: prefix).Pack();
        (IReadOnlyList<Igi1PackedTexture> packed, IReadOnlyDictionary<int, string> textureOf, _) =
            Igi1TexturePacker.Pack(scene, packer.Models.SelectMany(static m => m.SlotMaterials), options.TextureLimit, standIns, options.UpscaleTo, prefix + "t");
        HashSet<string> carried = new(MtpPack.Read(pack).TextureNames, StringComparer.OrdinalIgnoreCase);
        IReadOnlyList<Igi1PackedTexture> added = [.. packed.Where(t => !carried.Contains(t.Name))];

        (Vector3d min, Vector3d max) = scene.Bounds();
        return new Igi1AddedModels(
            Pack(pack, packer.Models, added, textureOf),
            Archive(models, packer.Models.Select(static m => ($"LOCAL:models/{m.Name}.mef", (ReadOnlyMemory<byte>)MefWriter.Write(m.Source)))),
            added.Count == 0 ? textures.ToArray() : Archive(textures, added.Select(static t => ($"LOCAL:textures/{t.Name}.tex", (ReadOnlyMemory<byte>)t.Bytes))),
            [.. packer.Models.Select(static m => m.Name)],
            min,
            max);
    }

    /// <summary>
    /// The base pack with models and textures after its own: ids continue from its last, and each model's one instance draws, slot
    /// by slot, the textures its materials were given.
    /// </summary>
    /// <param name="basePack">The level's <c>.mtp</c>.</param>
    /// <param name="models">The models to add.</param>
    /// <param name="textures">The textures to add.</param>
    /// <param name="textureOf">Each scene material's texture name.</param>
    /// <returns>The pack's bytes.</returns>
    /// <exception cref="ArgumentException">The pack would hold more than it can address.</exception>
    public static byte[] Pack(
        ReadOnlyMemory<byte> basePack,
        IReadOnlyList<Igi1PackedModel> models,
        IReadOnlyList<Igi1PackedTexture> textures,
        IReadOnlyDictionary<int, string> textureOf)
    {
        ArgumentNullException.ThrowIfNull(models);
        ArgumentNullException.ThrowIfNull(textures);
        ArgumentNullException.ThrowIfNull(textureOf);
        MtpContents own = MtpContents.From(MtpPack.Read(basePack));
        List<string> textureNames = [.. own.Textures, .. textures.Select(static t => t.Name)];
        Dictionary<string, int> textureIndex = new(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < textureNames.Count; i++)
        {
            textureIndex.TryAdd(textureNames[i], i);
        }

        List<MtpMaterial> materials = [.. own.Materials];
        for (int i = own.Materials.Count; i < textureNames.Count; i++)
        {
            materials.Add(new MtpMaterial(new PackId((uint)i), PackId.None));
        }

        List<MtpInstance> instances = [.. own.Instances];
        List<string> modelNames = [.. own.Models];
        foreach (Igi1PackedModel model in models)
        {
            int[] slots = [.. model.SlotMaterials.Select(m => textureIndex[textureOf[m]])];
            instances.Add(new MtpInstance(model.Name, new PackId((uint)modelNames.Count), slots));
            modelNames.Add(model.Name);
        }

        if (modelNames.Count > MtpWriter.MaxEntries || textureNames.Count > MtpWriter.MaxEntries)
        {
            throw new ArgumentException($"The level would need more than the {MtpWriter.MaxEntries} models or textures a level pack can address.");
        }

        return MtpWriter.Write(own with { Models = modelNames, Textures = textureNames, Materials = materials, Instances = instances });
    }

    /// <summary>The base archive with new entries after its own, at its own alignment.</summary>
    /// <param name="baseArchive">The archive.</param>
    /// <param name="added">The entries to add: name and bytes.</param>
    /// <returns>The archive's bytes.</returns>
    public static byte[] Archive(ReadOnlyMemory<byte> baseArchive, IEnumerable<(string Name, ReadOnlyMemory<byte> Bytes)> added)
    {
        IresArchive archive = IresArchive.Read(baseArchive);
        List<IresWriter.Entry> entries = [.. archive.Entries.Select(static e => new IresWriter.Entry(e.Name, e.Kind, e.Data))];
        entries.AddRange(added.Select(static a => new IresWriter.Entry(a.Name, IresEntryKind.Body, a.Bytes)));
        return IresWriter.Write(entries, Math.Max(IresWriter.DefaultAlignment, archive.Container.Align));
    }
}
