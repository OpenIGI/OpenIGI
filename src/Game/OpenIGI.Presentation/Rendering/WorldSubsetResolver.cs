using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Formats.World;
using OpenIGI.Game.World;
using OpenIGI.Presentation.Lighting;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Rendering;

/// <summary>
/// Resolves what each placement draws with: its geometry and mesh upload, cached by model, and its
/// per-subset textures, materials, lightmap pages and lamp binding, cached per placement.
/// </summary>
/// <remarks>
/// The per-placement state bakes in the material library and the switchboard, so replacing either
/// melts it and the next draw resolves it again from the caches.
/// </remarks>
internal sealed class WorldSubsetResolver
{
    /// <summary>Maximum binding distance in metres for lights without a source placement.</summary>
    private const double LampBindingRadius = 4.0;

    private readonly IGraphicsDevice _device;
    private readonly IOpenIgiLogger _logger;
    private readonly WorldPlacementTransforms _transforms;
    private readonly WorldTextureCache _textures;
    private readonly WorldLightmapPages _lightmaps;
    private LampSwitchboard? _switchboard;
    private MaterialLibrary _materials = MaterialLibrary.Empty;
    private readonly Dictionary<string, MeshGeometry?> _geometry = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, MeshHandle> _meshes = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Each placement's mesh and per-subset draw state, resolved once and kept.</summary>
    /// <remarks>
    /// Keyed by reference: <see cref="WorldPlacement"/> is a record, and its value equality would hash
    /// every field of every placement on every lookup.
    /// </remarks>
    private readonly Dictionary<WorldPlacement, ResolvedWorldModel?> _resolved = new(ReferenceEqualityComparer.Instance);

    /// <summary>The destroyed-variant models, for placements whose head has been shot out.</summary>
    private readonly Dictionary<WorldPlacement, ResolvedWorldModel?> _resolvedDestroyed = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<WorldPlacement, ResolvedWorldModel?[]> _resolvedVariants = new(ReferenceEqualityComparer.Instance);

    /// <summary>The lower levels of detail, each placement the level-of-detail policy made for one.</summary>
    private readonly Dictionary<WorldPlacement, ResolvedWorldModel?> _resolvedLevels = new(ReferenceEqualityComparer.Instance);

    // The placements a bomb has blown holes through, each with its holed mesh, until the level is put back.
    private readonly Dictionary<WorldPlacement, ResolvedWorldModel> _breached = new(ReferenceEqualityComparer.Instance);

    /// <summary>Initializes the resolver over the renderer's device and its texture and lightmap caches.</summary>
    /// <param name="device">The device meshes upload to.</param>
    /// <param name="logger">Where to report upload problems.</param>
    /// <param name="transforms">What each placement is displayed as.</param>
    /// <param name="textures">The diffuse texture cache.</param>
    /// <param name="lightmaps">The baked lightmap pages.</param>
    internal WorldSubsetResolver(
        IGraphicsDevice device,
        IOpenIgiLogger logger,
        WorldPlacementTransforms transforms,
        WorldTextureCache textures,
        WorldLightmapPages lightmaps)
    {
        _device = device;
        _logger = logger;
        _transforms = transforms;
        _textures = textures;
        _lightmaps = lightmaps;
    }

    /// <summary>Gets or sets which of the level's sub-meshes are light fixtures.</summary>
    internal LampDetector.Lamps Lamps { get; set; } = LampDetector.Lamps.None;

    /// <summary>Gets or sets which of the level's lamps are currently lit, or <see langword="null"/> for all of them.</summary>
    internal LampSwitchboard? Switchboard
    {
        get => _switchboard;
        set
        {
            if (ReferenceEquals(_switchboard, value))
            {
                return;
            }

            _switchboard = value;

            // Each placement's binding to the light it houses is resolved with its subsets, so a new
            // board has to melt them for the same reason a reloaded material library does. They
            // re-resolve on the next draw at the cost of a dictionary lookup each.
            MeltResolvedSubsets();
        }
    }

