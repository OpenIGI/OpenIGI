using OpenIGI.Core.Graphics;
using OpenIGI.Formats.Textures;
using OpenIGI.Import.Scene;

namespace OpenIGI.Import.Procedural;

/// <summary>A material a generated shape is drawn with: its look, the surface it is (footsteps, impacts), and how big its pattern is.</summary>
/// <param name="Name">Its name, as shapes ask for it.</param>
/// <param name="Surface">What it is to walk on and shoot.</param>
/// <param name="TileMetres">How many metres one repeat of its texture covers.</param>
public sealed record ProceduralMaterial(string Name, SurfaceKind Surface, double TileMetres);

/// <summary>
/// The materials generated shapes are drawn with, each with a texture made from noise -- concrete, plaster, brick, metal, corrugated
/// sheet, wood, roofing, tiles, sandbags -- so a generated building needs no picture from anywhere.
/// </summary>
public static class ProceduralMaterials
{
    private const int Size = 256;

    /// <summary>Gets the materials, by name.</summary>
    public static IReadOnlyList<ProceduralMaterial> All { get; } =
    [
        new("concrete", SurfaceKind.Concrete, 3),
        new("plaster", SurfaceKind.Concrete, 3),
        new("brick", SurfaceKind.Concrete, 2),
        new("metal", SurfaceKind.Metal, 2),
        new("corrugated", SurfaceKind.MetalSheet, 2),
        new("wood", SurfaceKind.Wood, 2),
        new("roof", SurfaceKind.Tile, 3),
        new("tiles", SurfaceKind.Tile, 2),
        new("sandbag", SurfaceKind.Fabric, 2),
        new("camo", SurfaceKind.Fabric, 4),
    ];

    /// <summary>Gets a material by name.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The material, or <see langword="null"/>.</returns>
    public static ProceduralMaterial? Find(string name) => All.FirstOrDefault(m => m.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    /// <summary>Makes a material's texture, tinted.</summary>
    /// <param name="material">The material.</param>
    /// <param name="tint">A colour it is multiplied by, or white for its own.</param>
    /// <param name="seed">The seed.</param>
    /// <returns>The picture.</returns>
    public static TextureImage Texture(ProceduralMaterial material, Bgra32 tint, int seed)
    {
        ArgumentNullException.ThrowIfNull(material);
        Bgra32[] pixels = new Bgra32[Size * Size];
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                (double r, double g, double b) = Shade(material.Name, x, y, seed);
                pixels[(y * Size) + x] = new Bgra32(
                    Channel(b * tint.B / 255.0),
                    Channel(g * tint.G / 255.0),
                    Channel(r * tint.R / 255.0),
                    255);
            }
        }

