using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai;
using OpenIGI.Game.World;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;

namespace OpenIGI.Host;

/// <summary>The tracks in the lying snow: kept under the eye, filled by the blizzard, pressed by everyone walking in it.</summary>
public sealed partial class GameHost
{
    // The player's own prints are keyed by this, since the player is not one of the soldiers.
    private static readonly object PlayerWalker = new();

    private SnowPrints? _snowPrints;
    private readonly List<SoldierSnapshot> _snowWalkers = [];
    private readonly List<(object Key, Vector3d PositionUnits)> _snowVehicles = [];
    private long _snowPrintsClock = -1;

    /// <summary>Remembers where the vehicles are this tick, for their ruts. Presentation only.</summary>
    /// <param name="engines">The vehicles the game is sounding.</param>
    private void NoteSnowVehicles(IEnumerable<VehicleSoundSource> engines)
    {
        _snowVehicles.Clear();
        if (_snowPrints is not { Enabled: true })
        {
            return;
        }

        foreach (VehicleSoundSource engine in engines)
        {
            _snowVehicles.Add((engine.Key ?? engine.Vehicle, engine.PositionUnits));
        }
    }

    /// <summary>Keeps the tracks under the eye, lets the snow fill them, presses everyone's prints, and hands them over.</summary>
    /// <param name="eye">The camera.</param>
    /// <remarks>
    /// On only where the blizzard is the snow's renderer and the cover has settled at all; the shading reads the
    /// map wherever the cover lies, so with none it is told there is none.
    /// </remarks>
    private void UpdateSnowPrints(Camera3D eye)
    {
        long now = _loop.TimeSource.Milliseconds;
        float seconds = _snowPrintsClock < 0 ? 0f : (now - _snowPrintsClock) / 1000f;
        _snowPrintsClock = now;

        if (_snowPrints is not { } prints)
        {
            _device.SetSnowPrints(null);
            return;
        }

        bool wanted = _blizzard is { Enabled: true }
            && WeatherCVars.SnowCover.Value
            && WeatherCVars.SnowDeform.Value
            && _snowCover.DepthMetres > 0.005f;

        if (!wanted)
        {
            if (prints.Enabled)
            {
                prints.Enabled = false;
                prints.Clear();
            }

            _device.SetSnowPrints(null);
            return;
        }

        prints.Enabled = true;
        prints.DepthMetres = _snowCover.DepthMetres;

        // Built as a surface, the snow takes a print as deep as it lies; only shaded, no deeper than the shading can look.
        prints.DeepestMetres = WeatherCVars.SnowLayer.Value ? float.MaxValue : SnowPrints.ShadedDeepestMetres;
        prints.RefillPerSecond = SnowRefillPerSecond * BlizzardSettings.Curve(_blizzard!.Settings.Intensity).Snowfall;

        double perMetre = WorldScene.UnitsPerMetre;
        Vector3d centre = Viewpoint?.BodyPositionUnits is { } feet ? feet / perMetre : eye.Position;
        prints.Update(centre, seconds);

        SnowFootprints steps = prints.Footprints;
        steps.BeginFrame();
        if (Viewpoint?.BodyPositionUnits is { } playerFeet)
        {
            steps.Walker(PlayerWalker, playerFeet / perMetre, dead: false, facing: 0f, prints);
        }

        _snowWalkers.Clear();
        _soldiers?.Snapshot(_snowWalkers);
        for (int i = 0; i < _snowWalkers.Count; i++)
        {
            SoldierSnapshot soldier = _snowWalkers[i];
            if (soldier.IsCutsceneActor)
            {
                continue;
            }

            // Facing is about the up axis with forward at (-sin, cos); a body lies along it. The snapshot is in metres
            // already. A soldier the level leaves unnamed is keyed by its place in the roster, which holds all mission.
            float along = soldier.Facing + (MathF.PI * 0.5f);
            object key = string.IsNullOrEmpty(soldier.Name) ? i : soldier.Name;
            steps.Walker(key, soldier.Position, soldier.IsDead, along, prints);
        }

        foreach ((object key, Vector3d position) in _snowVehicles)
        {
            steps.Vehicle(key, position / perMetre, prints);
        }

        steps.EndFrame();
        _device.SetSnowPrints(prints.IsActive ? prints.Field : null);
    }

    // The share of a track the falling snow fills back in a second at a full snowfall: a minute and a half to
    // fill a print in a blizzard, and in still air it stays as it was trodden.
    private const float SnowRefillPerSecond = 0.012f;
}
