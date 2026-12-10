using System.Globalization;
using System.Text;

namespace OpenIGI.Game.MapLogic;

/// <summary>One thing a map-logic task sends when something happens to it: an input, to every task of a name, after a delay.</summary>
/// <param name="Event">What makes it send (<c>OnTrigger</c>, <c>OnFullyOpen</c>…).</param>
/// <param name="Target">The name of the tasks it is sent to.</param>
/// <param name="Input">What they are told (<c>Use</c>, <c>Open</c>, <c>Enable</c>…).</param>
/// <param name="Parameter">What goes with it, or empty.</param>
/// <param name="DelaySeconds">How long after the event it arrives.</param>
/// <param name="Times">How many times it is sent at all; 0 or less for every time.</param>
/// <remarks>
/// A task keeps its outputs as one line of text a person can read and edit, entries split by <c>;</c>:
/// <c>Event &gt; Target.Input(Parameter) @ delay x times</c> -- <c>OnTrigger &gt; mousetrap.Use</c>,
/// <c>OnPressed &gt; sinkflow.Toggle @ 10</c>. The parameter, the delay and the count may each be left out.
/// </remarks>
public sealed record MapOutput(string Event, string Target, string Input, string Parameter = "", double DelaySeconds = 0, int Times = 0)
{
    /// <summary>The event every task sends when it fires for its own reason (a trigger entered, a button pressed, a relay told).</summary>
    public const string OnTrigger = "OnTrigger";

    /// <summary>The input every task takes as "do your thing": a door toggles, a relay fires, a volume switches.</summary>
    public const string Use = "Use";

    /// <summary>Reads a task's outputs.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The outputs, in order; entries that do not read are skipped.</returns>
    public static IReadOnlyList<MapOutput> ParseAll(string? text)
    {
        List<MapOutput> outputs = [];
        foreach (string entry in (text ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (TryParse(entry, out MapOutput? output))
            {
                outputs.Add(output);
            }
        }

        return outputs;
    }

    /// <summary>Writes outputs as a task keeps them.</summary>
    /// <param name="outputs">The outputs.</param>
    /// <returns>The text.</returns>
    public static string FormatAll(IEnumerable<MapOutput> outputs) => string.Join("; ", outputs.Select(static o => o.ToString()));

    /// <summary>Reads one output.</summary>
    /// <param name="entry">Its text.</param>
    /// <param name="output">The output.</param>
    /// <returns><see langword="true"/> when it reads.</returns>
    public static bool TryParse(string entry, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out MapOutput? output)
    {
        output = null;
        int arrow = entry.IndexOf('>', StringComparison.Ordinal);
        if (arrow <= 0)
        {
            return false;
        }

        string evt = entry[..arrow].Trim();
        string rest = entry[(arrow + 1)..].Trim();

        int times = 0;
        int x = rest.LastIndexOf(" x ", StringComparison.OrdinalIgnoreCase);
        if (x > 0 && int.TryParse(rest[(x + 3)..].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int count))
        {
            times = count;
            rest = rest[..x].Trim();
        }

        double delay = 0;
        int at = rest.LastIndexOf('@');
        if (at > 0)
        {
            if (!double.TryParse(rest[(at + 1)..].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out delay))
            {
                return false;
            }

            rest = rest[..at].Trim();
        }

        string parameter = string.Empty;
        int open = rest.IndexOf('(', StringComparison.Ordinal);
        if (open > 0 && rest.EndsWith(')'))
        {
            parameter = rest[(open + 1)..^1].Trim();
            rest = rest[..open].Trim();
        }

        int dot = rest.LastIndexOf('.');
        string target = dot > 0 ? rest[..dot].Trim() : rest;
        string input = dot > 0 ? rest[(dot + 1)..].Trim() : Use;
        if (evt.Length == 0 || target.Length == 0 || input.Length == 0)
        {
            return false;
        }

        output = new MapOutput(evt, target, input, parameter, Math.Max(0, delay), times);
        return true;
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        StringBuilder text = new();
        text.Append(Event).Append(" > ").Append(Target).Append('.').Append(Input);
        if (Parameter.Length > 0)
        {
            text.Append('(').Append(Parameter).Append(')');
        }

        if (DelaySeconds > 0)
        {
            text.Append(" @ ").Append(DelaySeconds.ToString("0.###", CultureInfo.InvariantCulture));
        }

        if (Times > 0)
        {
            text.Append(" x ").Append(Times.ToString(CultureInfo.InvariantCulture));
        }

        return text.ToString();
    }
}