    /// <summary>Gets or sets what each of the level's textures is made of.</summary>
    internal MaterialLibrary Materials
    {
        get => _materials;
        set
        {
            _materials = value ?? MaterialLibrary.Empty;

            // The resolved subsets bake each surface's material in, so a reloaded library has to melt
            // them; they re-resolve from the caches on the next draw at dictionary-lookup cost.
            MeltResolvedSubsets();
        }
    }

    /// <summary>Resolves one placement's mesh, textures and lightmap pages without drawing it.</summary>
    /// <param name="scene">The scene the placement belongs to.</param>
    /// <param name="authored">The placement as authored.</param>
    internal void MakeResident(WorldScene scene, WorldPlacement authored)
    {
        WorldPlacement placement = _transforms.DisplayedPlacement(authored);

        MeshGeometry? geometry = placement.BentGeometry ?? GetGeometry(placement);
        if (geometry is null)
        {
            return;
        }

        GetMesh(placement.BentGeometry is null ? placement.Instance.Name : placement.TaskName, geometry);
        _lightmaps.GetLightmapPages(scene, placement);

        foreach (MeshSubset subset in geometry.Subsets)
        {
            if (subset.IndexCount > 0
                && subset.HasMaterial
                && placement.Pack.TryGetTextureName(placement.Instance, subset.MaterialSlot, out string texture))
            {
                _textures.GetTexture(texture);
            }
        }
    }

    /// <summary>Chooses the model a placement shows this frame, resolving it the first time it is shown.</summary>
    /// <param name="authored">The placement as authored.</param>
    /// <param name="entry">The placement's frame entry, whose displayed placement is refreshed as the choice changes.</param>
    /// <param name="destroyed">Whether it shows its destroyed replacement.</param>
    /// <param name="variant">The variant it wears, or -1.</param>
    /// <returns>The model, or <see langword="null"/> when it has nothing to draw.</returns>
    internal ResolvedWorldModel? SelectModel(WorldPlacement authored, ref WorldFrameEntry entry, bool destroyed, int variant)
    {
        ResolvedWorldModel? model;

        // A wall a bomb has blown a hole through draws its holed mesh until the level is put back.
        if (_breached.Count > 0 && _breached.TryGetValue(authored, out ResolvedWorldModel? holed))
        {
            entry.Displayed ??= _transforms.DisplayedPlacement(authored);
            return holed;
        }

        if (variant >= 0)
        {
            // A placement wearing one of its variants: each resolved once, the displayed one refreshed as it changes.
            if (!_resolvedVariants.TryGetValue(authored, out ResolvedWorldModel?[]? resolvedVariants))
            {
                resolvedVariants = new ResolvedWorldModel?[authored.Variants!.Count];
                _resolvedVariants[authored] = resolvedVariants;
            }

            model = resolvedVariants[variant];
            if (model is null || entry.Displayed is null || variant != entry.Variant || destroyed != entry.WasDestroyed)
            {
                WorldPlacement displayed = _transforms.DisplayedPlacement(authored);
                if (model is null)
                {
                    model = ResolveModel(displayed);
                    resolvedVariants[variant] = model;
                }

                entry.Displayed = displayed;
            }
        }
        else
        {
            Dictionary<WorldPlacement, ResolvedWorldModel?> cache = destroyed ? _resolvedDestroyed : _resolved;
            if (!cache.TryGetValue(authored, out model))
            {
                WorldPlacement displayed = _transforms.DisplayedPlacement(authored);
                model = ResolveModel(displayed);
                entry.Displayed = displayed;
                cache[authored] = model;
            }
            else if (entry.Displayed is null || destroyed != entry.WasDestroyed || entry.Variant >= 0)
            {
                entry.Displayed = _transforms.DisplayedPlacement(authored);
            }
        }

        return model;
    }

    /// <summary>Drops every placement's resolved state, returning its occlusion queries to the device.</summary>
    internal void ForgetResolved()
    {
        MendBreaches();
        DestroyResolvedQueries();
        _resolved.Clear();
        _resolvedDestroyed.Clear();
        _resolvedVariants.Clear();
        _resolvedLevels.Clear();
    }

