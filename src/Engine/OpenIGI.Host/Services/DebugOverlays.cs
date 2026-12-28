using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Resources;
using OpenIGI.Game;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using OpenIGI.Host.Configuration;
using OpenIGI.Platform;
using OpenIGI.Presentation;
using OpenIGI.Presentation.Cameras;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;

namespace OpenIGI.Host.Services;

/// <summary>What the developer overlays read of the host.</summary>
internal interface IDebugOverlaysHost
{
    /// <summary>Gets what draws the world, or null with no level up.</summary>
    IWorldPresenter? World { get; }

    /// <summary>Gets the free camera, or null with no level up.</summary>
    FreeCamera? Camera { get; }

    /// <summary>Gets what draws the ground, or null for a level with none.</summary>
    ITerrainPresenter? Terrain { get; }

    /// <summary>Gets the level's placed collision, which the crosshair readout is cast against; null for none.</summary>
    ObjectCollisionIndex? Solids { get; }

    /// <summary>Gets the soldiers' bodies, or null before a mission has them.</summary>
    ISoldierBodies? Soldiers { get; }

    /// <summary>Gets the level's actor and hit queries.</summary>
    ISoldierRoster? Roster { get; }

    /// <summary>Gets a value indicating whether the frame is looked at through the player rather than the free camera.</summary>
    bool PlayerMode { get; }

    /// <summary>Gets the title's own player's viewpoint, or null for a title with none.</summary>
    IMissionViewpoint? Viewpoint { get; }

    /// <summary>Gets the panel the overlays are printed on, or null when it did not load.</summary>
    DebugOverlayRenderer? Overlay { get; }

    /// <summary>Gets the sun gizmo, which is drawn over everything while it is up.</summary>
    SunGizmo SunGizmo { get; }

    /// <summary>Gets the content layers, which the texture line reports on.</summary>
    ResourceOverrides Overrides { get; }

    /// <summary>Gets the resource registry, which counts what the overrides replaced.</summary>
    ResourceRegistry Resources { get; }

    /// <summary>Gets the window width the 2D pass projects to, never zero.</summary>
    int SafeWindowWidth { get; }

    /// <summary>Gets the window height the 2D pass projects to, never zero.</summary>
    int SafeWindowHeight { get; }

    /// <summary>Names the lamp under the crosshair, if any.</summary>
    /// <returns>The line to show, or null with no lamp aimed at.</returns>
    string? DescribeAimedLamp();
}

