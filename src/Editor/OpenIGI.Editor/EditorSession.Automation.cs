using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;
using OpenIGI.Core.Configuration;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Editor.Automation;
using OpenIGI.Editor.Core.Commands;
using OpenIGI.Editor.Core.Missions;
using OpenIGI.Editor.Core.Projects;
using OpenIGI.Editor.Panels;
using OpenIGI.Editor.Viewport;
using OpenIGI.Game.World;
using OpenIGI.Host.Editor;
using OpenIGI.Mcp;
using OpenIGI.UI.Layout;

namespace OpenIGI.Editor;

/// <summary>
/// The editor's automation: its tools, run on the editor's own thread between frames, and served to programs on this
/// machine over the Model Context Protocol while <c>ed_automation</c> is on (or <c>editor automation start</c> asks).
/// </summary>
internal sealed partial class EditorSession
{
    private const int AutomationFrameBudgetMilliseconds = 12;

    private readonly EditorThread _automationThread = new();
    private AutomationToolbox? _toolbox;

    /// <summary>Gets whether the host's pictures can be read back for automation's renders.</summary>
    internal bool DrawsPictures { get; init; } = true;
    private McpHttpTransport? _automationHttp;
    private ToolCallRecord? _lastAutomationCall;
    private float _automationShownSeconds;

    /// <summary>Gets the editor's tools, made on first use.</summary>
    internal AutomationToolbox Toolbox => _toolbox ??= MakeToolbox();

    /// <summary>Gets the server the tools are offered through: the one the HTTP endpoint and a headless host's standard streams answer from.</summary>
    private static DesignLibrary Library { get; } = new();

    internal McpServer AutomationProtocol => _automationProtocol ??= AutomationServer.Create(Toolbox, Library, Library, BuildVersion(), _host.Logger);

    private McpServer? _automationProtocol;

    private static string BuildVersion() =>
        typeof(EditorSession).Assembly.GetName().Version?.ToString() ?? "0.0.0";

    private AutomationToolbox MakeToolbox()
    {
        AutomationContext context = new(new SessionBridge(this), new WorldBridge(this));
        AutomationToolbox toolbox = new(AutomationServer.StandardTools(_host.Authoring).Concat(EditorTools()), context, _automationThread, _host.Logger);
        toolbox.Called += record =>
        {
            _lastAutomationCall = record;
            _automationShownSeconds = 4f;
            _host.Logger.Information(AutomationToolbox.LogCategory, $"{record.Tool}: {record.Summary}");
        };
        return toolbox;
    }

    // The tools that need the running game and the editor's own machinery, beside the standard ones.
    private IEnumerable<AutomationTool> EditorTools() =>
        TerrainTools.All(_host).Concat(GuardTools()).Concat(PlayTools());

    // Each frame: what automation has posted runs here, on the editor's thread, within a budget so the editor stays smooth.
    private void PumpAutomation(float elapsedSeconds)
    {
        _automationThread.Pump(TimeSpan.FromMilliseconds(AutomationFrameBudgetMilliseconds));
        _automationShownSeconds -= elapsedSeconds;
        if (EditorCVars.Automation.Value && _automationHttp is null && !_automationFailed)
        {
            StartAutomation((int)EditorCVars.AutomationPort.Value);
        }
        else if (!EditorCVars.Automation.Value && _automationHttp is not null && !_automationAskedOutright)
        {
            StopAutomation();
        }
    }

    private bool _automationFailed;
    private bool _automationAskedOutright;

