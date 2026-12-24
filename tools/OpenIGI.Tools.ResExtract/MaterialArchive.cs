using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using OpenIGI.Formats.Ilff;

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
        }
        catch (Exception ex) when (ex is AggregateException or InvalidDataException or JsonException or KeyNotFoundException
            or InvalidOperationException or DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            return ctx.Fail(ex.Message, ex);
        }

        return ToolExitCode.Ok;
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
