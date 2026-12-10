using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using OpenIGI.Formats.Ilff;
using static OpenIGI.Editor.Automation.ToolSchema;

namespace OpenIGI.Editor.Automation.Tools;

/// <summary>
/// The words a mission shows: its objectives, its status messages, its computer's screens. The game keeps words in each
/// language's archives under keys, and a mission names the keys.
/// </summary>
internal static class TextTools
{
    private const string Group = "logic";

    private static readonly string[] Archives = ["objectives", "messages", "computer"];

    /// <summary>Gets the tools.</summary>
    /// <returns>The tools.</returns>
    public static IEnumerable<AutomationTool> All()
    {
        yield return new FunctionTool(
            "mission_text_set",
            Group,
            ToolEffect.Edits,
            "Writes words under keys into the game's text archives, in every language the installation has, as one undoable step: "
            + "'objectives' for objective lines, 'messages' for status messages (a StatusMessage's Text names the key), 'computer' for the map computer's screens. "
            + "Keys are up to 31 characters; start them with the mission's own prefix (M<mission id>_) so they do not clash with the game's. A key the archive has is changed.",
            Object(
                null,
                ("archive", String("Which archive.", Archives), true),
                ("texts", Any("An object of key to words, e.g. {\"M104_MSG_1\": \"The radar is down.\"}."), true)),
            SetTexts);
    }

    private static ToolOutcome SetTexts(AutomationContext context, ToolArguments arguments)
    {
        string archive = arguments.String("archive");
        if (!Archives.Contains(archive, StringComparer.Ordinal))
        {
            throw new ToolException($"'archive' is one of {string.Join(", ", Archives)}.");
        }

        if (arguments.Json["texts"] is not JsonObject texts || texts.Count == 0)
        {
            throw new ToolException("'texts' is an object of key to words.");
        }

        Dictionary<string, string> words = [];
        foreach ((string key, JsonNode? value) in texts)
        {
            words[CheckKey(key)] = value?.GetValueKind() == System.Text.Json.JsonValueKind.String
                ? value.GetValue<string>()
                : throw new ToolException($"The words for '{key}' are not text.");
        }

        int languages = WriteTexts(context, archive, words);
        return new ToolOutcome(
            string.Create(CultureInfo.InvariantCulture, $"Wrote {words.Count} text(s) into the {archive} archive of {languages} language(s)."),
            new JsonObject { ["keys"] = new JsonArray([.. words.Keys.Select(static k => (JsonNode)JsonValue.Create(k)!)]), ["languages"] = languages });
    }

    /// <summary>Checks a text key: up to 31 plain characters.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The key.</returns>
    /// <exception cref="ToolException">It is not one.</exception>
    internal static string CheckKey(string key)
    {
        if (key.Length is 0 or > 31 || key.Any(static c => c < ' ' || c > '~'))
        {
            throw new ToolException($"'{key}' is not a text key: up to 31 plain characters.");
        }

        return key;
    }

    /// <summary>Writes keys into one archive of every language that has it, as one step of the call.</summary>
    /// <param name="context">The call's context.</param>
    /// <param name="archive">The archive: objectives, messages or computer.</param>
    /// <param name="words">Key to words.</param>
    /// <returns>How many languages took them.</returns>
    internal static int WriteTexts(AutomationContext context, string archive, Dictionary<string, string> words)
    {
        List<(string, byte[]?)> files = [];
        foreach (string language in context.Session.GameFolders("language"))
        {
            string path = $"language/{language}/{archive}.res";
            if (context.Session.ReadGameFile(path) is not { } bytes)
            {
                continue;
            }

            IresArchive read;
            try
            {
                read = IresArchive.Read(bytes);
            }
            catch (IlffFormatException)
            {
                continue;
            }

            // A new key takes the kind the archive's words already have, and is named as they are: the first game's by the bare
            // key, the second's under the language's path (LOCAL:USA/M13_OBJ1).
            IresEntryKind kind = read.Entries.Count > 0 ? read.Entries[0].Kind : IresEntryKind.Body;
            string prefix = read.Entries.Count > 0 && read.Entries[0].Name.LastIndexOf('/') is var slash and >= 0 ? read.Entries[0].Name[..(slash + 1)] : string.Empty;
            HashSet<string> named = [.. words.Keys.Select(k => prefix + k)];
            List<IresWriter.Entry> entries =
            [
                .. read.Entries.Where(e => !named.Contains(e.Name)).Select(static e => new IresWriter.Entry(e.Name, e.Kind, e.Data)),
                .. words.Select(w => new IresWriter.Entry(prefix + w.Key, kind, Encoding.Latin1.GetBytes(w.Value + "\0"))),
            ];
            files.Add((path, IresWriter.Write(entries)));
        }

        if (files.Count == 0)
        {
            throw new ToolException($"No language here has a {archive} archive to write into.");
        }

        ProjectFiles.Write(context, files, $"Write {archive} texts");
        return files.Count;
    }
}
