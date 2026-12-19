using OpenIGI.Audio;
using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Level;
using OpenIGI.Game.MapLogic;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.World;

/// <summary>
/// Project I.G.I.'s side of a level's map logic: its player as the body triggers and buttons answer to, its health and step
/// as hurt and push volumes reach them, and its collision as movers carry their solids and break.
/// </summary>
/// <remarks>
/// A body is the player standing in the level, id 0. Damage goes into its health as a fall's does (zone 13, unscaled by
/// difficulty), a hundred points being its whole health. Whether a mover crushes a body is told by short lines through the
/// body -- up its middle and across it at the waist -- meeting the mover's own solids.
/// </remarks>
/// <param name="mission">The mission.</param>
/// <param name="solids">The level's collision.</param>
/// <param name="placements">The level's placements, which a part's solids are found among.</param>
/// <param name="harm">The players' harm, which a part's damage goes through so that a lethal one kills.</param>
/// <param name="sounds">Where the level's own sounds play: a break's, its pieces' landing.</param>
public sealed class Igi1MapWorld(
    MissionWorld mission,
    ObjectCollisionIndex solids,
    IReadOnlyList<WorldPlacement> placements,
    Igi1PlayerHarm harm,
    IMissionSoundHost sounds) : IMapWorld
{
    private const int PlayerBody = 0;
    private const double RadiusMetres = 0.3;
    private const double HeadroomMetres = 0.15;

    private readonly MissionWorld _mission = mission ?? throw new ArgumentNullException(nameof(mission));
    private readonly ObjectCollisionIndex _solids = solids ?? throw new ArgumentNullException(nameof(solids));
    private readonly ILookup<GameTask, WorldPlacement> _placed = (placements ?? throw new ArgumentNullException(nameof(placements)))
        .ToLookup(static p => p.Owner, ReferenceEqualityComparer.Instance as IEqualityComparer<GameTask>);
    private readonly HashSet<GameTask> _removed = new(ReferenceEqualityComparer.Instance);
    private readonly List<MapBody> _bodies = [];

    /// <inheritdoc/>
    public double UnitsPerMetre => WorldScene.UnitsPerMetre;

    /// <inheritdoc/>
    public IReadOnlyList<MapBody> Bodies => _bodies;

    /// <summary>Gets whether what a task placed has been taken out of the level, as a broken part is.</summary>
    /// <param name="owner">The task.</param>
    /// <returns><see langword="true"/> when it has.</returns>
    public bool IsRemoved(GameTask owner) => _removed.Contains(owner);

    /// <inheritdoc/>
    public void BeginTick()
    {
        _bodies.Clear();
        if (_mission.Player is not { } player || _mission.IsPlayerDead)
        {
            return;
        }

        Vector3d feet = player.Body.Position;
        Vector3d eye = player.SeenEyeUnits;
        double yaw = player.Yaw, pitch = player.Pitch;
        Vector3d look = new(SimMath.Sin(yaw) * SimMath.Cos(pitch), SimMath.Cos(yaw) * SimMath.Cos(pitch), SimMath.Sin(pitch));
        double height = Math.Max(eye.Z - feet.Z, 0) + (HeadroomMetres * UnitsPerMetre);
        _bodies.Add(new MapBody(PlayerBody, feet, height, RadiusMetres * UnitsPerMetre, eye, look, IsPlayer: true, player.IsActivating));
    }

    /// <inheritdoc/>
    public void Damage(int body, float amount, MapDamageKind kind)
    {
        if (body != PlayerBody || amount <= 0)
        {
            return;
        }

        Game.Player.HumanHealth health = _mission.PlayerLife.Health;
        Vector3d from = _bodies.Count > 0 ? _bodies[0].Feet : default;
        harm.HazardPlayer(harm.Own, amount / 100f * health.MaximumHealth, from);
    }

    /// <inheritdoc/>
    public void Push(int body, Vector3d velocity)
    {
        if (body == PlayerBody && _mission.Player is { } player)
        {
            Vector3d perTick = velocity / LevelRun.Frequency;
            player.Push(perTick.ToVector3f());
        }
    }

    /// <inheritdoc/>
    public bool Touches(GameTask owner, MapBody body)
    {
        if (!_placed.Contains(owner) || _removed.Contains(owner))
        {
            return false;
        }

        IReadOnlyList<WorldPlacement> own = [.. _placed[owner]];
        Vector3d waist = body.Feet + new Vector3d(0, 0, body.Height * 0.5);
        (Vector3d From, Vector3d To)[] lines =
        [
            (body.Feet + new Vector3d(0, 0, body.Height * 0.05), body.Feet + new Vector3d(0, 0, body.Height)),
            (waist - new Vector3d(body.Radius, 0, 0), waist + new Vector3d(body.Radius, 0, 0)),
            (waist - new Vector3d(0, body.Radius, 0), waist + new Vector3d(0, body.Radius, 0)),
        ];

        return lines.Any(l => _solids.TryCastPlacements(l.From, l.To, own, out _, out _) || _solids.TryCastPlacements(l.To, l.From, own, out _, out _));
    }

    /// <inheritdoc/>
    public void Move(GameTask owner, Vector3d position, Matrix3f orientation) =>
        _solids.UpdateTransform(owner, position / UnitsPerMetre, orientation);

    /// <inheritdoc/>
    public void Remove(GameTask owner, bool shatters)
    {
        if (_removed.Add(owner))
        {
            _solids.SetPassable(owner, passable: true);
        }
    }

    /// <inheritdoc/>
    public bool Trace(Vector3d start, Vector3d finish, out Vector3d point, out Vector3d normal)
    {
        // As a round meets the level: walls and floors, not the bodies-only clips.
        if (_solids.TryCast(start, finish, out WorldRayHit hit) && !hit.IsExit)
        {
            point = hit.Position;
            normal = new Vector3d(hit.Normal.X, hit.Normal.Y, hit.Normal.Z);
            return true;
        }

        point = finish;
        normal = default;
        return false;
    }

    /// <inheritdoc/>
    public void Sound(string name, Vector3d at, float volume, float pitch, double silentAt)
    {
        // The level's own wave files, by name: the original fades a sound evenly from where it plays to where it is lost.
        sounds.SoundOutput?.Play(name, (VoiceParameters.Default with { Gain = volume, Pitch = pitch, Priority = 60 })
            .At(at / UnitsPerMetre, 0f, (float)(silentAt / UnitsPerMetre)));
    }

    /// <inheritdoc/>
    public void Restore(GameTask owner)
    {
        if (_removed.Remove(owner))
        {
            _solids.SetPassable(owner, passable: false);
        }
    }
}
