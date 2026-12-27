using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using OpenIGI.Formats.Ilff;
using OpenIGI.Core.Graphics;
using OpenIGI.Formats.Textures;
using OpenIGI.Presentation.Igi1.World;
using OpenIGI.Presentation.Rendering;

namespace OpenIGI.Tools.ResExtract;

/// <summary>Builds native overlay archives using only the material revisions selected by the HD manifests.</summary>
internal static class MaterialArchive
{
    internal static int Run(ToolContext ctx)
    {
        if (ctx.Arguments.Count != 3 && (ctx.Arguments.Count != 5 || ctx.Arguments[3] != "--ispc"))
        {
            return ctx.Usage("usage: ResExtract pack-materials <composition-assets> <hd-pack-dir> [--ispc <library>]");
        }

        string root = Path.GetFullPath(ctx.Arguments[1]);
        string output = Path.Combine(ctx.Arguments[2], "openigi", "materials");
        if (Directory.Exists(output) && Directory.EnumerateFileSystemEntries(output).Any())
        {
            return ctx.Usage("Use a fresh HD staging directory so old material archives cannot shadow this build.");
        }

        Directory.CreateDirectory(output);
        try
        {
            using var encoder = ctx.Arguments.Count == 5 ? new IspcEncoder(ctx.Arguments[4]) : null;
            foreach (string group in new[] { "Pbr", "Ground", "Vehicles" })
            {
                Build(root, output, group, ctx, encoder);
            }

            BuildVegetation(root, output, ctx, encoder);
            BuildViewModels(root, output, ctx, encoder);
            string skins = Path.Combine(root, "PlayerModels");
            if (Directory.Exists(skins))
            {
                var files = Directory.EnumerateFiles(skins, "*.bin").Order(StringComparer.Ordinal)
                    .Select(path => new IresWriter.Entry($"LOCAL:PlayerModels~{Path.GetFileName(path)}",
                        IresEntryKind.Body, File.ReadAllBytes(path))).ToArray();
                if (files.Length > 0)
                {
                    File.WriteAllBytes(Path.Combine(output, "player-models.res"), IresWriter.Write(files));
                }
            }
        }
        catch (Exception ex) when (ex is AggregateException or InvalidDataException or JsonException or KeyNotFoundException
            or InvalidOperationException or DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            return ctx.Fail(ex.Message, ex);
        }

        return ToolExitCode.Ok;
    }

    private static void BuildViewModels(string root, string output, ToolContext ctx, IspcEncoder? encoder)
    {
        string directory = Path.Combine(root, "ViewModels");
        if (!Directory.Exists(directory))
        {
            return;
        }

        foreach (string folder in Directory.EnumerateDirectories(directory).Order(StringComparer.Ordinal))
        {
            string model = Path.GetFileName(folder);
            string prefix = $"ViewModels/{model}";
            var spec = JsonNode.Parse(File.ReadAllBytes(Path.Combine(folder, "finish.json")))
                ?? throw new InvalidDataException(prefix);
            MaterialBake bake = MaterialBake.Create(prefix, spec);
            byte[] surface = bake.Encode(root, encoder);
            byte[] mesh = File.ReadAllBytes(Path.Combine(folder, "mesh.bin"));
            using var bundle = new MemoryStream();
            using var writer = new BinaryWriter(bundle);
            writer.Write(bake.Width);
            writer.Write(bake.Height);
            writer.Write(SHA256.HashData(surface));
            writer.Write(mesh);
            List<IresWriter.Entry> entries =
            [
                new($"LOCAL:ViewModels~{model}~model.bin", IresEntryKind.Body, bundle.ToArray()),
                new($"LOCAL:ViewModels~{model}~surface.tex", IresEntryKind.Body, surface),
            ];
            string belt = Path.Combine(folder, "belt.bin");
            if (File.Exists(belt))
            {
                entries.Add(new($"LOCAL:ViewModels~{model}~belt.bin", IresEntryKind.Body, File.ReadAllBytes(belt)));
            }

            File.WriteAllBytes(Path.Combine(output, $"view-{model}.res"), IresWriter.Write(entries));
            ctx.Out.WriteLine($"ViewModels: {model} with compressed surface.");
        }
    }

