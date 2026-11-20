using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Tasks;

namespace OpenIGI.Game.MapLogic;

/// <summary>A body map logic can touch, hurt, push or be pressed by: a player or a soldier, as the title sees it this tick.</summary>
/// <param name="Id">The title's id for it, which it is hurt and pushed by.</param>
/// <param name="Feet">Where its feet are, in level units.</param>
/// <param name="Height">How tall it stands, in level units.</param>
/// <param name="Radius">How wide round its middle, in level units.</param>
/// <param name="Eye">Where it looks from, in level units.</param>
/// <param name="Look">Which way it looks, unit length.</param>
/// <param name="IsPlayer">Whether a person plays it.</param>
/// <param name="IsUsing">Whether it pressed the use key this tick.</param>
public readonly record struct MapBody(int Id, Vector3d Feet, double Height, double Radius, Vector3d Eye, Vector3d Look, bool IsPlayer, bool IsUsing);

/// <summary>How a map-logic volume hurts.</summary>
public enum MapDamageKind
{
    /// <summary>A blow, a cut or a crush.</summary>
    Generic = 0,

    /// <summary>Cold.</summary>
    Freeze = 1,

    /// <summary>Heat or fire.</summary>
    Burn = 2,

    /// <summary>Poison, gas or radiation.</summary>
    Poison = 3,

    /// <summary>A fall.</summary>
    Fall = 4,

    /// <summary>Drowning.</summary>
    Drown = 5,
}

/// <summary>What map logic needs of the title it runs in: its bodies, and the ways to hurt, push and test them.</summary>
/// <remarks>
/// The logic itself is the same in every title; a title binds this to its own players, soldiers and collision. Everything here
/// is in the title's level units.
/// </remarks>
public interface IMapWorld
{
    /// <summary>Gets how many level units make a metre.</summary>
    double UnitsPerMetre { get; }

    /// <summary>Takes in where the bodies stand for a new tick, before any map-logic task looks at them.</summary>
    void BeginTick();

    /// <summary>Gets the bodies alive this tick.</summary>
    IReadOnlyList<MapBody> Bodies { get; }

    /// <summary>Hurts a body.</summary>
    /// <param name="body">The body's id.</param>
    /// <param name="amount">How much, in points of a hundred: a hundred kills a body at full health.</param>
    /// <param name="kind">How.</param>
    void Damage(int body, float amount, MapDamageKind kind);

    /// <summary>Pushes a body this tick.</summary>
    /// <param name="body">The body's id.</param>
    /// <param name="velocity">The velocity it is given, in level units a second.</param>
    void Push(int body, Vector3d velocity);

    /// <summary>Gets whether a body stands in what a task places, as its solids now stand.</summary>
    /// <param name="owner">The task.</param>
    /// <param name="body">The body.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    bool Touches(GameTask owner, MapBody body);

    /// <summary>Moves what a task places, solids and all.</summary>
    /// <param name="owner">The task.</param>
    /// <param name="position">Where it now stands, in level units.</param>
    /// <param name="orientation">How it is now turned.</param>
    void Move(GameTask owner, Vector3d position, Matrix3f orientation);

    /// <summary>Takes what a task places out of the level: drawn, solid and hit no more.</summary>
    /// <param name="owner">The task.</param>
    /// <param name="shatters">Whether it breaks as glass does.</param>
    void Remove(GameTask owner, bool shatters);

    /// <summary>Puts back what a task placed, as the level began with it.</summary>
    /// <param name="owner">The task.</param>
    void Restore(GameTask owner);

    /// <summary>Follows a line through the level's solids as a thrown piece meets them: walls and floors, not bodies.</summary>
    /// <param name="start">Where it starts, in level units.</param>
    /// <param name="finish">Where it ends.</param>
    /// <param name="point">Receives where it meets one.</param>
    /// <param name="normal">Receives the face's normal there, unit length.</param>
    /// <returns><see langword="true"/> when it meets one before its end.</returns>
    bool Trace(Vector3d start, Vector3d finish, out Vector3d point, out Vector3d normal)
    {
        point = finish;
        normal = default;
        return false;
    }

    /// <summary>Plays a sound the level brought, at a place.</summary>
    /// <param name="name">The sound's name.</param>
    /// <param name="at">Where, in level units.</param>
    /// <param name="volume">How loud, nought to one.</param>
    /// <param name="pitch">How fast, one for as recorded.</param>
    /// <param name="silentAt">How far off it is no longer heard, in level units; it fades evenly to there.</param>
    void Sound(string name, Vector3d at, float volume, float pitch, double silentAt)
    {
    }
}
