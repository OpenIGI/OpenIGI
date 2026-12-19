using System.Globalization;
using System.Text.Json.Nodes;
using OpenIGI.Audio;
using OpenIGI.Engine.Audio;
using OpenIGI.Formats.Sound;
using OpenIGI.Scripting.Qsc;
using OpenIGI.Scripting.Qvm;
using static OpenIGI.Editor.Automation.ToolSchema;

namespace OpenIGI.Editor.Automation.Tools;

/// <summary>
/// A mission's sounds. A sound task (a ConditionalSound, an AmbientArea, a StatusMessage) names a sound <em>definition</em>,
/// which the <c>sounds.qvm</c> scripts declare with <c>DefineSound</c>: how loud, how far it carries, whether it loops, and
/// the sound file it plays. The game's own definitions come first, then the location's (I.G.I. 2), then the mission's, and the
/// first of a name wins.
/// </summary>
internal static class SoundTools
{
    private const string Group = "assets";

    // The group an imported sound is filed in, in the mission's script.
    private const string ImportGroup = "EDITOR SOUNDS";

    // A task's Sound parameter holds sixteen bytes with the terminator.
    private const int MaximumNameLength = 15;

    // The script each sounds folder declares its definitions in.
    private const string ScriptName = "sounds.qvm";

    // Longer than this, a sound is streamed (music, ambience) rather than held in memory.
    private const double StreamedSeconds = 15;

    /// <summary>Gets the tools.</summary>
    /// <returns>The tools.</returns>
    public static IEnumerable<AutomationTool> All()
    {
        yield return new FunctionTool(
            "sounds_list",
            Group,
            ToolEffect.Reads,
            "Lists the sound definitions a sound task can name (a ConditionalSound's or AmbientArea's SoundDef, a StatusMessage's Sound): "
            + "each one's name, its group, where it is declared (the game's common sounds, the location's, or the mission's own), how loud it is, "
            + "how far it carries in metres, and whether it loops.",
            Object(
                null,
                ("filter", String("Only names or groups containing this (any case)."), false),
                ("limit", Integer("The most to list (default 100)."), false)),
            List);

        yield return new FunctionTool(
            "sound_import",
            Group,
            ToolEffect.Edits,
            "Brings a WAV (8/16/24/32-bit or float PCM, any rate; more than two channels keep the first two) into the open mission as a sound "
            + "definition its sound tasks can name, as one undoable step: the sound goes into the mission's sounds folder in the game's own format, "
            + "and its definition into the mission's sounds script. A name the game already defines cannot be used (the game's own would answer). "
            + "Use it as a ConditionalSound's or AmbientArea's SoundDef, or a StatusMessage's Sound; level_reload to hear it.",
            Object(
                null,
                ("path", String("The .wav file's full path."), false),
                ("data", String("Or the .wav's bytes in base64."), false),
                ("name", String("The definition's name (up to 15 letters, digits and _; default the file's name)."), false),
                ("volume", Number("How loud, 0 to 1 (default 1)."), false),
                ("distance", Number("Metres it carries to (default 200; 1000 for a level-wide ambience)."), false),
                ("loop", Boolean("Whether it loops while it plays (default false)."), false),
                ("streamed", Boolean("Stream it rather than hold it in memory (default: when longer than 15 s)."), false)),
            Import);
    }

    /// <summary>Gets whether the open mission's sounds scripts define a name.</summary>
    /// <param name="context">The context.</param>
    /// <param name="name">The definition's name.</param>
    /// <returns>Whether a sound task naming it would find it.</returns>
    internal static bool Defines(AutomationContext context, string name) =>
        Scripts(context).Any(s => Read(context, s.Path, s.Where).Any(d => d.Name == name));

    private static ToolOutcome List(AutomationContext context, ToolArguments arguments)
    {
        string? filter = arguments.OptionalString("filter");
        int limit = arguments.OptionalInteger("limit") ?? 100;
        List<Definition> all = [.. Scripts(context).SelectMany(s => Read(context, s.Path, s.Where))];
        List<Definition> matching = [.. all.Where(d => filter is null
            || d.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)
            || d.Group.Contains(filter, StringComparison.OrdinalIgnoreCase))];
        JsonArray sounds = [];
        foreach (Definition d in matching.Take(limit))
        {
            sounds.Add((JsonNode)new JsonObject
            {
                ["name"] = d.Name,
                ["group"] = d.Group,
                ["kind"] = d.Kind,
                ["where"] = d.Where,
                ["volume"] = d.Volume,
                ["distance"] = d.Distance,
                ["loop"] = d.Loop,
            });
        }

