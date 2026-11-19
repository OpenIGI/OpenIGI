using OpenIGI.Core.Numerics;

namespace OpenIGI.Formats.World;

/// <summary>One run of triangles a new model draws with one material slot: what becomes a draw record.</summary>
/// <param name="MaterialSlot">The slot of the drawing instance it takes its texture from (<see cref="MefDrawRecord.MaterialSlot"/>).</param>
/// <param name="BaseVertex">The first vertex it uses.</param>
/// <param name="VertexCount">How many vertices from <paramref name="BaseVertex"/> it uses.</param>
/// <param name="Indices">Its triangle list, relative to <paramref name="BaseVertex"/>.</param>
/// <param name="IsTransparent">Whether it is drawn sorted and blended.</param>
/// <param name="IsAdditive">Whether a transparent run adds its texture rather than blending it.</param>
/// <param name="LightmapPage">The lightmap page it samples; a lightmapped model's only.</param>
public readonly record struct MefDrawRun(
    int MaterialSlot,
    int BaseVertex,
    int VertexCount,
    ReadOnlyMemory<ushort> Indices,
    bool IsTransparent = false,
    bool IsAdditive = false,
    int LightmapPage = 0);

/// <summary>One collision triangle of a new model.</summary>
/// <param name="I0">Its first vertex.</param>
/// <param name="I1">Its second vertex.</param>
/// <param name="I2">Its third vertex.</param>
/// <param name="Material">The row of the level's <see cref="MefCollisionLevel.MaterialRows"/> it is made of.</param>
public readonly record struct MefCollisionTriangle(int I0, int I1, int I2, int Material);

/// <summary>One collision mesh level of a new model: the shape the world is solid with, for rounds or for bodies.</summary>
/// <param name="Vertices">Its vertices, in the model's own units.</param>
/// <param name="Triangles">Its triangles.</param>
/// <param name="MaterialRows">
/// Per mesh material, the game-material row it is made of (<c>material/material.qvm</c>'s order), or
/// <see cref="MefCollisionMesh.NotAPortal"/> for none.
/// </param>
public sealed record MefCollisionLevel(
    IReadOnlyList<Vector3f> Vertices,
    IReadOnlyList<MefCollisionTriangle> Triangles,
    IReadOnlyList<int> MaterialRows)
{
    /// <summary>The most faces one level can hold: its sphere tree's links are sixteen bits and it has two nodes a face.</summary>
    public const int MaxTriangles = 32768;

    /// <summary>The most vertices one level can hold: a face names them in sixteen bits.</summary>
    public const int MaxVertices = 65535;

    /// <summary>Gets whether the level holds no triangle.</summary>
    public bool IsEmpty => Triangles.Count == 0;
}

/// <summary>A new static model, as <see cref="MefWriter"/> writes it.</summary>
/// <remarks>
/// Static only: no bones, no portals, no attachments. Every position is in the model's own units, which for Project I.G.I. are
/// the world's (4096 to the metre), about the model's placement point.
/// </remarks>
public sealed class MefModelSource
{
    /// <summary>The most vertices one model can hold: a draw record names its base vertex in sixteen bits.</summary>
    public const int MaxVertices = 65535;

    /// <summary>Gets the mesh format: <see cref="MefMeshFormat.Diffuse"/> or <see cref="MefMeshFormat.Lightmapped"/>.</summary>
    public required MefMeshFormat Format { get; init; }

    /// <summary>Gets the vertices.</summary>
    public required IReadOnlyList<MefVertex> Vertices { get; init; }

    /// <summary>Gets the draw runs, in draw order.</summary>
    public required IReadOnlyList<MefDrawRun> Runs { get; init; }

    /// <summary>Gets the lightmap pages a lightmapped model's runs sample; empty otherwise.</summary>
    public IReadOnlyList<MefLightmapPage> LightmapPages { get; init; } = [];

    /// <summary>Gets the collision rounds and sight lines meet (level zero), or <see langword="null"/> for none.</summary>
    public MefCollisionLevel? Collision { get; init; }

    /// <summary>
    /// Gets the collision bodies move against (level one): <see langword="null"/> for the same as <see cref="Collision"/>, an
    /// empty level for none.
    /// </summary>
    public MefCollisionLevel? PlayerCollision { get; init; }
}