    private static void BuildVegetation(string root, string output, ToolContext ctx, IspcEncoder? encoder)
    {
        var (bark, detail) = TreeTextures.Bark();
        List<IresWriter.Entry> entries = [];
        void Tree(string name, TextureImage image, TextureImage? surface = null)
        {
            ctx.Out.WriteLine($"Vegetation: encoding {name} ({image.Width}x{image.Height}).");
            var frame = new PackPicture.Frame(image, image.Width, image.Height, Surface: surface);
            var packed = PackCompression.Compress(frame, BlockQuality.Balanced, encoder: encoder);
            var bytes = PackPicture.Write(new PackPicture.Content([packed], image.Width, image.Height, 0, 0, default));
            var check = PackPicture.ReadFirstFrame(bytes.AsMemory());
            bool opaque = name == "bark" || name.EndsWith("-bark", StringComparison.Ordinal);
            if (check.Compressed?.Format != (opaque ? BlockFormat.Bc1 : BlockFormat.Bc7)
                || (surface is not null && check.CompressedSurface?.Format != BlockFormat.Bc7))
            {
                throw new InvalidDataException($"Invalid vegetation blocks for {name}.");
            }

            entries.Add(new($"LOCAL:Vegetation~{name}.tex", IresEntryKind.Body, bytes));
        }

        Tree("bark", bark, TextureImage.FromPixels(bark.Width, bark.Height, detail));
        Tree("pine", TreeTextures.Spray(true));
        Tree("leaves", TreeTextures.Spray(false));
        // Keep the smaller procedural maps in the same archive for older clients.
        string trees = Path.Combine(root, "Vegetation");
        if (Directory.Exists(trees))
        {
            void Include(string name) => entries.Add(new($"LOCAL:Vegetation~{name}", IresEntryKind.Body,
                File.ReadAllBytes(Path.Combine(trees, name))));

            Include("LICENSE.txt");
            foreach (string species in new[] { "oak", "spruce" })
            {
                foreach (string kind in new[] { "bark", "leaf" })
                {
                    string name = $"{species}-{kind}";
                    byte[] data = File.ReadAllBytes(Path.Combine(trees, name + ".rgba"));
                    const int Size = 1024;
                    if (data.Length != Size * Size * 8)
                    {
                        throw new InvalidDataException($"Invalid tree maps for {name}.");
                    }

                    var pixels = new Bgra32[Size * Size];
                    var surface = new Bgra32[pixels.Length];
                    for (int i = 0; i < pixels.Length; i++)
                    {
                        int p = i * 8;
                        pixels[i] = new(data[p + 2], data[p + 1], data[p], data[p + 3]);
                        surface[i] = new(data[p + 6], data[p + 5], data[p + 4], data[p + 7]);
                    }

                    Tree(name, TextureImage.FromPixels(Size, Size, pixels), TextureImage.FromPixels(Size, Size, surface));
                }

                for (int variant = 0; variant < 2; variant++)
                {
                    for (int level = 0; level < 4; level++)
                    {
                        Include($"{species}-{variant}-{level}.tree");
                    }
                }
            }
        }

        entries.Add(new("LOCAL:" + GrassProfile.Path.Replace('/', '~'), IresEntryKind.Body,
            JsonSerializer.SerializeToUtf8Bytes(GrassProfile.Default, GrassJson.Default.GrassProfile)));
        File.WriteAllBytes(Path.Combine(output, "vegetation-00.res"), IresWriter.Write(entries));
        ctx.Out.WriteLine("Vegetation: bark, pine, leaves and grass in 1 archive.");
    }

