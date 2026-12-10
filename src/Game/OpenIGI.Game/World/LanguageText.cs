using OpenIGI.Engine.Resources;

namespace OpenIGI.Game.World;

/// <summary>
/// A key's text where the second game keeps it: as a resource named <c>GLOBAL:&lt;key&gt;</c>, else under the language's folder,
/// <c>LOCAL:&lt;language&gt;/&lt;key&gt;</c> (<c>Config_GetLocalizedStringForLanguage</c>, <c>igi2 0x424BD0</c>).
/// </summary>
public static class LanguageText
{
    /// <summary>Finds a key's text among what is loaded.</summary>
    /// <param name="resources">The registry the language's archives were registered into.</param>
    /// <param name="key">The key.</param>
    /// <param name="language">The language folder; by default the one the player has chosen now.</param>
    /// <param name="text">Receives the text: Latin-1 to its first NUL.</param>
    /// <returns>Whether something holds it.</returns>
    /// <remarks>
    /// Not retail: an installation without the chosen language has English mounted in its place, so English is asked after it.
    /// </remarks>
    public static bool TryGet(ResourceRegistry resources, string key, string? language, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? text)
    {
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(key);
        string chosen = language ?? LanguageCVars.Directory;
        if (resources.TryGetEntry("GLOBAL:" + key, out ResourceEntry? entry)
            || resources.TryGetEntry("LOCAL:" + chosen + "/" + key, out entry)
            || (!string.Equals(chosen, MenuStringTable.DefaultLanguageDirectory, StringComparison.OrdinalIgnoreCase)
                && resources.TryGetEntry("LOCAL:" + MenuStringTable.DefaultLanguageDirectory + "/" + key, out entry)))
        {
            ReadOnlySpan<byte> bytes = entry.Data.Span;
            int end = bytes.IndexOf((byte)0);
            text = System.Text.Encoding.Latin1.GetString(end < 0 ? bytes : bytes[..end]);
            return true;
        }

        text = null;
        return false;
    }
}