        return new ToolOutcome(
            string.Create(CultureInfo.InvariantCulture, $"{matching.Count} sound definition(s){(matching.Count > limit ? $", the first {limit} listed" : string.Empty)}."),
            new JsonObject { ["total"] = matching.Count, ["sounds"] = sounds });
    }

    private static ToolOutcome Import(AutomationContext context, ToolArguments arguments)
    {
        AutomationMission mission = context.Session.OpenMission ?? throw new ToolException("No mission is open.");
        byte[] wav = arguments.FileBytes("a .wav file");
        string name = (arguments.OptionalString("name") ?? (arguments.OptionalString("path") is { } path ? Path.GetFileNameWithoutExtension(path) : null)
            ?? throw new ToolException("Give the sound a 'name'.")).ToLowerInvariant();
        if (name.Length is 0 or > MaximumNameLength || !name.All(static c => char.IsAsciiLetterOrDigit(c) || c == '_'))
        {
            throw new ToolException($"'{name}' is not a sound name: up to {MaximumNameLength} letters, digits and _.");
        }

        string directory = mission.Directory.Replace('\\', '/').TrimEnd('/');
        string scriptPath = $"{directory}/sounds/{ScriptName}";
        if (Scripts(context).Where(s => s.Path != scriptPath).SelectMany(s => Read(context, s.Path, s.Where)).FirstOrDefault(d => d.Name == name || string.Equals(d.BankKey, name, StringComparison.OrdinalIgnoreCase)) is { } taken)
        {
            throw new ToolException($"The game already has '{name}' ({taken.Where}, group {taken.Group}): its own would play. Choose another name.");
        }

        if (!WavPcm.TryReadForGame(wav, out AudioFormat format, out byte[] pcm, out string? problem))
        {
            throw new ToolException($"The sound could not be read: {problem}.");
        }

        double seconds = pcm.Length / (double)(format.SampleRate * format.Channels * format.BitsPerSample / 8);
        bool streamed = arguments.Boolean("streamed", fallback: seconds > StreamedSeconds);
        byte[] sound = IlsfWriter.WritePcm(pcm, format.SampleRate, format.Channels, format.BitsPerSample, streamed);
        double volume = Math.Clamp(arguments.OptionalNumber("volume") ?? 1, 0, 1);
        double distance = arguments.OptionalNumber("distance") ?? 200;
        bool loop = arguments.Boolean("loop", fallback: false);
        if (distance <= 0)
        {
            throw new ToolException("'distance' is metres above nought.");
        }

        byte[]? before = context.Session.ReadGameFile(scriptPath);
        bool replaces = before is not null && Read(context, scriptPath, "mission").Any(d => d.Name == name);
        byte[] script = WithDefinition(before, DefineSound(name, volume, distance, loop));
        ProjectFiles.Write(context, [($"{directory}/sounds/{name}.wav", sound), (scriptPath, script)], $"Import sound {name}");
        return new ToolOutcome(
            string.Create(
                CultureInfo.InvariantCulture,
                $"Imported '{name}' ({seconds:0.0} s, {format.SampleRate} Hz, {format.Channels} channel(s){(streamed ? ", streamed" : string.Empty)}){(replaces ? ", in place of the mission's own" : string.Empty)}. ")
                + "Name it as a ConditionalSound's or AmbientArea's SoundDef, or a StatusMessage's Sound; level_reload to hear it.",
            new JsonObject
            {
                ["name"] = name,
                ["seconds"] = Math.Round(seconds, 2),
                ["sampleRate"] = format.SampleRate,
                ["channels"] = format.Channels,
                ["streamed"] = streamed,
                ["volume"] = volume,
                ["distance"] = distance,
                ["loop"] = loop,
                ["replaced"] = replaces,
            });
    }

    // DefineSound(name, BANK KEY, offset x, y, z, volume, nearest, farthest, gain, pitch, bank-key parameters: none, loop),
    // as the shipped scripts write it.
    private static QscCall DefineSound(string name, double volume, double distance, bool loop) =>
        new(SoundDefinitionRegistry.DefineSoundNative,
        [
            new QscStringLiteral(name),
            new QscStringLiteral(name.ToUpperInvariant()),
            new QscIntLiteral(0),
            new QscIntLiteral(0),
            new QscIntLiteral(0),
            new QscRealLiteral((float)volume),
            new QscIntLiteral(0),
            new QscRealLiteral((float)distance),
            new QscIntLiteral(-1),
            new QscIntLiteral(-1),
            new QscIntLiteral(-1),
            new QscIntLiteral(-1),
            new QscSymbol(loop ? "TRUE" : "FALSE"),
        ]);

    // The mission's script with a definition put in its editor group, any earlier one of that name taken out.
    private static byte[] WithDefinition(byte[]? existing, QscCall definition)
    {
        string name = ((QscStringLiteral)definition.Arguments[0]).Value;
        QscScript script = existing is null ? new QscScript([], QvmProgram.IgiVersion) : QscDecompiler.Decompile(existing);
        List<QscStatement> statements = [];
        bool filed = false;
        foreach (QscStatement statement in script.Statements)
        {
            if (statement is not QscExpressionStatement { Expression: QscCall call })
            {
                statements.Add(statement);
                continue;
            }

            if (Without(call, name) is not { } kept)
            {
                continue;
            }

            if (!filed && kept is { Name: SoundDefinitionRegistry.DefineGroupNative, Arguments: [QscStringLiteral { Value: ImportGroup }, ..] })
            {
                kept = new QscCall(kept.Name, [.. kept.Arguments, definition]);
                filed = true;
            }

            statements.Add(new QscExpressionStatement(kept));
        }

        if (!filed)
        {
            statements.Add(new QscExpressionStatement(new QscCall(SoundDefinitionRegistry.DefineGroupNative, [new QscStringLiteral(ImportGroup), definition])));
        }

        return QscCompiler.Compile(new QscScript(statements, script.Version)
        {
            RequestedStackSizeBytes = script.RequestedStackSizeBytes,
            RequestedMaxLocals = script.RequestedMaxLocals,
            FileInfo = script.FileInfo,
        });
    }

    // A definition call without any definition of a name (a group keeps its other members); null when it is that definition.
    private static QscCall? Without(QscCall call, string name)
    {
        if (call.Name != SoundDefinitionRegistry.DefineGroupNative)
        {
            return call.Arguments is [QscStringLiteral { Value: var own }, ..] && own == name ? null : call;
        }

        List<QscExpression> members = [];
        foreach (QscExpression argument in call.Arguments)
        {
            if (argument is QscCall member)
            {
                if (Without(member, name) is { } kept)
                {
                    members.Add(kept);
                }
            }
            else
            {
                members.Add(argument);
            }
        }

        return new QscCall(call.Name, members);
    }

    // The sounds scripts the open mission loads, in the order the game loads them.
    private static IEnumerable<(string Path, string Where)> Scripts(AutomationContext context)
    {
        yield return ($"common/sounds/{ScriptName}", "common");
        if (context.Session.OpenMission is { } mission)
        {
            string directory = mission.Directory.Replace('\\', '/').TrimEnd('/');
            int slash = directory.LastIndexOf('/');
            if (context.Session.TitleId == "igi2" && slash > 0)
            {
                yield return ($"{directory[..slash]}/common/sounds/{ScriptName}", "location");
            }

            yield return ($"{directory}/sounds/{ScriptName}", "mission");
        }
    }

    // A script's definitions, groups walked in order.
    private static List<Definition> Read(AutomationContext context, string path, string where)
    {
        List<Definition> found = [];
        if (context.Session.ReadGameFile(path) is not { } bytes)
        {
            return found;
        }

        QscScript script;
        try
        {
            script = QscDecompiler.Decompile(bytes);
        }
        catch (Exception error) when (error is InvalidDataException or QvmFormatException or ArgumentException)
        {
            return found;
        }

        foreach (QscStatement statement in script.Statements)
        {
            if (statement is QscExpressionStatement { Expression: QscCall call })
            {
                CollectDefinitions(call, string.Empty, where, found);
            }
        }

        return found;
    }

    private static void CollectDefinitions(QscCall call, string group, string where, List<Definition> found)
    {
        if (call.Arguments is not [QscStringLiteral { Value: var name }, ..])
        {
            return;
        }

        if (call.Name == SoundDefinitionRegistry.DefineGroupNative)
        {
            foreach (QscCall member in call.Arguments.OfType<QscCall>())
            {
                CollectDefinitions(member, name, where, found);
            }

            return;
        }

        string kind = call.Name switch
        {
            SoundDefinitionRegistry.DefineSoundNative => "sound",
            SoundDefinitionRegistry.DefineGraphNative => "graph",
            SoundDefinitionRegistry.DefineTriggerOnceNative => "trigger",
            _ => string.Empty,
        };
        if (kind.Length == 0)
        {
            return;
        }

        int loopArgument = kind == "trigger" ? 13 : 12;
        found.Add(new Definition(
            name,
            call.Arguments.Count > 1 && call.Arguments[1] is QscStringLiteral { Value: var key } ? key : string.Empty,
            group,
            kind,
            where,
            Figure(call, 5),
            Figure(call, 7),
            kind == "graph" || (call.Arguments.Count > loopArgument && call.Arguments[loopArgument] is QscSymbol { Name: "TRUE" } or QscIntLiteral { Value: not 0 })));
    }

    private static double? Figure(QscCall call, int index) => call.Arguments.Count > index
        ? call.Arguments[index] switch
        {
            QscIntLiteral { Value: var i } => i,
            QscRealLiteral { Value: var r } => Math.Round(r, 3),
            _ => null,
        }
        : null;

    private sealed record Definition(string Name, string BankKey, string Group, string Kind, string Where, double? Volume, double? Distance, bool Loop);
}
