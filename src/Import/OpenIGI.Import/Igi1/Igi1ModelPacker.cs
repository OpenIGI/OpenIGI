using OpenIGI.Core.Numerics;
using OpenIGI.Formats.World;
using OpenIGI.Import.Equivalents;
using OpenIGI.Import.Scene;

namespace OpenIGI.Import.Igi1;

/// <summary>A model an import made, and the scene materials its slots draw.</summary>
/// <param name="Name">Its name in the level's pack.</param>
/// <param name="Source">The model.</param>
/// <param name="SlotMaterials">Per material slot, the index of the scene material it draws.</param>
public sealed record Igi1PackedModel(string Name, MefModelSource Source, IReadOnlyList<int> SlotMaterials);

/// <summary>Where an import places one of its models.</summary>
/// <param name="Model">The model's name.</param>
/// <param name="PositionUnits">Where its origin stands, in world units.</param>
/// <param name="Angles">Its orientation as the engine's three angles, in radians (<see cref="Matrix3f.FromEngineEulerAngles"/>).</param>
public sealed record Igi1Placement(string Model, Vector3d PositionUnits, Vector3f Angles);

/// <summary>
/// Cuts a scene's geometry into Project I.G.I. models: the world into square columns, each a model the renderer can cull, and
/// each prop into one model placed as many times as the map has it.
/// </summary>
/// <remarks>
/// <para>
/// A model holds what the format allows: 65,535 vertices, runs of at most 65,535 indices, collision levels of at most 32,768
/// faces. Anything larger is carried on in another model at the same place, so no limit is ever met by dropping geometry.
/// </para>
/// <para>
/// Triangles are written the way the shipped models are: their stored order turns AGAINST the outward normal (measured over
/// every retail level model: 478,374 faces against, 96,870 along). A scene triangle's front is counter-clockwise, so each is
/// written with its last two corners swapped. A two-sided material is written both ways round.
/// </para>
/// <para>
/// Collision is split by what it stops: rounds and sight lines meet level zero, bodies level one. A solid face is in both, a
/// player clip in level one only; water and ladders are not solid.
/// </para>
/// </remarks>
public sealed class Igi1ModelPacker
{
    /// <summary>The prefix of a world column model's name.</summary>
    public const string WorldPrefix = "cs_w";

    /// <summary>The prefix of a prop model's name.</summary>
    public const string PropPrefix = "cs_p";

    /// <summary>The prefix of the models a working part (a door, a button, a breakable) places itself.</summary>
    public const string LogicPrefix = "cs_e";

    /// <summary>The prefix of the models of the pieces a breakable part throws.</summary>
    public const string ShardPrefix = "cs_g";

    private const int MaxRunIndices = 65535 - 2;

    private readonly ImportedScene _scene;
    private readonly Igi1WorldFrame _frame;
    private readonly Igi1SurfaceMaterials _surfaces;
    private readonly Igi1ImportOptions _options;
    private readonly List<Igi1PackedModel> _models = [];
    private readonly List<Igi1Placement> _placements = [];
    private readonly Dictionary<int, string> _logicModels = [];
    private readonly Dictionary<string, string> _shardModels = new(StringComparer.Ordinal);
    private readonly IReadOnlyDictionary<int, UvTransform> _uv;
    private readonly string _propPrefix;

