using System.Globalization;

namespace OpenIGI.Releases.Accounts;

/// <summary>What a <see cref="MissionBoardFeed"/> reads its boards through.</summary>
public interface IRunBoardReader
{
    /// <summary>A board.</summary>
    /// <param name="title">The game.</param>
    /// <param name="mission">The mission, or null for every mission together.</param>
    /// <param name="difficulty">The difficulty.</param>
    /// <param name="ruleset">The rules.</param>
    /// <param name="metric">time or rank.</param>
    /// <param name="you">The asking player's account, or null.</param>
    /// <param name="cancel">Stops it.</param>
    /// <returns>The board.</returns>
    Task<RunBoard> BoardAsync(string title, int? mission, int difficulty, string ruleset, string metric, string? you, CancellationToken cancel);

    /// <summary>A mission's custom boards, the most played first.</summary>
    /// <param name="title">The game.</param>
    /// <param name="mission">The mission.</param>
    /// <param name="difficulty">The difficulty.</param>
    /// <param name="cancel">Stops it.</param>
    /// <returns>The boards; none where the reader has no custom boards.</returns>
    Task<CustomBoards> CustomBoardsAsync(string title, int mission, int difficulty, CancellationToken cancel) =>
        Task.FromResult(new CustomBoards(title, mission, difficulty, []));

    /// <summary>Reads a hardcore board; an empty one where the reader keeps none.</summary>
    /// <param name="title">The game.</param>
    /// <param name="difficulty">The difficulty.</param>
    /// <param name="preset">The rules.</param>
    /// <param name="you">The asking player's account, or null.</param>
    /// <param name="cancel">Stops it.</param>
    /// <returns>The board.</returns>
    Task<HardcoreBoard> HardcoreBoardAsync(string title, int difficulty, string preset, string? you, CancellationToken cancel) =>
        Task.FromResult(new HardcoreBoard(title, difficulty, preset, 0, 0, [], null));
}

/// <summary>
/// The single-player boards a page shows, as the launcher and the game's menu read them: which game, which mission (or all of
/// them), which difficulty, which rules and which metric, and the board for that, kept while fresh and asked for again when it
/// is old (<see cref="PolledCache{T}"/>). The page calls <see cref="Update"/> each frame and draws again when
/// <see cref="Revision"/> moves.
/// </summary>
/// <param name="reader">What the boards are read through.</param>
/// <param name="title">The game shown first.</param>
/// <param name="now">The clock; the system's when omitted.</param>
public sealed partial class MissionBoardFeed(IRunBoardReader reader, string title, Func<DateTimeOffset>? now = null)
{
    /// <summary>The rules the boards rank, by id, as they are offered.</summary>
    public static readonly IReadOnlyList<string> Rulesets = ["classic", "modern"];

    /// <summary>The rules shown while a mission's custom boards are read, before the most played of them is shown.</summary>
    public const string CustomTab = "custom";

    /// <summary>The metrics the boards rank by, by id, as they are offered: the fastest, then the best rank.</summary>
    public static readonly IReadOnlyList<string> Metrics = ["time", "rank"];

    private readonly PolledCache<RunBoard> _boards = new(TimeSpan.FromSeconds(30), now ?? (() => DateTimeOffset.UtcNow));
    private readonly PolledCache<CustomBoards> _customs = new(TimeSpan.FromSeconds(60), now ?? (() => DateTimeOffset.UtcNow));
    private string? _you;

    /// <summary>Gets the game shown.</summary>
    public string Title { get; private set; } = title;

    /// <summary>Gets the hardcore boards, read by the same reader and following the same game and player.</summary>
    public HardcoreBoardFeed Hardcore { get; } = new(reader, title, now);

    /// <summary>Gets or sets whether the hardcore boards are shown in the missions' place; kept here so a page built again keeps it.</summary>
    public bool ShowsHardcore
    {
        get => _showsHardcore;
        set => Set(() => _showsHardcore = value, _showsHardcore != value);
    }

    private bool _showsHardcore;

    /// <summary>Gets the mission shown, or null for every mission together.</summary>
    public int? Mission { get; private set; }