    /// <summary>Resolves one of a placement's lower levels of detail, once.</summary>
    /// <param name="level">The level's placement.</param>
    /// <returns>Its model, or <see langword="null"/> when it does not build.</returns>
    internal ResolvedWorldModel? ResolveLevel(WorldPlacement level)
    {
        if (!_resolvedLevels.TryGetValue(level, out ResolvedWorldModel? model))
        {
            model = ResolveModel(level);
            _resolvedLevels[level] = model;
        }

        return model;
    }

    /// <summary>Draws a placement as a holed mesh in place of its own, until <see cref="MendBreaches"/>.</summary>
    /// <param name="authored">The placement as authored.</param>
    /// <param name="holed">Its mesh with the hole cut through it, in the model's own space.</param>
    /// <returns>Whether it uploaded.</returns>
    internal bool Breach(WorldPlacement authored, MeshGeometry holed)
    {
        MeshHandle mesh = _device.CreateMesh(holed.Vertices, holed.Indices);
        if (!mesh.IsValid)
        {
            return false;
        }

        if (_breached.Remove(authored, out ResolvedWorldModel? earlier))
        {
            Release(earlier);
        }

        _breached[authored] = new ResolvedWorldModel(holed, mesh);
        return true;
    }

    /// <summary>Gets a value indicating whether a placement is drawn holed.</summary>
    /// <param name="authored">The placement as authored.</param>
    /// <returns>Whether it is.</returns>
    internal bool IsBreached(WorldPlacement authored) => _breached.ContainsKey(authored);

    /// <summary>Puts every holed placement back as it was, letting its holed mesh go.</summary>
    internal void MendBreaches()
    {
        foreach (ResolvedWorldModel model in _breached.Values)
        {
            Release(model);
        }

        _breached.Clear();
    }

    private void Release(ResolvedWorldModel model)
    {
        if (model.Query.IsValid)
        {
            _device.DestroyOcclusionQuery(model.Query);
            model.Query = OcclusionQueryHandle.None;
        }

        _device.DestroyMesh(model.Mesh);
    }

    /// <summary>Destroys every uploaded model mesh, as disposing the renderer does.</summary>
    internal void DestroyMeshes()
    {
        MendBreaches();
        foreach (MeshHandle mesh in _meshes.Values)
        {
            _device.DestroyMesh(mesh);
        }
    }

    /// <summary>Forgets every cached mesh, geometry and resolution, as disposing the renderer does.</summary>
    internal void Clear()
    {
        _meshes.Clear();
        _geometry.Clear();
        _resolved.Clear();
        _resolvedDestroyed.Clear();
        _resolvedVariants.Clear();
        _resolvedLevels.Clear();
    }

    /// <summary>Returns every resolved placement's occlusion query to the device.</summary>
    internal void DestroyResolvedQueries()
    {
        foreach (ResolvedWorldModel? model in _resolved.Values)
        {
            if (model is { Query.IsValid: true })
            {
                _device.DestroyOcclusionQuery(model.Query);
                model.Query = OcclusionQueryHandle.None;
            }
        }

        foreach (ResolvedWorldModel? model in _resolvedDestroyed.Values)
        {
            if (model is { Query.IsValid: true })
            {
                _device.DestroyOcclusionQuery(model.Query);
                model.Query = OcclusionQueryHandle.None;
            }
        }

        foreach (ResolvedWorldModel? model in _resolvedLevels.Values)
        {
            if (model is { Query.IsValid: true })
            {
                _device.DestroyOcclusionQuery(model.Query);
                model.Query = OcclusionQueryHandle.None;
            }
        }

        foreach (ResolvedWorldModel?[] variants in _resolvedVariants.Values)
        {
            foreach (ResolvedWorldModel? model in variants)
            {
                if (model is { Query.IsValid: true })
                {
                    _device.DestroyOcclusionQuery(model.Query);
                    model.Query = OcclusionQueryHandle.None;
                }
            }
        }
    }

