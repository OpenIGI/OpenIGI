using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.MapLogic;
using OpenIGI.Game.World;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation;

/// <summary>Draws the pieces a level's breakables have thrown (<see cref="MapShards"/>), with the level's own models.</summary>
/// <remarks>
/// Like a grenade in flight, a piece is in the world at a transform the simulation owns, drawn in the world region of the
/// frame from the models the level packs; it arrives with the view model only because both are built from the same request.
/// </remarks>
public interface IMapShardPresenter : IDisposable
{
    /// <summary>Gets or sets the level's fixed-function light, which lights any rigid model without a lightmap; none for none.</summary>
    FixedFunctionSun? Sun { get; set; }

    /// <summary>Takes the mission whose packs the pieces' models are read from, as each is first drawn.</summary>
    /// <param name="mission">The mission.</param>
    void Load(LoadedMission mission);

    /// <summary>Draws the pieces.</summary>
    /// <param name="shards">The pieces.</param>
    /// <param name="camera">Where they are seen from.</param>
    /// <param name="projection">The projection to draw under.</param>
    /// <param name="alpha">How far the frame sits between the previous tick and the next.</param>
    void Draw(IReadOnlyList<MapShard> shards, in Camera3D camera, in Matrix4f projection, float alpha);
}
