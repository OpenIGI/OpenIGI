using System.Globalization;
using OpenIGI.Core.Numerics;
using OpenIGI.Import.Scene;

namespace OpenIGI.Import.GoldSrc;

/// <summary>
/// What a Half-Life breakable throws and sounds as it breaks, carried over with it: its material's gib model, piece by
/// piece, and the wave files the game plays as it breaks and as its pieces land.
/// </summary>
/// <remarks>
/// <para>
/// As the game's <c>CBreakable</c> picks them (<c>Precache</c> and <c>Die</c>): each material has its own gib model and two
/// break sounds (a ceiling tile one), unless the map names a <c>gibmodel</c>; and the break tells the pieces what they are
/// made of, which is the sound each makes on landing -- the engine's <c>debris/metal1</c> to <c>3</c> and the like. Glass
/// that does not break, and no material at all, throw the glass pieces but make no sound and no landing sound.
/// </para>
/// <para>
/// The pieces go into the scene once per model however many parts throw them, each in its model's own frame, in metres.
/// A sound is kept under the name the level plays it by (<c>cs_bustmetal1</c>).
/// </para>
/// </remarks>
internal static class GoldSrcShards
{
    /// <summary>The value a breakable's <c>gibmodel</c> key is carried in, until its pieces are read.</summary>
    public const string GibModelValue = "Gib model";

    /// <summary>The prefix of the names imported sounds are played by.</summary>
    public const string SoundPrefix = "cs_";

    // By the game's material number: glass, wood, metal, flesh, cinder block, ceiling tile, computer, unbreakable glass, rock.
    private static readonly string[] GibModels =
    [
        "glassgibs", "woodgibs", "metalplategibs", "fleshgibs", "cindergibs", "ceilinggibs", "computergibs", "glassgibs", "rockgibs",
    ];

    private static readonly string[][] BreakSounds =
    [
        ["bustglass1", "bustglass2"], ["bustcrate1", "bustcrate2"], ["bustmetal1", "bustmetal2"], ["bustflesh1", "bustflesh2"],
        ["bustconcrete1", "bustconcrete2"], ["bustceiling"], ["bustmetal1", "bustmetal2"], [], ["bustconcrete1", "bustconcrete2"],
    ];

    // What the pieces are made of, as the break sends it (TE_BREAKMODEL's last byte): glass 1, metal 2, flesh 4, wood 8,
    // concrete 64.
    private static readonly int[] PieceKinds = [1, 8, 2, 4, 64, 0, 2, 0, 64];

    // The engine's landing sounds for each kind (the client's temporary entities' bounce, CL_TempEntPlaySound).
    private static readonly Dictionary<int, string[]> LandingSounds = new()
    {
        [1] = ["glass1", "glass2", "glass3"],
        [2] = ["metal1", "metal2", "metal3"],
        [4] = ["flesh1", "flesh2", "flesh3", "flesh5", "flesh6", "flesh7"],
        [8] = ["wood1", "wood2", "wood3"],
        [64] = ["concrete1", "concrete2", "concrete3"],
    };

    /// <summary>Gives every breakable in the scene its pieces and its sounds.</summary>
    /// <param name="scene">The scene, its parts read.</param>
    /// <param name="files">Where the game's models and sounds are found.</param>
    public static void Attach(ImportedScene scene, GoldSrcFiles files)
    {
        Dictionary<string, List<string>?> read = new(StringComparer.OrdinalIgnoreCase);
        foreach (ImportedLogic part in scene.Logic.Where(static p => p.Kind == LogicKind.Breakable))
        {
            int material = part.Values.TryGetValue("Material", out object? m) && m is int known ? known : 0;
            string? named = part.Values.TryGetValue(GibModelValue, out object? g) ? g as string : null;
            part.Values.Remove(GibModelValue);
            if (material is < 0 or >= 9)
            {
                continue;
            }

            string model = Stem(named) ?? GibModels[material];
            if (!read.TryGetValue(model, out List<string>? pieces))
            {
                pieces = ReadPieces(scene, files, model, named ?? $"models/{model}.mdl");
                read[model] = pieces;
            }

            part.Shards.AddRange(pieces ?? []);
            int kind = PieceKinds[material];
            part.Values["Shard kind"] = kind;
            part.Values["Break sounds"] = Sounds(scene, files, BreakSounds[material]);
            part.Values["Landing sounds"] = LandingSounds.TryGetValue(kind, out string[]? landing) ? Sounds(scene, files, landing) : string.Empty;
        }
    }

    // A model's pieces into the scene, by name; null when the game's files do not hold it.
    private static List<string>? ReadPieces(ImportedScene scene, GoldSrcFiles files, string model, string path)
    {
        string relative = path.Replace('\\', '/');
        if (files.Find(relative) is not { } bytes)
        {
            return null;
        }

        string companion = relative[..^4] + "T.mdl";
        GoldSrcStudio? studio = GoldSrcStudio.Read(bytes, files.Find(companion));
        if (studio is null || studio.Bodies.Count == 0)
        {
            return null;
        }

        int[] materials = new int[studio.Pictures.Count];
        for (int i = 0; i < studio.Pictures.Count; i++)
        {
            StudioPicture picture = studio.Pictures[i];
            scene.Textures.Add(new ImportedTexture($"{model}/{picture.Name}", picture.Image));
            materials[i] = scene.Materials.Count;
            scene.Materials.Add(new ImportedMaterial(
                $"{model}/{picture.Name}",
                scene.Textures.Count - 1,
                SurfaceKind.Default,
                picture.IsCutOut ? MaterialBlend.CutOut : MaterialBlend.Opaque,
                IsDrawn: true,
                IsTwoSided: true));
        }

        List<string> names = [];
        for (int b = 0; b < studio.Bodies.Count; b++)
        {
            string name = string.Create(CultureInfo.InvariantCulture, $"{model}#{b}");
            ImportedMesh mesh = new(name);
            foreach ((StudioCorner a, StudioCorner c1, StudioCorner c2, int picture) in studio.Bodies[b].Triangles)
            {
                int first = mesh.Vertices.Count;
                mesh.Vertices.AddRange([Corner(a), Corner(c1), Corner(c2)]);
                mesh.Triangles.Add(new ImportedTriangle(first, first + 1, first + 2, materials[picture]));
            }

            if (mesh.Triangles.Count > 0)
            {
                scene.Shards[name] = mesh;
                names.Add(name);
            }
        }

        return names;
    }

    private static ImportedVertex Corner(StudioCorner corner) =>
        new(corner.Position * GoldSrcMapReader.MetresPerUnit, corner.Normal, corner.U, corner.V);

    // The sounds into the scene, and the names they are played by, space apart; those the game's files do not hold are left out.
    private static string Sounds(ImportedScene scene, GoldSrcFiles files, string[] stems)
    {
        List<string> names = [];
        foreach (string stem in stems)
        {
            string name = SoundPrefix + stem;
            if (!scene.Sounds.ContainsKey(name))
            {
                if (files.Find($"sound/debris/{stem}.wav") is not { } wave)
                {
                    continue;
                }

                scene.Sounds[name] = wave;
            }

            names.Add(name);
        }

        return string.Join(' ', names);
    }

    private static string? Stem(string? path) => string.IsNullOrWhiteSpace(path) ? null : Path.GetFileNameWithoutExtension(path.Trim());
}
