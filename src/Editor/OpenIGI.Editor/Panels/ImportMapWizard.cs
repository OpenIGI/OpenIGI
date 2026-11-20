using System.Globalization;
using OpenIGI.Editor.Core.Missions;
using OpenIGI.Game.World;
using OpenIGI.Host.Editor;
using OpenIGI.Import.Equivalents;
using OpenIGI.Import.Sources;
using OpenIGI.UI.Editor.Input;
using OpenIGI.UI.Editor.Widgets;

namespace OpenIGI.Editor.Panels;

/// <summary>An import a person asked for: the map, its look, its name and number, and the level whose sky and light it takes.</summary>
/// <param name="Map">The map.</param>
/// <param name="Reader">What reads it.</param>
/// <param name="Look">Its look.</param>
/// <param name="Name">The mission's name.</param>
/// <param name="Id">Its number.</param>
/// <param name="Base">The game's own mission it is built on.</param>
internal sealed record ImportMapRequest(MapSummary Map, IMapReader Reader, AssetLook Look, string Name, int Id, MissionDescriptor Base)
{
    /// <summary>Gets how far above the base level's player start the map stands, in metres; <see langword="null"/> for the importer's own.</summary>
    public double? ClearanceMetres { get; init; }
}

/// <summary>
/// Importing a map, one decision at a time: where the maps are, which one, how it should look, what it is called and whose
/// sky it is under, then a review of exactly what will be made.
/// </summary>
/// <remarks>
/// Every map the installed games hold is listed with what it is for (bomb defusal, hostage rescue) and how many start on each
/// side, so it is chosen by sight rather than by file name. The look is one choice for the whole map; the surfaces are fine
/// tuned afterwards on the map itself, in the Assets panel.
/// </remarks>
internal static class ImportMapWizard
{
    /// <summary>The first number an imported mission is offered, so imported maps sit together after the game's own.</summary>
    public const int FirstNumber = 101;

