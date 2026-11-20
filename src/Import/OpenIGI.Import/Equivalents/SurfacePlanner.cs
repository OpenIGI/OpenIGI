using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Ilff;
using OpenIGI.Formats.Textures;
using OpenIGI.Import.Scene;

namespace OpenIGI.Import.Equivalents;

/// <summary>How a texture's coordinates are turned on a surface: scaled, rotated, slid.</summary>
/// <param name="Scale">How many times more often it repeats.</param>
/// <param name="RotationDegrees">How far it turns, counter-clockwise.</param>
/// <param name="OffsetU">How far it slides across, in repeats.</param>
/// <param name="OffsetV">How far it slides down, in repeats.</param>
public readonly record struct UvTransform(double Scale, double RotationDegrees, double OffsetU, double OffsetV)
{
    /// <summary>Gets the transform that changes nothing.</summary>
    public static UvTransform Identity => new(1, 0, 0, 0);

    /// <summary>Applies it.</summary>
    /// <param name="u">The coordinate across.</param>
    /// <param name="v">The coordinate down.</param>
    /// <returns>The coordinates turned.</returns>
    public (float U, float V) Apply(float u, float v)
    {
        double r = RotationDegrees * Math.PI / 180, c = Math.Cos(r), s = Math.Sin(r);
        return ((float)((((u * c) - (v * s)) * Scale) + OffsetU), (float)((((u * s) + (v * c)) * Scale) + OffsetV));
    }
}

/// <summary>One imported texture as the map uses it, what it might become, and what it is drawn as.</summary>
/// <param name="Texture">Its index in the scene.</param>
/// <param name="Name">Its name.</param>
/// <param name="Signature">What it looks like; <see langword="null"/> when its picture is missing.</param>
/// <param name="Surface">What it is mostly made of.</param>
/// <param name="Share">How much of the map's drawn area it covers, 0 to 1.</param>
/// <param name="RepeatsPerMetre">How often it repeats a metre where the map lays it.</param>
/// <param name="Candidates">The game's textures offered for it, best first.</param>
/// <param name="Choice">What it is drawn as.</param>
public sealed record SurfacePlan(
    int Texture,
    string Name,
    PictureSignature? Signature,
    SurfaceKind Surface,
    double Share,
    double RepeatsPerMetre,
    IReadOnlyList<EquivalentCandidate> Candidates,
    TextureChoice Choice)
{
    /// <summary>Gets whether its match is uncertain enough to put to a person.</summary>
    public bool NeedsReview => !Choice.KeepsSource && Choice.Origin == ChoiceOrigin.Suggested
        && Candidates.FirstOrDefault(c => c.Entry.Name == Choice.Igi) is { Confidence: < EquivalentMatcher.ReviewBelow };
}

/// <summary>A game texture standing in for an imported one, ready for the level: its name in the pack, its bytes, how it is laid.</summary>
/// <param name="Name">Its name in the level's pack.</param>
/// <param name="Bytes">The texture file.</param>
/// <param name="Uv">How the surface's coordinates are turned to lay it at the right size.</param>
public sealed record Igi1StandIn(string Name, ReadOnlyMemory<byte> Bytes, UvTransform Uv);

/// <summary>
/// Plans what every imported texture of a map is drawn as -- its own, or one of the game's -- and makes the stand-ins.
/// </summary>
/// <remarks>
/// <para>
/// A plan is ordered by how much of the map a texture covers, most first: the few that make most of what a player sees head
/// the list a person reviews. A missing picture is given the game's best match whatever the look, since the stand-in grid is
/// worse than any real surface.
/// </para>
/// <para>
/// A stand-in is laid at the size the game lays it (<see cref="Igi1TextureEntry.RepeatsPerMetre"/> over the source's), unless
/// the fit asks for the source's own size; then the fit's own scale, turn and slide. With a tone it is drawn toward the
/// source's colour and written anew as a <see cref="PackPicture"/>; without, the game's own file goes in untouched, under its
/// own name, read from the player's own installation.
/// </para>
/// </remarks>
/// <param name="catalogue">The game's textures.</param>
/// <param name="read">Reads one of them: its archive and its name, to the texture file, or <see langword="null"/>.</param>
public sealed class SurfacePlanner(Igi1TextureCatalogue catalogue, Func<string, string, ReadOnlyMemory<byte>?> read)
{
    /// <summary>The prefix of a toned stand-in's name.</summary>
    public const string TonedPrefix = "cs_s";