/// <summary>
/// The tools drawn over the frame: the sun gizmo, the F12 overlay with its crosshair readout, and the r_perflog panel, and
/// the one line that reports the world the first time it is drawn.
/// </summary>
/// <param name="device">The device the overlays are drawn through and whose timings they print.</param>
/// <param name="window">The window, whose size the panels are laid out against.</param>
/// <param name="options">The command line, which says whether this is a benchmark.</param>
/// <param name="logger">The log the world's first report goes to.</param>
/// <param name="host">What the overlays read of the host.</param>
internal sealed class DebugOverlays(
    IGraphicsDevice device, IGameWindow window, HostOptions options, IOpenIgiLogger logger, IDebugOverlaysHost host) : IHostService
{
    private MaterialLabelGrid? _labels;
    private bool? _lastPbr;
    private int _lastGround;
    private long _pbrNoticeUntil;

    // Continue the opaque pass's depth selection when a translucent mesh is in front.
    internal MaterialLabelGrid? ForwardLabels => MaterialCVars.MaterialLabels.Value == 0 ? null : _labels;

    internal MaterialLabelGrid? BeginMaterialLabels(in Matrix4f projection)
    {
        if (MaterialCVars.MaterialLabels.Value == 0)
        {
            return null;
        }

        _labels ??= new MaterialLabelGrid();
        _labels.Clear(projection, MaterialCVars.MaterialLabels.Value == 2);
        return _labels;
    }

    // The performance overlay's managed-allocation sampler. The GPU stage timers see none of this: a frame
    // that allocates megabytes churns Gen0 and, on the large-object heap, triggers the Gen2 collections that
    // stall the render thread -- a cost that shows only as a gap between the frame's wall time and the GPU's.
    private long _perfAllocBytes;
    private long _perfAllocTicks;
    private double _perfAllocRate;

    // g_ragdoll_debug's marks, reused frame to frame.
    private readonly List<BoneDebugMark> _boneMarks = [];
    private readonly List<ScreenMark> _screenMarks = [];

    // How far out the bone view looks: a room or two, not the whole level.
    private const double BoneMarkRangeMetres = 30.0;

    // ai_debug's marks, reused frame to frame, and how far out it looks: a compound's worth.
    private readonly List<AiDebugMark> _aiMarks = [];
    private const double AiMarkRangeMetres = 80.0;

    /// <inheritdoc/>
    public string Name => "Debug overlays";

    // Every nearby soldier's bones, named where they sit, and with g_ragdoll_debug 2 the capsules a
    // ragdoll of him collides with -- projected through the eye that is drawing.
    private void DrawBoneMarks(
        FrameLoopState state, Camera3D eye, float tanX, ISoldierBodies soldiers, DebugOverlayRenderer overlay)
    {
        _boneMarks.Clear();
        soldiers.CollectBoneMarks(eye.Position, BoneMarkRangeMetres, GameplayCVars.RagdollDebug.Value > 1, _boneMarks);
        if (_boneMarks.Count == 0 || tanX <= 0f)
        {
            return;
        }

        Matrix3f rows = eye.Orientation;
        Vector3f right = rows.Row1;
        Vector3f up = rows.Row2;
        Vector3f forward = rows.Row3;
        float width = window.Width;
        float height = window.Height;
        float tanY = tanX * height / Math.Max(1f, width);
        float cx = width * 0.5f;
        float cy = height * 0.5f;

        bool Project(Vector3d at, out UI.Layout.UiVec2 screen, out double depth)
        {
            double dx = at.X - eye.Position.X, dy = at.Y - eye.Position.Y, dz = at.Z - eye.Position.Z;
            double x = (dx * right.X) + (dy * right.Y) + (dz * right.Z);
            double y = (dx * up.X) + (dy * up.Y) + (dz * up.Z);
            depth = (dx * forward.X) + (dy * forward.Y) + (dz * forward.Z);
            screen = new UI.Layout.UiVec2(
                cx + (float)(x / Math.Max(depth, 1e-3) / tanX * cx),
                cy - (float)(y / Math.Max(depth, 1e-3) / tanY * cy));
            return depth > 0.05;
        }

        _screenMarks.Clear();
        Bgra32 capsule = Bgra32.FromRgba(255, 170, 40, 80);
        Bgra32 bone = Bgra32.FromRgba(60, 230, 255, 230);

        // Capsules first, so the bones and their names are drawn over them.
        for (int pass = 0; pass < 2; pass++)
        {
            foreach (BoneDebugMark mark in _boneMarks)
            {
                bool isCapsule = mark.Label is null;
                if (isCapsule != (pass == 0)
                    || !Project(mark.From, out UI.Layout.UiVec2 from, out double nearDepth)
                    || !Project(mark.To, out UI.Layout.UiVec2 to, out double farDepth))
                {
                    continue;
                }

                float Radius(double depth) => (float)(mark.Radius / depth / tanX * cx);
                _screenMarks.Add(isCapsule
                    ? new ScreenMark(from, to, Radius(nearDepth), Radius(farDepth), capsule, null)
                    : new ScreenMark(from, to, 0f, 0f, bone, mark.Label));
            }
        }

        device.Set2DProjection(host.SafeWindowWidth, host.SafeWindowHeight);
        state.Batch.Begin();
        overlay.DrawScreenMarks(state.Batch, _screenMarks, window.Width, window.Height);
        state.Batch.End();
    }

    // What the modern AI's guards think (ai_debug), labelled over them and drawn from them, projected through the eye.
    private void DrawAiMarks(
        FrameLoopState state, Camera3D eye, float tanX, ISoldierBodies soldiers, DebugOverlayRenderer overlay)
    {
        _aiMarks.Clear();
        soldiers.CollectAiMarks(eye.Position, AiMarkRangeMetres, GameplayCVars.AiDebug.Value, _aiMarks);
        if (_aiMarks.Count == 0 || tanX <= 0f)
        {
            return;
        }

        Matrix3f rows = eye.Orientation;
        Vector3f right = rows.Row1;
        Vector3f up = rows.Row2;
        Vector3f forward = rows.Row3;
        float width = window.Width;
        float height = window.Height;
        float tanY = tanX * height / Math.Max(1f, width);
        float cx = width * 0.5f;
        float cy = height * 0.5f;

        bool Project(Vector3d at, out UI.Layout.UiVec2 screen)
        {
            double dx = at.X - eye.Position.X, dy = at.Y - eye.Position.Y, dz = at.Z - eye.Position.Z;
            double x = (dx * right.X) + (dy * right.Y) + (dz * right.Z);
            double y = (dx * up.X) + (dy * up.Y) + (dz * up.Z);
            double depth = (dx * forward.X) + (dy * forward.Y) + (dz * forward.Z);
            screen = new UI.Layout.UiVec2(
                cx + (float)(x / Math.Max(depth, 1e-3) / tanX * cx),
                cy - (float)(y / Math.Max(depth, 1e-3) / tanY * cy));
            return depth > 0.05;
        }

        _screenMarks.Clear();
        foreach (AiDebugMark mark in _aiMarks)
        {
            if (!Project(mark.From, out UI.Layout.UiVec2 from) || !Project(mark.To, out UI.Layout.UiVec2 to))
            {
                continue;
            }

            uint c = mark.Color;
            Bgra32 color = Bgra32.FromRgba((byte)(c >> 24), (byte)(c >> 16), (byte)(c >> 8), (byte)c);
            _screenMarks.Add(mark.Label is null
                ? new ScreenMark(from, to, 1f, 1f, color, null)
                : new ScreenMark(from, to, 0f, 0f, color, mark.Label));
        }

        device.Set2DProjection(host.SafeWindowWidth, host.SafeWindowHeight);
        state.Batch.Begin();
        overlay.DrawScreenMarks(state.Batch, _screenMarks, window.Width, window.Height);
        state.Batch.End();
    }

    /// <summary>Draws the tools over the frame: the sun gizmo, the F12 overlay and its crosshair, and the r_perflog panel.</summary>
    /// <param name="state">What the frame loop keeps from one frame to the next.</param>
    /// <param name="eye">The eye the frame was drawn from, which the crosshair readout is cast from.</param>
    /// <param name="cameraIndoors">Whether the eye is under cover, as the weather was told.</param>
    /// <param name="horizontalTangent">The tangent of half the eye's horizontal field of view, for placing marks in the world.</param>
    public void Draw(FrameLoopState state, Camera3D eye, bool cameraIndoors, float horizontalTangent)
    {
        if (host.World is not { } worldPresenter || host.Camera is not { } camera)
        {
            return;
        }

        ObjectCollisionIndex? solids = host.Solids;
        ISoldierBodies? soldiers = host.Soldiers;

        float debugPanelHeight = 0f;
        if (MaterialCVars.MaterialLabels.Value != 0 && _labels is not null && host.Overlay is { IsReady: true } overlay)
        {
            device.Set2DProjection(host.SafeWindowWidth, host.SafeWindowHeight);
            state.Batch.Begin();
            overlay.DrawMaterialLabels(state.Batch, _labels, window.Width, window.Height);
            state.Batch.End();
        }

        if (GameplayCVars.RagdollDebug.Value > 0 && soldiers is not null && host.Overlay is { IsReady: true } boneOverlay)
        {
            device.BeginStageTiming(RenderStage.DebugRendering);
            DrawBoneMarks(state, eye, horizontalTangent, soldiers, boneOverlay);
            device.EndStageTiming();
        }

        if (GameplayCVars.AiDebug.Value > 0 && soldiers is not null && host.Overlay is { IsReady: true } aiOverlay)
        {
            device.BeginStageTiming(RenderStage.DebugRendering);
            DrawAiMarks(state, eye, horizontalTangent, soldiers, aiOverlay);
            device.EndStageTiming();
        }

        // The sun gizmo, over everything, whenever it is up -- not gated on the F12 overlay, since it
        // is a tool being used rather than an inspection panel.
        if (host.SunGizmo.Active)
        {
            device.BeginStageTiming(RenderStage.DebugRendering);
            state.Batch.Begin();
            host.SunGizmo.Draw(state.Batch);
            state.Batch.End();
            device.EndStageTiming();
        }

        // The F12 debug overlay and crosshair. Works in both the walking player and the free (flying)
        // camera: the state lines come from whichever is active, the crosshair readout and the reticle
        // are cast from the eye that is actually drawing.
        if (state.ShowDebug && host.Overlay is { IsReady: true } debugOverlay)
        {
            device.BeginStageTiming(RenderStage.DebugRendering);
            static string I(FormattableString s) => FormattableString.Invariant(s);

            Vector3d originU = new(
                eye.Position.X * WorldScene.UnitsPerMetre,
                eye.Position.Y * WorldScene.UnitsPerMetre,
                eye.Position.Z * WorldScene.UnitsPerMetre);
            Matrix3f orient = eye.Orientation;
            Vector3d fwd = new(orient.M31, orient.M32, orient.M33);
            const double ReachU = 300.0 * WorldScene.UnitsPerMetre;
            Vector3d endU = new(
                originU.X + (fwd.X * ReachU), originU.Y + (fwd.Y * ReachU), originU.Z + (fwd.Z * ReachU));

            string target = "target: (nothing / terrain / sky)";
            string? detect = null;
            double bestT = double.MaxValue;
            if (solids is not null
                && solids.TryIdentify(
                    originU,
                    endU,
                    out string objLabel,
                    out WorldPlacement? objPlacement,
                    out WorldRayHit objHit))
            {
                bestT = objHit.Distance;

                // The texture, from the RENDER mesh, because mat= cannot give it. The contact
                // above is on the collision mesh and names a game-material row -- SoftMetal,
                // Glass -- which drives bullets and decals and is read by nothing in the
                // renderer. What the renderer reads is materials.json, keyed by texture name,
                // and until this line there was no way to learn that name from inside the game:
                // somebody wanting to say "this pane is glass" had to guess which of a level's
                // hundred numbered textures they were looking at.
                string surface =
                    objPlacement is not null
                    && RenderSurfaceProbe.TryFindTexture(
                        objPlacement,
                        originU,
                        new Vector3d(endU.X - originU.X, endU.Y - originU.Y, endU.Z - originU.Z),
                        out string objTexture,
                        out _)
                        ? objTexture
                        : "?";

                target = I($"target: OBJECT {objLabel} @ {objHit.Distance / WorldScene.UnitsPerMetre:F1}m ({objHit.Position.X:F0}, {objHit.Position.Y:F0}, {objHit.Position.Z:F0}) mat={objHit.Material} tex={surface}");
            }

            if (host.Roster is { } roster
                && roster.TryPick(originU, fwd, ReachU, out string botName, out double botT, out Vector3d feetU, out int botZone)
                && botT < bestT)
            {
                // The floor the game's collision puts under this soldier's feet — so a sunk guard shows
                // its feet Z below the floor Z, and a correct one shows them level.
                string floor = "?";
                if (solids is not null)
                {
                    Vector3d fTop = new(feetU.X, feetU.Y, feetU.Z + 2048.0);
                    Vector3d fBot = new(feetU.X, feetU.Y, feetU.Z - (10.0 * WorldScene.UnitsPerMetre));
                    if (solids.TryIdentify(fTop, fBot, out string floorLbl, out WorldRayHit floorHit))
                    {
                        floor = I($"{floorHit.Position.Z:F0} ({floorLbl} mat{floorHit.Material}) Δ={(feetU.Z - floorHit.Position.Z) / WorldScene.UnitsPerMetre:F2}m");
                    }
                }

                string describedBot = ModelNameRegistry.DescribeModel(botName);
                target = I($"target: SOLDIER {describedBot} zone={HumanDamage.ZoneName(botZone)} feetZ={feetU.Z:F0} floorZ={floor}");
            }

            // Whatever soldier the crosshair is on, ask its brain which detection gate is (not) passing
            // against the point the guards actually test -- the player's own eye in engine units, the same
            // point soldiers.Tick is fed.
            Vector3d watchedEye = host.PlayerMode && host.Viewpoint?.EyeUnits is { } playerEye
                ? playerEye
                : camera.Position;
            if (host.Roster is { } actors
                && actors.TryDetectionInfo(originU, fwd, ReachU, watchedEye, out string detectInfo))
            {
                detect = detectInfo;
            }

            List<string> lines;
            if (host.PlayerMode && host.Viewpoint?.DebugLines() is { } walking)
            {
                lines = [.. walking, target];

                // Where the frame was drawn from, when that is not the walking eye -- the camera over a dead body, the orbit
                // round a climber -- and the sector the cull found it in, which together say why a view lost its rooms.
                Vector3d drawnFrom = eye.Position * WorldScene.UnitsPerMetre;
                if (host.Viewpoint.EyeUnits is not { } walkingEye || (walkingEye - drawnFrom).Length > 1.0)
                {
                    lines.Add(I($"view units ({drawnFrom.X:F0}, {drawnFrom.Y:F0}, {drawnFrom.Z:F0})"));
                }

                if (worldPresenter.Visibility?.DescribeView() is { } walkingSector)
                {
                    lines.Add(walkingSector);
                }
            }
            else
            {
                Vector3d cm = camera.Position;
                lines =
                [
                    "mode: FREE CAM",
                    I($"pos units ({cm.X * WorldScene.UnitsPerMetre:F0}, {cm.Y * WorldScene.UnitsPerMetre:F0}, {cm.Z * WorldScene.UnitsPerMetre:F0})"),
                    I($"pos m     ({cm.X:F2}, {cm.Y:F2}, {cm.Z:F2})"),
                    I($"yaw {camera.Yaw * 180f / MathF.PI:F1}  pitch {camera.Pitch * 180f / MathF.PI:F1}"),
                    target,
                ];

                // The sector the title's cull found the eye in, as the original prints "Camera sector: %s" to its frame console.
                if (worldPresenter.Visibility?.DescribeView() is { } sector)
                {
                    lines.Add(sector);
                }
            }

            if (detect is not null)
            {
                lines.Add(detect);
            }

            // Which of the level's lamps the crosshair is on, if any -- so the switch keys can be
            // aimed rather than guessed at, and so a press that appeared to do nothing can be told
            // apart from a press that landed on a lamp whose light is off screen.
            if (host.DescribeAimedLamp() is { } aimedLamp)
            {
                lines.Add(aimedLamp);
            }

            device.Set2DProjection(host.SafeWindowWidth, host.SafeWindowHeight);
            state.Batch.Begin();
            debugPanelHeight = debugOverlay.Draw(state.Batch, lines, window.Width, window.Height);

            // A centre reticle so the target readout can be aimed — the crosshair the free camera lacks.
            float cx = window.Width * 0.5f;
            float cy = window.Height * 0.5f;
            const float Len = 9f;
            const float Th = 1f;
            static Bgra32 White() => new(255, 255, 255, 220);
            void Bar(float x0, float y0, float x1, float y1) => state.Batch.DrawQuad(
                TextureHandle.None,
                new Vertex2D(x0, y0, 0f, 0f, White()),
                new Vertex2D(x1, y0, 1f, 0f, White()),
                new Vertex2D(x1, y1, 1f, 1f, White()),
                new Vertex2D(x0, y1, 0f, 1f, White()));
            Bar(cx - Len, cy - Th, cx + Len, cy + Th);
            Bar(cx - Th, cy - Len, cx + Th, cy + Len);

            state.Batch.End();
            device.EndStageTiming();
        }

        // The live sight tuning's panel (g_ads_tune): the held weapon's changes and the keys, and a reticle on the screen's
        // middle, where the sights belong.
        if (Game.Player.Aim.AdsTuningCVars.Tune.Value && !state.ShowDebug && host.Overlay is { IsReady: true } tuningOverlay)
        {
            device.BeginStageTiming(RenderStage.DebugRendering);
            device.Set2DProjection(host.SafeWindowWidth, host.SafeWindowHeight);
            state.Batch.Begin();
            debugPanelHeight = tuningOverlay.Draw(state.Batch, [.. Game.Player.Aim.AdsLiveTuning.Describe()], window.Width, window.Height);
            float mx = window.Width * 0.5f;
            float my = window.Height * 0.5f;
            static Bgra32 Red() => new(255, 60, 60, 200);
            void Line(float x0, float y0, float x1, float y1) => state.Batch.DrawQuad(
                TextureHandle.None,
                new Vertex2D(x0, y0, 0f, 0f, Red()),
                new Vertex2D(x1, y0, 1f, 0f, Red()),
                new Vertex2D(x1, y1, 1f, 1f, Red()),
                new Vertex2D(x0, y1, 0f, 1f, Red()));
            Line(mx - 14f, my - 0.5f, mx - 4f, my + 0.5f);
            Line(mx + 4f, my - 0.5f, mx + 14f, my + 0.5f);
            Line(mx - 0.5f, my - 14f, mx + 0.5f, my - 4f);
            Line(mx - 0.5f, my + 4f, mx + 0.5f, my + 14f);
            state.Batch.End();
            device.EndStageTiming();
        }

        // r_perflog, its own overlay rather than a section of F12's: it answers a different question
        // and is read while the game is being played rather than while it is being inspected. Top
        // right, so the two can be up together. When F12 is also enabled, place this panel below
        // the measured F12 panel instead of letting both panels claim the same top-right corner.
        if (FrameCVars.PerformanceLog.Value
            && !options.IsBenchmark
            && host.Overlay is { IsReady: true } performanceOverlay)
        {
            device.BeginStageTiming(RenderStage.DebugRendering);
            static string I(FormattableString s) => FormattableString.Invariant(s);

            IReadOnlyList<RenderStageTiming> timings = device.StageTimings();
            GpuFrameTiming gpu = device.GpuTiming();
            FramePerformanceStatistics frame = state.FramePerformance.Statistics();
            GraphicsPreset preset = GraphicsPresetRegistry.Default.Current;
            List<string> perf =
            [
                I($"{preset}  {window.Width}x{window.Height}  vsync {(device.VSyncEnabled ? "on" : "off")}  indoor {(cameraIndoors ? "yes" : "no")}"),

                // Which of the two shadow systems is actually drawing, spelled out with the keys
                // that move it. Judging a shadow in a capture means knowing which one
                // produced it, and the answer is two cvars deep -- r_rt_shadows does nothing
                // while r_rt is off, and neither means anything with shadows turned off.
                I($"shadow   {ShadowModeLabel()}"),
                I($"texture  {TextureModeLabel(state)}"),
                I($"fps {frame.FramesPerSecond:0.0}  frame {frame.AverageMilliseconds:0.00} ms  1% {frame.OnePercentLowFramesPerSecond:0.0}"),

                // The whole GPU frame measured end to end, against the sum of the stages listed
                // below it. Everything else on this overlay is built from those stages, so a pass
                // recorded outside every one of them shows up nowhere -- and a millisecond of lamp
                // shadow did exactly that for a whole session while this panel read as though the
                // lamps were free. "lost" is that difference: a few hundredths is the timestamps'
                // own overhead, anything more is real work with nobody's name on it.
                MeasuredFrameLine(device, gpu),

                "gpu ms   avg    p95   peak  budget",
            ];
            foreach (RenderStageTiming timing in timings)
            {
                if (!timing.Active)
                {
                    perf.Add($"{timing.Stage,-24} off");
                    continue;
                }

                // The budget beside the measurement, because a number without the number it was
                // supposed to beat is a number nobody acts on.
                string budget = RenderBudget.For(timing.Stage) is { } allowed
                    ? I($" /{allowed:0.0}{(timing.Milliseconds > allowed ? " OVER" : string.Empty)}")
                    : string.Empty;

                perf.Add(I($"{timing.Stage,-24} {timing.Milliseconds,5:0.00} {timing.P95Milliseconds,6:0.00} {timing.PeakMilliseconds,6:0.00}{budget}"));
            }

            perf.Add(gpu.SampleCount > 0
                ? I($"{"gpu total",-24} {gpu.Milliseconds,5:0.00} {gpu.P95Milliseconds,6:0.00} {gpu.PeakMilliseconds,6:0.00}")
                : "measuring...");

            if (FrameCVars.PerformanceLogPasses.Value is > 0 and int shown)
            {
                IReadOnlyList<RenderPassTiming> passes = device.PassTimings();
                for (int p = 0; p < passes.Count && p < shown; p++)
                {
                    RenderPassTiming pass = passes[p];
                    perf.Add(I($"  {pass.Label,-22} {pass.Milliseconds,5:0.00}        {pass.PeakMilliseconds,6:0.00}"));
                }
            }

            // The CPU side the GPU timers cannot see. cpu is how much longer the frame's wall time
            // is than the GPU's -- submission, game logic and GC that did not overlap the GPU. alloc
            // is the managed allocation rate, eased so it is readable; a high figure is what feeds the
            // GC collections whose pauses read as the frame's stutter, and the LOH share of it drives
            // the Gen2 collections that stall hardest. gc shows the Gen0/1/2 collection counts so a
            // climbing Gen2 is visible while playing rather than only under a profiler.
            long allocNow = GC.GetTotalAllocatedBytes();
            long nowTicks = System.Diagnostics.Stopwatch.GetTimestamp();
            if (_perfAllocTicks != 0)
            {
                double seconds = (nowTicks - _perfAllocTicks) / (double)System.Diagnostics.Stopwatch.Frequency;
                if (seconds > 1e-4)
                {
                    double sample = (allocNow - _perfAllocBytes) / seconds / (1024.0 * 1024.0);
                    _perfAllocRate = (_perfAllocRate * 0.9) + (sample * 0.1);
                }
            }

            _perfAllocBytes = allocNow;
            _perfAllocTicks = nowTicks;
            double cpuMilliseconds = Math.Max(0.0, frame.AverageMilliseconds - gpu.Milliseconds);
            perf.Add(I($"cpu {cpuMilliseconds,5:0.00} ms   alloc {_perfAllocRate,6:0} MB/s   gc {GC.CollectionCount(0)}/{GC.CollectionCount(1)}/{GC.CollectionCount(2)}"));

            device.Set2DProjection(host.SafeWindowWidth, host.SafeWindowHeight);
            state.Batch.Begin();
            float performanceTopOffset = debugPanelHeight > 0f
                ? debugPanelHeight + DebugOverlayRenderer.PanelGapPixels(window.Width, window.Height)
                : 0f;
            performanceOverlay.DrawTopRight(
                state.Batch,
                perf,
                window.Width,
                window.Height,
                performanceTopOffset);
            state.Batch.End();
            device.EndStageTiming();
        }

        bool pbr = MaterialCVars.MaterialDetailEnabled.Value;
        if (_lastPbr is bool previous && (previous != pbr || _lastGround != MaterialCVars.GroundMode.Value))
        {
            _pbrNoticeUntil = Environment.TickCount64 + 1500;
            logger.Information("Materials", MaterialStatus());
        }

        _lastPbr = pbr;
        _lastGround = MaterialCVars.GroundMode.Value;
        if (Environment.TickCount64 < _pbrNoticeUntil && host.Overlay is { IsReady: true } status)
        {
            device.Set2DProjection(host.SafeWindowWidth, host.SafeWindowHeight);
            state.Batch.Begin();
            status.DrawMaterialStatus(state.Batch, MaterialStatus(), window.Width, window.Height);
            state.Batch.End();
        }

        if (!state.ReportedWorld)
        {
            state.ReportedWorld = true;
            List<string> world = [];
            worldPresenter.Describe(world);
            logger.Information("World", $"{string.Join("; ", world)}, from {camera.Position}.");

            if (host.Terrain is { } terrainPresenter)
            {
                // The presenter formats its own counters: what is worth reporting about a
                // streamed octree is not what is worth reporting about a grid of tiles.
                List<string> terrain = [];
                terrainPresenter.Describe(terrain);
                logger.Information("Terrain", string.Join("; ", terrain));
            }
        }
    }

    /// <summary>The overlay's line comparing the measured GPU frame against the sum of its stages.</summary>
    /// <remarks>
    /// Reports "not measured" rather than a zero on a backend with no frame bracket, because a zero
    /// difference and an absent measurement mean opposite things and the whole point of the line is that
    /// it can be believed.
    /// </remarks>
    private static string MeasuredFrameLine(IGraphicsDevice frameDevice, GpuFrameTiming summed)
    {
        GpuFrameTiming measured = frameDevice.GpuMeasuredTiming();

        if (measured.Milliseconds <= 0.0)
        {
            return string.Create(System.Globalization.CultureInfo.InvariantCulture,
                $"gpu      {summed.Milliseconds:0.00} ms summed   (frame not measured)");
        }

        return string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"gpu      {measured.Milliseconds:0.00} measured   {summed.Milliseconds:0.00} summed   lost {measured.Milliseconds - summed.Milliseconds:0.00}");
    }

    /// <summary>What the remaster's two asset features are doing, and the keys that move them.</summary>
    /// <remarks>
    /// Both are comparison switches, so the thing worth saying is which side of the comparison is on
    /// screen right now — a frame is worth nothing as evidence if you cannot tell which picture it is.
    /// Spelled out with the keys for the same reason <see cref="ShadowModeLabel"/> is: the answer is two
    /// variables deep, and "no overrides present" looks exactly like "overrides turned off" in the picture.
    /// </remarks>
    private string TextureModeLabel(FrameLoopState state)
    {
        int layers = host.Overrides.Layers.Count(layer => layer.Enabled && layer.Wins > 0);
        string upscaled = host.Overrides.Count == 0
            ? "original (no content)"
            : MaterialCVars.OverridesEnabled.Value
                ? $"{host.Resources.OverriddenCount} override(s) from {layers} layer(s) [F8 for the originals]"
                : $"original [F8 for the {host.Overrides.Count} override(s)]";

        string key = DefaultBinds.KeyOf(state.Console.System.Binds, DefaultBinds.TogglePbr) ?? "unbound";
        return $"{upscaled}, {MaterialStatus()} [{key}]";
    }

    private static string MaterialStatus() =>
        !MaterialCVars.MaterialDetailEnabled.Value ? "PBR OFF"
        : GraphicsPresetRegistry.Default.Look == GraphicsPreset.Vanilla
            ? "PBR requires Enhanced, High or Ultra"
        : !AuthoredSurface.Enabled ? "PBR requires HDR and deferred rendering"
        : !MaterialCVars.OverridesEnabled.Value ? "PBR ON - HD overrides off"
        : $"PBR ON - Ground {MaterialCVars.GroundLabel}";

    /// <summary>Names the shadow system actually drawing this frame, for the performance overlay.</summary>
    /// <returns>The mode, and the keys that move it.</returns>
    /// <remarks>
    /// Reads the same three conditions the renderer does, in the same order, rather than reporting a
    /// cvar: r_rt_shadows means nothing while r_rt is off, r_rt means nothing on a backend that cannot
    /// trace, and neither means anything with shadows turned off. Reporting the cvar rather than the
    /// consequence is how someone ends up comparing two shadows they believe came from different systems.
    /// </remarks>
    private string ShadowModeLabel()
    {
        bool enabled = ShadowCVars.Shadows.Value > 0
            && FrameCVars.OffscreenScene.Value
            && LightingCVars.Deferred.Value;

        if (!enabled)
        {
            return "off (r_shadows 0)";
        }

        if (!device.Capabilities.SupportsRayQuery)
        {
            return string.Create(System.Globalization.CultureInfo.InvariantCulture,
                $"cascaded map, {ShadowCVars.ShadowCascades.Value} cascades at {ShadowCVars.Shadows.Value} (no ray tracing on this backend)");
        }

        if (!RayTracingCVars.HardwareRayTracing.Value)
        {
            return string.Create(System.Globalization.CultureInfo.InvariantCulture,
                $"cascaded map, {ShadowCVars.ShadowCascades.Value} cascades at {ShadowCVars.Shadows.Value}  [F6 traces everything]");
        }

        if (!RayTracingCVars.TracedSunShadows.Value)
        {
            return string.Create(System.Globalization.CultureInfo.InvariantCulture,
                $"cascaded map, {ShadowCVars.ShadowCascades.Value} cascades at {ShadowCVars.Shadows.Value}  [F7 traces the sun; rest of the frame is traced]");
        }

        return string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"ray query, sun disc {ShadowCVars.SunAngle.Value:0.0} deg  [F7 back to the map, F6 back to software]");
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        // The panel is the host's, released with the level; nothing here holds a resource.
    }
}
