using System.Globalization;

namespace OpenIGI.Releases.Accounts;

/// <summary>
/// The hardcore boards as a page shows them: the game, the difficulty and the rules shown, the board read for them and kept
/// fresh while the page is up. A board is one game's whole campaign, so there is no mission to pick.
/// </summary>
/// <param name="reader">Reads a board.</param>
/// <param name="title">The game shown first.</param>
/// <param name="now">The clock, for how fresh a board is.</param>
public sealed class HardcoreBoardFeed(IRunBoardReader reader, string title, Func<DateTimeOffset>? now = null)
{
    /// <summary>The rules a hardcore run is played under, by id, as they are offered.</summary>
    public static readonly IReadOnlyList<string> Presets = ["classic", "modern"];

    private readonly PolledCache<HardcoreBoard> _boards = new(TimeSpan.FromSeconds(30), now ?? (() => DateTimeOffset.UtcNow));
    private string? _you;

    /// <summary>Gets the game shown.</summary>
    public string Title { get; private set; } = title;

    /// <summary>Gets the difficulty shown, nought to two.</summary>
    public int Difficulty { get; private set; } = 2;

    /// <summary>Gets the rules shown, by id.</summary>
    public string Preset { get; private set; } = Presets[1];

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
                Revision++;
            }
        }
    }

    /// <summary>Gets a number that moves whenever anything shown changes.</summary>
    public int Revision { get; private set; }

    /// <summary>Gets the board shown, or null while it has not been read.</summary>
    public HardcoreBoard? Board => _boards.Get(Key);

    /// <summary>Gets how the board shown stands.</summary>
    public FeedState BoardState => _boards.State(Key);

    private string Key => string.Create(CultureInfo.InvariantCulture, $"{Title}/{Difficulty}/{Preset}");

    /// <summary>Shows another game's board.</summary>
    /// <param name="title">The game.</param>
    public void ShowTitle(string title) => Set(() => Title = title, Title != title);

    /// <summary>Shows another difficulty's board.</summary>
    /// <param name="difficulty">The difficulty, nought to two.</param>
    public void ShowDifficulty(int difficulty) => Set(() => Difficulty = Math.Clamp(difficulty, 0, 2), Difficulty != difficulty);

    /// <summary>Shows another rules' board.</summary>
    /// <param name="preset">The rules, by id.</param>
    public void ShowPreset(string preset) => Set(() => Preset = Presets.Contains(preset) ? preset : Presets[1], Preset != preset);

    /// <summary>Forgets the board shown, for it to be read again now.</summary>
    public void Refresh()
    {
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

        string title = Title;
        int difficulty = Difficulty;
        string preset = Preset;
        string? you = You;
        if (watching && _boards.Ask(Key, () => reader.HardcoreBoardAsync(title, difficulty, preset, you, CancellationToken.None)))
        {
            Revision++;
        }
    }

    private void Set(Action change, bool changes)
    {
        if (changes)
        {
            change();
            Revision++;
        }
    }
}
