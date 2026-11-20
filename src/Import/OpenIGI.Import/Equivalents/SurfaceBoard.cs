using OpenIGI.Import.Scene;

namespace OpenIGI.Import.Equivalents;

/// <summary>The counts the Assets panel's summary bar shows.</summary>
/// <param name="Total">Every texture the map draws.</param>
/// <param name="Igi">How many are drawn as one of the game's.</param>
/// <param name="Own">How many keep their own.</param>
/// <param name="Review">How many matches want a look.</param>
/// <param name="Missing">How many had no picture in the source game's files.</param>
public readonly record struct SurfaceCounts(int Total, int Igi, int Own, int Review, int Missing);

/// <summary>
/// An imported map's surfaces as a person works on them: the plan, every choice made, and what changes it -- the look, a
/// texture chosen or reset, a fit, the same choice for all alike -- each change one step that can be taken back.
/// </summary>
/// <remarks>
/// <para>
/// A person's own choices outlive the look: switching between Original, I.G.I. and Mixed re-suggests every texture but the
/// ones chosen by hand. Taking a choice back (<see cref="Suggest"/>) returns the texture to the look's suggestion.
/// </para>
/// <para>
/// Every change is made through <see cref="Snapshot"/> and <see cref="Restore"/> by the caller's history, so undo is exact:
/// the choices are small, and a snapshot is all of them.
/// </para>
/// </remarks>
public sealed class SurfaceBoard
{
    /// <summary>How unlike two textures may be, made of the same stuff, to count as alike for "use for all alike".</summary>
    public const double AlikeWithin = 9;

    private readonly ImportedScene _scene;
    private readonly SurfacePlanner _planner;
    private readonly AssetChoices? _library;
    private AssetChoices _choices;

    /// <summary>Initializes a new instance of the <see cref="SurfaceBoard"/> class.</summary>
    /// <param name="scene">The imported map.</param>
    /// <param name="planner">What plans its surfaces.</param>
    /// <param name="choices">The choices made so far.</param>
    /// <param name="library">A person's earlier choices, or <see langword="null"/>.</param>
    public SurfaceBoard(ImportedScene scene, SurfacePlanner planner, AssetChoices choices, AssetChoices? library = null)
    {
        _scene = scene ?? throw new ArgumentNullException(nameof(scene));
        _planner = planner ?? throw new ArgumentNullException(nameof(planner));
        _choices = choices ?? throw new ArgumentNullException(nameof(choices));
        _library = library;
        Plans = Replan();
    }

    /// <summary>Raised after any change.</summary>
    public event Action? Changed;

    /// <summary>Gets every texture of the map, most of it first.</summary>
    public IReadOnlyList<SurfacePlan> Plans { get; private set; }

    /// <summary>Gets the map's look.</summary>
    public AssetLook Look => _choices.Look;

    /// <summary>Gets the doubtful matches, most of the map first: the review queue.</summary>
    public IReadOnlyList<SurfacePlan> ReviewQueue => [.. Plans.Where(static p => p.NeedsReview)];

    /// <summary>Gets the summary bar's counts.</summary>
    public SurfaceCounts Counts => new(
        Plans.Count,
        Plans.Count(static p => !p.Choice.KeepsSource),
        Plans.Count(static p => p.Choice.KeepsSource),
        Plans.Count(static p => p.NeedsReview),
        Plans.Count(static p => p.Signature is null));

    /// <summary>Gets a texture's plan.</summary>
    /// <param name="texture">Its name.</param>
    /// <returns>Its plan, or <see langword="null"/>.</returns>
    public SurfacePlan? Find(string texture) => Plans.FirstOrDefault(p => p.Name.Equals(texture, StringComparison.OrdinalIgnoreCase));

    /// <summary>Gets every choice as it stands, the suggested ones too: what an import or a rebuild is made with.</summary>
    /// <returns>The choices.</returns>
    public AssetChoices Current()
    {
        AssetChoices current = new() { Look = _choices.Look };
        foreach (SurfacePlan plan in Plans)
        {
            current.Textures[plan.Name] = plan.Choice;
        }

        return current;
    }