    /// <summary>Starts serving the tools over HTTP on this machine.</summary>
    /// <param name="port">The port.</param>
    /// <returns>What to tell the person who asked.</returns>
    private string StartAutomation(int port)
    {
        if (_automationHttp is { } running)
        {
            return $"Automation is already served at {running.Endpoint}.";
        }

        if (port is < 1 or > 65535)
        {
            return "The automation port must be between 1 and 65535.";
        }

        McpHttpTransport? http = null;
        try
        {
            http = new McpHttpTransport(AutomationProtocol, port, KeptToken(), _host.Logger);
            http.Start();
            string file = WriteConnection(http);
            _automationHttp = http;
            _automationFailed = false;
            _host.Logger.Information(AutomationToolbox.LogCategory, $"Serving the editor's tools at {http.Endpoint}; the connection is in {file}.");
            Notify($"Automation on at {http.Endpoint}.");
            return $"Serving the editor's tools at {http.Endpoint}. Bearer token and a client entry are in {file}.";
        }
        catch (Exception error) when (error is HttpListenerException or IOException or UnauthorizedAccessException)
        {
            _automationFailed = true;
            _host.Logger.Warning(AutomationToolbox.LogCategory, $"Could not serve on port {port}: {error.Message}");
            return $"Could not serve on port {port}: {error.Message}";
        }
        finally
        {
            if (!ReferenceEquals(http, _automationHttp))
            {
                http?.Dispose();
            }
        }
    }

    private string StopAutomation()
    {
        if (_automationHttp is not { } running)
        {
            return "Automation is not being served.";
        }

        running.Dispose();
        _automationHttp = null;
        _automationAskedOutright = false;
        return "Stopped serving the editor's tools.";
    }

    private static string ConnectionPath => Path.Combine(SettingsPaths.GetUserDirectory(), "editor", "automation.json");