    /// <summary>Resolves a displayed placement's geometry and mesh; subsets stay lazy.</summary>
    /// <remarks>
    /// Deliberately in two stages: the mesh is needed before culling, but the textures and lightmaps
    /// are not — resolving those only when a placement first passes a frustum keeps residency
    /// spreading over the walk exactly as it did when the draw loop resolved them inline.
    /// </remarks>
    internal ResolvedWorldModel? ResolveModel(WorldPlacement displayed)
    {
        MeshGeometry? geometry = displayed.BentGeometry ?? GetGeometry(displayed);
        if (geometry is null)
        {
            return null;
        }

        MeshHandle mesh = GetMesh(
            displayed.BentGeometry is null ? displayed.Instance.Name : displayed.TaskName,
            geometry);
        return mesh.IsValid ? new ResolvedWorldModel(geometry, mesh) : null;
    }

    /// <summary>The same surface with its lamp turned down, or turned off altogether.</summary>
    /// <remarks>
    /// <para>
    /// Emission is not a brightness on this path — it is a SHADING MODEL. A surface with any emission at
    /// all is written to the G-buffer as unlit and comes out of the lighting pass as its own albedo
    /// times that number, so scaling it towards zero does not fade a panel back into the room: it fades
    /// it to black, and a switched-off lamp in a lit corridor ends up a hole in the wall.
    /// </para>
    /// <para>
    /// So the last part of the fade is a handover rather than a ramp. Below the threshold the emission
    /// is dropped outright and the panel becomes an ordinary lit surface, which is what a dead fitting
    /// is. The threshold is low — under a third of albedo, dimmer than the same panel would be lit in
    /// any room worth lighting — so the step it costs is smaller than the step of leaving it out, and it
    /// lands two hundred milliseconds into a fade nobody is looking at the panel during.
    /// </para>
    /// <para>
    /// It also has to clear <see cref="SurfaceMaterial.ExcludedFromOcclusion"/>, which is a quarter and
    /// is not a brightness at all: the G-buffer has no flags channel, so that one value in the emissive
    /// slot means "leave this surface out of the ambient occlusion". A lamp allowed to fade through it
    /// would spend a frame claiming to be that instead.
    /// </para>
    /// </remarks>
    internal static SurfaceMaterial Dimmed(SurfaceMaterial material, float glow)
    {
        float emissive = material.Emissive * glow;

        return material with { Emissive = emissive < 0.3f ? 0f : emissive };
    }