    /// <summary>Gets the choices made, for a step's undo.</summary>
    /// <returns>A copy.</returns>
    public AssetChoices Snapshot() => AssetChoices.FromJson(_choices.ToJson())!;

    /// <summary>Puts choices back, as a step's undo or redo does.</summary>
    /// <param name="choices">The choices.</param>
    public void Restore(AssetChoices choices)
    {
        ArgumentNullException.ThrowIfNull(choices);
        _choices = AssetChoices.FromJson(choices.ToJson())!;
        Refresh();
    }

    /// <summary>Gives the map a look; a person's own choices stay.</summary>
    /// <param name="look">The look.</param>
    public void SetLook(AssetLook look)
    {
        _choices.Look = look;
        foreach (string suggested in _choices.Textures.Values.Where(static c => c.Origin != ChoiceOrigin.Person).Select(static c => c.Source).ToList())
        {
            _choices.Textures.Remove(suggested);
        }

        Refresh();
    }

    /// <summary>Chooses what textures are drawn as: one of the game's, or their own.</summary>
    /// <param name="textures">The textures.</param>
    /// <param name="igi">The game's texture, or <see langword="null"/> to keep their own.</param>
    public void Choose(IEnumerable<string> textures, string? igi)
    {
        ArgumentNullException.ThrowIfNull(textures);
        foreach (string texture in textures)
        {
            TextureFit fit = _choices.Textures.TryGetValue(texture, out TextureChoice? was) ? was.Fit : TextureFit.Natural;
            _choices.Textures[texture] = new TextureChoice(texture, igi, igi is null ? TextureFit.Natural : fit, ChoiceOrigin.Person);
        }

        Refresh();
    }

    /// <summary>Takes textures back to the look's suggestion.</summary>
    /// <param name="textures">The textures.</param>
    public void Suggest(IEnumerable<string> textures)
    {
        ArgumentNullException.ThrowIfNull(textures);
        foreach (string texture in textures)
        {
            _choices.Textures.Remove(texture);
        }

        Refresh();
    }

    /// <summary>Lays a texture's stand-in another way; the choice becomes the person's.</summary>
    /// <param name="texture">The texture.</param>
    /// <param name="fit">The fit.</param>
    public void SetFit(string texture, TextureFit fit)
    {
        ArgumentNullException.ThrowIfNull(fit);
        if (Find(texture) is not { Choice.Igi: { } igi })
        {
            return;
        }

        _choices.Textures[texture] = new TextureChoice(texture, igi, fit, ChoiceOrigin.Person);
        Refresh();
    }

    /// <summary>Gets the textures alike to one: made of the same stuff, and close to it in look.</summary>
    /// <param name="texture">The texture.</param>
    /// <returns>The alike ones, the texture itself first.</returns>
    public IReadOnlyList<string> Alike(string texture)
    {
        if (Find(texture) is not { Signature: { } signature } plan)
        {
            return [texture];
        }

        return [plan.Name, .. Plans
            .Where(p => !ReferenceEquals(p, plan) && p.Signature is { } other && p.Surface == plan.Surface
                && other.IsCutOut == signature.IsCutOut && other.DistanceTo(signature) <= AlikeWithin)
            .Select(static p => p.Name)];
    }

    /// <summary>Keeps the person's own choices in their library, so the same textures arrive chosen on the next map.</summary>
    /// <param name="library">The library.</param>
    public void RememberIn(AssetChoices library)
    {
        ArgumentNullException.ThrowIfNull(library);
        foreach (TextureChoice choice in _choices.Textures.Values.Where(static c => c.Origin == ChoiceOrigin.Person))
        {
            library.Textures[choice.Source] = choice;
        }
    }

    private void Refresh()
    {
        Plans = Replan();
        Changed?.Invoke();
    }

    private IReadOnlyList<SurfacePlan> Replan() => _planner.Plan(_scene, _choices, _library);
}
