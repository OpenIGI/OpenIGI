using System.Text.Json;
using OpenIGI.Game.Saves;

namespace OpenIGI.Game.Hardcore;

/// <summary>
/// A hardcore run through a game's campaign: every mission in order on one life, each after the first starting with the kit and
/// the health the one before it ended on. A failed mission ends it.
/// </summary>
/// <param name="Id">The run's id: the boards chain its missions by it.</param>
/// <param name="TitleId">The game, by title id.</param>
/// <param name="Preset">The rules it is played under, by the preset's ruleset id: <c>classic</c> or <c>modern</c>.</param>
/// <param name="Missions">The missions, in the order played.</param>
/// <param name="Index">How many are done: the next is <see cref="Current"/>.</param>
/// <param name="Difficulty">The difficulty, nought to two.</param>
/// <param name="Kit">What it carries into the next mission; <see langword="null"/> before the first.</param>
/// <param name="Ticks">The played ticks of every mission done, added up.</param>
/// <param name="InMission">Whether a mission of it was started and has not been cleared: found so on reading, the run was left
/// mid-mission -- quit, or the game closed -- and is lost, as a death would lose it.</param>
/// <param name="OffBoards">Why the run is played off the boards, empty while it is on them: a mission's start the servers never
/// recorded -- played offline, signed out, or refused -- leaves it unranked, though it plays on as ever.</param>
public sealed record HardcoreRun(
    string Id,
    string TitleId,
    string Preset,
    IReadOnlyList<int> Missions,
    int Index,
    int Difficulty,
    CarriedKit? Kit,
    long Ticks,
    bool InMission = false,
    string OffBoards = "")
{
    /// <summary>The file a run in progress is kept in, in the user directory.</summary>
    public const string FileName = "hardcore-run.json";

    /// <summary>Gets the mission played next, or <see langword="null"/> once every one is done.</summary>
    public int? Current => Index < Missions.Count ? Missions[Index] : null;

    /// <summary>Gets whether every mission is done.</summary>
    public bool IsFinished => Index >= Missions.Count;

    /// <summary>Gets whether nothing of it has been played.</summary>
    public bool IsFresh => Index == 0 && !InMission;

    /// <summary>Gets whether it was left mid-mission, and so is lost.</summary>
    public bool IsLost => InMission;

    /// <summary>Gets whether its missions may still reach the boards.</summary>
    public bool IsOnBoards => OffBoards.Length == 0;

    /// <summary>The run taken off the boards, for good: the first reason is kept.</summary>
    /// <param name="why">Why, as the pages say it.</param>
    /// <returns>The run.</returns>
    public HardcoreRun OffTheBoards(string why) => IsOnBoards && !string.IsNullOrWhiteSpace(why) ? this with { OffBoards = why } : this;

    /// <summary>The run with its next mission started: left before it is cleared, the run is lost.</summary>
    /// <returns>The run.</returns>
    public HardcoreRun Entering() => this with { InMission = true };

    /// <summary>Starts a run.</summary>
    /// <param name="titleId">The game.</param>
    /// <param name="preset">The rules, by the preset's ruleset id.</param>
    /// <param name="missions">The missions, in the order to play them.</param>
    /// <param name="difficulty">The difficulty.</param>
    /// <returns>The run, nothing done, a new id of its own.</returns>
    public static HardcoreRun Start(string titleId, string preset, IReadOnlyList<int> missions, int difficulty)
    {
        ArgumentException.ThrowIfNullOrEmpty(titleId);
        ArgumentException.ThrowIfNullOrEmpty(preset);
        ArgumentNullException.ThrowIfNull(missions);
        return new HardcoreRun(Guid.NewGuid().ToString("N")[..16], titleId, preset, [.. missions], 0, Math.Clamp(difficulty, 0, 2), null, 0);
    }

    /// <summary>The run with the mission played next done.</summary>
    /// <param name="kit">What it ended carrying.</param>
    /// <param name="ticks">Its played ticks.</param>
    /// <returns>The run, on to the one after.</returns>
    public HardcoreRun Advance(CarriedKit kit, int ticks)
    {
        ArgumentNullException.ThrowIfNull(kit);
        return this with { Index = Index + 1, Kit = kit, Ticks = Ticks + Math.Max(0, ticks), InMission = false };
    }

    /// <summary>Writes the run as its file holds it.</summary>
    /// <returns>The JSON.</returns>
    public string ToJson()
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            writer.WriteStartObject();
            writer.WriteNumber("version", 1);
            writer.WriteString("id", Id);
            writer.WriteString("title", TitleId);
            writer.WriteString("preset", Preset);
            writer.WriteNumber("index", Index);
            writer.WriteNumber("difficulty", Difficulty);
            writer.WriteString("kit", Kit?.ToCode() ?? string.Empty);
            writer.WriteNumber("ticks", Ticks);
            writer.WriteBoolean("inMission", InMission);
            writer.WriteString("offBoards", OffBoards);
            writer.WriteStartArray("missions");
            foreach (int mission in Missions)
            {
                writer.WriteNumberValue(mission);
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>Reads a run from its file's JSON.</summary>
    /// <param name="json">The JSON.</param>
    /// <returns>The run, or <see langword="null"/> where it is not one.</returns>
    public static HardcoreRun? FromJson(string json)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;
            string kitCode = root.GetProperty("kit").GetString() ?? string.Empty;
            CarriedKit? kit = null;
            if (kitCode.Length > 0)
            {
                if (!CarriedKit.TryParse(kitCode, out CarriedKit parsed))
                {
                    return null;
                }

                kit = parsed;
            }

            return new HardcoreRun(
                root.GetProperty("id").GetString() ?? string.Empty,
                root.GetProperty("title").GetString() ?? string.Empty,
                root.GetProperty("preset").GetString() ?? string.Empty,
                [.. root.GetProperty("missions").EnumerateArray().Select(static m => m.GetInt32())],
                root.GetProperty("index").GetInt32(),
                root.GetProperty("difficulty").GetInt32(),
                kit,
                root.GetProperty("ticks").GetInt64(),
                root.TryGetProperty("inMission", out JsonElement entered) && entered.GetBoolean(),
                root.TryGetProperty("offBoards", out JsonElement off) ? off.GetString() ?? string.Empty : string.Empty);
        }
        catch (Exception exception) when (exception is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }
}

/// <summary>Where a hardcore run is kept between sessions: one file, the run in progress or none.</summary>
/// <param name="path">The file.</param>
public sealed class HardcoreRunStore(string path)
{
    private readonly RunFile _file = new(path);

    /// <summary>Gets the file.</summary>
    public string Path => _file.Path;

    /// <summary>Reads the run in progress.</summary>
    /// <param name="titleId">The game being played: another game's run is not this one's.</param>
    /// <returns>The run, or <see langword="null"/> for none, a finished one, or one that cannot be read; a lost one is returned,
    /// for the page to say so (<see cref="HardcoreRun.IsLost"/>).</returns>
    public HardcoreRun? Load(string titleId) =>
        _file.Read() is { } json && HardcoreRun.FromJson(json) is { IsFinished: false } run && run.TitleId == titleId ? run : null;

    /// <summary>Keeps a run.</summary>
    /// <param name="run">The run.</param>
    /// <returns>Whether it was kept.</returns>
    public bool Save(HardcoreRun run)
    {
        ArgumentNullException.ThrowIfNull(run);
        return _file.Write(run.ToJson());
    }

    /// <summary>Lets the run go: it is over.</summary>
    /// <returns>Whether it is gone.</returns>
    public bool Clear() => _file.Clear();
}
