using System.Security.Cryptography;
using System.Text.Json.Nodes;
using OpenIGI.Core.Graphics;
using OpenIGI.Formats.Textures;

namespace OpenIGI.Tools.ResExtract;

/// <summary>One colour and one linear data chain, shared by every binding of the same revision.</summary>
internal sealed record MaterialBake(string Path, int Width, int Height, string Base, string Normal, string Mask, bool Scan, bool Grain)
{
    public static MaterialBake Create(string path, JsonNode spec, bool scan = false)
    {
        if (path.StartsWith('/') || path.Contains("..", StringComparison.Ordinal)
            || path.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('/' or '_' or '-')))
        {
            throw new InvalidDataException($"Invalid material name {path}.");
        }

        string Digest(string key) => spec[key]?.GetValue<string>() ?? throw new InvalidDataException($"Missing {path} {key}.");
        int scale = spec["MapScale"]?.GetValue<int>() ?? 1;
        int Edge(string key) => scan ? 1024 : checked(scale * (spec[key]?.GetValue<int>() ?? 0));
        bool grain = spec["DetailRepeats"] is not null;
        if (grain && (scan || !path.StartsWith("Ground/", StringComparison.Ordinal)
            || spec["DetailRepeats"] is not JsonArray { Count: 2 } repeats
            || repeats.Any(v => v?.GetValue<int>() is not (>= 1 and <= 63))))
        {
            throw new InvalidDataException($"Invalid detail repeats for {path}.");
        }

        return new(path, Edge("Width"), Edge("Height"), Digest("Base"), Digest("Normal"), Digest(scan ? "ARH" : "ORM"), scan, grain);
    }

    public byte[] Encode(string root, IspcEncoder? encoder)
    {
        Bgra32[] Read(string channel, string expected)
        {
            string name = Path + (Scan ? $"-{channel}.jpg" : $"/{channel}.png");
            byte[] data = File.ReadAllBytes(System.IO.Path.Combine(root, name));
            if (Convert.ToHexString(SHA256.HashData(data)) != expected)
            {
                throw new InvalidDataException($"Stale material map {name}.");
            }

            if (Scan)
            {
                var image = JpegImage.Read(data);
                if (image.Width == Width && image.Height == Height)
                {
                    return image.GetLevel(0).ToArray();
                }
            }
            else
            {
                var (pixels, w, h) = PngReader.Read(data);
                if (w == Width && h == Height)
                {
                    return pixels;
                }
            }

            throw new InvalidDataException($"Wrong dimensions for {name}.");
        }

        var colour = Read("Base", Base);
        var expectedFormat = Scan || Array.Exists(colour, p => p.A != 255) ? BlockFormat.Bc7 : BlockFormat.Bc1;
        var image = TextureImage.FromPixels(Width, Height, colour);
        if (!PackCompression.CanCompress(image))
        {
            throw new InvalidDataException($"Material {Path} needs block-aligned dimensions.");
        }

        var normal = Read("Normal", Normal);
        var mask = Read(Scan ? "ARH" : "ORM", Mask);
        Bgra32[] detail = new Bgra32[Width * Height];
        Bgra32[]? heightMask = null;
        if (Scan)
        {
            // Terrain stores AO in place of metalness and height in the colour chain's alpha.
            heightMask = LinearMipChain.Build(mask, Width, Height).Pixels;
            for (int i = 0; i < detail.Length; i++)
            {
                detail[i] = new Bgra32(mask[i].G, (byte)(255 - normal[i].G), normal[i].R, mask[i].R);
            }
        }
        else
        {
            MaterialMapGenerator.PackAuthoredDetail(new(normal, Width), new(mask, Width), 1f, 1f, detail, Width, Height);
            if (Grain)
            {
                for (int i = 0; i < detail.Length; i++)
                {
                    detail[i] = detail[i].WithAlpha(normal[i].A);
                }
            }
        }

        var frame = new PackPicture.Frame(image, Width, Height, Surface: TextureImage.FromPixels(Width, Height, detail));
        var encoded = PackCompression.Compress(frame, BlockQuality.Balanced, heightMask, encoder);
        byte[] bytes = PackPicture.Write(new PackPicture.Content([encoded], Width, Height, 0, 0, default));
        var check = PackPicture.ReadFirstFrame(bytes.AsMemory());
        int levels = MipChainBuilder.LevelCount(Width, Height);
        bool Valid(CompressedTextureImage? chain, BlockFormat format) => chain is not null
            && chain.Format == format && chain.Width == Width && chain.Height == Height && chain.MipLevels == levels;
        if (!Valid(check.Compressed, expectedFormat) || !Valid(check.CompressedSurface, BlockFormat.Bc7))
        {
            throw new InvalidDataException($"Expected full {expectedFormat} colour and BC7 data mip chains for {Path}.");
        }

        return bytes;
    }
}