    /// <summary>Reads stand-ins out of the installation's own archives, as a folder on disk holds them.</summary>
    /// <param name="installation">The installation's folder.</param>
    /// <returns>The reader.</returns>
    public static Func<string, string, ReadOnlyMemory<byte>?> FromInstallation(string installation)
    {
        Dictionary<string, IresArchive?> archives = new(StringComparer.OrdinalIgnoreCase);
        return (archive, name) =>
        {
            if (!archives.TryGetValue(archive, out IresArchive? opened))
            {
                string path = Path.Combine(installation, archive);
                opened = File.Exists(path) ? IresArchive.Read(File.ReadAllBytes(path)) : null;
                archives.Add(archive, opened);
            }

            return opened?.Entries.FirstOrDefault(e => Path.GetFileNameWithoutExtension(e.Name.Replace('\\', '/')).Equals(name, StringComparison.OrdinalIgnoreCase))?.Data;
        };
    }

    /// <summary>Plans a map's textures.</summary>
    /// <param name="scene">The map.</param>
    /// <param name="choices">The map's choices and look.</param>
    /// <param name="library">A person's earlier choices, or <see langword="null"/>.</param>
    /// <returns>Every texture the map draws, most of the map first.</returns>
    public IReadOnlyList<SurfacePlan> Plan(ImportedScene scene, AssetChoices choices, AssetChoices? library = null)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(choices);
        Dictionary<int, (double Area, double Repeats, Dictionary<SurfaceKind, double> Kinds)> usage = Usage(scene);
        double total = Math.Max(1e-9, usage.Values.Sum(static u => u.Area));
        List<SurfacePlan> plans = [];
        foreach ((int texture, (double area, double repeats, Dictionary<SurfaceKind, double> kinds)) in usage)
        {
            ImportedTexture source = scene.Textures[texture];
            SurfaceKind surface = kinds.OrderByDescending(static k => k.Value).ThenBy(static k => k.Key).First().Key;
            PictureSignature? signature = source.Image is { } image ? PictureSignature.Of(image) : null;
            IReadOnlyList<EquivalentCandidate> candidates = EquivalentMatcher.Candidates(signature ?? Neutral, surface, catalogue);
            TextureChoice choice = signature is null
                ? new TextureChoice(source.Name, candidates.Count > 0 ? candidates[0].Entry.Name : null, TextureFit.Natural, ChoiceOrigin.Suggested)
                : choices.Resolve(source.Name, signature, candidates, library);
            if (choices.Textures.TryGetValue(source.Name, out TextureChoice? own) && own.Origin == ChoiceOrigin.Person)
            {
                choice = own;
            }

            plans.Add(new SurfacePlan(texture, source.Name, signature, surface, area / total, area > 0 ? repeats / area : 1, candidates, choice));
        }

