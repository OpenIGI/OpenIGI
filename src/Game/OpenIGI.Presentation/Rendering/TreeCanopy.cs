using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Resources;
using OpenIGI.Formats.Textures;
using OpenIGI.Game.World;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Rendering;

/// <summary>Level-local tree prototypes. Only the presentation changes, never the placement or its collision.</summary>
internal sealed class TreeCanopy(IGraphicsDevice device, IOpenIgiLogger logger, ResourceRegistry resources) : IDisposable
{
    private readonly Dictionary<(MeshGeometry Source, int Variant, bool Far), ResolvedWorldModel?> _models = [];
    private readonly Dictionary<(MeshGeometry Source, int Variant, int Level), ResolvedWorldModel?> _packed = [];
    private readonly Dictionary<string, (TextureHandle Colour, TextureHandle Detail)> _species = [];
    private TextureHandle _wood;
    private TextureHandle _barkDetail;
    private TextureHandle _pine;
    private TextureHandle _leaf;

    internal static bool Supports(string name) => name is "900_01_1" or "902_01_1" or "905_01_1";

    internal ResolvedWorldModel? Resolve(WorldPlacement placement, MeshGeometry source, int index, Vector3d eye)
    {
        bool grove = placement.Instance.Name == "902_01_1";
        bool pine = placement.Instance.Name != "905_01_1";
        double distance = (placement.Position - eye).Length;
        int variant = grove ? 0 : index & 3;
        if (ResolvePacked(source, pine, grove, variant, distance) is { } tree)
        {
            return tree;
        }

        bool far = distance > (grove ? 170 : pine ? 105 : 70);
        var key = (source, variant, far);
        if (_models.TryGetValue(key, out var cached))
        {
            return cached;
        }

        // Each tree has eight half sheets and a central intersection. TREE_BIG is a stand of ten.
        // Leave custom replacement models alone if they don't have the original layout.
        var geometry = TreeGeometry.Grow(source, grove ? 10 : 1, pine, variant, far);
        if (geometry is null)
        {
            return _models[key] = null;
        }

        try
        {
            ref TextureHandle crown = ref (pine ? ref _pine : ref _leaf);
            if (!crown.IsValid)
            {
                var spray = Packed(pine ? "pine" : "leaves", bark: false);
                if (spray?.Compressed is { } branches)
                {
                    crown = UploadBlocks(branches, TextureAddressMode.Clamp);
                }
                else
                {
                    var image = TreeTextures.Spray(pine);
                    image.PreserveAlphaCoverage(TextureDecodeCache.AlphaTestCutoff);
                    crown = Upload(image, TextureAddressMode.Clamp);
                }
            }

            if (!_wood.IsValid)
            {
                if (Packed("bark", bark: true) is { Compressed: { } wood, CompressedSurface: { } surface })
                {
                    _wood = UploadBlocks(wood, TextureAddressMode.Repeat);
                    _barkDetail = UploadBlocks(surface, TextureAddressMode.Repeat, data: true);
                }
                else
                {
                    var (colour, detail) = TreeTextures.Bark();
                    _wood = Upload(colour, TextureAddressMode.Repeat);
                    var (chain, levels) = LinearMipChain.Build(detail, colour.Width, colour.Height);
                    _barkDetail = device.CreateTexture(new TextureDescription(colour.Width, colour.Height,
                        levels, TextureFilter.Linear, TextureAddressMode.Repeat) { HoldsData = true }, chain);
                }

                if (_barkDetail.IsValid)
                {
                    device.SetTextureDetail(_wood, _barkDetail);
                }
            }

            var mesh = device.CreateMesh(geometry.Vertices, geometry.Indices);
            return _models[key] = new ResolvedWorldModel(geometry, mesh)
            {
                Subsets =
                [
                    Draw(geometry.Subsets[0], _wood, "bark"),
                    Draw(geometry.Subsets[1], crown, pine ? "spruce" : "leaves"),
                ],
            };
        }
        catch (GraphicsDeviceException ex)
        {
            logger.Warning(WorldRenderer.LogCategory, $"Using original tree geometry: {ex.Message}");
            return _models[key] = null;
        }
    }

