using OpenIGI.Releases.Maps;
using OpenIGI.Editor.Core.Commands;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Editor.Core.Missions;
using OpenIGI.Core.Numerics;
using OpenIGI.Editor.Viewport;
using OpenIGI.UI.Editor.Actions;

namespace OpenIGI.Editor;

/// <summary>The editor's console verbs (<c>editor select|find|move|turn|pick|sculpt|graph|do</c>), queued and run in order.</summary>
internal sealed partial class EditorSession
{
    /// <inheritdoc/>
    public string? RunCommand(IReadOnlyList<string> arguments)
    {
        // editor automation [start [port] | stop | status | tools]: the editor's tools served to programs on this machine.
        if (arguments is [string automationVerb, ..] && automationVerb.Equals("automation", StringComparison.OrdinalIgnoreCase))
        {
            return AutomationCommand(arguments);
        }

        if (RunImportCommand(arguments) is { } importing)
        {
            return importing;
        }

        if (arguments is [string run, string id] && run.Equals("do", StringComparison.OrdinalIgnoreCase))
        {
            // Run once the mission is open and any selection asked for before it has been made, in the order given.
            EditorAction? action = _root.Actions.All.FirstOrDefault(a => a.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
            if (action is null)
            {
                return $"No editor action '{id}'.";
            }

            _pendingSteps.Enqueue(() =>
            {
                _host.Logger.Information("Editor", action.TryExecute() ? $"Ran {action.Id}." : $"{action.Id} could not run.");
                return true;
            });
            return $"Running {action.Id} once the mission is open.";
        }

        // editor node <title>: the first node of the open graph whose title holds it, selected, so the Inspector shows it.
        if (arguments is [string nodeVerb, _, ..] && nodeVerb.Equals("node", StringComparison.OrdinalIgnoreCase))
        {
            string title = string.Join(' ', arguments.Skip(1));
            _pendingSteps.Enqueue(() =>
            {
                _host.Logger.Information("Editor", _logic.SelectNamed(title) ? $"Selected the {title} node." : $"No node of the open graph is called {title}.");
                return true;
            });
            return $"Selecting the {title} node once the mission is open.";
        }

        // editor graph <name>: the Logic panel opened on the mission graph of that name (or the first whose name holds it).
        if (arguments is [string graphVerb, _, ..] && graphVerb.Equals("graph", StringComparison.OrdinalIgnoreCase))
        {
            string graphName = string.Join(' ', arguments.Skip(1));
            _pendingSteps.Enqueue(() =>
            {
                _dock.Show("logic");
                _host.Logger.Information("Editor", _logic.OpenNamed(graphName) ? $"Opened the {graphName} graph." : $"No graph is named {graphName}.");
                return true;
            });
            return $"Opening the {graphName} graph once the mission is open.";
        }

        // editor rules / editor map [guards | floor <n> | zoom <metres a pixel>] / editor show <panel>: a panel in front, once
        // the mission is open.
        if (arguments is [string panelVerb, ..] && (panelVerb.Equals("rules", StringComparison.OrdinalIgnoreCase) || panelVerb.Equals("map", StringComparison.OrdinalIgnoreCase)
            || (panelVerb.Equals("show", StringComparison.OrdinalIgnoreCase) && arguments.Count == 2)))
        {
            bool isMap = panelVerb.Equals("map", StringComparison.OrdinalIgnoreCase);
            bool allGuards = arguments is [_, string option] && isMap && option.Equals("guards", StringComparison.OrdinalIgnoreCase);
            int? floor = isMap && arguments is [_, string floorWord, string floorNumber] && floorWord.Equals("floor", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(floorNumber, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int f) ? f : null;
            double? zoom = isMap && arguments is [_, string zoomWord, string zoomNumber] && zoomWord.Equals("zoom", StringComparison.OrdinalIgnoreCase)
                && double.TryParse(zoomNumber, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double z) && z > 0 ? z : null;
            string panel = (arguments.Count == 2 && !allGuards && !isMap ? arguments[1] : panelVerb).ToLowerInvariant();
            if (!_dock.Panels.ContainsKey(panel))
            {
                return $"No panel '{panel}'.";
            }

            _pendingSteps.Enqueue(() =>
            {
                if (_workspace.Document is null || _host.IsWarmingUp)
                {
                    return false;
                }

                _dock.Show(panel);
                if (allGuards)
                {
                    _map.ShowAllGuards();
                }

                if (floor is { } storey)
                {
                    _map.ShowFloor(storey);
                }

                if (zoom is { } metresPerPixel)
                {
                    _map.ZoomOnSelection(metresPerPixel);
                }

                return true;
            });
            return $"Showing {panel} once the mission is open.";
        }

        // editor scene new: a new cutscene; editor move <orbit|pushin|flyover|craneup|pan> #<id>: a move round an object.
        if (arguments is [string newVerb, string newWhat] && newVerb.Equals("scene", StringComparison.OrdinalIgnoreCase) && newWhat.Equals("new", StringComparison.OrdinalIgnoreCase))
        {
            _pendingSteps.Enqueue(() =>
            {
                if (_workspace.Document is null || _host.IsWarmingUp)
                {
                    return false;
                }

                _dock.Show("sequencer");
                _dock.Show("viewport");
                _sequencer.MakeScene();
                return true;
            });
            return "Making a cutscene once the mission is open.";
        }

        if (arguments is [string moveVerb, string moveName, string subjectId] && moveVerb.Equals("move", StringComparison.OrdinalIgnoreCase)
            && Enum.TryParse(moveName, ignoreCase: true, out Panels.CameraMove cameraMove))
        {
            _pendingSteps.Enqueue(() =>
            {
                if (_workspace.Document is not { } document || _host.IsWarmingUp)
                {
                    return false;
                }

                if (int.TryParse(subjectId.TrimStart('#'), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int id)
                    && document.EnumerateTasks().FirstOrDefault(t => t.Id == id) is { } subject)
                {
                    _sequencer.Move(cameraMove, subject);
                }

                return true;
            });
            return "Adding the move once the mission is open.";
        }

        // editor prefab save <name...>: the selection kept as a prefab; editor prefab place <name...>: one placed where the view looks.
        if (arguments is [string prefabVerb, string prefabWhat, _, ..] && prefabVerb.Equals("prefab", StringComparison.OrdinalIgnoreCase)
            && (prefabWhat.Equals("save", StringComparison.OrdinalIgnoreCase) || prefabWhat.Equals("place", StringComparison.OrdinalIgnoreCase)))
        {
            string prefabName = string.Join(' ', arguments.Skip(2));
            bool saving = prefabWhat.Equals("save", StringComparison.OrdinalIgnoreCase);
            _pendingSteps.Enqueue(() =>
            {
                if (_workspace.Document is null || _host.IsWarmingUp)
                {
                    return false;
                }

                if (saving)
                {
                    KeepPrefab(prefabName);
                }
                else if (Prefabs.List(_host.Title.Id).FirstOrDefault(p => p.Name.Equals(prefabName, StringComparison.OrdinalIgnoreCase)) is { } chosen)
                {
                    PlacePrefab(chosen);
                }

                return true;
            });
            return saving ? "Keeping the selection once the mission is open." : "Placing the prefab once the mission is open.";
        }

        // editor fencerun <east> <north>: the selected fence run on that far, in metres.
        if (arguments is [string fenceVerb, string fenceX, string fenceY] && fenceVerb.Equals("fencerun", StringComparison.OrdinalIgnoreCase)
            && double.TryParse(fenceX, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double toX)
            && double.TryParse(fenceY, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double toY))
        {
            _pendingSteps.Enqueue(() =>
            {
                if (_workspace.Document is null || _host.IsWarmingUp)
                {
                    return false;
                }

                RunFence(new Vector3d(toX, toY, 0));
                return true;
            });
            return "Running the fence once the mission is open.";
        }

        // editor live on|off: the sequencer's Live.
        if (arguments is [string liveVerb, string liveState] && liveVerb.Equals("live", StringComparison.OrdinalIgnoreCase))
        {
            bool on = liveState.Equals("on", StringComparison.OrdinalIgnoreCase);
            _pendingSteps.Enqueue(() =>
            {
                _sequencer.SetLive(on);
                return true;
            });
            return on ? "Scenes play live." : "Scenes show the shots' path.";
        }

        // editor wait <frames>: the commands after it wait that many frames, for a scripted run to let something play out.
        if (arguments is [string waitVerb, string framesText] && waitVerb.Equals("wait", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(framesText, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int frames))
        {
            int left = frames;
            _pendingSteps.Enqueue(() => --left <= 0);
            return $"Waiting {frames} frames.";
        }

        // editor playtest <pause|run|step [n]|speed x|god|unseen|camera>: the play-test's controls, once playing.
        if (arguments is [string testVerb, _, ..] && testVerb.Equals("playtest", StringComparison.OrdinalIgnoreCase))
        {
            string command = string.Join(' ', arguments.Skip(1));
            _pendingSteps.Enqueue(() =>
            {
                if (!IsPlaying || _host.IsWarmingUp)
                {
                    return false;
                }

                _host.Logger.Information("Editor", $"editor playtest {command}: {_host.PlaytestCommand(command)}");
                return true;
            });
            return $"Play-test '{command}' once playing.";
        }

        // editor play: the sequencer's Play (Space), live where the game can play scenes on the level.
        if (arguments is [string playVerb] && playVerb.Equals("play", StringComparison.OrdinalIgnoreCase))
        {
            _pendingSteps.Enqueue(() =>
            {
                if (_workspace.Document is null || _host.IsWarmingUp)
                {
                    return false;
                }

                _sequencer.PlayOrPause();
                return true;
            });
            return "Playing the scene once the mission is open.";
        }

        // editor shot <n>: the menu of the open scene's nth shot.
        if (arguments is [string shotVerb, string shotNumber] && shotVerb.Equals("shot", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(shotNumber, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int shotIndex))
        {
            _pendingSteps.Enqueue(() =>
            {
                if (_workspace.Document is null || _host.IsWarmingUp)
                {
                    return false;
                }

                _sequencer.ShotMenu(shotIndex);
                return true;
            });
            return "Opening the shot's menu once the mission is open.";
        }

        // editor seek <seconds> [outside]: the sequencer's playhead in the scene it has open; outside, the viewport stands back
        // to show the whole camera path rather than looking through it.
        if (arguments is [string seekVerb, string seekText, ..] && arguments.Count <= 3 && seekVerb.Equals("seek", StringComparison.OrdinalIgnoreCase)
            && double.TryParse(seekText, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double seekTo))
        {
            _pendingSteps.Enqueue(() =>
            {
                if (_workspace.Document is null || _host.IsWarmingUp)
                {
                    return false;
                }

                _sequencer.Seek(seekTo);
                if (arguments.Count == 3)
                {
                    _sequencer.ViewPath();
                }

                return true;
            });
            return "Seeking once the mission is open.";
        }

        if (RunCameraCommand(arguments) is { } cameraSaid)
        {
            return cameraSaid;
        }

        // editor pilot [<n>]: pilots the open scene's nth key (or the selected one), or stops; editor fly <right> <forward> <up>
        // [<yaw degrees>]: the viewport's camera moved by so many metres along its own axes and turned, as flying it does.
        if (arguments is [string pilotVerb, ..] && pilotVerb.Equals("pilot", StringComparison.OrdinalIgnoreCase) && arguments.Count <= 2)
        {
            int? keyNumber = arguments.Count == 2 && int.TryParse(arguments[1], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int n) ? n : null;
            _pendingSteps.Enqueue(() =>
            {
                if (_workspace.Document is null || _host.IsWarmingUp)
                {
                    return false;
                }

                _sequencer.PilotKey(keyNumber);
                _host.Logger.Information("Editor", _sequencer.PilotBanner ?? "Not piloting.");
                return true;
            });
            return "Piloting once the mission is open.";
        }

        if (arguments is [string flyVerb, string rightText, string forwardText, string upText, ..] && flyVerb.Equals("fly", StringComparison.OrdinalIgnoreCase)
            && double.TryParse(rightText, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double right)
            && double.TryParse(forwardText, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double forward)
            && double.TryParse(upText, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double up))
        {
            double yawDegrees = arguments.Count > 4 && double.TryParse(arguments[4], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double y) ? y : 0;
            _pendingSteps.Enqueue(() =>
            {
                if (_host.Camera is not { } view)
                {
                    return false;
                }

                Matrix3f axes = view.Camera.Orientation;
                static Vector3d Along(Vector3f axis) => new(axis.X, axis.Y, axis.Z);
                Vector3d to = view.Position + (Along(axes.Row1) * right) + (Along(axes.Row3) * forward) + (Vector3d.UnitZ * up);
                view.MoveTo(to, view.Yaw + (float)(yawDegrees * Math.PI / 180), view.Pitch);
                return true;
            });
            return "Flying the viewport.";
        }

        // editor scene <#id|name> [seconds]: the sequencer on a cutscene, its playhead at a moment.
        if (arguments is [string sceneVerb, string scene, ..] && sceneVerb.Equals("scene", StringComparison.OrdinalIgnoreCase))
        {
            double at = arguments.Count > 2 && double.TryParse(arguments[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double s) ? s : 0;
            _pendingSteps.Enqueue(() =>
            {
                if (_workspace.Document is null || _host.IsWarmingUp)
                {
                    return false;
                }

                _dock.Show("sequencer");
                _dock.Show("viewport");
                _host.Logger.Information("Editor", _sequencer.Open(scene) ? $"Opened the scene {scene}." : $"No scene {scene}.");
                _sequencer.Seek(at);
                return true;
            });
            return "Opening the scene once the mission is open.";
        }

        // editor link #<id> #<id>: the ways the first object can be wired to the second, as a Ctrl-drag on the map offers them.
        if (arguments is [string linkVerb, string fromId, string toId] && linkVerb.Equals("link", StringComparison.OrdinalIgnoreCase))
        {
            _pendingSteps.Enqueue(() =>
            {
                if (_workspace.Document is not { } document || _host.IsWarmingUp)
                {
                    return false;
                }

                MissionTask? Find(string id) => int.TryParse(id.TrimStart('#'), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int value)
                    ? document.EnumerateTasks().FirstOrDefault(t => t.Id == value)
                    : null;
                if (Find(fromId) is { } from && Find(toId) is { } to)
                {
                    _dock.Show("map");
                    _workspace.Selection.Set([from, to]);
                    _map.OfferLinks(from, to);
                }

                return true;
            });
            return "Offering the links once the mission is open.";
        }

        // editor rule <when> then wait 2 then call Game_X() then do StatusMessage_40.Send: a rule made from one line, in the Rules panel.
        if (arguments is [string ruleVerb, _, ..] && ruleVerb.Equals("rule", StringComparison.OrdinalIgnoreCase))
        {
            string line = string.Join(' ', arguments.Skip(1));
            _pendingSteps.Enqueue(() =>
            {
                if (_workspace.Document is null || _host.IsWarmingUp)
                {
                    return false;
                }

                _dock.Show("rules");
                _host.Logger.Information("Editor", _rules.AddFromLine(line) ? $"Made the rule: {line}" : $"Not a rule: {line}");
                return true;
            });
            return "Making the rule once the mission is open.";
        }

        if (arguments is [string find, ..] && find.Equals("find", StringComparison.OrdinalIgnoreCase) && arguments.Count >= 2)
        {
            string query = string.Join(' ', arguments.Skip(1));
            _dock.Show("content");
            return _content.Find(query) ? $"Found '{query}': {_content.PreviewFacts}" : $"No file name contains '{query}'.";
        }

        // editor config <path>: a config script opened in its form editor, as double-clicking it in Content would.
        if (arguments is [string configVerb, string configPath] && configVerb.Equals("config", StringComparison.OrdinalIgnoreCase))
        {
            string path = configPath.Contains(':', StringComparison.Ordinal) ? configPath : "LOCAL:" + configPath;
            _pendingSteps.Enqueue(() =>
            {
                _content.OpenConfig?.Invoke(path);
                _host.Logger.Information("Editor", $"Opened {path} in its config editor.");
                return true;
            });
            return $"Opening {path} in its config editor once the mission is open.";
        }

        // editor drag <file> <fx> <fy> [drop]: a content file held over the view (fractions of its size), as a mouse drag
        // holds it, or dropped there; "editor drag none" lets it go.
        if (arguments is [string dragVerb, string dragged, ..] && dragVerb.Equals("drag", StringComparison.OrdinalIgnoreCase))
        {
            if (dragged.Equals("none", StringComparison.OrdinalIgnoreCase))
            {
                _viewport.ScriptDrag(null, default);
                return "Let the drag go.";
            }

            if (arguments.Count < 4 || !float.TryParse(arguments[2], System.Globalization.CultureInfo.InvariantCulture, out float fx)
                || !float.TryParse(arguments[3], System.Globalization.CultureInfo.InvariantCulture, out float fy))
            {
                return "editor drag <file> <fx> <fy> [drop], fractions of the view.";
            }

            bool drop = arguments.Count > 4 && arguments[4].Equals("drop", StringComparison.OrdinalIgnoreCase);

            // In turn with the other steps, once the level has settled, its objects are linked and the camera has stopped
            // gliding to where the level puts it (a second, as a scripted pick waits).
            int settled = 0;
            _pendingSteps.Enqueue(() =>
            {
                settled = _host.IsWarmingUp || _live.LinkedCount == 0 ? 0 : settled + 1;
                if (settled < 60)
                {
                    return false;
                }

                if (!_content.Find(dragged) || _content.Selected is not { } file)
                {
                    _host.Logger.Information("Editor", $"editor drag: no file name contains '{dragged}'.");
                    return true;
                }

                _viewport.ScriptDrag(file, new UI.Layout.UiVec2(fx, fy), drop);
                _host.Logger.Information("Editor", string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{(drop ? "Dropped" : "Dragging")} {file.Name} at {fx}, {fy} of the view."));
                return true;
            });
            return string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{(drop ? "Dropping" : "Dragging")} '{dragged}' at {fx}, {fy} of the view once it is up.");
        }

        if (arguments is [string move, string dx, string dy, string dz] && move.Equals("move", StringComparison.OrdinalIgnoreCase))
        {
            // Moves the selection by metres, as a drag of the move gizmo would: for scripted checks.
            System.Globalization.CultureInfo invariant = System.Globalization.CultureInfo.InvariantCulture;
            if (!double.TryParse(dx, System.Globalization.NumberStyles.Float, invariant, out double x)
                || !double.TryParse(dy, System.Globalization.NumberStyles.Float, invariant, out double y)
                || !double.TryParse(dz, System.Globalization.NumberStyles.Float, invariant, out double z))
            {
                return "editor move <dx> <dy> <dz>, in metres.";
            }

            Vector3d by = new(x, y, z);
            _pendingSteps.Enqueue(() => MoveSelection(by));
            return "Moving the selection once something is picked.";
        }

        if (arguments is [string turn, string amount] && turn.Equals("turn", StringComparison.OrdinalIgnoreCase)
            && double.TryParse(amount, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double degrees))
        {
            // Turns the selection about the world's up axis, as a drag of the rotate gizmo's up ring would: for scripted checks.
            _pendingSteps.Enqueue(() => TurnSelection(degrees));
            return string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Turning the selection {degrees}° once something is selected.");
        }

        if (arguments is [string pick] && pick.Equals("pick", StringComparison.OrdinalIgnoreCase))
        {
            // Clicks the middle of the viewport, for scripted checks.
            _pendingPick = true;
            return "Picking at the middle of the view once it is up.";
        }

        if (arguments is [string sculpt, ..] && sculpt.Equals("sculpt", StringComparison.OrdinalIgnoreCase))
        {
            // Paints the terrain brush at the middle of the viewport for a while, as a held stroke would: for scripted
            // checks, which cannot move a mouse.
            bool inverted = arguments.Skip(1).Any(static a => a.Equals("invert", StringComparison.OrdinalIgnoreCase));
            double holdFor = arguments is [_, string time, ..] && double.TryParse(time, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double seconds)
                ? Math.Clamp(seconds, 0.0, 30.0)
                : 1.0;

            // In turn with the other steps, once the level has settled where it puts the camera.
            _pendingSteps.Enqueue(() =>
            {
                if (_host.IsWarmingUp || _host.Terrain is null)
                {
                    return false;
                }

                _host.Logger.Information("Editor", _viewport.SculptAtCentre(holdFor, inverted) ? "Sculpted at the middle of the view." : "No sculptable ground under the middle of the view.");
                return true;
            });
            return string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Sculpting for {holdFor:0.##} s once the view is up.");
        }

        if (arguments is [string brushVerb, ..] && brushVerb.Equals("brush", StringComparison.OrdinalIgnoreCase))
        {
            // Sets the terrain brush for scripted strokes: "brush radius 40", "brush strength 20", "brush layer 2", or several.
            for (int i = 1; i + 1 < arguments.Count; i += 2)
            {
                if (!double.TryParse(arguments[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double value))
                {
                    return $"'{arguments[i + 1]}' is not a number.";
                }

                switch (arguments[i].ToLowerInvariant())
                {
                    case "radius":
                        _terrainTool.Brush.RadiusMetres = Math.Clamp(value, 0.5, 500.0);
                        break;
                    case "layer":
                        _terrainTool.Brush.PaintLayer = (int)value;
                        break;
                    case "strength":
                        _terrainTool.Brush.Strength = Math.Clamp(value, 0.05, 100.0);
                        break;
                    default:
                        return $"The brush has no '{arguments[i]}'; it has radius, strength and layer.";
                }
            }

            return string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Brush: {_terrainTool.Brush.RadiusMetres:0.#} m, paint layer {_terrainTool.Brush.PaintLayer}.");
        }

        if (arguments is [string near, string sx, string sy, ..] && near.Equals("near", StringComparison.OrdinalIgnoreCase)
            && double.TryParse(sx, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double nx)
            && double.TryParse(sy, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double ny))
        {
            // Selects the placed object nearest a point (x y, in metres), or every one within a radius: for scripted edits of
            // objects with no name.
            double radius = arguments is [_, _, _, string r] && double.TryParse(r, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double within)
                ? within
                : 0.0;
            _pendingSteps.Enqueue(() => SelectNear(nx, ny, radius));
            return string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Selecting near ({nx}, {ny}) once the mission is open.");
        }

        // editor publishmap <id> <author> <name...>: the open mission published as Publish Map does, for scripted checks.
        if (arguments is [string publishVerb, string mapId, string author, _, ..] && publishVerb.Equals("publishmap", StringComparison.OrdinalIgnoreCase))
        {
            string title = string.Join(' ', arguments.Skip(3));
            _pendingSteps.Enqueue(() =>
            {
                if (_workspace.Document is null || _host.IsWarmingUp)
                {
                    return false;
                }

                if (MapFolder() is not { } folder || _workspace.Mission is not { } mission)
                {
                    _host.Logger.Warning("Editor", "editor publishmap: the open mission is not one the editor made.");
                    return true;
                }

                (MapManifest manifest, Dictionary<string, byte[]> bytes, IReadOnlyList<string> problems) =
                    PackMap(new MapManifest(MapManifest.CurrentSchema, mapId, title, "Published from a scripted check.", _host.Title.Id, author, mission.Id, folder, []));
                int named = manifest.Files.Count(static f => f.Origin is not null);
                _host.Logger.Information("Editor", string.Create(System.Globalization.CultureInfo.InvariantCulture, $"editor publishmap: {manifest.Files.Count} files, {named} named from the game, {manifest.EmbeddedSize} bytes carried; problems: {(problems.Count == 0 ? "none" : string.Join(" | ", problems))}"));
                if (problems.Count == 0)
                {
                    StartPublishing(manifest, bytes);
                }

                return true;
            });
            return $"Publishing the open mission as '{title}' once it is open.";
        }

        if (arguments is [string make, string from, _, ..] && make.Equals("newmission", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(from, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int baseId))
        {
            // Makes a mission from another, as the New Mission panel does: for scripted checks.
            string title = string.Join(' ', arguments.Skip(2));
            _pendingSteps.Enqueue(() =>
            {
                if (_host.Missions.FirstOrDefault(m => m.Id == baseId) is not { } source)
                {
                    _host.Logger.Warning("Editor", $"No mission {baseId} to make a mission from.");
                    return true;
                }

                int id = _host.Missions.Max(static m => m.Id) + 1;
                CreateMission(new Panels.NewMissionRequest(source, title, id, JoinCampaign: true, Core.Projects.MissionTarget.Retail));
                return true;
            });
            return $"Making mission '{title}' from mission {baseId} once the editor is open.";
        }

        if (arguments is [string game, string titleId, ..] && game.Equals("game", StringComparison.OrdinalIgnoreCase))
        {
            // Switches to another game and opens the editor again there, running what follows as an editor command:
            // "game igi2 wizard newmission retail".
            string[] then = [.. arguments.Skip(2)];
            _host.SwitchTitle(titleId, then.Length > 0 ? [then] : []);
            return $"Switching to {titleId}.";
        }

        if (arguments is [string wizard, string which, ..] && wizard.Equals("wizard", StringComparison.OrdinalIgnoreCase)
            && which.Equals("newmission", StringComparison.OrdinalIgnoreCase))
        {
            // Opens the new-mission wizard, as the menu does, with a target and a name to start on: what a switch of game
            // leaves to run, so the wizard comes back where it was.
            Core.Projects.MissionTarget target = arguments.Count > 2 && arguments[2].Equals("openigi", StringComparison.OrdinalIgnoreCase)
                ? Core.Projects.MissionTarget.OpenIgi
                : Core.Projects.MissionTarget.Retail;
            string named = string.Join(' ', arguments.Skip(3));
            _pendingSteps.Enqueue(() =>
            {
                if (_host.IsWarmingUp)
                {
                    return false;
                }

                OpenNewMission(target, named);
                return true;
            });
            return "Opening the new-mission wizard.";
        }

        if (arguments is not [string verb, ..] || !verb.Equals("select", StringComparison.OrdinalIgnoreCase) || arguments.Count < 2)
        {
            return null;
        }

        // editor select also <name>: added to the selection rather than replacing it.
        bool also = arguments.Count > 2 && arguments[1].Equals("also", StringComparison.OrdinalIgnoreCase);
        string name = string.Join(' ', arguments.Skip(also ? 2 : 1));
        _pendingSteps.Enqueue(() => SelectNamed(name, also));
        return $"Selecting '{name}' once the mission is open.";
    }

    // Steps asked for by command, run in order once the mission is open and the view has been drawn; a step that returns
    // false is tried again next frame.
    private readonly Queue<Func<bool>> _pendingSteps = new();

    // A click at the middle of the view asked for by command, made once the view is up and linked.
    private bool _pendingPick;

    // How many frames the view has been ready for a pending pick.
    private int _pickReadyFrames;

    // Moves the selection by metres, as a drag of the move gizmo would, with whatever it carries; false while nothing
    // movable is selected.
    private bool MoveSelection(Vector3d by)
    {
        if (_workspace.Document is not { } document || _workspace.Selection.Count == 0)
        {
            return false;
        }

        List<MissionTask> moving = [.. _workspace.Selection.Items];
        List<IEditorCommand> moves = [];
        List<string> names = [];
        foreach (MissionTask task in moving.Concat(ObjectCarry.Carried(document, _live, moving)))
        {
            if (TaskPresentation.Position(task) is { } position && TaskPresentation.PositionMetres(task) is { } at && !MissionGraphs.IsGraph(task))
            {
                names.Add(TaskPresentation.Name(task));
                Vector3d to = at + by;
                moves.Add(SetParameterCommand.Numbers(document, task, position.Name, [WorldUnits.FromMetres(to.X), WorldUnits.FromMetres(to.Y), WorldUnits.FromMetres(to.Z)]));
            }
        }

        if (moves.Count == 0)
        {
            return false;
        }

        _workspace.Execute(moves.Count == 1 ? moves[0] : new CompositeCommand("Move", moves));
        _host.Logger.Information("Editor", string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Moved {moves.Count} object(s) by ({by.X}, {by.Y}, {by.Z}) m: {string.Join(", ", names)}."));
        return true;
    }

    // Turns the selection about the up axis and writes it as the rotate gizmo does (a heading alone for a type that keeps
    // one), swinging what it carries round with it.
    private bool TurnSelection(double degrees)
    {
        if (_workspace.Selection.Primary is not { } turning || _workspace.Document is not { } document
            || TaskPresentation.Orientation(turning) is not { } orientation)
        {
            return false;
        }

        Matrix3f world = Matrix3f.RotationAxis(new Vector3d(0, 0, 1), (float)(degrees * Math.PI / 180.0));
        Matrix3f turned = TaskPresentation.OrientationMatrix(turning) * world.Transposed();
        Vector3f angles = turned.ToEngineEulerAngles();
        SetParameterCommand turn = TaskPresentation.TurnsAboutUpOnly(turning)
            ? SetParameterCommand.Numbers(document, turning, orientation.Name, [angles.Z])
            : SetParameterCommand.Numbers(document, turning, orientation.Name, [angles.X, angles.Y, angles.Z]);
        IReadOnlyList<MissionTask> carried = ObjectCarry.Carried(document, _live, [turning]);
        _workspace.Execute(carried.Count == 0 || TaskPresentation.PositionMetres(turning) is not { } pivot
            ? turn
            : new CompositeCommand(turn.Name, [turn, .. ObjectCarry.Turn(document, ObjectCarry.Snapshot(carried), pivot, world)]));
        _host.Logger.Information("Editor", string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Turned {TaskPresentation.Name(turning)} {degrees}° with {carried.Count} carried: {orientation.Name} now {angles.X:0.###}, {angles.Y:0.###}, {angles.Z:0.###}."));
        return true;
    }

    // The object a script names, selected and framed; in turn with the other scripted steps.
    private bool SelectNamed(string name, bool adding = false)
    {
        if (_workspace.Document is not { } document)
        {
            return false;
        }

        // 'first <Type>' is the first task of a type, for a task with neither label nor id.
        if (name.StartsWith("first ", StringComparison.OrdinalIgnoreCase)
            && document.EnumerateTasks().FirstOrDefault(t => t.TypeName.Equals(name[6..].Trim(), StringComparison.OrdinalIgnoreCase)) is { } firstOfType)
        {
            _workspace.Selection.Set(adding ? [.. _workspace.Selection.Items.Where(t => !ReferenceEquals(t, firstOfType)), firstOfType] : [firstOfType]);
            _viewport.Frame(firstOfType);
            _host.Logger.Information("Editor", $"Selected {TaskPresentation.Name(firstOfType)}.");
            return true;
        }

        // '#12' is the task with id 12, for tasks with no label such as AI graphs.
        int id = -1;
        bool byId = name.StartsWith('#') && int.TryParse(name.AsSpan(1), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out id);
        MissionTask? task = byId
            ? document.EnumerateTasks().FirstOrDefault(t => t.Id == id)
            : document.EnumerateTasks().FirstOrDefault(t => string.Equals(t.Label, name, StringComparison.OrdinalIgnoreCase))
            ?? document.EnumerateTasks().FirstOrDefault(t => t.Label.Contains(name, StringComparison.OrdinalIgnoreCase));
        if (task is null)
        {
            _host.Logger.Warning("Editor", $"No object is called '{name}'.");
            return true;
        }

        _workspace.Selection.Set(adding ? [.. _workspace.Selection.Items.Where(t => !ReferenceEquals(t, task)), task] : [task]);
        _viewport.Frame(task);
        _host.Logger.Information("Editor", $"Selected {TaskPresentation.Name(task)}.");
        return true;
    }

    // The placed object nearest a point on the ground plane, or all within a radius of it.
    private bool SelectNear(double x, double y, double radius)
    {
        if (_workspace.Document is not { } document)
        {
            return false;
        }

        List<(MissionTask Task, double Distance)> placed = [];
        foreach (MissionTask task in document.EnumerateTasks())
        {
            if (task.FindParameter(Game.World.WorldScene.ModelParameter) is not null
                && TaskPresentation.Position(task) is { } position
                && position.TryGetNumbers(out double[] at)
                && at.Length >= 2)
            {
                double dx = WorldUnits.ToMetres(at[0]) - x;
                double dy = WorldUnits.ToMetres(at[1]) - y;
                placed.Add((task, Math.Sqrt((dx * dx) + (dy * dy))));
            }
        }

        MissionTask[] chosen = radius > 0.0
            ? [.. placed.Where(p => p.Distance <= radius).Select(static p => p.Task)]
            : [.. placed.OrderBy(static p => p.Distance).Take(1).Select(static p => p.Task)];
        _workspace.Selection.Set(chosen);
        _host.Logger.Information("Editor", $"Selected {chosen.Length} object(s): {string.Join(", ", chosen.Select(TaskPresentation.Name))}.");
        return true;
    }
}
