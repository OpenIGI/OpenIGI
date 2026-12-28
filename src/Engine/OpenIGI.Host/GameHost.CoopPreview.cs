using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Resources;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Multiplayer;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;
using OpenIGI.Host.Menu;
using OpenIGI.Presentation;
using OpenIGI.Scripting.Runtime;

namespace OpenIGI.Host;

/// <summary>The look a co-op player picks, shown standing in the level behind the menu, and looks borrowed from other levels.</summary>
public sealed partial class GameHost
{
    // Where the look stands in the picture, as a view model is held: how far ahead of the menu's eye, how far to its right,
    // and how far above its feet the point it is centred on is. Metres.
    private const double PreviewDistance = 3.4;
    private const double PreviewAside = 0.0;
    private const double PreviewMiddle = 0.9;

    // The game's weapon table, read once for the look's gun; null until read, and when it could not be.
    private WeaponType? _previewGun;
    private bool _previewGunRead;

    // A tick of the look's idle, as the game's own ticks run.
    private const float PreviewTickSeconds = 1f / 30f;

    private string? _previewLook;
    private ISoldierRoster? _previewRoster;
    private ISoldierBodies? _previewBodies;
    private MissionPreview? _previewFor;
    private float _previewElapsed;
    private float _previewTurn;
    private int _previewClock;

    /// <summary>Shows a look standing in the level behind the menu, or none.</summary>
    /// <param name="skinId">The look, a <see cref="PlayerSkins"/> id, or <see langword="null"/> to stop.</param>
    internal void PreviewLook(string? skinId) => _previewLook = skinId;

    /// <summary>Turns the look being shown about its feet.</summary>
    /// <param name="radians">How far, positive to its left.</param>
    internal void TurnLook(float radians) => _previewTurn = (_previewTurn + radians) % MathF.Tau;

    // Once a frame: the look stood in the backdrop while the co-op page asks for it, and put away otherwise.
    private void UpdateLookPreview()
    {
        int now = _loop.TimeSource.Milliseconds;
        float elapsed = Math.Clamp((now - _previewClock) / 1000f, 0f, 0.1f);
        _previewClock = now;

        MissionPreview? backdrop = _menuFlow.OverShowcase && _session.Mission is null ? _menuBackdrop.Preview : null;
        if (_previewLook is null || backdrop is null)
        {
            EndLookPreview();
            return;
        }

        if (!ReferenceEquals(_previewFor, backdrop))
        {
            EndLookPreview();
            _previewFor = backdrop;

            // A renderer of the backdrop level's humans of its own: a lite backdrop builds none, and a full one's are kept
            // for Play to take over, never drawn.
            if (_mission is IMissionSoldiers actors)
            {
                _previewRoster = actors.CreateLookPreview(_logger, ModelSource(backdrop.Mission, backdrop.Resources));
                _previewBodies = _presentation.Presenters.Create<SoldierPresentationRequest, ISoldierBodies>(
                    new SoldierPresentationRequest(_device, backdrop.Resources, _logger, _mission.MagicObjects, _detailMaps)
                    {
                        Roster = _previewRoster,
                    });
            }
        }

        if (_previewBodies is not { } bodies)
        {
            return;
        }

        for (_previewElapsed += elapsed; _previewElapsed >= PreviewTickSeconds; _previewElapsed -= PreviewTickSeconds)
        {
            bodies.TickPreviewBody();
        }
    }

    // Once the frame's eye is settled: the look held in front of it. The backdrop keeps the menu's own camera -- its
    // orbits, rails and cuts, as behind every other page -- and the look stays where it is in the picture.
    private void PlaceLook(in Camera3D eye)
    {
        if (_previewLook is null || _previewFor is not { } backdrop || _previewBodies is not { } bodies)
        {
            return;
        }

        (Vector3d feet, float facing) = StandLook(eye);
        bodies.ShowPreviewBody(backdrop.Mission, _simulation.Multiplayer.Looks.Of(_previewLook).Model, feet, facing + _previewTurn, PreviewGun(backdrop));

        // Drawn between its last two ticks, as the game's own bodies are.
        bodies.BeginFrame(_previewElapsed / PreviewTickSeconds, smooth: true);
    }

    private void EndLookPreview()
    {
        _previewBodies?.Dispose();
        _previewBodies = null;
        _previewRoster?.Dispose();
        _previewRoster = null;
        _previewFor = null;
        _previewGun = null;
        _previewGunRead = false;
        _previewElapsed = 0f;
        _previewTurn = 0f;
    }

    // The gun the look holds, from the game's weapon table: read once, through a script namespace of its own so the game's
    // is left as it was. A table that won't read leaves the look empty-handed.
    private WeaponType? PreviewGun(MissionPreview backdrop)
    {
        if (_previewGunRead)
        {
            return _previewGun;
        }

        _previewGunRead = true;

        // The title names the gun (IGameTitleRuntime.CoopPreviewWeapon); a title that names none leaves the look empty-handed.
        if (_titleRuntime.CoopPreviewWeapon is not { } previewWeapon)
        {
            return null;
        }

        try
        {
            WeaponTypeRegistry weapons = new(_logger);
            NativeRegistry natives = new();
            weapons.Register(natives);
            weapons.Load(backdrop.FileSystem, backdrop.Resources, natives);
            _previewGun = weapons.TryGetByScriptId(previewWeapon, out WeaponType gun) ? gun : null;
        }
        catch (Exception ex) when (ex is EngineFatalException or IOException or InvalidDataException or InvalidOperationException)
        {
            _logger.Warning("Coop", $"The co-op look holds no gun: the weapon table would not read ({ex.Message}).");
        }

        return _previewGun;
    }

    // Where the look stands: held in the picture as a view model is, a few metres straight ahead of the eye, upright and
    // facing it, wherever the menu's camera goes. Stood on the level's floors it slid over them as the camera moved on, and
    // stood out of the picture where there was none near.
    private static (Vector3d Feet, float Facing) StandLook(in Camera3D eye)
    {
        double metre = WorldScene.UnitsPerMetre;
        Vector3f look = eye.Orientation.Row3;
        Vector3d from = eye.Position * metre;
        Vector3d middle = from + (new Vector3d(look.X, look.Y, look.Z) * (PreviewDistance * metre));
        double flat = Math.Sqrt((look.X * look.X) + (look.Y * look.Y));
        (double ax, double ay) = flat > 1e-4 ? (look.X / flat, look.Y / flat) : (0.0, 1.0);

        // The camera's right, as Camera3D.LookRotation builds it for a look along (ax, ay).
        double x = middle.X + (ay * PreviewAside * metre);
        double y = middle.Y - (ax * PreviewAside * metre);

        // The body's heading is a gamma, the negated yaw of the way it looks: here, back at the camera.
        float facing = -(float)Math.Atan2(from.X - x, from.Y - y);
        return (new Vector3d(x, y, middle.Z - (PreviewMiddle * metre)), facing);
    }

    private Func<int, LoadedMission?> ModelSource(LoadedMission mission, ResourceRegistry resources) =>
        MissionPreparation.CreateModelSource(mission, _missions, resources, _logger, level => _loadGate.IsReady(level, out _));
}