    /// <summary>Opens the wizard.</summary>
    /// <param name="root">The editor's window.</param>
    /// <param name="host">The running game.</param>
    /// <param name="readers">The map readers.</param>
    /// <param name="start">Starts the import; whether it started.</param>
    /// <param name="imported">Whether a mission is one an earlier import made, which a new import may write over.</param>
    /// <param name="path">A map or folder to start on, as one dropped on the editor is.</param>
    /// <returns>The dialog the wizard is in.</returns>
    public static Dialog Open(EditorRoot root, IEditorHost host, IReadOnlyList<IMapReader> readers, Func<ImportMapRequest, bool> start, Func<int, bool> imported, string? path = null)
    {
        UI.Editor.Theme.EditorTheme theme = root.Theme;
        IReadOnlyList<MapInstall> installs = MapSources.Installed(readers);
        IReadOnlyList<MissionDescriptor> missions = [.. host.Missions.Where(static m => m.Id < FirstNumber)];

        // 1. Where the maps are: each installed game, or a folder or file of one's own.
        TextField pathField = new(theme) { Text = path ?? string.Empty, Placeholder = "A .bsp file, or a folder of them" };
        OptionCards sources = new(theme)
        {
            Cards =
            [
                .. installs.Select(static i => new OptionCard(i.Reader.DisplayName, i.MapsFolder, string.Create(CultureInfo.InvariantCulture, $"{i.Maps} maps"))),
                new OptionCard("A folder or file", "Maps you have somewhere else: type or paste where they are below."),
            ],
            SelectedIndex = path is null && installs.Count > 0 ? 0 : installs.Count,
        };
        WizardForm pathForm = new(theme, [("Where", pathField)]);
        WizardStack sourceStep = new(theme, [("Maps from", sources, 0), (string.Empty, pathForm, 0)]);
        bool OwnFolder() => sources.SelectedIndex >= installs.Count;
        void ShowPath() => pathForm.Visibility = OwnFolder() ? UI.Visibility.Visible : UI.Visibility.Collapsed;
        sources.SelectionChanged += _ => ShowPath();
        ShowPath();

        // 2. Which map.
        IReadOnlyList<MapSummary> maps = [];
        OptionCards mapCards = new(theme);
        void FillMaps()
        {
            string where = OwnFolder() ? pathField.Text.Trim().Trim('"') : installs[sources.SelectedIndex].MapsFolder;
            maps = File.Exists(where)
                ? MapSources.ReaderFor(where, readers)?.Summarize(where) is { } one ? [one] : []
                : MapSources.List(where, readers);
            int chosen = mapCards.SelectedIndex;
            mapCards.Cards = [.. maps.Select(static m => new OptionCard(m.Name, m.Description, Badge(m), m.IsPlayable))];
            mapCards.SelectedIndex = Math.Clamp(chosen, 0, Math.Max(0, maps.Count - 1));
        }

        MapSummary? Map() => mapCards.SelectedIndex >= 0 && mapCards.SelectedIndex < maps.Count ? maps[mapCards.SelectedIndex] : null;

        // 3. The look.
        OptionCards looks = new(theme)
        {
            Cards =
            [
                new OptionCard("Original", "Every surface as the map's own game drew it: the map as you know it.", "recommended"),
                new OptionCard("I.G.I.", "Every surface one of I.G.I.'s own, matched by colour and what it is made of, laid at I.G.I.'s size."),
                new OptionCard("Mixed", "I.G.I.'s surfaces, but the map's own signs, decals, stencils and fences: what tells you where you are."),
            ],
            SelectedIndex = 0,
        };

        // 4. Details.
        int nextId = Math.Max(FirstNumber, host.Missions.Count == 0 ? FirstNumber : host.Missions.Max(static m => m.Id) + 1);
        TextField nameField = new(theme) { Placeholder = "Mission name", Validate = static text => text.Length <= NewMission.MaximumNameLength };
        NumberField number = new(theme) { Decimals = 0, Minimum = 1, Maximum = 999, Step = 1 };
        number.Value = nextId;
        WizardForm details = new(theme, [("Name", nameField), ("Number", number)]);
        OptionCards bases = new(theme)
        {
            Cards = [.. missions.Select(m => new OptionCard(string.Create(CultureInfo.InvariantCulture, $"{m.Id}.  {host.MissionName(m)}"), "Its sky, sun and light."))],
            SelectedIndex = 0,
        };
        WizardStack detailStep = new(theme, [("Mission", details, 0), ("Sky and light from", bases, 1)]);

        // 5. Review.
        WizardReview review = new(theme);
        int Id() => (int)Math.Round(number.Value);
        string Name() => nameField.Text.Trim();
        MissionDescriptor? Base() => bases.SelectedIndex >= 0 && bases.SelectedIndex < missions.Count ? missions[bases.SelectedIndex] : null;
        AssetLook Look() => looks.SelectedIndex switch { 0 => AssetLook.Original, 1 => AssetLook.Igi, _ => AssetLook.Mixed };

        Dialog? dialog = null;
        Wizard wizard = new(
            theme,
            [
                new WizardPage("Source", "Where are the maps?", "Maps are read from your own installed game: nothing is downloaded, and the game is left as it was.", sourceStep)
                {
                    Problem = () => OwnFolder() && pathField.Text.Trim().Length == 0 ? "Say where the maps are."
                        : OwnFolder() && !File.Exists(pathField.Text.Trim().Trim('"')) && !Directory.Exists(pathField.Text.Trim().Trim('"')) ? "There is no such file or folder."
                        : null,
                },
                new WizardPage("Map", "Which map?", "Each is shown with what it is for and how many start on each side.", mapCards)
                {
                    Entered = FillMaps,
                    Problem = () => maps.Count == 0 ? "No map here can be read." : Map() is { IsPlayable: false } ? "That map has no start for one of the sides." : null,
                },
                new WizardPage("Look", "How should it look?", "One choice for the whole map. Every surface can be changed afterwards, on the map itself, in the Assets panel.", looks),
                new WizardPage("Details", "Name, number and sky", $"The name shows in the mission and server lists (at most {NewMission.MaximumNameLength} characters).", detailStep)
                {
                    Entered = () =>
                    {
                        if (nameField.Text.Length == 0 && Map() is { } map)
                        {
                            nameField.Text = map.Name.Length > NewMission.MaximumNameLength ? map.Name[..NewMission.MaximumNameLength] : map.Name;
                        }
                    },
                    Problem = () => Name().Length == 0 ? "Give the mission a name."
                        : host.Missions.FirstOrDefault(m => m.Id == Id()) is { } taken && !imported(Id()) ? string.Create(CultureInfo.InvariantCulture, $"Mission {Id()} is {host.MissionName(taken)} already.")
                        : Base() is null ? "Pick the level whose sky it is under."
                        : null,
                },
                new WizardPage("Review", "Import this map?", "Nothing is written until you import it. The map is built in the background; the editor opens it when it is ready.", review)
                {
                    Entered = () => review.Lines = Lines(),
                },
            ],
            "Import Map",
            () => Map() is { } map && Base() is { } level
                && MapSources.ReaderFor(map.Path, readers) is { } reader
                && start(new ImportMapRequest(map, reader, Look(), Name(), Id(), level)));

        IReadOnlyList<(string Label, string Value, bool Warning)> Lines()
        {
            MapSummary map = Map()!;
            List<(string, string, bool)> lines =
            [
                ("Map", $"{map.Name}  ({MapSources.ReaderFor(map.Path, readers)?.DisplayName})", false),
                ("For", map.Description, false),
                ("Look", Look() switch { AssetLook.Original => "Original surfaces", AssetLook.Igi => "I.G.I.'s surfaces", _ => "I.G.I.'s surfaces, the map's signs and fences" }, false),
                ("Mission", string.Create(CultureInfo.InvariantCulture, $"{Id()}. {Name()}"), false),
                ("Sky from", Base() is { } level ? string.Create(CultureInfo.InvariantCulture, $"{level.Id}. {host.MissionName(level)}") : string.Empty, false),
                ("Modes", map.Kind == MapKind.BombDefusal ? "Team deathmatch, free for all, elimination, search and destroy" : "Team deathmatch, free for all, elimination", false),
                ("Runs in", "OpenIGI only", false),
            ];
            if (host.Missions.FirstOrDefault(m => m.Id == Id()) is { } replaced && imported(Id()))
            {
                lines.Add(("Replaces", string.Create(CultureInfo.InvariantCulture, $"{replaced.Id}. {host.MissionName(replaced)}, imported before: its files are written again"), true));
            }

            lines.Add(("Note", "Each player imports the map from their own copy of the game; it is never sent or published.", true));
            return lines;
        }

        wizard.Finished += () => dialog?.Close();
        dialog = Dialog.Open(root, "Import Map", wizard, 760f, 560f);
        return dialog;
    }

    private static string Badge(MapSummary map) => map.Kind switch
    {
        MapKind.BombDefusal => "defusal",
        MapKind.HostageRescue => "hostages",
        _ => string.Empty,
    };
}