    /// <summary>Resolves a model's per-subset textures, materials and lightmap pages, once.</summary>
    internal WorldSubsetDraw[] ResolveSubsets(WorldScene scene, ResolvedWorldModel model, WorldPlacement displayed)
    {
        TextureHandle[] pages = _lightmaps.GetLightmapPages(scene, displayed);

        int drawable = 0;
        foreach (MeshSubset subset in model.Geometry.Subsets)
        {
            if (subset.IndexCount > 0)
            {
                drawable++;
            }
        }

        WorldSubsetDraw[] subsets = new WorldSubsetDraw[drawable];
        int cursor = 0;
        bool anyLamp = false;
        foreach (MeshSubset subset in model.Geometry.Subsets)
        {
            if (subset.IndexCount == 0)
            {
                continue;
            }

            TextureHandle diffuse = TextureHandle.None;
            SurfaceMaterial material = _materials.Default;
            bool lamp = false;
            string? textureName = null;

            if (subset.HasMaterial
                && displayed.Pack.TryGetTextureName(displayed.Instance, subset.MaterialSlot, out string texture))
            {
                diffuse = _textures.GetSurfaceTexture(texture, displayed.Instance.Name, model.Geometry, subset);
                textureName = texture;

                // What this surface is made of. A sub-mesh that names no texture takes the default
                // rather than inheriting the previous draw's, exactly as the inline loop did.
                material = _textures.ForUpload(diffuse, _materials.For(texture));

                // ...and whether this particular sub-mesh is a lamp, which is not a property of the
                // texture. A texture is shared -- the page that skins a ceiling tube also skins the panel
                // it hangs from and, in level 1, the side of an office cabinet -- so making a texture
                // emissive glowed a whole garage soffit and put a flat white slab down that cabinet.
                // Size alone does not save it either: the cabinet's panel is smaller than a fluorescent
                // batten. Only the model and material slot the detector or the manifest named will do.
                //
                // The strength comes from there too, because one texture is not one brightness: a
                // floodlight and the lamp over a door draw with the same page and are not the same light.
                //
                // Never over an authored material. A materials.json entry saying a surface glows is
                // somebody having looked at it, and nothing worked out here overrules that.
                if (material.Emissive <= 0f
                    && Lamps.TryGetStrength(displayed.Instance.Name, subset.MaterialSlot, out float glow)
                    // Older mission lists include the steel joints. Respect the shared casing
                    // classification even when no authored texture pack is active.
                    && !_materials.IsHousing(texture, displayed.Instance.Name)
                    && !_textures.IsHousing(diffuse, displayed.Instance.Name))
                {
                    material = material with { Emissive = glow };

                    // ...and this, and only this, is what a wall switch may turn down. An authored
                    // emissive above -- a screen, a sign, the sky dome -- is somebody having decided that
                    // surface gives off light, and it is not a lamp anybody can switch off.
                    lamp = true;
                    anyLamp = true;
                }
            }

            // Each sub-mesh names the page it samples; a model with none, or one whose bake is
            // absent, draws with the device's white lightmap and is simply unshaded.
            TextureHandle lightmap = subset.LightmapPage < pages.Length
                ? pages[subset.LightmapPage]
                : TextureHandle.None;

            subsets[cursor++] = new WorldSubsetDraw(
                subset.IndexOffset,
                subset.IndexCount,
                subset.TriangleCount,
                diffuse,
                material,
                lightmap,
                lamp,
                subset.SkinIndexCount,
                subset.Blend,
                textureName);
        }

        // Use the same switch as the bullet contact. Only unsourced glows need a distance lookup.
        model.LampFixture = -1;
        if (anyLamp && Switchboard is { } board)
        {
            model.LampFixture = board.FixtureFor(displayed);
            if (model.LampFixture < 0)
            {
                model.LampFixture = board.NearestFixture(displayed.Position, LampBindingRadius);
            }
        }

        model.Subsets = subsets;

        bool glass = false;
        foreach (WorldSubsetDraw drawn in subsets)
        {
            glass |= drawn.Material.Glass;
        }

        model.HasGlass = glass;
        return subsets;
    }

    /// <summary>Drops every placement's resolved per-subset state, so the next draw resolves it again.</summary>
    internal void MeltResolvedSubsets()
    {
        foreach (var model in _breached.Values)
        {
            model.Subsets = null;
        }

        foreach (ResolvedWorldModel? model in _resolved.Values)
        {
            if (model is not null)
            {
                model.Subsets = null;
            }
        }

        foreach (ResolvedWorldModel? model in _resolvedDestroyed.Values)
        {
            if (model is not null)
            {
                model.Subsets = null;
            }
        }

        foreach (ResolvedWorldModel? model in _resolvedLevels.Values)
        {
            if (model is not null)
            {
                model.Subsets = null;
            }
        }

        foreach (ResolvedWorldModel?[] variants in _resolvedVariants.Values)
        {
            foreach (ResolvedWorldModel? model in variants)
            {
                if (model is not null)
                {
                    model.Subsets = null;
                }
            }
        }
    }

    /// <summary>Builds a placement's model geometry, once per model name.</summary>
    internal MeshGeometry? GetGeometry(WorldPlacement placement)
    {
        if (_geometry.TryGetValue(placement.Instance.Name, out MeshGeometry? cached))
        {
            return cached;
        }

        MeshGeometry? built = BuildGeometry(placement.Instance.Name, placement.Model);
        _geometry[placement.Instance.Name] = built;
        return built;
    }

