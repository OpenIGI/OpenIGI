namespace OpenIGI.Core.Titles;

/// <summary>Whether a game title can be played by this port.</summary>
public enum GameAvailability
{
    /// <summary>The title is supported and its data is present.</summary>
    Available,

    /// <summary>The title is known to the shell but cannot be played — not yet supported, or not installed.</summary>
    Unavailable,
}

/// <summary>
/// The static identity of a game this shell can present: its name, the file that proves an installation,
/// and the data directories it reads from.
/// </summary>
/// <remarks>
/// <para>
/// A <see cref="GameTitle"/> is the game in the abstract; a <see cref="GameProfile"/> binds it to a
/// concrete installation on disk. The shell's game selector lists the titles and greys out the ones the
/// player cannot take — a title this build does not support, or one it supports and cannot find on
/// disk. Both games are supported now, so what greys an entry out is the installation being absent.
/// </para>
/// <para>
/// <see cref="SignatureFile"/> is a file whose presence in a directory is taken as proof that the
/// directory is that game's data root. For I.G.I. it is <c>config.qvm</c>, which every retail install
/// ships and which the port reads but never overwrites.
/// </para>
/// </remarks>
/// <param name="Id">A stable machine identifier, e.g. <c>igi1</c>.</param>
/// <param name="DisplayName">The name shown to the player.</param>
/// <param name="Support">Whether the port supports the title at all, before checking any disk.</param>
/// <param name="SignatureFile">A file, relative to the data root, whose presence proves an installation.</param>
/// <param name="AssetRoots">The data subdirectories the title reads from, relative to the data root.</param>
/// <param name="GamePathVariable">The environment variable that names the installation, ahead of any search.</param>
public sealed record GameTitle(
    string Id,
    string DisplayName,
    GameAvailability Support,
    string SignatureFile,
    IReadOnlyList<string> AssetRoots,
    string GamePathVariable)
{
    /// <summary>Gets the name without its subtitle: <c>I.G.I. 2: Covert Strike</c> is <c>I.G.I. 2</c>.</summary>
    public string ShortName => ShortNameOf(DisplayName);

    /// <summary>A title's name without its subtitle: <c>I.G.I. 2: Covert Strike</c> is <c>I.G.I. 2</c>.</summary>
    /// <param name="displayName">The name, as shown.</param>
    /// <returns>The name before its colon, or all of it.</returns>
    public static string ShortNameOf(string displayName)
    {
        ArgumentNullException.ThrowIfNull(displayName);
        int colon = displayName.IndexOf(':', StringComparison.Ordinal);
        return colon < 0 ? displayName : displayName[..colon].Trim();
    }

    /// <summary>Gets Project I.G.I. (2000).</summary>
    public static GameTitle Igi1 { get; } = new(
        "igi1",
        "Project I.G.I.",
        GameAvailability.Available,
        "config.qvm",
        ["missions", "common", "language", "menusystem"],
        "IGI_GAME_PATH")
    {
        CampaignMissions =
        [
            (1, "Trainyard"), (2, "SAM Base"), (3, "Military Airbase"), (4, "GOD"),
            (5, "Radar Base"), (6, "Get Priboi"), (7, "Border Crossing"), (8, "Re-Supply"),
            (9, "Missile Trainyard"), (10, "Defend Priboi"), (11, "Eagle's Nest I"),
            (12, "Eagle's Nest II"), (13, "Nuclear Infiltration"), (14, "Finding the Bomb"),
        ],
    };

    /// <summary>Gets I.G.I. 2: Covert Strike (2003). Its installation root is the pc directory.</summary>
    public static GameTitle Igi2 { get; } = new(
        "igi2",
        "I.G.I. 2: Covert Strike",
        GameAvailability.Available,
        "igi2.exe",
        ["missions", "common", "language", "menusystem"],
        "IGI2_GAME_PATH")
    {
        // English fallback labels from missions.res. The scripts use location-based IDs.
        CampaignMissions =
        [
            (11, "Infiltration"), (12, "Deep in the Mines"), (13, "The Weather Station"),
            (14, "Bridge Across the Dnestr"), (15, "Ambush"), (16, "Production Facility"), (17, "Border Crossing"),
            (21, "Libyan Rendezvous"), (22, "Prison Escape"), (23, "Priboi's Villa"), (24, "The Airfield"),
            (25, "Zaleb's Stronghold"), (26, "Showdown at the Docks"), (31, "Island Assault"),
            (32, "Air-Strike"), (33, "The Ancient Temple"), (34, "Secret Weapons Lab"),
            (35, "Mission Control"), (36, "The Launch Pad"),
        ],

        // Its missions' lighting under the remastered presets is still being tuned; the menu shows them as coming soon.
        GraphicsPresetHeld = Configuration.Presets.GraphicsPreset.Vanilla,
    };

    /// <summary>Gets the one graphics preset the title offers for now, or <see langword="null"/> when it offers every one.</summary>
    /// <remarks>
    /// Held while the title is played (<see cref="Configuration.Presets.GraphicsPresetRegistry.Hold"/>): a title whose look
    /// under the remastered presets is not ready is drawn as the original, and the player's own preset comes back with a title
    /// that offers it.
    /// </remarks>
    public Configuration.Presets.GraphicsPreset? GraphicsPresetHeld { get; init; }

    /// <summary>
    /// Gets a value indicating whether the title's single-player runs are held back for now: not recorded, watched, raced or
    /// ranked, and its mission boards shown as coming soon.
    /// </summary>
    public bool RunsHeld { get; init; }

    /// <summary>Gets whether a title's single-player runs are offered: recorded, watched, raced and ranked.</summary>
    /// <param name="titleId">The title.</param>
    /// <returns>Whether they are; a title not known holds none back.</returns>
    public static bool RunsOffered(string titleId) => All.FirstOrDefault(t => t.Id == titleId) is not { RunsHeld: true };

    /// <summary>Gets the first title whose runs are offered: what a board asked for a held one shows instead.</summary>
    /// <param name="titleId">The title asked for.</param>
    /// <returns>Its id, or the first offered title's where its runs are held.</returns>
    public static string RunsOfferedFor(string titleId) =>
        RunsOffered(titleId) ? titleId : All.First(static t => !t.RunsHeld).Id;

    /// <summary>Gets the campaign as shipped, for clients without the installed game's localized catalogue.</summary>
    public IReadOnlyList<(int Id, string Name)> CampaignMissions
    {
        get;
        init
        {
            ArgumentNullException.ThrowIfNull(value);
            field = value;
            MissionCount = value.Count;
        }
    } = [];

    /// <summary>Gets the number of campaign missions, independent of how their IDs are assigned.</summary>
    public int MissionCount { get; init; }

    /// <summary>Gets the campaign names in order. A legacy list of names uses consecutive IDs starting at one.</summary>
    public IReadOnlyList<string> MissionNames
    {
        get => [.. CampaignMissions.Select(static m => m.Name)];
        init => CampaignMissions = [.. value.Select(static (name, index) => (index + 1, name))];
    }

    /// <summary>Gets the fallback label for an actual campaign mission ID.</summary>
    /// <param name="mission">The mission's script ID.</param>
    /// <returns>The label, or <see langword="null"/> for a different map.</returns>
    public string? MissionName(int mission) => CampaignMissions.FirstOrDefault(m => m.Id == mission).Name;

    /// <summary>Gets how many ranks a mission's score may earn at each difficulty.</summary>
    public const int RanksPerDifficulty = 3;

    /// <summary>
    /// Gets the ranks a mission's score earns, as the menus name them in English (I.G.I. 2's <c>language/english/menusystem.res</c>,
    /// <c>Rank1</c> to <c>Rank9</c>): <see cref="RanksPerDifficulty"/> a difficulty from Easy, lowest first. Both games' rank screens
    /// are I.G.I. 2's, and name them so.
    /// </summary>
    public static IReadOnlyList<string> RankNames { get; } =
    [
        "Desk Officer", "Operative", "Agent",
        "Field Officer", "Covert Operative", "Secret Agent",
        "IGI Recruit", "IGI Operative", "David Jones",
    ];

    /// <summary>Gets a rank's English name.</summary>
    /// <param name="rank">The rank at its difficulty, from nought, lowest first.</param>
    /// <param name="difficulty">The difficulty, nought (Easy) to two (Hard).</param>
    /// <returns>The name, or <see langword="null"/> for no rank.</returns>
    public static string? RankName(int rank, int difficulty) =>
        rank is >= 0 and < RanksPerDifficulty && difficulty is >= 0 and <= 2 ? RankNames[(difficulty * RanksPerDifficulty) + rank] : null;

    /// <summary>Gets every title the shell knows about, active first.</summary>
    public static IReadOnlyList<GameTitle> All { get; } = [Igi1, Igi2];
}
