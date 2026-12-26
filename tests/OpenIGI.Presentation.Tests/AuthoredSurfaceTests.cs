using System.Security.Cryptography;
using System.Text.Json;
using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Threading;
using OpenIGI.Engine.Resources;
using OpenIGI.Formats.Ilff;
using OpenIGI.Formats.Textures;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;
using OpenIGI.Rendering.Headless;
using Xunit;

namespace OpenIGI.Presentation.Tests;

public sealed class AuthoredSurfaceTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("openigi-pbr").FullName;

    [Theory]
    [InlineData(BlockFormat.Bc1)]
    [InlineData(BlockFormat.Bc7)]
    public void BlockPairKeepsFullSizeAndFallsBackOnDevicesWithoutBlocks(BlockFormat format)
    {
        byte[] source = [33, 87];
        string id = Convert.ToHexString(SHA256.HashData(source));
        var proxy = TextureImage.FromPixels(1, 1, [Bgra32.White]);
        var white = Bgra32.White;
        var packed = Bgra32.FromRgba(140, 80, 175, 45);
        var colour = Chain(format, white, proxy);
        var data = Chain(BlockFormat.Bc7, packed, null);
        var frame = new PackPicture.Frame(proxy, 4, 4, Compressed: colour, CompressedSurface: data);
        var bytes = PackPicture.Write(new PackPicture.Content([frame], 4, 4, 0, 0, default));
        string folder = Directory.CreateDirectory(Path.Combine(_root, "openigi", "materials")).FullName;
        File.WriteAllBytes(Path.Combine(folder, "pbr-00.res"), IresWriter.Write([
            new($"LOCAL:Pbr~test~{id}~v2~surface.tex", IresEntryKind.Body, bytes),
        ]));
        ResourceOverrides layers = new(_root);
        layers.Rescan();
        string hash = Convert.ToHexString(SHA256.HashData(bytes));
        var spec = JsonSerializer.SerializeToElement(new
        {
            Source = id, Width = 2, Height = 2, Revision = 2, MapScale = 2, Base = "source-base", Blocks = hash,
        });
        var surface = AuthoredSurface.Read("Pbr/test", spec, source, 2, 2, layers);
        Assert.True(surface.IsCompressed);
        Assert.Equal(4, surface.Width);
        Assert.Equal(4, surface.Height);
        Assert.Equal(3, surface.Colour.MipLevels);
        Assert.Equal(16, surface.Detail.Length);
        Assert.InRange(surface.Detail[0].G, 76, 84);
        Assert.InRange(surface.Detail[0].A, 41, 49);

        using var device = new RecordingGraphicsDevice();
        using MaterialDetailPack maps = new(device, InlineWorkScheduler.Instance) { Enabled = false };
        var handle = surface.Upload(device, maps, TextureAddressMode.Clamp);
        Assert.True(handle.IsValid);
        Assert.Equal(handle, Assert.Single(device.TextureDetails).Diffuse);
        Assert.Equal(2, device.Textures.Count);
        Assert.All(device.Textures, texture =>
        {
            Assert.Equal(3, texture.MipLevels);
            Assert.Equal(TextureAddressMode.Clamp, texture.AddressMode);
        });
        Assert.True(device.Textures[1].HoldsData);

        string key = $"Pbr/test/{id}/v2/surface.tex";
        Assert.Throws<InvalidDataException>(() => AuthoredSurface.ReadBlocks(layers, key, "wrong", 4, 4));
        Assert.Throws<InvalidDataException>(() => AuthoredSurface.ReadBlocks(layers, key, hash, 2, 4));
        layers.Bypassed = true;
        Assert.Throws<InvalidDataException>(() => AuthoredSurface.Read("Pbr/test", spec, source, 2, 2, layers));

        static CompressedTextureImage Chain(BlockFormat kind, Bgra32 pixel, TextureImage? preview)
        {
            byte[] block = BlockCodec.Encode(Enumerable.Repeat(pixel, 16).ToArray(), 4, 4, kind, BlockQuality.Fast);
            byte[] levels = [.. block, .. block, .. block];
            return new CompressedTextureImage(kind, 4, 4, 3, levels, false, preview);
        }
    }

    [Fact]
    public void MaterialArchiveFollowsLayerSwitchesAndOriginalTextureBypass()
    {
        string folder = Directory.CreateDirectory(Path.Combine(_root, "openigi", "materials")).FullName;
        var image = Path.Combine(_root, "test.png");
        PngWriter.Write(image, [Bgra32.White], 1, 1);
        byte[] png = File.ReadAllBytes(image);
        byte[] source = [4, 9];
        string digest = Convert.ToHexString(SHA256.HashData(png));
        string id = Convert.ToHexString(SHA256.HashData(source));
        var variant = new
        {
            Source = id, Width = 1, Height = 1, Revision = 8, Base = digest, Normal = digest, ORM = digest,
        };
        var entries = new List<IresWriter.Entry>
        {
            new("LOCAL:Pbr~test~variants.json", IresEntryKind.Body, JsonSerializer.SerializeToUtf8Bytes(new[] { variant })),
        };
        foreach (var channel in new[] { "Base", "Normal", "ORM" })
        {
            entries.Add(new($"LOCAL:Pbr~test~{id}~v8~{channel}.png", IresEntryKind.Body, png));
        }

        File.WriteAllBytes(Path.Combine(folder, "pbr-00.res"), IresWriter.Write(entries));
        ResourceOverrides layers = new(_root);
        layers.Rescan();
        const string manifest = "Pbr/test/variants.json";
        Assert.True(AuthoredSurface.TryMaterialFile(layers, manifest, out var data));
        using var variants = JsonDocument.Parse(data);
        var surface = AuthoredSurface.Read("Pbr/test", variants.RootElement[0], source, 1, 1, layers);
        Assert.Equal(Bgra32.White, surface.Colour.GetLevel(0)[0]);
        layers.Bypassed = true;
        Assert.False(AuthoredSurface.TryMaterialFile(layers, manifest, out _));
        layers.Bypassed = false;
        Assert.True(layers.SetEnabled("1", false, out _));
        Assert.False(AuthoredSurface.TryMaterialFile(layers, manifest, out _));
        Assert.True(layers.SetEnabled("1", true, out _));
        Assert.True(AuthoredSurface.TryMaterialFile(layers, manifest, out _));
    }

    [Theory]
    [InlineData(GraphicsPreset.Vanilla, true, true, false)]
    [InlineData(GraphicsPreset.Enhanced, true, true, true)]
    [InlineData(GraphicsPreset.Enhanced, false, true, false)]
    [InlineData(GraphicsPreset.Enhanced, true, false, false)]
    [InlineData(GraphicsPreset.High, true, true, true)]
    [InlineData(GraphicsPreset.Ultra, true, true, true)]
    [InlineData(GraphicsPreset.Custom, true, true, true)]
    [InlineData(GraphicsPreset.Custom, false, true, false)]
    [InlineData(GraphicsPreset.Custom, true, false, false)]
    public void AuthoredMapsUseTheDeferredPathIndependentlyOfGeneratedRelief(
        GraphicsPreset look, bool offscreen, bool deferred, bool expected) =>
        Assert.Equal(expected, AuthoredSurface.SupportsMaps(look, offscreen, deferred));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WholeSetIsRequiredAndGreenIsFlippedOnce(bool revised)
    {
        byte[] source = [12, 39];
        string fingerprint = Convert.ToHexString(SHA256.HashData(source));
        string directory = Directory.CreateDirectory(Path.Combine(_root, fingerprint)).FullName;
        if (revised)
        {
            directory = Directory.CreateDirectory(Path.Combine(directory, "v2")).FullName;
        }
        string Write(string channel, Bgra32 pixel)
        {
            string path = Path.Combine(directory, channel + ".png");
            PngWriter.Write(path, [pixel], 1, 1);
            return Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
        }

        var colour = Bgra32.FromRgba(17, 18, 19, 255);
        var properties = new
        {
            Source = fingerprint,
            Width = 1,
            Height = 1,
            Base = Write("Base", colour),
            Normal = Write("Normal", Bgra32.FromRgb(151, 87, 242)),
            ORM = Write("ORM", Bgra32.FromRgb(7, 182, 63)),
            EmissionBounds = LampRegion,
        };
        var spec = JsonSerializer.SerializeToElement(properties);
        if (revised)
        {
            var manifest = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(spec)!;
            manifest["Revision"] = JsonSerializer.SerializeToElement("../other");
            Assert.Throws<InvalidDataException>(() =>
                AuthoredSurface.Read(_root, JsonSerializer.SerializeToElement(manifest), source, 1, 1));
            manifest["Revision"] = JsonSerializer.SerializeToElement(2);
            manifest["HousingOn"] = JsonSerializer.SerializeToElement("216_01_1");
            spec = JsonSerializer.SerializeToElement(manifest);
        }
        var surface = AuthoredSurface.Read(_root, spec, source, 1, 1);
        Assert.Equal(colour, surface.Colour.GetLevel(0)[0]);
        Assert.Equal(revised ? "216_01_1" : null, surface.HousingOn);
        Assert.Equal((0xA6A64A, 0xE0E0FF), surface.EmissionBounds);
        Assert.Equal(Bgra32.FromRgba(151, 168, 182, 63), Assert.Single(surface.Detail));
        Assert.Throws<InvalidDataException>(() => AuthoredSurface.Read(_root, spec, [12, 40], 1, 1));
        Assert.Throws<InvalidDataException>(() => AuthoredSurface.Read(_root, spec, source, 2, 1));
        Write("Normal", Bgra32.White);
        Assert.Throws<InvalidDataException>(() => AuthoredSurface.Read(_root, spec, source, 1, 1));
        File.Delete(Path.Combine(directory, "Base.png"));
        Assert.Throws<FileNotFoundException>(() => AuthoredSurface.Read(_root, spec, source, 1, 1));
    }

    [Fact]
    public void ScaledMapsValidateSourceAndAllThreeOutputsIndependently()
    {
        byte[] source = [51, 79];
        string hash = Convert.ToHexString(SHA256.HashData(source));
        string folder = Directory.CreateDirectory(Path.Combine(_root, hash)).FullName;
        string Map(string name, int size)
        {
            string path = Path.Combine(folder, name + ".png");
            PngWriter.Write(path, Enumerable.Repeat(Bgra32.White, size * size).ToArray(), size, size);
            return Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
        }

        var spec = new { Source = hash, Width = 1, Height = 1, MapScale = 4,
            Base = Map("Base", 4), Normal = Map("Normal", 4), ORM = Map("ORM", 4) };
        AuthoredSurface Read(object data, int width = 1) =>
            AuthoredSurface.Read(_root, JsonSerializer.SerializeToElement(data), source, width, 1);
        var surface = Read(spec);
        Assert.Equal(4, surface.Colour.Width);
        Assert.Equal(4, surface.Colour.Height);
        Assert.Equal(16, surface.Detail.Length);
        Assert.Throws<InvalidDataException>(() => Read(spec, 4));
        Assert.Throws<InvalidDataException>(() => Read(spec with { MapScale = 0 }));
        Assert.Throws<InvalidDataException>(() => Read(spec with { MapScale = 8 }));
        Assert.Throws<InvalidDataException>(() => Read(spec with { ORM = Map("ORM", 1) }));
    }

    [Fact]
    public void GroundChoicesRequireTheMatchingOverrideFinishAndMode()
    {
        byte[] source = [7, 17];
        string hash = Convert.ToHexString(SHA256.HashData(source));
        string folder = Directory.CreateDirectory(Path.Combine(_root, hash, "v1")).FullName;
        foreach (var channel in new[] { "Base", "Normal", "ORM" })
        {
            PngWriter.Write(Path.Combine(folder, channel + ".png"), [Bgra32.White], 1, 1);
        }

        string digest = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(folder, "Base.png"))));
        var spec = JsonSerializer.SerializeToElement(new
        {
            Source = hash, Width = 1, Height = 1, Revision = 1, Base = digest, Normal = digest, ORM = digest,
            Png = "hd", PriorBases = new[] { "other", digest },
        });
        var prior = AuthoredSurface.Read(_root, spec, source, 1, 1);
        Assert.Equal(Bgra32.White, GroundChoices.ReadChoice(prior, _root, spec, 1).Colour.GetLevel(0)[0]);
        Assert.Throws<InvalidDataException>(() => GroundChoices.ReadChoice(prior, _root, spec, 2));
        Assert.Throws<InvalidDataException>(() => GroundChoices.ReadChoice(prior with { HdDigest = "old" }, _root, spec, 1));
        Assert.Throws<InvalidDataException>(() => GroundChoices.ReadChoice(prior with { BaseDigest = "old" }, _root, spec, 1));
        Assert.Throws<InvalidDataException>(() => GroundChoices.ReadChoice(prior with { Fingerprint = "old" }, _root, spec, 1));

        foreach (var channel in new[] { "Base", "Normal", "ORM" })
        {
            PngWriter.Write(Path.Combine(folder, channel + ".png"), Enumerable.Repeat(Bgra32.White, 16).ToArray(), 4, 4);
        }

        string scaled = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(folder, "Base.png"))));
        var mesh = JsonSerializer.SerializeToElement(new
        {
            Source = hash, Width = 1, Height = 1, MapScale = 4, Revision = 1,
            Base = scaled, Normal = scaled, ORM = scaled, Png = "hd", PriorBases = new[] { digest },
        });
        Assert.Equal(4, GroundChoices.ReadChoice(prior, _root, mesh, 1).Width);
        Assert.Throws<InvalidDataException>(() => GroundChoices.ReadChoice(prior, _root, mesh, 1, terrain: true));
        var finish = JsonSerializer.SerializeToElement(new
        {
            Source = hash, Width = 1, Height = 1, MapScale = 4, Revision = 1, Base = scaled, Normal = scaled,
            ORM = scaled, Png = "hd", PriorBase = digest,
        });
        Assert.Equal(4, prior.ReadVehicle(_root, finish).Width);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 64)]
    public void GroundRejectsInvalidDetailPeriods(int u, int v)
    {
        var spec = JsonSerializer.SerializeToElement(new { DetailRepeats = new[] { u, v } });
        Assert.Throws<InvalidDataException>(() => GroundChoices.ReadRepeats(spec));
    }

    [Theory]
    [InlineData(true, 1, 183)]
    [InlineData(true, 2, 0)]
    [InlineData(false, 1, 0)]
    [InlineData(false, 2, 0)]
    public void OnlyBlendedTerrainReplacesMetalWithAmbientVisibility(bool terrain, int mode, int expected)
    {
        byte[] source = [51, 52];
        string hash = Convert.ToHexString(SHA256.HashData(source));
        string folder = Directory.CreateDirectory(Path.Combine(_root, hash, $"v{mode}")).FullName;
        string Write(string channel, Bgra32 pixel)
        {
            string path = Path.Combine(folder, channel + ".png");
            PngWriter.Write(path, [pixel], 1, 1);
            return Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
        }

        string digest = Write("Base", Bgra32.White);
        var spec = JsonSerializer.SerializeToElement(new
        {
            Source = hash, Width = 1, Height = 1, Revision = mode, Base = digest,
            Normal = Write("Normal", new Bgra32(255, 128, 128, 255)),
            ORM = Write("ORM", new Bgra32(0, 204, 183, 255)), Png = "hd", PriorBases = new[] { digest },
        });
        var prior = AuthoredSurface.Read(_root, spec, source, 1, 1);
        var detail = GroundChoices.ReadChoice(prior, _root, spec, mode, terrain).Detail[0];
        Assert.Equal(prior.Detail[0].WithAlpha((byte)expected), detail);
        Assert.Equal(204, detail.B);
        var mesh = JsonSerializer.SerializeToElement(new
        {
            Source = hash, Width = 1, Height = 1, Revision = mode, Base = digest,
            Normal = Write("Normal", new Bgra32(255, 128, 128, 163)),
            ORM = Write("ORM", new Bgra32(0, 204, 183, 255)), Png = "hd", PriorBases = new[] { digest },
            DetailRepeats = RunwayRepeats,
        });
        Assert.Equal((20, 18), GroundChoices.ReadRepeats(mesh));
        Assert.Equal(163, GroundChoices.ReadChoice(prior, _root, mesh, mode).Detail[0].A);
        Assert.Throws<InvalidDataException>(() => GroundChoices.ReadChoice(prior, _root, mesh, mode, terrain: true));
    }

    [Fact]
    public void VehicleGlassIsOnlyUsedOnRegisteredModelAndSlotPairs()
    {
        var binding = JsonSerializer.SerializeToElement(new Dictionary<string, int[]>
        {
            ["600_01_1"] = [33],
            ["617_03_1"] = [0],
        });
        var vehicle = new VehicleFinish(new TextureHandle(12), binding);
        Assert.True(vehicle.Matches("600_01_1", 33));
        Assert.True(vehicle.Matches("617_03_1", 0));
        Assert.False(vehicle.Matches("600_01_1", 0));
        Assert.False(vehicle.Matches("600_01_2", 33));
        Assert.False(vehicle.Matches("410_03_1", 1));
        Assert.False(vehicle.Matches("709_01_1", 0));
    }

    [Fact]
    public void VehicleMapsRejectStalePaintAndWrongArtwork()
    {
        byte[] source = [7, 23];
        string hash = Convert.ToHexString(SHA256.HashData(source));
        string folder = Directory.CreateDirectory(Path.Combine(_root, hash)).FullName;
        foreach (var channel in new[] { "Base", "Normal", "ORM" })
        {
            PngWriter.Write(Path.Combine(folder, channel + ".png"), [Bgra32.White], 1, 1);
        }

        string digest = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(folder, "Base.png"))));
        var spec = JsonSerializer.SerializeToElement(new
        {
            Source = hash, Width = 1, Height = 1, Base = digest, Normal = digest, ORM = digest,
            Png = "hd", PriorBase = digest,
        });
        var prior = AuthoredSurface.Read(_root, spec, source, 1, 1);
        Assert.False(prior.HasModelFinish);
        var scoped = JsonSerializer.SerializeToElement(new
        {
            Source = hash, Width = 1, Height = 1, Base = digest, Normal = digest, ORM = digest,
            Png = "hd", ModelFinish = true,
        });
        var selected = AuthoredSurface.Read(_root, scoped, source, 1, 1);
        Assert.True(selected.HasModelFinish);
        Assert.Equal(Bgra32.White, selected.ReadVehicle(_root, spec).Colour.GetLevel(0)[0]);
        Assert.Equal(Bgra32.White, prior.ReadVehicle(_root, spec).Colour.GetLevel(0)[0]);
        Assert.Throws<InvalidDataException>(() => (prior with { HdDigest = "other" }).ReadVehicle(_root, spec));
        Assert.Throws<InvalidDataException>(() => (prior with { BaseDigest = "other" }).ReadVehicle(_root, spec));
        Assert.Throws<InvalidDataException>(() => (prior with { Fingerprint = "other" }).ReadVehicle(_root, spec));
        File.WriteAllBytes(Path.Combine(folder, "Normal.png"), [0]);
        Assert.Throws<InvalidDataException>(() => prior.ReadVehicle(_root, spec));
    }

    private static readonly int[] RunwayRepeats = [20, 18];
    private static readonly int[] LampRegion = [74, 255, 166, 224, 166, 224];

    public void Dispose() => Directory.Delete(_root, recursive: true);
}