    /// <summary>Builds the mesh used by the world renderer and its lighting passes.</summary>
    internal static MeshGeometry? BuildGeometry(string name, MefModel model)
    {
        MeshGeometry? mesh = MefMeshBuilder.Build(model, (float)(1.0 / WorldScene.UnitsPerMetre));
        if (mesh is { HasDerivedNormals: false } && name == "206_01_1")
        {
            RepairCabinetFront(mesh);
        }

        if (mesh is null || mesh.HasDerivedNormals || !InvertedLightmapModels.Contains(name))
        {
            return mesh;
        }

        // Some doors and room shells have inward-facing normals. Lamp rays then
        // start inside the solid and direct lighting hits the wrong side.
        // Keep smoothing and winding. The entrance includes a few correctly oriented faces,
        // so only flip vertices whose incident faces all disagree with their normals.
        Vertex3D[] vertices = mesh.Vertices;
        ushort[] indices = mesh.Indices;
        bool mixedShell = name.Equals("488_05_1", StringComparison.OrdinalIgnoreCase);
        bool[] aligned = new bool[vertices.Length];
        bool[] opposed = new bool[vertices.Length];
        for (int i = 0; i + 2 < indices.Length; i += 3)
        {
            Vertex3D a = vertices[indices[i]];
            Vertex3D b = vertices[indices[i + 1]];
            Vertex3D c = vertices[indices[i + 2]];
            Vector3f face = Vector3f.Cross(b.Position - a.Position, c.Position - a.Position);
            if (!mixedShell && Vector3f.Dot(face, a.Normal + b.Normal + c.Normal) > 0f)
            {
                // A replacement for a uniformly inverted model may already be fixed.
                return mesh;
            }

            for (int j = i; j < i + 3; j++)
            {
                int index = indices[j];
                float dot = Vector3f.Dot(face, vertices[index].Normal);
                aligned[index] |= dot > 0f;
                opposed[index] |= dot < 0f;
            }
        }

        for (int i = 0; i < vertices.Length; i++)
        {
            if (aligned[i] || !opposed[i])
            {
                continue;
            }

            Vertex3D v = vertices[i];
            vertices[i] = new Vertex3D(v.Position, -v.Normal, v.DiffuseU, v.DiffuseV, v.LightmapU, v.LightmapV, v.Colour, v.SurfaceNormal);
        }

        return mesh;
    }

    // The lower drawer's upper corner carries the underside normal. Only repair
    // that perpendicular corner on a forward-facing panel. The pull shares its UVs.
    private static void RepairCabinetFront(MeshGeometry mesh)
    {
        foreach (MeshSubset subset in mesh.Subsets)
        {
            if (subset.MaterialSlot != 3)
            {
                continue;
            }

            for (int i = subset.IndexOffset; i < subset.IndexOffset + subset.IndexCount; i += 3)
            {
                Vertex3D a = mesh.Vertices[mesh.Indices[i]];
                Vertex3D b = mesh.Vertices[mesh.Indices[i + 1]];
                Vertex3D c = mesh.Vertices[mesh.Indices[i + 2]];
                if (a.Position.Y != b.Position.Y || a.Position.Y != c.Position.Y ||
                    a.Normal.Y + b.Normal.Y + c.Normal.Y < 1.99f)
                {
                    continue;
                }

                for (int j = i; j < i + 3; j++)
                {
                    ref Vertex3D v = ref mesh.Vertices[mesh.Indices[j]];
                    if (v.Normal.Z < -0.99f)
                    {
                        v = new Vertex3D(v.Position, new Vector3f(0, 1, 0), v.DiffuseU, v.DiffuseV,
                            v.LightmapU, v.LightmapV, v.Colour, v.SurfaceNormal);
                    }
                }
            }
        }
    }

    private static readonly HashSet<string> InvertedLightmapModels = new(StringComparer.OrdinalIgnoreCase)
    {
        "500_01_1", // Panelled office door and its lower detail meshes
        "500_01_2",
        "500_01_3",
        "506_01_1", // Sliding tunnel door
        "462_03_1", // Underground divider room
        "462_04_1", // Ammunition room
        "488_05_1", // Entrance hall
        "480_02_1", // Common room
        "481_02_1", // Sentry gun area
        "482_02_1", // Second area
    };