    /// <summary>Gets the difficulty shown, nought to two.</summary>
    public int Difficulty { get; private set; } = 2;

    /// <summary>Gets the rules shown, by id.</summary>
    public string Ruleset { get; private set; } = Rulesets[0];

    /// <summary>Gets the metric shown, by id.</summary>
    public string Metric { get; private set; } = Metrics[0];

    /// <summary>Gets or sets the account whose own row the board pins, or null for none.</summary>
    public string? You
    {
        get => _you;
        set
        {
            if (_you != value)
            {
                _you = value;
                _boards.Clear();
                Hardcore.You = value;
                Revision++;
            }
        }
    }

    /// <summary>Gets a number that moves whenever anything shown changes.</summary>
    public int Revision { get; private set; }

    /// <summary>Gets the board shown, or null while it has not been read; while the custom boards are asked after, an empty one
    /// once they are read and there are none.</summary>
    public RunBoard? Board => Ruleset != CustomTab
        ? _boards.Get(Key)
        : _customs.Get(CustomKey) is { Boards.Count: 0 }
            ? new RunBoard(Title, Mission?.ToString(CultureInfo.InvariantCulture) ?? "all", Difficulty, CustomTab, Metric, 0, [], null)
            : null;

    /// <summary>Gets how the board shown stands.</summary>
    public FeedState BoardState => Ruleset == CustomTab ? _customs.State(CustomKey) : _boards.State(Key);

    /// <summary>Gets whether a custom set's board is shown, or asked after.</summary>
    public bool ShowsCustom => Ruleset == CustomTab || Ruleset.StartsWith("custom-", StringComparison.Ordinal);

    /// <summary>Gets the mission's custom boards at the difficulty shown, the most played first; none over every mission.</summary>
    public IReadOnlyList<CustomBoard> CustomChoices => Mission is null ? [] : _customs.Get(CustomKey)?.Boards ?? [];

    private string CustomKey => string.Create(CultureInfo.InvariantCulture, $"{Title}/{Mission}/{Difficulty}");

    private string Key => string.Create(CultureInfo.InvariantCulture, $"{Title}/{Mission?.ToString(CultureInfo.InvariantCulture) ?? "all"}/{Difficulty}/{Ruleset}/{Metric}");

    /// <summary>Shows another game's boards, from every mission together.</summary>
    /// <param name="title">The game.</param>
    public void ShowTitle(string title)
    {
        Hardcore.ShowTitle(title);
        if (Title != title)
        {
            Title = title;
            Mission = null;
            Revision++;
        }
    }

    /// <summary>Shows one mission's board, or every mission's together.</summary>
    /// <param name="mission">The mission, or null.</param>
    /// <remarks>Every mission together is ranked by a preset's rules only: a custom board shown goes back to the first preset's.</remarks>
    public void ShowMission(int? mission) => Set(
        () =>
        {
            Mission = mission;
            if (mission is null && ShowsCustom)
            {
                Ruleset = Rulesets[0];
            }
        },
        Mission != mission);

    /// <summary>Shows another difficulty's board.</summary>
    /// <param name="difficulty">The difficulty, nought to two.</param>
    /// <remarks>A custom set's board is the difficulty's own: shown at another, the most played set there is asked after again.</remarks>
    public void ShowDifficulty(int difficulty) => Set(
        () =>
        {
            Difficulty = Math.Clamp(difficulty, 0, 2);
            if (ShowsCustom)
            {
                Ruleset = CustomTab;
            }
        },
        Difficulty != difficulty);

    /// <summary>Shows another rules' board.</summary>
    /// <param name="ruleset">The rules, by id.</param>
    /// <remarks>A custom set's board or a day's is shown by its own id, a mission's alone: neither is summed over every mission.</remarks>
    public void ShowRuleset(string ruleset) => Set(() => Ruleset = IsBoard(ruleset) || ruleset == CustomTab ? ruleset : Rulesets[0], Ruleset != ruleset);

