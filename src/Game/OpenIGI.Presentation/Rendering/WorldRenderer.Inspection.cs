using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Formats.World;
using OpenIGI.Game.World;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Rendering;

public sealed partial class WorldRenderer
{
    private WorldScene? _inspectionScene;
    private bool _inspectPack;
    private int _loggedPage;
    private bool _exportedView;
    private bool _exportedPoses;

    // Export only transforms. The audit joins these to verified model triangles on disk.
    private void LogPoses()
    {
        foreach (int i in _frameState.DrawOrder)
        {
            ref WorldFrameEntry entry = ref _frameState.Entries[i];
            if (entry.Skip || entry.Displayed is not { } placed || entry.Model is null)
            {
                continue;
            }

            var p = entry.Position;
            var r = entry.Orientation;
            _logger.Information(LogCategory, FormattableString.Invariant(
                $"HDPose {i} {placed.Instance.Name} {p.X} {p.Y} {p.Z} {r.M11} {r.M12} {r.M13} {r.M21} {r.M22} {r.M23} {r.M31} {r.M32} {r.M33}"));
        }
    }

    // Export submitted HD triangles in eye space. Only the name, UVs and vertex positions
    // leave the renderer. The offline tool checks the live manifest before loading artwork.
    private void LogPatch(int index, string name, ReadOnlySpan<Vertex3D> vertices, ReadOnlySpan<ushort> indices, in Matrix4f view)
    {
        float[] data = new float[indices.Length * 5];
        int n = 0;
        foreach (ushort i in indices)
        {
            ref readonly Vertex3D v = ref vertices[i];
            var p = view.TransformPoint(v.Position);
            data[n++] = p.X;
            data[n++] = p.Y;
            data[n++] = p.Z;
            data[n++] = v.DiffuseU;
            data[n++] = v.DiffuseV;
        }

        string payload = Convert.ToBase64String(System.Runtime.InteropServices.MemoryMarshal.AsBytes(data.AsSpan()));
        _logger.Information(LogCategory, $"HDMesh {index} {name} {payload}");
    }
    private MeshHandle _inspectionMesh;
    private readonly List<WorldSubsetDraw> _inspectionItems = [];
    private readonly Dictionary<string, (MefModel Model, int Slot)> _cellSources = new(StringComparer.OrdinalIgnoreCase);
    private MeshGeometry? _cellGeometry;
    private MeshHandle _cellMesh;
    private int _cellIndex = -1;
    private Vector3d? _cellOrigin;

    private void ReleaseModelCell()
    {
        if (_cellMesh.IsValid)
        {
            _device.DestroyMesh(_cellMesh);
        }

        _cellMesh = default;
        _cellGeometry = null;
        _cellIndex = -1;
    }

    // A diagnostic placement, never added to gameplay. Use the original draw records
    // and UVs even for a collapsed slot. The ordinary grid remains a flat swatch.
    private void DrawModelCell(WorldScene scene, in Camera3D camera, MaterialLabelGrid? labels, bool blendedOnly)
    {
        if (!ReferenceEquals(scene, _inspectionScene) || !_inspectPack)
        {
            CollectInspection(scene);
        }

        _cellOrigin ??= camera.Position;
        int index = ((MaterialCVars.WorldInspection.Value - 1) * 18) + MaterialCVars.ModelCell.Value - 1;
        if ((uint)index >= (uint)_inspectionItems.Count)
        {
            return;
        }

        WorldSubsetDraw draw = _inspectionItems[index];
        if (draw.TextureName is not { } name || !_cellSources.TryGetValue(name, out var source))
        {
            return;
        }

        if (_cellIndex != index)
        {
            ReleaseModelCell();
            if (MefMeshBuilder.Build(source.Model, (float)(1.0 / WorldScene.UnitsPerMetre)) is not { } geometry)
            {
                return;
            }

            _cellMesh = _device.CreateMesh(geometry.Vertices, geometry.Indices);
            _cellGeometry = geometry;
            _cellIndex = index;
            foreach (MeshSubset part in geometry.Subsets)
            {
                if (part.MaterialSlot == source.Slot && part.IndexCount > 0)
                {
                    _logger.Information(LogCategory, $"HDCell {index} {name} {source.Slot} {part.Blend} {part.IndexCount / 3}");
                }
            }
        }

        if (_cellGeometry is not { } mesh || !_cellMesh.IsValid)
        {
            return;
        }

        var view = camera.CreateModelView(_cellOrigin.Value);
        _device.SetCullMode(CullMode.None);
        foreach (MeshSubset part in mesh.Subsets)
        {
            if (part.MaterialSlot != source.Slot || part.IndexCount == 0)
            {
                continue;
            }

            bool blended = part.Blend is SubsetBlend.Translucent or SubsetBlend.Additive;
            if ((blended && FaceGroupBlending) != blendedOnly)
            {
                continue;
            }

            BlendMode blend = !blendedOnly ? BlendMode.Opaque
                : part.Blend == SubsetBlend.Additive ? _additiveFaceGroups : BlendMode.AlphaBlend;
            _device.SetMaterialOverride(draw.Material);
            _device.DrawMesh(_cellMesh, part.IndexOffset, part.IndexCount, view, draw.Diffuse, TextureHandle.None, blend);
            labels?.Add(mesh.Vertices, mesh.Indices.AsSpan(part.IndexOffset, part.IndexCount),
                view, name, draw.Material, _textures.UploadFor(name, draw.Diffuse));
        }

        _device.SetMaterialOverride(SurfaceMaterial.Default);
    }