    // The token the last session served with, so a client set up once keeps working from one session to the next; none (a
    // fresh one is made) when there was none. Deleting the connection file makes a new one.
    private static string? KeptToken()
    {
        try
        {
            return File.Exists(ConnectionPath)
                && JsonNode.Parse(File.ReadAllText(ConnectionPath))?["mcpServers"]?[AutomationServer.Name]?["headers"]?["Authorization"]?.GetValue<string>() is { } header
                && header.StartsWith("Bearer ", StringComparison.Ordinal) && header.Length > "Bearer ".Length + 16
                    ? header["Bearer ".Length..]
                    : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    // The address and token, where a client (or a person setting one up) finds them: a client entry ready to paste.
    private static string WriteConnection(McpHttpTransport http)
    {
        string path = ConnectionPath;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        JsonObject entry = new()
        {
            ["mcpServers"] = new JsonObject
            {
                [AutomationServer.Name] = new JsonObject
                {
                    ["type"] = "http",
                    ["url"] = http.Endpoint,
                    ["headers"] = new JsonObject { ["Authorization"] = $"Bearer {http.Token}" },
                },
            },
        };
        File.WriteAllText(path, entry.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
        return path;
    }

    // editor automation [start [port] | stop | status | tools]
    private string AutomationCommand(IReadOnlyList<string> arguments)
    {
        string verb = arguments.Count > 1 ? arguments[1].ToLowerInvariant() : "status";
        switch (verb)
        {
            case "start":
                _automationAskedOutright = true;
                int port = arguments.Count > 2 && int.TryParse(arguments[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int p) ? p : (int)EditorCVars.AutomationPort.Value;
                return StartAutomation(port);
            case "stop":
                return StopAutomation();
            case "tools":
                return string.Join(Environment.NewLine, Toolbox.All.OrderBy(static t => t.Group, StringComparer.Ordinal).ThenBy(static t => t.Name, StringComparer.Ordinal).Select(static t => $"{t.Group,-10} {t.Name}"));
            default:
                return _automationHttp is { } running
                    ? $"Serving {Toolbox.All.Count} tools at {running.Endpoint}."
                    : $"Not serving; 'editor automation start' or ed_automation 1 serves {Toolbox.All.Count} tools.";
        }
    }

    private void DisposeAutomation()
    {
        _automationThread.Dispose();
        _automationHttp?.Dispose();
        _automationHttp = null;
    }

    // While automation works, a line over the status bar says what it did last, so the person at the editor can follow.
    private string? AutomationStatus() =>
        _lastAutomationCall is { } call && _automationShownSeconds > 0f
            ? $"Automation: {call.Tool}{(call.Succeeded ? string.Empty : " (failed)")} — {call.Summary}"
            : null;

    /// <summary>The editor as the tools see it.</summary>
    private sealed class SessionBridge(EditorSession editor) : IAutomationSession
    {
        private int? _opening;

        public string TitleId => editor._host.Title.Id;

        public IReadOnlyList<AutomationMission> Missions =>
            [.. editor._host.Missions.Select(Describe)];

        public AutomationMission? OpenMission => editor._host.Mission is { } m ? Describe(m) : null;

        // The level pack is the last the mission opens (the common pack comes first); its device prefix is dropped.
        private AutomationMission Describe(MissionDescriptor m) =>
            new(m.Id, editor._host.MissionName(m), m.MissionDirectory, m.GameMode, m.PacksToOpen is [.., var level] ? StripDevice(level.ToString()[..^".mtp".Length]) : null);

        private static string StripDevice(string path) => path.IndexOf(':', StringComparison.Ordinal) is var colon and > 0 ? path[(colon + 1)..] : path;

        public bool IsLoading
        {
            get
            {
                if (_opening is { } wanted && editor._host.Mission?.Id == wanted && !editor._host.IsWarmingUp)
                {
                    _opening = null;
                }

                // Until the loading card has left the picture too: a level that is up but still under the card would be
                // rendered with the card over it.
                return _opening is not null || editor._host.IsWarmingUp || editor._host.IsLoadCardShowing
                    || (editor._host.Mission is not null && editor._workspace.Document is null && editor._workspace.LoadError is null);
            }
        }

        public string? LoadError => editor._workspace.LoadError;

        public MissionDocument? Document => editor._workspace.Document;

        public EditHistory History => editor._workspace.History;

        public IMissionFacts Facts { get; } = new EditorMissionFacts(editor._host, editor._workspace, editor.WrittenOnSave);

        public string? ProjectDirectory => editor._workspace.Project.Root;

        public Core.Graphs.GraphLayout? Logic => editor._workspace.Document is null ? null : editor._workspace.Logic.Layout;

        public Core.Graphs.MissionGraph? Graph => editor._workspace.Logic.Graph;

        public string? MissionText(string key) => editor._host.MissionText(key);

        public byte[]? ReadGameFile(string gamePath)
        {
            Core.Projects.EditorProject project = editor._workspace.Project;
            if (project.Has(gamePath))
            {
                return File.ReadAllBytes(project.PathFor(gamePath));
            }

            if (editor._host.Files.TryOpenRead("LOCAL:" + gamePath.Replace('\\', '/').TrimStart('/'), out Stream? stream))
            {
                using (stream)
                using (MemoryStream copy = new())
                {
                    stream.CopyTo(copy);
                    return copy.ToArray();
                }
            }

            string shipped = Path.Combine(AppContext.BaseDirectory, "Assets", gamePath);
            return File.Exists(shipped) ? File.ReadAllBytes(shipped) : null;
        }

        public IReadOnlyList<string> GameFolders(string gamePath)
        {
            try
            {
                return [.. editor._host.Files.EnumerateDirectories("LOCAL:" + gamePath.Replace('\\', '/').Trim('/'))
                    .Select(static d => Path.GetFileName(d.Replace('\\', '/').TrimEnd('/')))
                    .Where(static d => d.Length > 0)
                    .Distinct(StringComparer.OrdinalIgnoreCase)];
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                return [];
            }
        }

        public bool WriteProjectFile(string gamePath, byte[]? bytes)
        {
            Core.Projects.EditorProject project = editor._workspace.Project;
            if (bytes is null)
            {
                File.Delete(project.PathFor(gamePath));
            }
            else
            {
                project.Write(gamePath, bytes);
            }

            // The game reads its text archives once; a new copy is read before the next frame.
            if (gamePath.Replace('\\', '/').TrimStart('/').StartsWith("language/", StringComparison.OrdinalIgnoreCase))
            {
                editor._host.ReloadText();
            }

            return true;
        }

        public IReadOnlyList<MissionTask> Selection
        {
            get => [.. editor._workspace.Selection.Items];
            set => editor._workspace.Selection.Set([.. value]);
        }

        public bool RequestOpen(int missionId)
        {
            if (!editor._host.Missions.Any(m => m.Id == missionId))
            {
                return false;
            }

            _opening = missionId;
            editor._host.OpenMission(missionId);
            return true;
        }

        public bool Save() => editor._workspace.Document is not null && editor.Save();

        public bool ReloadLevel()
        {
            if (editor._workspace.Document is null || (editor._workspace.History.IsDirty && !editor.Save()))
            {
                return false;
            }

            _opening = editor._host.Mission?.Id;
            editor._host.ReloadMission();
            return true;
        }

        public (int? Id, string? Problem) CreateMission(MissionCreation request)
        {
            IReadOnlyList<MissionDescriptor> missions = editor._host.Missions;
            if (missions.FirstOrDefault(m => m.Id == request.FromMissionId) is not { } from)
            {
                return (null, $"The title has no mission {request.FromMissionId}.");
            }

            if (request.Name.Length is 0 or > NewMission.MaximumNameLength)
            {
                return (null, $"A mission's name is 1 to {NewMission.MaximumNameLength} characters.");
            }

            if (request.Blank && !editor._host.Authoring.CanCreateBlankMission)
            {
                return (null, "This game supports copying a whole mission. Starting blank is unavailable.");
            }

            int id = missions.Max(static m => m.Id) + 1;
            BlankGround ground = request.Ground.ToLowerInvariant() switch
            {
                "flat" => BlankGround.Flat,
                "seeded" => BlankGround.Seeded,
                _ => BlankGround.Keep,
            };
            NewMissionRequest made = new(from, request.Name, id, request.JoinCampaign, request.OpenIgiOnly ? MissionTarget.OpenIgi : MissionTarget.Retail)
            {
                Blank = request.Blank,
                Ground = ground,
                Seed = request.Seed,
            };
            if (!editor.CreateMission(made))
            {
                return (null, editor._notice ?? "The mission could not be made.");
            }

            _opening = id;
            return (id, null);
        }

        public void Reveal(MissionTask task) => editor.GoTo(task);

        public void Notify(string message) => editor.Notify(message);
    }

    /// <summary>The running game as the tools see it.</summary>
    private sealed class WorldBridge(EditorSession editor) : IAutomationWorld
    {
        public IReadOnlyList<string> ModelNames => [.. editor._workspace.Values.For(ValueKind.Model).Select(static m => m.Value)];

        // Levels stand at any height (the first game's sit tens of kilometres up), so the ground is found by a drop
        // from far above every level to far below it.
        private const double GroundProbeMetres = 200_000;

        public double? GroundHeight(double xMetres, double yMetres) =>
            editor._host.Ground is { } ground
            && ground.TryDrop(WorldUnits.FromMetres(xMetres), WorldUnits.FromMetres(yMetres), WorldUnits.FromMetres(GroundProbeMetres), WorldUnits.FromMetres(2 * GroundProbeMetres), upward: false, out TerrainGround found)
                ? WorldUnits.ToMetres(found.Height)
                : null;

        public double? SurfaceBelow(Vector3d pointMetres, double reachMetres) => editor._host.SurfaceBelow(pointMetres, reachMetres);

        public bool? Blocked(Vector3d fromMetres, Vector3d toMetres) => editor._host.Blocked(fromMetres, toMetres);

        public (Vector3d Min, Vector3d Max)? ModelBounds(string model) =>
            editor._host.FindModel(model) is { } found ? ModelExtent.Of(found) : null;

        // The capture last asked for. Pictures are taken one after another: each places the camera and waits frames for its
        // picture, so two at once would both be taken from wherever the later one put the camera.
        private Task _capturing = Task.CompletedTask;

        public Task<byte[]?> RenderViewAsync(Vector3d eyeMetres, Vector3d lookAtMetres, int width, int height, double lensTangent)
        {
            Task<byte[]?> render = RenderAfterAsync(_capturing, eyeMetres, lookAtMetres, width, height, lensTangent);
            _capturing = render;
            return render;
        }

        private async Task<byte[]?> RenderAfterAsync(Task before, Vector3d eyeMetres, Vector3d lookAtMetres, int width, int height, double lensTangent)
        {
            // Waited on, not rethrown: a picture that failed is its own caller's to hear about.
            await Task.WhenAny(before).ConfigureAwait(true);
            if (editor.IsPlaying)
            {
                throw new ToolException("The mission is being played; stop playing to render the editor's view.");
            }

            if (!editor.DrawsPictures)
            {
                return null;
            }

            editor._dock.Show("viewport");
            editor._viewport.PlaceCamera(eyeMetres, lookAtMetres);
            float? lens = editor._host.LensTangent;
            editor._host.LensTangent = (float)Math.Clamp(lensTangent, 0.05, 5);
            EditorCapture frame;
            try
            {
                if (editor._host.CaptureNextFrame(4) is not { } capturing)
                {
                    return null;
                }

                frame = await capturing.ConfigureAwait(true);
            }
            finally
            {
                editor._host.LensTangent = lens;
            }

            return editor._viewport.WorldRect is { Width: > 1f, Height: > 1f } view
                ? Pictures.CropScalePng(frame, view, width, height)
                : null;
        }

        public Task<(byte[] Png, double West, double South, double East, double North)?> RenderOverheadAsync(int maxPixels)
        {
            if (editor._host.MakeOverheadMap(maxPixels) is not { } map)
            {
                return Task.FromResult<(byte[], double, double, double, double)?>(null);
            }

            using MemoryStream png = new();
            PngWriter.Write(png, map.Pixels, map.Width, map.Height);
            double east = map.WestMetres + (map.Width * map.MetresPerPixel);
            double south = map.NorthMetres - (map.Height * map.MetresPerPixel);
            return Task.FromResult<(byte[], double, double, double, double)?>((png.ToArray(), map.WestMetres, south, east, map.NorthMetres));
        }
    }
}

/// <summary>Pictures for automation: part of a captured frame, scaled and written as a PNG.</summary>
internal static class Pictures
{
    /// <summary>Cuts a rectangle out of a frame, scales it to a size (box-filtered when shrinking) and encodes it.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="area">The rectangle, in window pixels.</param>
    /// <param name="width">The picture's width.</param>
    /// <param name="height">The picture's height.</param>
    /// <returns>The PNG.</returns>
    public static byte[] CropScalePng(EditorCapture frame, UiRect area, int width, int height)
    {
        int x0 = Math.Clamp((int)area.X, 0, frame.Width - 1);
        int y0 = Math.Clamp((int)area.Y, 0, frame.Height - 1);
        int w = Math.Clamp((int)area.Width, 1, frame.Width - x0);
        int h = Math.Clamp((int)area.Height, 1, frame.Height - y0);

        // Keep the view's shape: fit inside the size asked for.
        double scale = Math.Min((double)width / w, (double)height / h);
        int outW = Math.Max(1, (int)(w * scale));
        int outH = Math.Max(1, (int)(h * scale));
        Bgra32[] pixels = new Bgra32[outW * outH];
        for (int y = 0; y < outH; y++)
        {
            int sy0 = y0 + (int)(y / scale);
            int sy1 = Math.Min(y0 + h, Math.Max(sy0 + 1, y0 + (int)((y + 1) / scale)));
            for (int x = 0; x < outW; x++)
            {
                int sx0 = x0 + (int)(x / scale);
                int sx1 = Math.Min(x0 + w, Math.Max(sx0 + 1, x0 + (int)((x + 1) / scale)));
                int r = 0, g = 0, b = 0, n = 0;
                for (int sy = sy0; sy < sy1; sy++)
                {
                    for (int sx = sx0; sx < sx1; sx++)
                    {
                        Bgra32 p = frame.Pixels[(sy * frame.Width) + sx];
                        r += p.R;
                        g += p.G;
                        b += p.B;
                        n++;
                    }
                }

                pixels[(y * outW) + x] = new Bgra32((byte)(b / n), (byte)(g / n), (byte)(r / n), 255);
            }
        }

        using MemoryStream png = new();
        PngWriter.Write(png, pixels, outW, outH);
        return png.ToArray();
    }
}