    private static void Build(string root, string output, string group, ToolContext ctx, IspcEncoder? encoder)
    {
        var manifests = new SortedDictionary<string, JsonNode>(StringComparer.Ordinal);
        var jobs = new SortedDictionary<string, (MaterialBake Bake, List<JsonNode> Bindings)>(StringComparer.Ordinal);
        HashSet<string> pages = new(StringComparer.Ordinal);

        JsonNode Manifest(string name)
        {
            var json = JsonNode.Parse(File.ReadAllBytes(Path.Combine(root, name))) ?? throw new InvalidDataException(name);
            manifests.Add(name, json);
            return json;
        }

        void Include(MaterialBake bake, JsonNode spec)
        {
            string key = bake.Path + (bake.Scan ? ".tex" : "/surface.tex");
            if (!jobs.TryGetValue(key, out var job))
            {
                job = (bake, []);
                jobs.Add(key, job);
            }

            if (job.Bake != bake)
            {
                throw new InvalidDataException($"Conflicting material maps for {key}.");
            }

            job.Bindings.Add(spec);
        }

        if (group == "Ground")
        {
            var scans = Manifest("Ground/Surfaces/library.json");
            var surfaces = scans["Surfaces"]?.AsObject() ?? throw new InvalidDataException("Missing terrain surfaces.");
            var bindings = scans["Pages"]?.AsObject() ?? throw new InvalidDataException("Missing terrain pages.");
            foreach (var page in bindings)
            {
                if (page.Value is null || !surfaces.ContainsKey(page.Value.GetValue<string>()))
                {
                    throw new InvalidDataException($"Missing scan for {page.Key}.");
                }

                pages.Add(page.Key);
            }

            foreach (var (name, spec) in surfaces)
            {
                if (spec is null)
                {
                    throw new InvalidDataException($"Missing terrain scan {name}.");
                }

                Include(MaterialBake.Create($"Ground/Surfaces/{name}", spec, scan: true), spec);
            }
        }

        foreach (string sub in Directory.EnumerateDirectories(Path.Combine(root, group)))
        {
            string key = Path.GetFileName(sub);
            if (group == "Ground" && (key == "Surfaces" || pages.Contains(key)))
            {
                continue;
            }

            string manifest = group == "Vehicles" ? "finish.json" : "variants.json";
            var document = Manifest($"{group}/{key}/{manifest}");
            IEnumerable<JsonNode?> entries = group == "Vehicles" ? [document] : document.AsArray();
            foreach (var entry in entries)
            {
                if (entry is null || entry["Source"]?.GetValue<string>() is not { Length: 64 } source
                    || !source.All(char.IsAsciiHexDigitUpper))
                {
                    throw new InvalidDataException($"Invalid source digest in {group}/{key}/{manifest}.");
                }

                string prefix = group == "Ground" ? group : $"{group}/{key}";
                string path = $"{prefix}/{source}";
                if (entry["Revision"] is { } revision)
                {
                    path += FormattableString.Invariant($"/v{revision.GetValue<int>()}");
                }

                Include(MaterialBake.Create(path, entry), entry);
            }
        }

        List<IresWriter.Entry> batch = [];
        int part = 0;
        int size = 0;
        void Flush()
        {
            string file = FormattableString.Invariant($"{group.ToLowerInvariant()}-{part++:D2}.res");
            string path = Path.Combine(output, file);
            File.WriteAllBytes(path, IresWriter.Write(batch));
            using var stream = File.OpenRead(path);
            var stored = IresIndex.Read(stream);
            if (stored.Count != batch.Count)
            {
                throw new InvalidDataException($"Invalid material archive {file}.");
            }

            for (int i = 0; i < stored.Count; i++)
            {
                var entry = stored[i];
                if (!entry.Name.Equals(batch[i].Name, StringComparison.OrdinalIgnoreCase)
                    || entry.Kind != IresEntryKind.Body || entry.Length != batch[i].Data.Length)
                {
                    throw new InvalidDataException($"Invalid material entry {entry.Name}.");
                }

                stream.Position = entry.Offset;
                byte[] bytes = new byte[entry.Length];
                stream.ReadExactly(bytes);
                if (!bytes.AsSpan().SequenceEqual(batch[i].Data.Span))
                {
                    throw new InvalidDataException($"Readback failed for {entry.Name}.");
                }
            }

            batch.Clear();
            size = 0;
        }

        void Store(string name, byte[] data)
        {
            batch.Add(new IresWriter.Entry("LOCAL:" + name.Replace('/', '~'), IresEntryKind.Body, data));
            size += data.Length;
            if (size >= 64 * 1024 * 1024)
            {
                Flush();
            }
        }

        // Encode independent images in parallel, but sign the manifests and write
        // archives in ordinal order so scheduling cannot change the shipped bytes.
        int done = 0;
        foreach (var chunk in jobs.Chunk(64))
        {
            byte[][] results = new byte[chunk.Length][];
            Parallel.For(0, chunk.Length, i => results[i] = chunk[i].Value.Bake.Encode(root, encoder));
            for (int i = 0; i < chunk.Length; i++)
            {
                string digest = Convert.ToHexString(SHA256.HashData(results[i]));
                foreach (var spec in chunk[i].Value.Bindings)
                {
                    spec["Blocks"] = digest;
                }

                Store(chunk[i].Key, results[i]);
            }

            done += chunk.Length;
            ctx.Out.WriteLine($"{group}: encoded {done}/{jobs.Count} surfaces.");
        }

        foreach (var (name, json) in manifests)
        {
            Store(name, JsonSerializer.SerializeToUtf8Bytes(json));
        }

        if (group == "Ground")
        {
            const string Credits = "Ground/Surfaces/README.md";
            Store(Credits, File.ReadAllBytes(Path.Combine(root, Credits)));
        }

        if (batch.Count > 0)
        {
            Flush();
        }

        ctx.Out.WriteLine($"{group}: {jobs.Count} compressed surfaces in {part} archives.");
    }
}
