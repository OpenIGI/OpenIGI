using System.Globalization;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Modifiers;
using OpenIGI.Host.Content;

namespace OpenIGI.Host.Configuration;

/// <summary>The game, content and startup commands accepted by clients and dedicated processes.</summary>
public sealed class SimulationArguments : IContentLayerOptions
{
    private readonly List<string> _directories = [];
    private readonly List<string> _commands = [];
    private string? _title = Environment.GetEnvironmentVariable(TitleVariable);

    /// <summary>Environment variable selecting the game when the command line does not.</summary>
    public const string TitleVariable = "OPENIGI_TITLE";

    /// <summary>Gets the chosen game, if any.</summary>
    public string? Title => string.IsNullOrWhiteSpace(_title) ? null : _title.Trim();

    /// <summary>Gets the installation specified explicitly. The per-title fallback is resolved after selecting a game.</summary>
    public string? GamePath { get; private set; }

    /// <summary>Gets the requested mission, or zero to use the normal application default.</summary>
    public int StartMission { get; private set; }

    /// <summary>Gets the optional difficulty override.</summary>
    public AiDifficulty? Difficulty { get; private set; }

    /// <inheritdoc/>
    public string? ContentProfilePath { get; private set; }

    /// <inheritdoc/>
    public IReadOnlyList<string> ContentDirectories => _directories;

    /// <summary>Gets the settings in their original command-line order.</summary>
    public IReadOnlyList<string> StartupCommands => _commands;

    /// <summary>Adds a command implied by an application option at the position of that option.</summary>
    public void AddCommand(string command) => _commands.Add(command);

    /// <summary>Consumes one shared option and advances to the following argument. Unrecognized options are left untouched.</summary>
    public bool Take(string[] args, ref int index)
    {
        ArgumentNullException.ThrowIfNull(args);
        string raw = args[index];
        if (raw.StartsWith('+'))
        {
            List<string> statement = [raw[1..]];
            index++;
            while (index < args.Length && !args[index].StartsWith('+') && !args[index].StartsWith('-'))
            {
                statement.Add(args[index++]);
            }
            if (statement[0].Length > 0)
            {
                _commands.Add(string.Join(' ', statement));
            }
            return true;
        }

        string option = raw.TrimStart('-', '/').ToLowerInvariant();
        if (option is not ("game" or "title" or "mission" or "difficulty" or "modifiers" or "content" or "contentprofile"))
        {
            return false;
        }
        if (index + 1 >= args.Length)
        {
            throw new ArgumentException($"-{option} expects a value.", nameof(args));
        }
        string value = args[index + 1];
        switch (option)
        {
            case "game":
                GamePath = value;
                break;
            case "title":
                _title = value;
                break;
            case "mission":
                if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.CurrentCulture, out int mission) || mission < 1)
                {
                    throw new ArgumentException($"-mission expects a mission id, got '{value}'.", nameof(args));
                }
                StartMission = mission;
                break;
            case "difficulty":
                Difficulty = value.ToLowerInvariant() switch
                {
                    "easy" or "gd_1" or "1" => AiDifficulty.Easy,
                    "normal" or "gd_2" or "2" => AiDifficulty.Normal,
                    "hard" or "gd_3" or "3" => AiDifficulty.Hard,
                    _ => throw new ArgumentException($"-difficulty expects easy, normal or hard, got '{value}'.", nameof(args)),
                };
                break;
            case "modifiers":
                if (!ModifierCode.TryDecode(value, out MissionModifiers modifiers))
                {
                    throw new ArgumentException($"-modifiers expects a mission setup's share code, got '{value}'.", nameof(args));
                }
                foreach ((string name, string setting) in modifiers.Settings())
                {
                    _commands.Add($"{name} {setting}");
                }
                break;
            case "content":
                _directories.Add(value);
                break;
            case "contentprofile":
                ContentProfilePath = value;
                break;
        }
        index += 2;
        return true;
    }
}