    private ResolvedWorldModel? ResolvePacked(MeshGeometry source, bool pine, bool grove, int variant, double distance)
    {
        if (!device.Capabilities.SupportsBlockCompression)
        {
            return null;
        }

        // Groves share a placement. Their ten crowns are batched together at
        // forest detail, leaving the full leaf meshes for nearby single trees.
        int level = grove ? (distance < 110 ? 2 : 3)
            : distance < 20 ? 0 : distance < 55 ? 1 : distance < 125 ? 2 : 3;
        var key = (source, variant, level);
        if (_packed.TryGetValue(key, out var cached))
        {
            return cached;
        }

        string species = pine ? "spruce" : "oak";
        bool Read(int seed, out ReadOnlyMemory<byte> data) =>
            AuthoredSurface.TryMaterialFile(resources.Overrides, $"Vegetation/{species}-{seed}-{level}.tree", out data);

        ReadOnlyMemory<byte> second = default;
        if (TreeGeometry.Sites(source, grove ? 10 : 1) is not { } sites ||
            !Read(variant & 1, out var first) || (grove && !Read(1, out second)))
        {
            return _packed[key] = null;
        }

        List<ResolvedWorldModel> batches = [];
        try
        {
            var pieces = PackedTree.Place(sites, variant, first, second);
            var bark = SpeciesTexture(species + "-bark", bark: true);
            var leaves = SpeciesTexture(species + "-leaf", bark: false);
            var subsets = new WorldSubsetDraw[pieces.Length];
            var centre = source.Bounds.Centre;
            float radius = 0;
            int triangles = 0;
            foreach (var piece in pieces)
            {
                foreach (var vertex in piece.Vertices)
                {
                    radius = MathF.Max(radius, (vertex.Position - centre).LengthSquared);
                }

                bool leaf = piece.Subsets[0].Blend == SubsetBlend.AlphaTested;
                subsets[batches.Count] = Draw(piece.Subsets[0], leaf ? leaves : bark,
                    leaf ? species + "-leaf" : species + "-bark", mapped: true);
                batches.Add(new(piece, device.CreateMesh(piece.Vertices, piece.Indices)));
                triangles += piece.TriangleCount;
            }

            logger.Information(WorldRenderer.LogCategory,
                $"Packed {species} level {level}: {sites.Length} tree(s), {triangles} triangles in {pieces.Length} batches.");
            return _packed[key] = new ResolvedWorldModel(pieces[0], batches[0].Mesh)
            {
                Subsets = subsets,
                TreeBatches = [.. batches],
                DrawBounds = new(centre, MathF.Sqrt(radius)),
            };
        }
        catch (Exception ex) when (ex is GraphicsDeviceException or InvalidDataException or TextureFormatException)
        {
            foreach (var batch in batches)
            {
                device.DestroyMesh(batch.Mesh);
            }

            logger.Warning(WorldRenderer.LogCategory, $"Using procedural fallback for {species}: {ex.Message}");
            return _packed[key] = null;
        }
    }

    private TextureHandle SpeciesTexture(string name, bool bark)
    {
        if (_species.TryGetValue(name, out var stored))
        {
            return stored.Colour;
        }

        if (!AuthoredSurface.TryMaterialFile(resources.Overrides, $"Vegetation/{name}.tex", out var bytes))
        {
            throw new InvalidDataException($"Missing {name}.");
        }

        var frame = PackPicture.ReadFirstFrame(bytes);
        if (frame.Compressed is not { Width: 1024, Height: 1024, MipLevels: 11 } image
            || image.Format != (bark ? BlockFormat.Bc1 : BlockFormat.Bc7)
            || frame.CompressedSurface is not { Width: 1024, Height: 1024, MipLevels: 11, Format: BlockFormat.Bc7 } surface)
        {
            throw new InvalidDataException($"Unexpected maps for {name}.");
        }

        var address = bark ? TextureAddressMode.Repeat : TextureAddressMode.Clamp;
        var colour = UploadBlocks(image, address);
        var detail = TextureHandle.None;
        try
        {
            detail = UploadBlocks(surface, address, data: true);
            device.SetTextureDetail(colour, detail);
            _species.Add(name, (colour, detail));
            return colour;
        }
        catch
        {
            device.DestroyTexture(colour);
            if (detail.IsValid)
            {
                device.DestroyTexture(detail);
            }

            throw;
        }
    }

