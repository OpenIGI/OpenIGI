using OpenIGI.Formats;
using OpenIGI.Formats.Textures;
using OpenIGI.Formats.World;
using OpenIGI.Game.Igi2.World;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Game.Igi2.Tests;

/// <summary>
/// The last link of the world chain: from a placed model's draw record to the pixels it samples.
/// </summary>
/// <remarks>
/// <para>
/// A level names a virtual model; the pack turns it into a mesh and a set of material slots; the mesh's
/// draw records name slots; <c>GTT</c> and <c>TEXF</c> turn a slot into a texture name; the level's
/// <c>textures/*.res</c> holds its pixels. Every step of that was established separately, and this walks
/// all of it end to end over the whole corpus, because a chain is exactly the kind of thing where every
/// link passes its own test and the join still fails.
/// </para>
/// <para>
/// Nothing here draws. It establishes that a renderer asking these questions gets an answer.
/// </para>
/// </remarks>
public sealed class RetailIgi2MaterialTests
{
    /// <summary>Every material slot a placed mesh names resolves to a texture the level ships.</summary>
    /// <remarks>
    /// <para>
    /// The counts are exact because the corpus is fixed, and they are the point: a regression in any of
    /// the five links moves one of them, and which one moves says which link broke.
    /// </para>
    /// <para>
    /// Records with no slot are not failures — <see cref="MefDrawRecord.NoMaterialSlot"/> means the record
    /// draws untextured, which is a thing the format says and the renderer has to honour.
    /// </para>
    /// </remarks>
    [RequiresTitleDataFact("igi2")]
    public void Every_material_slot_of_every_placed_mesh_resolves_to_a_shipped_texture()
    {
        int meshes = 0;
        int records = 0;
        int untextured = 0;
        int resolved = 0;
        int missing = 0;
        int editorModels = 0;
        List<(string Model, int Records)> destroyedOnly = [];
        HashSet<string> textures = new(StringComparer.OrdinalIgnoreCase);

        foreach (Igi2Level level in Igi2Level.All())
        {
            // Game_CreateHandler clears the LODs of the editor's "none" model. The archives still
            // contain one untextured mesh for it in each level that names it.
            if (level.Root.Descendants().Any(Igi2Level.WearsNoModel))
            {
                Assert.True(level.Table.TryGetInstance(Igi2WorldScene.NoModel, out _));
                Assert.True(level.TryReadModel(Igi2WorldScene.NoModel, out MefModel? marker));
                Assert.False(Assert.Single(marker.DrawRecords).HasMaterial);
                Assert.Null(level.ModelFor(Igi2WorldScene.NoModel));
                editorModels++;
            }

            // The same virtual model wears the same textures on every placement within a level.
            foreach (IGrouping<string, Igi2Placement> group in level.Scene.Placements.GroupBy(p => p.Model, StringComparer.OrdinalIgnoreCase))
            {
                string virtualModel = group.Key;
                if (!level.Table.TryResolveMesh(virtualModel, out string? mesh)
                    || !Igi2Level.TryRead(level.Models, Igi2WorldScene.ModelResourceName(mesh), out ReadOnlyMemory<byte> bytes))
                {
                    continue;
                }

                MefModel model = MefModel.Read(bytes, AssetFormatProfile.Igi2);
                if (group.All(p => p.IsHiddenUntilDestroyed))
                {
                    destroyedOnly.Add((virtualModel, model.DrawRecords.Count));
                }

                meshes++;
                foreach (MefDrawRecord record in model.DrawRecords)
                {
                    records++;
                    if (!record.HasMaterial)
                    {
                        untextured++;
                        continue;
                    }

                    if (!level.Table.TryResolveTexture(virtualModel, record.MaterialSlot, out string? texture))
                    {
                        missing++;
                        continue;
                    }

                    resolved++;
                    textures.Add(texture);
                    Assert.True(
                        Igi2Level.TryRead(level.Textures, Igi2ModelTable.TextureResourceName(texture), out ReadOnlyMemory<byte> pixels),
                        $"'{virtualModel}' slot {record.MaterialSlot} wants '{texture}', which the level does not ship.");
                    Assert.Equal(11u, TexFile.ReadVersion(pixels.Span));
                }
            }
        }

        // The script's initial choices include the editor marker. Only one replacement mesh is
        // unique to a destroyed state. Check both inventories against the original archive counts.
        Assert.Equal(23, editorModels);
        Assert.Equal(("113_04_1", 3), Assert.Single(destroyedOnly));
        Assert.Equal(1_898, meshes + editorModels - destroyedOnly.Count);
        Assert.Equal(6_588, records + editorModels - destroyedOnly.Sum(item => item.Records));
        // Not one slot goes unanswered. This started at 358 and the residue was the finding: the missing
        // slots all belonged to meshes resolved against the wrong pack, so a mesh arrived wearing another
        // model's material list. Fixing the pack made the number zero rather than smaller, which is what
        // says the cause was found rather than the symptom trimmed.
        Assert.Equal(0, missing);
        Assert.Equal(records - untextured, resolved);
        Assert.Equal(25, untextured + editorModels);
        Assert.Equal(1_005, textures.Count);
    }

    /// <summary>Two uniforms of one soldier mesh really do sample different textures.</summary>
    /// <remarks>
    /// The measurement above would pass just as well if every slot resolved to the same texture, so this
    /// pins the thing the table exists for. <c>location1</c>'s <c>rsg1_1</c> and <c>rsg3_1</c> are one
    /// mesh with slot sets <c>[2,3]</c> and <c>[2,5]</c>; they share their first texture and differ in
    /// their second, which is the uniform.
    /// </remarks>
    [RequiresTitleDataFact("igi2")]
    public void One_mesh_in_two_uniforms_samples_two_different_textures()
    {
        string path = Path.Combine(
            GameDataSource.Igi2.RequireRoot(), "missions", "location1", "common", "location1.mtp");
        Igi2ModelTable table = Igi2ModelTable.Create([MtpPack.Read(File.ReadAllBytes(path))]);

        Assert.True(table.TryResolveTexture("rsg1_1", 0, out string? firstShared));
        Assert.True(table.TryResolveTexture("rsg3_1", 0, out string? thirdShared));
        Assert.Equal(firstShared, thirdShared);

        Assert.True(table.TryResolveTexture("rsg1_1", 1, out string? firstUniform));
        Assert.True(table.TryResolveTexture("rsg3_1", 1, out string? thirdUniform));
        Assert.NotEqual(firstUniform, thirdUniform);
    }
}