        return TextureImage.FromPixels(Size, Size, pixels).WithMipChain();
    }

    private static byte Channel(double v) => (byte)Math.Clamp(Math.Round(v * 255), 0, 255);

    // Tileable noise: the lattice wraps at the texture's edge, so the pattern repeats without a seam.
    private static double Tiled(double x, double y, double cells, int seed)
    {
        double fx = x / Size * cells;
        double fy = y / Size * cells;
        int c = (int)cells;
        int x0 = (int)Math.Floor(fx);
        int y0 = (int)Math.Floor(fy);
        double tx = Fade(fx - x0);
        double ty = Fade(fy - y0);
        double L(int i, int j) => (Noise.Hash01(((i % c) + c) % c, ((j % c) + c) % c, seed) * 2) - 1;
        double a = L(x0, y0) + ((L(x0 + 1, y0) - L(x0, y0)) * tx);
        double b = L(x0, y0 + 1) + ((L(x0 + 1, y0 + 1) - L(x0, y0 + 1)) * tx);
        return a + ((b - a) * ty);
    }

    private static double Fbm(double x, double y, int seed, double cells = 4, int octaves = 4)
    {
        double sum = 0, amplitude = 1, total = 0;
        for (int i = 0; i < octaves; i++)
        {
            sum += Tiled(x, y, cells, seed + (i * 31)) * amplitude;
            total += amplitude;
            amplitude *= 0.5;
            cells *= 2;
        }

        return sum / total;
    }

    private static double Fade(double t) => t * t * (3 - (2 * t));

    private static (double R, double G, double B) Grey(double v) => (v, v, v);

    private static (double R, double G, double B) Shade(string name, int x, int y, int seed)
    {
        double n = Fbm(x, y, seed);
        switch (name)
        {
            case "concrete":
            {
                double speck = Noise.Hash01(x, y, seed) > 0.97 ? -0.08 : 0;
                double seam = y % 128 < 2 ? -0.06 : 0;
                return Grey(0.58 + (0.09 * n) + speck + seam);
            }

            case "plaster":
            {
                double v = 0.78 + (0.06 * n) + (0.05 * Fbm(x, y, seed + 7, 16, 2));
                return (v, v * 0.97, v * 0.9);
            }

            case "brick":
            {
                const int rowH = 32, brickW = 64;
                int row = y / rowH;
                int bx = (x + (row % 2 * brickW / 2)) % brickW;
                bool mortar = y % rowH < 3 || bx < 3;
                if (mortar)
                {
                    return Grey(0.72 + (0.05 * n));
                }

                double tone = 0.85 + (0.25 * (Noise.Hash01(row, (x + (row % 2 * brickW / 2)) / brickW, seed) - 0.5));
                return (0.55 * tone * (1 + (0.1 * n)), 0.27 * tone, 0.2 * tone);
            }

            case "metal":
            {
                double brushed = 0.04 * Tiled(x * 0.05, y * 8, 4, seed);
                double rust = Math.Max(0, Fbm(x, y, seed + 3) - 0.25) * 0.8;
                double v = 0.5 + (0.06 * n) + brushed;
                return (v + (rust * 0.25), v - (rust * 0.05), v - (rust * 0.2));
            }

            case "corrugated":
            {
                double ridge = 0.12 * Math.Sin(x / (double)Size * Math.Tau * 16);
                double rust = Math.Max(0, Fbm(x, y, seed + 5) - 0.2);
                double v = 0.55 + ridge + (0.05 * n);
                return (v + (0.2 * rust), v - (0.05 * rust), v - (0.15 * rust));
            }

            case "wood":
            {
                const int plank = 32;
                double grain = 0.08 * Math.Sin(((x / 3.0) + (12 * Fbm(x, y, seed + 9, 2, 3))) * 0.9);
                double gap = y % plank < 2 ? -0.18 : 0;
                double tone = 0.9 + (0.15 * (Noise.Hash01(y / plank, 0, seed) - 0.5));
                return ((0.5 + grain + gap) * tone, (0.36 + grain + gap) * tone, (0.22 + (grain * 0.6) + gap) * tone);
            }

            case "roof":
            {
                double v = 0.32 + (0.05 * n) + (y % 32 < 2 ? -0.06 : 0);
                return (v * 1.1, v * 0.75, v * 0.65);
            }

            case "tiles":
            {
                bool grout = x % 64 < 2 || y % 64 < 2;
                double v = grout ? 0.45 : 0.7 + (0.05 * n) + (0.06 * (Noise.Hash01(x / 64, y / 64, seed) - 0.5));
                return (v, v, v * 0.97);
            }

            case "sandbag":
            {
                double bag = 0.1 * Math.Cos((x % 64) / 64.0 * Math.Tau) * Math.Cos((y % 32) / 32.0 * Math.PI);
                double v = 0.55 + bag + (0.06 * n);
                return (v * 1.05, v * 0.95, v * 0.72);
            }

            case "camo":
            {
                double a = Fbm(x, y, seed, 3, 3);
                double b = Fbm(x, y, seed + 11, 3, 3);
                return a > 0.15 ? (0.26, 0.3, 0.18) : b > 0.1 ? (0.42, 0.38, 0.26) : (0.33, 0.4, 0.24);
            }

            default:
                return Grey(0.6 + (0.1 * n));
        }
    }
}