    /// <summary>Uploads a model's mesh, once per name.</summary>
    internal MeshHandle GetMesh(string name, MeshGeometry geometry)
    {
        if (_meshes.TryGetValue(name, out MeshHandle cached))
        {
            return cached;
        }

        MeshHandle handle = MeshHandle.None;
        try
        {
            handle = _device.CreateMesh(geometry.Vertices, geometry.Indices);
        }
        catch (Exception ex) when (ex is ArgumentException or GraphicsDeviceException)
        {
            _logger.Warning(WorldRenderer.LogCategory, $"Model '{name}' did not upload: {ex.Message}");
        }

        _meshes[name] = handle;
        return handle;
    }

    /// <summary>Captures every distinct model's surface into the card atlas.</summary>
    /// <param name="scene">The level, for the placements that name which models are used.</param>
    /// <param name="cardResolution">How many texels per world unit a card asks for.</param>
    /// <returns>What was captured, or <see langword="null"/> when there was nothing to capture.</returns>
    internal (SurfaceCacheCapture.Result Capture, SurfaceCacheInstances? Instances)? CaptureSurfaceCache(
        WorldScene scene, float cardResolution)
    {
        List<SurfaceCacheCapture.Subject> subjects = [];
        List<MeshHandle> meshes = [];

        // Which captured model each instance name became, so the per-placement lighting layout can join
        // a placement back to the cards its model contributed.
        Dictionary<string, int> modelOfName = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);

        foreach (WorldPlacement placement in scene.Placements)
        {
            if (placement.BentGeometry is not null || !seen.Add(placement.Instance.Name))
            {
                continue;
            }

            if (GetGeometry(placement) is not { } geometry || geometry.Indices.Length < 3)
            {
                continue;
            }

            MeshHandle mesh = GetMesh(placement.Instance.Name, geometry);

            if (!mesh.IsValid)
            {
                continue;
            }

            IReadOnlyList<MeshCard> cards = MeshCardBaker.Bake(geometry, cardResolution);

            if (cards.Count == 0)
            {
                continue;
            }

            // Captured by value so the closure does not depend on which placement the loop is on when
            // the capture actually runs.
            WorldPlacement owner = placement;

            subjects.Add(new SurfaceCacheCapture.Subject(
                geometry,
                cards,
                subset =>
                {
                    TextureHandle diffuse = TextureHandle.None;
                    SurfaceMaterial material = _materials.Default;

                    if (subset.HasMaterial
                        && owner.Pack.TryGetTextureName(owner.Instance, subset.MaterialSlot, out string texture))
                    {
                        diffuse = _textures.GetSurfaceTexture(texture, owner.Instance.Name, geometry, subset);
                        material = _textures.ForUpload(diffuse, _materials.For(texture));
                    }

                    // No lightmap. A card belongs to a model and a bake belongs to a placement, so
                    // there is no single bake a shared card could carry -- see CardAtlasShaders.
                    return (diffuse, TextureHandle.None, material);
                }));

            modelOfName[placement.Instance.Name] = subjects.Count - 1;
            meshes.Add(mesh);
        }

        if (SurfaceCacheCapture.Capture(_device, subjects, meshes, 8192, _logger) is not { } captured)
        {
            return null;
        }

        // A card's SURFACE belongs to the model and is shared; its LIGHTING belongs to the placement and
        // is not -- one crate stands in sunlight and another in a hangar's shadow. So the lighting gets
        // a second layout, a page per placement of each card.
        SurfaceCacheInstances? instances = SurfaceCacheInstances.Build(
            captured,
            scene.Placements,
            placement => placement.BentGeometry is null
                && modelOfName.TryGetValue(placement.Instance.Name, out int model) ? model : -1,
            8192,
            _logger);

        return (captured, instances);
    }
}