    /// <summary>Initializes a new instance of the <see cref="Igi1ModelPacker"/> class.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="frame">Where it stands in the level.</param>
    /// <param name="surfaces">The game materials surfaces are built as.</param>
    /// <param name="options">How it is built.</param>
    /// <param name="uv">How each material's texture coordinates are turned (a stand-in laid at its own size), by material; none for as they are.</param>
    /// <param name="propPrefix">What the props' model names start with, so models added to a pack later never take an earlier one's name.</param>
    public Igi1ModelPacker(
        ImportedScene scene,
        Igi1WorldFrame frame,
        Igi1SurfaceMaterials surfaces,
        Igi1ImportOptions options,
        IReadOnlyDictionary<int, UvTransform>? uv = null,
        string propPrefix = PropPrefix)
    {
        _propPrefix = propPrefix;
        _uv = uv ?? new Dictionary<int, UvTransform>();
        _scene = scene ?? throw new ArgumentNullException(nameof(scene));
        _frame = frame;
        _surfaces = surfaces ?? throw new ArgumentNullException(nameof(surfaces));
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    /// <summary>Gets the models made.</summary>
    public IReadOnlyList<Igi1PackedModel> Models => _models;

    /// <summary>Gets where they are placed.</summary>
    public IReadOnlyList<Igi1Placement> Placements => _placements;

    /// <summary>Gets the model each working part with a shape of its own places, by its index in the scene's logic.</summary>
    public IReadOnlyDictionary<int, string> LogicModels => _logicModels;

    /// <summary>Gets the model of each piece a breakable throws, by the piece's name in the scene.</summary>
    public IReadOnlyDictionary<string, string> ShardModels => _shardModels;

    /// <summary>Packs the whole scene.</summary>
    /// <returns>This packer, its models and placements filled.</returns>
    public Igi1ModelPacker Pack()
    {
        PackWorld();
        PackProps();
        PackLogic();
        PackShards();
        return this;
    }

    private void PackWorld()
    {
        double cell = _options.CellMetres;
        (Vector3d min, _) = _scene.Bounds();

        // Every drawn and solid triangle of the world, by the column its centre falls in.
        SortedDictionary<(int X, int Y), Column> columns = [];
        Column ColumnAt(Vector3d centre)
        {
            (int, int) key = ((int)Math.Floor(centre.X / cell), (int)Math.Floor(centre.Y / cell));
            if (!columns.TryGetValue(key, out Column? column))
            {
                column = new Column();
                columns.Add(key, column);
            }

            return column;
        }

        foreach (ImportedMesh mesh in _scene.World)
        {
            foreach (ImportedTriangle triangle in mesh.Triangles)
            {
                ImportedVertex a = mesh.Vertices[triangle.A], b = mesh.Vertices[triangle.B], c = mesh.Vertices[triangle.C];
                ColumnAt((a.Position + b.Position + c.Position) / 3).Drawn.Add((a, b, c, triangle.Material));
            }

            foreach (CollisionTriangle triangle in mesh.Collision)
            {
                ColumnAt((triangle.A + triangle.B + triangle.C) / 3).Solid.Add(triangle);
            }
        }

        int next = 0;
        foreach (((int x, int y), Column column) in columns)
        {
            // A column's model stands at its centre on the map's floor, so its own coordinates stay small.
            Vector3d originMetres = new((x + 0.5) * cell, (y + 0.5) * cell, min.Z);
            Vector3d originUnits = _frame.ToUnits(originMetres);
            foreach (Igi1PackedModel model in Build(column, originMetres, () => $"{WorldPrefix}{++next:0000}"))
            {
                _models.Add(model);
                _placements.Add(new Igi1Placement(model.Name, originUnits, Vector3f.Zero));
            }
        }
    }

    private void PackProps()
    {
        // One set of models a distinct mesh and scale, placed at every prop of it.
        Dictionary<(int Mesh, float Scale), List<Igi1PackedModel>> made = [];
        int next = 0;
        foreach (ImportedProp prop in _scene.Props)
        {
            if (!made.TryGetValue((prop.Mesh, prop.Scale), out List<Igi1PackedModel>? models))
            {
                ImportedMesh mesh = _scene.PropMeshes[prop.Mesh];
                Column column = new();
                foreach (ImportedTriangle t in mesh.Triangles)
                {
                    column.Drawn.Add((Scaled(mesh.Vertices[t.A], prop.Scale), Scaled(mesh.Vertices[t.B], prop.Scale), Scaled(mesh.Vertices[t.C], prop.Scale), t.Material));
                }

                foreach (CollisionTriangle t in mesh.Collision)
                {
                    column.Solid.Add(t with { A = t.A * prop.Scale, B = t.B * prop.Scale, C = t.C * prop.Scale });
                }

                models = [.. Build(column, Vector3d.Zero, () => $"{_propPrefix}{++next:0000}")];
                _models.AddRange(models);
                made.Add((prop.Mesh, prop.Scale), models);
            }

            Vector3f angles = prop.Rotation.ToEngineEulerAngles();
            Vector3d at = _frame.ToUnits(prop.Position);
            foreach (Igi1PackedModel model in models)
            {
                _placements.Add(new Igi1Placement(model.Name, at, angles));
            }
        }
    }

    // A part's shape is one model in its own frame, placed by the part's task rather than by an object of its own. A shape
    // too big for one model keeps its first: parts are doors and buttons, never that big.
    private void PackLogic()
    {
        int next = 0;
        for (int i = 0; i < _scene.Logic.Count; i++)
        {
            if (_scene.Logic[i].Mesh is not { } mesh || (mesh.Triangles.Count == 0 && mesh.Collision.Count == 0))
            {
                continue;
            }

            Column column = new();
            column.Drawn.AddRange(mesh.Triangles.Select(t => (mesh.Vertices[t.A], mesh.Vertices[t.B], mesh.Vertices[t.C], t.Material)));
            column.Solid.AddRange(mesh.Collision);
            Igi1PackedModel model = Build(column, Vector3d.Zero, () => $"{LogicPrefix}{++next:0000}").First();
            _models.Add(model);
            _logicModels[i] = model.Name;
        }
    }

    // A piece is one drawn model in its own frame, never solid: nobody stands on what a break throws.
    private void PackShards()
    {
        int next = 0;
        foreach ((string name, ImportedMesh mesh) in _scene.Shards)
        {
            Column column = new();
            column.Drawn.AddRange(mesh.Triangles.Select(t => (mesh.Vertices[t.A], mesh.Vertices[t.B], mesh.Vertices[t.C], t.Material)));
            Igi1PackedModel model = Build(column, Vector3d.Zero, () => $"{ShardPrefix}{++next:0000}").First();
            _models.Add(model);
            _shardModels[name] = model.Name;
        }
    }

    private static ImportedVertex Scaled(ImportedVertex v, float scale) => scale == 1f ? v : v with { Position = v.Position * scale };

    // The models one column (or one prop) needs: its drawn runs and both collision levels, in as many models as the limits ask.
    private IEnumerable<Igi1PackedModel> Build(Column column, Vector3d originMetres, Func<string> name)
    {
        List<RenderChunk> drawn = DrawnChunks(column.Drawn, originMetres);
        List<MefCollisionLevel> solid = CollisionChunks(column.Solid.Where(static t => t.Role == CollisionRole.Solid), originMetres);
        List<MefCollisionLevel> bodies = CollisionChunks(column.Solid.Where(static t => t.Role is CollisionRole.Solid or CollisionRole.PlayerClip), originMetres);
        int count = Math.Max(drawn.Count, Math.Max(solid.Count, bodies.Count));
        for (int i = 0; i < count; i++)
        {
            RenderChunk render = i < drawn.Count ? drawn[i] : RenderChunk.Empty;
            yield return new Igi1PackedModel(
                name(),
                new MefModelSource
                {
                    Format = MefMeshFormat.Diffuse,
                    Vertices = render.Vertices,
                    Runs = render.Runs,
                    Collision = i < solid.Count ? solid[i] : null,
                    PlayerCollision = i < bodies.Count ? bodies[i] : new MefCollisionLevel([], [], []),
                },
                render.Slots);
        }
    }

    private List<RenderChunk> DrawnChunks(List<(ImportedVertex A, ImportedVertex B, ImportedVertex C, int Material)> triangles, Vector3d originMetres)
    {
        List<RenderChunk> chunks = [];
        RenderChunk current = new();
        foreach (IGrouping<int, (ImportedVertex A, ImportedVertex B, ImportedVertex C, int Material)> group in triangles
            .Where(t => _scene.Materials[t.Material].IsDrawn)
            .GroupBy(static t => t.Material)
            .OrderBy(static g => g.Key))
        {
            ImportedMaterial material = _scene.Materials[group.Key];
            bool transparent = material.Blend != MaterialBlend.Opaque;
            bool additive = material.Blend == MaterialBlend.Additive;
            Run run = current.Open(group.Key);
            foreach ((ImportedVertex a, ImportedVertex b, ImportedVertex c, _) in group)
            {
                // Stored against the normal, as the shipped models are: the scene's front is counter-clockwise.
                Emit(a, c, b);
                if (material.IsTwoSided)
                {
                    Emit(a, b, c);
                }
            }

            current.Close(run, transparent, additive);

            void Emit(ImportedVertex a, ImportedVertex b, ImportedVertex c)
            {
                if (!run.Fits(current))
                {
                    current.Close(run, transparent, additive);
                    if (current.IsFull)
                    {
                        chunks.Add(current);
                        current = new RenderChunk();
                    }

                    run = current.Open(group.Key);
                }

                UvTransform turn = _uv.GetValueOrDefault(group.Key, UvTransform.Identity);
                run.Add(current, Local(a, originMetres, turn), Local(b, originMetres, turn), Local(c, originMetres, turn));
            }
        }

        if (current.Runs.Count > 0)
        {
            chunks.Add(current);
        }

        return chunks;
    }

    private static MefVertex Local(ImportedVertex v, Vector3d originMetres, UvTransform turn)
    {
        Vector3d local = (v.Position - originMetres) * Igi1WorldFrame.UnitsPerMetre;
        (float u, float t) = turn == UvTransform.Identity ? (v.U, v.V) : turn.Apply(v.U, v.V);
        return new MefVertex(local.ToVector3f(), v.Normal, u, t, 0f, 0f);
    }

    private List<MefCollisionLevel> CollisionChunks(IEnumerable<CollisionTriangle> triangles, Vector3d originMetres)
    {
        List<MefCollisionLevel> levels = [];
        List<Vector3f> vertices = [];
        Dictionary<Vector3f, int> welded = [];
        List<MefCollisionTriangle> faces = [];
        List<int> rows = [];
        Dictionary<int, int> rowIndex = [];

        void Flush()
        {
            if (faces.Count > 0)
            {
                levels.Add(new MefCollisionLevel([.. vertices], [.. faces], [.. rows]));
            }

            vertices.Clear();
            welded.Clear();
            faces.Clear();
            rows.Clear();
            rowIndex.Clear();
        }

        int Vertex(Vector3d metres)
        {
            Vector3f local = ((metres - originMetres) * Igi1WorldFrame.UnitsPerMetre).ToVector3f();
            if (!welded.TryGetValue(local, out int index))
            {
                index = vertices.Count;
                vertices.Add(local);
                welded.Add(local, index);
            }

            return index;
        }

        foreach (CollisionTriangle t in triangles)
        {
            if (faces.Count >= MefCollisionLevel.MaxTriangles || vertices.Count + 3 > MefCollisionLevel.MaxVertices)
            {
                Flush();
            }

            int row = _surfaces.RowOf(t.Surface);
            if (!rowIndex.TryGetValue(row, out int material))
            {
                material = rows.Count;
                rows.Add(row);
                rowIndex.Add(row, material);
            }

            int a = Vertex(t.A), b = Vertex(t.B), c = Vertex(t.C);
            if (a != b && b != c && a != c)
            {
                // Against the normal, as the drawn faces are.
                faces.Add(new MefCollisionTriangle(a, c, b, material));
            }
        }

        Flush();
        return levels;
    }

    private sealed class Column
    {
        public List<(ImportedVertex A, ImportedVertex B, ImportedVertex C, int Material)> Drawn { get; } = [];

        public List<CollisionTriangle> Solid { get; } = [];
    }

    // One model's drawn half: its vertices, its runs, and the scene material each slot draws.
    private sealed class RenderChunk
    {
        public static RenderChunk Empty { get; } = new();

        public List<MefVertex> Vertices { get; } = [];

        public List<MefDrawRun> Runs { get; } = [];

        public List<int> Slots { get; } = [];

        public bool IsFull => Vertices.Count + 3 > MefModelSource.MaxVertices;

        public Run Open(int material) => new(material, Vertices.Count);

        public void Close(Run run, bool transparent, bool additive)
        {
            if (run.Indices.Count == 0)
            {
                return;
            }

            int slot = Slots.IndexOf(run.Material);
            if (slot < 0)
            {
                slot = Slots.Count;
                Slots.Add(run.Material);
            }

            Runs.Add(new MefDrawRun(slot, run.BaseVertex, Vertices.Count - run.BaseVertex, run.Indices.ToArray(), transparent, additive));
            run.Indices.Clear();
        }
    }

    // A run being filled: its vertices are welded among themselves, and its indices count from its base.
    private sealed class Run(int material, int baseVertex)
    {
        private readonly Dictionary<(Vector3f Position, Vector3f Normal, float U, float V), ushort> _welded = [];

        public int Material { get; } = material;

        public int BaseVertex { get; } = baseVertex;

        public List<ushort> Indices { get; } = [];

        public bool Fits(RenderChunk chunk) => Indices.Count + 3 <= MaxRunIndices && !chunk.IsFull;

        public void Add(RenderChunk chunk, MefVertex a, MefVertex b, MefVertex c)
        {
            Indices.Add(Index(chunk, a));
            Indices.Add(Index(chunk, b));
            Indices.Add(Index(chunk, c));
        }

        private ushort Index(RenderChunk chunk, MefVertex v)
        {
            (Vector3f, Vector3f, float, float) key = (v.Position, v.Normal, v.DiffuseU, v.DiffuseV);
            if (!_welded.TryGetValue(key, out ushort index))
            {
                index = (ushort)(chunk.Vertices.Count - BaseVertex);
                chunk.Vertices.Add(v);
                _welded.Add(key, index);
            }

            return index;
        }
    }
}