    // Enumerate actual model/slot combinations, including geometry outside the spawn view.
    // One representative slot per winning texture. This is separate from the gameplay camera.
    private void CollectInspection(WorldScene scene)
    {
        ReleaseModelCell();
        _cellOrigin = null;
        _cellSources.Clear();
        _inspectionItems.Clear();
        var rows = new SortedDictionary<string, (WorldSubsetDraw Draw, string Model, int Slot)>(StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (int i in _frameState.DrawOrder)
        {
            ref WorldFrameEntry entry = ref _frameState.Entries[i];
            if (entry.Skip || entry.Displayed is not { } placed || entry.Model is not { } model
                || !seen.Add(placed.Instance.Name))
            {
                continue;
            }

            var draws = model.Subsets ?? _subsets.ResolveSubsets(scene, model, placed);
            int n = 0;
            foreach (var subset in model.Geometry.Subsets)
            {
                if (subset.IndexCount == 0)
                {
                    continue;
                }

                var draw = draws[n++];
                if (draw.TextureName is { } name && draw.Diffuse.IsValid && _textures.UploadFor(name, draw.Diffuse).Replaced)
                {
                    rows.TryAdd(name, (draw, placed.Instance.Name, subset.MaterialSlot));
                }
            }
        }

        _inspectPack = MaterialCVars.ModelInspection.Value != 0;
        _loggedPage = 0;
        if (_inspectPack)
        {
            var placedKeys = rows.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
            rows.Clear();
            foreach (var pack in new[] { scene.Mission.LevelPack, scene.Mission.CommonPack })
            {
                foreach (var instance in pack.Instances)
                {
                    if (!pack.TryGetModel(instance, out var model) || model is null)
                    {
                        continue;
                    }

                    foreach (var record in model.DrawRecords)
                    {
                        if (record.Indices.IsEmpty || !pack.TryGetTextureName(instance, record.MaterialSlot, out var key)
                            || placedKeys.Contains(key) || rows.ContainsKey(key) || _textures.InspectOverride(key) is null)
                        {
                            continue;
                        }

                        var diffuse = _textures.GetModelTexture(key, instance.Name, record.MaterialSlot);
                        if (diffuse.IsValid)
                        {
                            var material = _textures.ForUpload(diffuse, Materials.For(key));
                            var draw = new WorldSubsetDraw(0, 6, 2, diffuse, material, TextureHandle.None,
                                Blend: key.EndsWith("argb8888", StringComparison.OrdinalIgnoreCase)
                                    ? SubsetBlend.Translucent : SubsetBlend.Opaque, TextureName: key);
                            rows.Add(key, (draw, instance.Name, record.MaterialSlot));
                            _cellSources.Add(key, (model, record.MaterialSlot));
                        }
                    }
                }
            }
        }

        foreach (var (name, row) in rows)
        {
            if (_textures.InspectOverride(name) is not { } source)
            {
                continue;
            }

            MaterialLabelGrid.Upload image = _textures.UploadFor(name, row.Draw.Diffuse);
            _logger.Information(LogCategory, $"Inspection {_inspectionItems.Count} {name} {row.Model} {row.Slot} "
                + $"{image.Width} {image.Height} {row.Draw.Material.AuthoredDetail} {row.Draw.Blend} {source}");
            _inspectionItems.Add(row.Draw);
        }
        _inspectionScene = scene;
    }

    private void DrawInspection(WorldScene scene, in Camera3D camera, MaterialLabelGrid? labels, int page)
    {
        if (!ReferenceEquals(scene, _inspectionScene) || _inspectPack != (MaterialCVars.ModelInspection.Value != 0))
        {
            CollectInspection(scene);
        }

        Vector3f up = new(0, 0, 1);
        ReadOnlySpan<Vertex3D> vertices =
        [
            new(new(-.985f, .985f, 0), up, 0, 0),
            new(new(-.985f, -.985f, 0), up, 0, 1),
            new(new(.985f, -.985f, 0), up, 1, 1),
            new(new(.985f, .985f, 0), up, 1, 0),
        ];
        ReadOnlySpan<ushort> indices = [0, 1, 2, 0, 2, 3];
        if (!_inspectionMesh.IsValid)
        {
            _inspectionMesh = _device.CreateMesh(vertices, indices);
        }

        _device.SetCullMode(CullMode.None);
        for (int i = 0, first = (page - 1) * 18; i < 18 && first + i < _inspectionItems.Count; i++)
        {
            var draw = _inspectionItems[first + i];
            var delta = new Vector3d(2 * (i % 6) - 5, 2 - 2 * (i / 6), -4.55);
            var view = camera.CreateModelView(camera.Position + delta);
            _device.SetMaterialOverride(draw.Material);
            _device.DrawMesh(_inspectionMesh, 0, indices.Length, view, draw.Diffuse, TextureHandle.None, BlendMode.Opaque);
            labels?.Add(vertices, indices, view, draw.TextureName, draw.Material, _textures.UploadFor(draw.TextureName, draw.Diffuse));
        }

        if (labels is not null && _loggedPage != page && MaterialCVars.MaterialLabels.Value == 1)
        {
            // Read back the inspector's actual hits after depth selection. The HUD may suppress
            // some of their captions to avoid overlap.
            for (int y = -MaterialLabelGrid.HalfHeight; y <= MaterialLabelGrid.HalfHeight; y++)
            {
                for (int x = -MaterialLabelGrid.HalfWidth; x <= MaterialLabelGrid.HalfWidth; x++)
                {
                    var hit = labels.At(x, y);
                    if (hit.Texture is { } key && hit.Image.Replaced)
                    {
                        _logger.Information(LogCategory, $"Inspector sample {page} {x} {y} {key} {hit.Material.AuthoredDetail}");
                    }
                }
            }

            _loggedPage = page;
        }

        _device.SetMaterialOverride(SurfaceMaterial.Default);
    }
}