    /// <summary>Shows the mission's custom boards: the most played, or the one so many steps on from the one shown.</summary>
    /// <param name="step">How many boards on; nought for the most played.</param>
    /// <returns>Whether a custom board is shown, or asked after; not over every mission, which none is.</returns>
    public bool ShowCustom(int step = 0)
    {
        if (Mission is null)
        {
            return false;
        }

        IReadOnlyList<CustomBoard> choices = CustomChoices;
        int at = choices.ToList().FindIndex(c => c.Ruleset == Ruleset);
        string next = choices.Count == 0 ? CustomTab : choices[step == 0 || at < 0 ? 0 : ((at + step) % choices.Count + choices.Count) % choices.Count].Ruleset;
        Set(() => Ruleset = next, Ruleset != next);
        return true;
    }

    /// <summary>Whether an id names rules a board ranks: a preset's, a custom set's or a day's challenge.</summary>
    /// <param name="ruleset">The id.</param>
    /// <returns>Whether it does.</returns>
    public static bool IsBoard(string? ruleset) =>
        ruleset is not null && (Rulesets.Contains(ruleset) || BoardPattern().IsMatch(ruleset));

    [System.Text.RegularExpressions.GeneratedRegex("^(custom-(classic|modern)-[0-9a-f]{12}|daily-[0-9]{8})$", System.Text.RegularExpressions.RegexOptions.CultureInvariant)]
    private static partial System.Text.RegularExpressions.Regex BoardPattern();

    /// <summary>Ranks by another metric.</summary>
    /// <param name="metric">The metric, by id.</param>
    public void ShowMetric(string metric) => Set(() => Metric = Metrics.Contains(metric) ? metric : Metrics[0], Metric != metric);

    /// <summary>Forgets the board shown, for it to be read again now.</summary>
    public void Refresh()
    {
        _customs.Forget(CustomKey);
        _boards.Forget(Key);
        Revision++;
    }

    /// <summary>Takes in what has come back, and asks for the board shown where it is missing or old.</summary>
    /// <param name="watching">Whether the page is up: nothing is asked for while it isn't.</param>
    public void Update(bool watching)
    {
        if (_boards.Collect())
        {
            Revision++;
        }

        if (_customs.Collect())
        {
            Revision++;
        }

        // The custom boards asked after for the tab: the most played shown as soon as they are read.
        if (ShowsCustom && Mission is { } mission)
        {
            string title = Title;
            int difficulty = Difficulty;
            if (watching && _customs.Ask(CustomKey, () => reader.CustomBoardsAsync(title, mission, difficulty, CancellationToken.None)))
            {
                Revision++;
            }

            if (Ruleset == CustomTab && CustomChoices is [{ } most, ..])
            {
                Ruleset = most.Ruleset;
                Revision++;
            }
        }

        if (watching && Ruleset != CustomTab && _boards.Ask(Key, Read(Title, Mission, Difficulty, Ruleset, Metric, You)))
        {
            Revision++;
        }
    }

    private Func<Task<RunBoard>> Read(string title, int? mission, int difficulty, string ruleset, string metric, string? you) =>
        () => reader.BoardAsync(title, mission, difficulty, ruleset, metric, you, CancellationToken.None);

    private void Set(Action change, bool changes)
    {
        if (changes)
        {
            change();
            Revision++;
        }
    }
}

/// <summary>The runs service as the boards' reader.</summary>
/// <param name="runs">The runs.</param>
public sealed class MasterRunBoardReader(RunsService runs) : IRunBoardReader
{
    /// <inheritdoc/>
    public Task<RunBoard> BoardAsync(string title, int? mission, int difficulty, string ruleset, string metric, string? you, CancellationToken cancel) =>
        runs.BoardAsync(title, mission, difficulty, ruleset, metric, you, cancel);

    /// <inheritdoc/>
    public Task<CustomBoards> CustomBoardsAsync(string title, int mission, int difficulty, CancellationToken cancel) =>
        runs.CustomBoardsAsync(title, mission, difficulty, cancel);

    /// <inheritdoc/>
    public Task<HardcoreBoard> HardcoreBoardAsync(string title, int difficulty, string preset, string? you, CancellationToken cancel) =>
        runs.HardcoreBoardAsync(title, difficulty, preset, you, cancel);
}
