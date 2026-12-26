using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Textures;
using OpenIGI.Game.World;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Rendering;

/// <summary>Level-local tree prototypes. Only the presentation changes, never the placement or its collision.</summary>
internal sealed class TreeCanopy(IGraphicsDevice device, IOpenIgiLogger logger) : IDisposable
{
    private readonly Dictionary<(MeshGeometry Source, int Variant, bool Far), ResolvedWorldModel?> _models = [];
    private TextureHandle _wood;
    private TextureHandle _barkDetail;
    private TextureHandle _pine;
    private TextureHandle _leaf;

    internal static bool Supports(string name) => name is "900_01_1" or "902_01_1" or "905_01_1";

    internal ResolvedWorldModel? Resolve(WorldPlacement placement, MeshGeometry source, int index, Vector3d eye)
    {
        bool grove = placement.Instance.Name == "902_01_1";
        bool pine = placement.Instance.Name != "905_01_1";
        bool far = (placement.Position - eye).Length > (grove ? 170 : pine ? 105 : 70);
        int variant = grove ? 0 : index & 3;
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
                crown = Upload(TreeTextures.Spray(pine), TextureAddressMode.Clamp);
            }

            if (!_wood.IsValid)
            {
                var (colour, detail) = TreeTextures.Bark();
                _wood = Upload(colour, TextureAddressMode.Repeat);
                var (chain, levels) = LinearMipChain.Build(detail, colour.Width, colour.Height);
                _barkDetail = device.CreateTexture(new TextureDescription(colour.Width, colour.Height,
                    levels, TextureFilter.Linear, TextureAddressMode.Repeat) { HoldsData = true }, chain);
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

    private WorldSubsetDraw Draw(MeshSubset part, TextureHandle texture, string name) =>
        new(part.IndexOffset, part.IndexCount, part.TriangleCount, texture,
            part.Blend == SubsetBlend.AlphaTested
                ? new SurfaceMaterial(Roughness: 1, Matte: true) { Foliage = true }
                : new SurfaceMaterial(Roughness: 0.85f) { AuthoredDetail = _barkDetail.IsValid },
            TextureHandle.None,
            Blend: part.Blend, TextureName: name);

    private TextureHandle Upload(TextureImage image, TextureAddressMode address) =>
        device.CreateTexture(new TextureDescription(image.Width, image.Height, image.MipLevels, TextureFilter.Linear, address), image.Pixels);

    public void Dispose()
    {
        foreach (var model in _models.Values)
        {
            if (model != null)
            {
                device.DestroyMesh(model.Mesh);
            }
        }

        _models.Clear();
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