        return [.. plans.OrderByDescending(static p => p.Share).ThenBy(static p => p.Name, StringComparer.Ordinal)];
    }

    /// <summary>Makes the stand-ins a plan asks for.</summary>
    /// <param name="plans">The plan.</param>
    /// <param name="scene">The map, for the source pictures a tone draws toward.</param>
    /// <returns>Each stand-in, by the scene texture it stands in for; a texture kept as it is has none.</returns>
    public IReadOnlyDictionary<int, Igi1StandIn> StandIns(IReadOnlyList<SurfacePlan> plans, ImportedScene scene)
    {
        ArgumentNullException.ThrowIfNull(plans);
        ArgumentNullException.ThrowIfNull(scene);
        Dictionary<int, Igi1StandIn> standIns = [];
        int toned = 0;
        foreach (SurfacePlan plan in plans)
        {
            if (plan.Choice.Igi is not { } name || catalogue.Find(name) is not { } entry || read(entry.Archive, entry.Name) is not { } bytes)
            {
                continue;
            }

            TextureFit fit = plan.Choice.Fit;
            double size = fit.MatchSourceSize ? 1 : entry.RepeatsPerMetre / Math.Max(1e-6, plan.RepeatsPerMetre);
            UvTransform uv = new(size * fit.Scale, fit.RotationDegrees, fit.OffsetU, fit.OffsetV);
            if (fit.Tone > 0 && scene.Textures[plan.Texture].Image is { } source)
            {
                TextureImage tinted = Tinted(TexFile.LoadLevelZero(bytes.Span), source, fit.Tone);
                PackPicture.Frame frame = new(tinted, tinted.Width, tinted.Height);
                byte[] picture = PackPicture.Write(new PackPicture.Content([frame], tinted.Width, tinted.Height, 0, 0, ReadOnlyMemory<byte>.Empty));
                standIns.Add(plan.Texture, new Igi1StandIn($"{TonedPrefix}{++toned:0000}", picture, uv));
            }
            else
            {
                standIns.Add(plan.Texture, new Igi1StandIn(entry.Name, bytes, uv));
            }
        }

        return standIns;
    }

    private static readonly PictureSignature Neutral = new(50, 0, 0, 10, new double[8], 1, 5, 0);

    // Each drawn texture's area in square metres, its area-weighted repeats a metre, and the area of each surface it is made of.
    private static Dictionary<int, (double Area, double Repeats, Dictionary<SurfaceKind, double> Kinds)> Usage(ImportedScene scene)
    {
        Dictionary<int, (double Area, double Repeats, Dictionary<SurfaceKind, double> Kinds)> usage = [];
        void Take(ImportedMesh mesh, double scale, int copies)
        {
            foreach (ImportedTriangle t in mesh.Triangles)
            {
                ImportedMaterial material = scene.Materials[t.Material];
                if (!material.IsDrawn || material.Texture < 0)
                {
                    continue;
                }

                ImportedVertex a = mesh.Vertices[t.A], b = mesh.Vertices[t.B], c = mesh.Vertices[t.C];
                double area = Vector3d.Cross(b.Position - a.Position, c.Position - a.Position).Length * 0.5 * scale * scale;
                double uv = Math.Abs(((b.U - a.U) * (c.V - a.V)) - ((c.U - a.U) * (b.V - a.V))) * 0.5;
                if (area < 1e-9)
                {
                    continue;
                }

                if (!usage.TryGetValue(material.Texture, out var u))
                {
                    u = (0, 0, []);
                }

                u.Area += area * copies;
                u.Repeats += Math.Sqrt(uv / area) * area * copies;
                u.Kinds[material.Surface] = u.Kinds.GetValueOrDefault(material.Surface) + (area * copies);
                usage[material.Texture] = u;
            }
        }

        scene.World.ForEach(m => Take(m, 1, 1));
        foreach (IGrouping<(int Mesh, float Scale), ImportedProp> group in scene.Props.GroupBy(static p => (p.Mesh, p.Scale)))
        {
            Take(scene.PropMeshes[group.Key.Mesh], group.Key.Scale, group.Count());
        }

        return usage;
    }

    // The game's picture drawn part of the way toward the source's mean colour, channel by channel.
    private static TextureImage Tinted(TextureImage image, TextureImage source, double tone)
    {
        (double r0, double g0, double b0) = Mean(image);
        (double r1, double g1, double b1) = Mean(source);
        double t = Math.Clamp(tone, 0, 1);
        double fr = Math.Pow(r1 / Math.Max(1, r0), t), fg = Math.Pow(g1 / Math.Max(1, g0), t), fb = Math.Pow(b1 / Math.Max(1, b0), t);
        ReadOnlySpan<Bgra32> pixels = image.Pixels;
        Bgra32[] tinted = new Bgra32[image.Width * image.Height];
        for (int i = 0; i < tinted.Length; i++)
        {
            Bgra32 p = pixels[i];
            tinted[i] = new Bgra32(Byte(p.B * fb), Byte(p.G * fg), Byte(p.R * fr), p.A);
        }

        return TextureImage.FromPixels(image.Width, image.Height, tinted);

        static byte Byte(double v) => (byte)Math.Clamp(Math.Round(v), 0, 255);
    }

    private static (double R, double G, double B) Mean(TextureImage image)
    {
        double r = 0, g = 0, b = 0;
        ReadOnlySpan<Bgra32> pixels = image.Pixels;
        int count = image.Width * image.Height;
        for (int i = 0; i < count; i++)
        {
            r += pixels[i].R;
            g += pixels[i].G;
            b += pixels[i].B;
        }

        return (r / Math.Max(1, count), g / Math.Max(1, count), b / Math.Max(1, count));
    }
}
