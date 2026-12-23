using System.Security.Cryptography;
using System.Text.Json;
using OpenIGI.Formats.Ilff;

namespace OpenIGI.Tools.ResExtract;

/// <summary>Builds native overlay archives using only the material revisions selected by the HD manifests.</summary>
internal static class MaterialArchive
{
    internal static int Run(ToolContext ctx)
    {
        if (ctx.Arguments.Count != 3)
        {
            return ctx.Usage("usage: ResExtract pack-materials <composition-assets> <hd-pack-dir>");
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
            foreach (string group in new[] { "Pbr", "Ground", "Vehicles" })
            {
                Build(root, output, group, ctx);
            }
        }
        catch (Exception ex) when (ex is InvalidDataException or JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return ctx.Fail(ex.Message, ex);
        }

        return ToolExitCode.Ok;
    }

    private static void Build(string root, string output, string group, ToolContext ctx)
    {
        var files = new SortedDictionary<string, string?>(StringComparer.Ordinal);
        string folder = Path.Combine(root, group);
        string manifest = group == "Vehicles" ? "finish.json" : "variants.json";
        HashSet<string> pages = new(StringComparer.Ordinal);

        void Add(string name, string? digest = null)
        {
            if (name.Contains("..", StringComparison.Ordinal) || name.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('/' or '_' or '-' or '.')))
            {
                throw new InvalidDataException($"Invalid material name {name}.");
            }

            if (!files.TryAdd(name, digest) && files[name] != digest)
            {
                throw new InvalidDataException($"Conflicting material hashes for {name}.");
            }
        }

        if (group == "Ground")
        {
            const string Library = "Ground/Surfaces/library.json";
            Add(Library);
            Add("Ground/Surfaces/README.md");
            using var scans = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root, Library)));
            var surfaces = scans.RootElement.GetProperty("Surfaces");
            foreach (var page in scans.RootElement.GetProperty("Pages").EnumerateObject())
            {
                if (!surfaces.TryGetProperty(page.Value.GetString()!, out _))
                {
                    throw new InvalidDataException($"Missing scan for {page.Name}.");
                }

                pages.Add(page.Name);
            }

            foreach (var scan in surfaces.EnumerateObject())
            {
                foreach (string channel in new[] { "Base", "Normal", "ARH" })
                {
                    Add($"Ground/Surfaces/{scan.Name}-{channel}.jpg",
                        scan.Value.GetProperty(channel).GetString() ?? throw new InvalidDataException(scan.Name));
                }
            }
        }

        foreach (string sub in Directory.EnumerateDirectories(folder))
        {
            string key = Path.GetFileName(sub);
            // The complete world-space scan set replaces the two earlier page bakes.
            if (group == "Ground" && (key == "Surfaces" || pages.Contains(key)))
            {
                continue;
            }

            Add($"{group}/{key}/{manifest}");
            using var document = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(sub, manifest)));
            void Include(JsonElement entry)
            {
                string prefix = group == "Ground" ? group : $"{group}/{key}";
                string path = $"{prefix}/{entry.GetProperty("Source").GetString()}";
                if (entry.TryGetProperty("Revision", out var revision))
                {
                    path += FormattableString.Invariant($"/v{revision.GetInt32()}");
                }

                foreach (string channel in new[] { "Base", "Normal", "ORM" })
                {
                    string hash = entry.GetProperty(channel).GetString() ?? throw new InvalidDataException(path);
                    Add($"{path}/{channel}.png", hash);
                }
            }

            if (group == "Vehicles")
            {
                Include(document.RootElement);
            }
            else
            {
                foreach (var entry in document.RootElement.EnumerateArray())
                {
                    Include(entry);
                }
            }
        }

        // Stable ordering and bounded archives keep memory use low and preserve chunk reuse on updates.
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

        foreach (var (name, digest) in files)
        {
            byte[] data = File.ReadAllBytes(Path.Combine(root, name));
            if (digest is not null && Convert.ToHexString(SHA256.HashData(data)) != digest)
            {
                throw new InvalidDataException($"Stale material map {name}.");
            }

            // OverridePath uses the basename of a BODY. Preserve its whole logical key.
            batch.Add(new IresWriter.Entry("LOCAL:" + name.Replace('/', '~'), IresEntryKind.Body, data));
            size += data.Length;
            if (size >= 64 * 1024 * 1024)
            {
                Flush();
            }
        }

        if (batch.Count > 0)
        {
            Flush();
        }

        ctx.Out.WriteLine($"{group}: {files.Count} files in {part} archives.");
    }
}