    private WorldSubsetDraw Draw(MeshSubset part, TextureHandle texture, string name, bool mapped = false) =>
        new(part.IndexOffset, part.IndexCount, part.TriangleCount, texture,
            part.Blend == SubsetBlend.AlphaTested
                ? new SurfaceMaterial(Roughness: 1, Matte: true) { Foliage = true, AuthoredDetail = mapped }
                : new SurfaceMaterial(Roughness: 0.85f) { AuthoredDetail = mapped || _barkDetail.IsValid },
            TextureHandle.None,
            Blend: part.Blend, TextureName: name);

    private TextureHandle Upload(TextureImage image, TextureAddressMode address) =>
        device.CreateTexture(new TextureDescription(image.Width, image.Height, image.MipLevels, TextureFilter.Linear, address), image.Pixels);

    private PackPicture.Frame? Packed(string name, bool bark)
    {
        if (!device.Capabilities.SupportsBlockCompression ||
            !AuthoredSurface.TryMaterialFile(resources.Overrides, $"Vegetation/{name}.tex", out var bytes))
        {
            return null;
        }

        try
        {
            var frame = PackPicture.ReadFirstFrame(bytes);
            if (frame.Compressed is not { Width: 512, Height: 512, MipLevels: 10 } image
                || image.Format != (bark ? BlockFormat.Bc1 : BlockFormat.Bc7)
                || (bark && frame.CompressedSurface is not { Width: 512, Height: 512, MipLevels: 10, Format: BlockFormat.Bc7 }))
            {
                throw new InvalidDataException("Unexpected tree texture format.");
            }

            logger.Information(WorldRenderer.LogCategory, $"Packed vegetation: {name} ({image.Format}).");
            return frame;
        }
        catch (Exception ex) when (ex is TextureFormatException or InvalidDataException)
        {
            logger.Warning(WorldRenderer.LogCategory, $"Generating {name} locally: {ex.Message}");
            return null;
        }
    }

    private TextureHandle UploadBlocks(CompressedTextureImage image, TextureAddressMode address, bool data = false)
    {
        var proxy = image.Proxy;
        return device.CreateCompressedTexture(new TextureDescription(image.Width, image.Height, image.MipLevels,
            TextureFilter.Linear, address) { HoldsData = data }, image.Format, image.Levels.Span,
            proxy is null ? default : proxy.GetLevel(0), proxy?.Width ?? 0, proxy?.Height ?? 0);
    }

    public void Dispose() => Clear();

    internal void Clear()
    {
        foreach (var model in _models.Values)
        {
            if (model != null)
            {
                device.DestroyMesh(model.Mesh);
            }
        }

        _models.Clear();
        foreach (var tree in _packed.Values)
        {
            if (tree?.TreeBatches is { } batches)
            {
                foreach (var batch in batches)
                {
                    device.DestroyMesh(batch.Mesh);
                }
            }
        }

        _packed.Clear();
        foreach (var (colour, detail) in _species.Values)
        {
            device.DestroyTexture(colour);
            device.DestroyTexture(detail);
        }

        _species.Clear();
        foreach (var texture in new[] { _wood, _barkDetail, _pine, _leaf })
        {
            if (texture.IsValid)
            {
                device.DestroyTexture(texture);
            }
        }

        _wood = _barkDetail = _pine = _leaf = TextureHandle.None;
    }
}
