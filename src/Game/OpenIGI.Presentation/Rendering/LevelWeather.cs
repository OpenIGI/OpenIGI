using OpenIGI.Engine.Tasks;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Rendering;

/// <summary>What a level's own <c>RainEffect</c> says of its weather.</summary>
/// <param name="Authored">Whether the level has weather at all: a <c>RainEffect</c> whose "Is Active" is set.</param>
/// <param name="Rain">Whether that weather is rain rather than snow ("Is Rain").</param>
/// <remarks>
/// One answer for every renderer of the weather -- the original's, the storm, the blizzard -- so none of them reads
/// the task a second time and none decides on its own whether it rains or snows.
/// </remarks>
public readonly record struct LevelWeather(bool Authored, bool Rain)
{
    /// <summary>Gets a value indicating whether the level itself snows.</summary>
    public bool Snows => Authored && !Rain;

    /// <summary>Gets a value indicating whether the level itself rains.</summary>
    public bool Rains => Authored && Rain;

    /// <summary>Reads a level's weather from its task tree.</summary>
    /// <param name="levelRoot">The level's root task.</param>
    /// <returns>What the level says; no weather where it has no <c>RainEffect</c>.</returns>
    public static LevelWeather Read(GameTask levelRoot)
    {
        ArgumentNullException.ThrowIfNull(levelRoot);
        return FindRainEffect(levelRoot) is { } task
            ? new LevelWeather(ReadFlag(task, "Is Active"), ReadFlag(task, "Is Rain"))
            : default;
    }

    /// <summary>Whether weather of one kind falls, given the player's settings.</summary>
    /// <param name="wanted">The kind asked about.</param>
    /// <param name="enabled">The player's <c>r_weather_enabled</c>.</param>
    /// <param name="kind">The kind the settings and the campaign choose.</param>
    /// <param name="force">Whether the weather falls in a level that authors none.</param>
    /// <param name="enclosed">Whether the entire level has no outdoors, even for forced weather.</param>
    /// <returns>True when it falls.</returns>
    /// <remarks>
    /// Forcing skips only the level's own answer, not the player's: weather switched off stays off, and asking for
    /// snow still means no rain.
    /// </remarks>
    public bool Falls(WeatherKind wanted, bool enabled, WeatherKind kind, bool force, bool enclosed = false) =>
        !enclosed && enabled && (Authored || force) && kind == wanted;

    /// <summary>Recursively searches the task tree for a <c>RainEffect</c> task.</summary>
    /// <param name="task">Root task to search.</param>
    /// <returns>The <c>RainEffect</c> declared task, or <see langword="null"/> if not found.</returns>
    public static GameTask? FindRainEffect(GameTask task)
    {
        ArgumentNullException.ThrowIfNull(task);

        // Declared from level data, or typed by a title that runs it: either answers its parameters by name.
        if (string.Equals(task.Type.Name, "RainEffect", StringComparison.Ordinal))
        {
            return task;
        }

        foreach (GameTask child in task.Children)
        {
            if (FindRainEffect(child) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Reads one RainEffect flag, tolerating boolean, integer and quoted-string spellings.</summary>
    /// <param name="task">The task.</param>
    /// <param name="name">The parameter.</param>
    /// <returns>The flag; true where the task does not set it.</returns>
    internal static bool ReadFlag(GameTask task, string name)
    {
        if (!task.TryGetScriptValue(name, out object? raw))
        {
            return true;
        }

        return raw switch
        {
            bool flag => flag,
            int value => value != 0,
            string text => IsTrueText(text),
            _ => true,
        };
    }

    /// <summary>Reads a flag spelled as text: TRUE or FALSE in any case, quoted or not, or a number.</summary>
    /// <param name="text">The text.</param>
    /// <returns>Whether it says true.</returns>
    internal static bool IsTrueText(string text)
    {
        string trimmed = text.Trim();
        if (trimmed.Length >= 2 && trimmed[0] == '"' && trimmed[^1] == '"')
        {
            trimmed = trimmed.Substring(1, trimmed.Length - 2).Trim();
        }

        if (string.Equals(trimmed, "TRUE", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(trimmed, "FALSE", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return int.TryParse(trimmed, out int numeric) && numeric != 0;
    }

    /// <summary>Reads one RainEffect number.</summary>
    /// <param name="task">The task.</param>
    /// <param name="name">The parameter.</param>
    /// <param name="fallback">What it is where the task does not set it.</param>
    /// <returns>The number.</returns>
    internal static float ReadFloat(GameTask task, string name, float fallback) =>
        task.TryGetScriptValue(name, out object? value) && value is float f ? f : fallback;
}
