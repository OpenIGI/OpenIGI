using System.Globalization;
using OpenIGI.Import.Scene;

namespace OpenIGI.Import.Equivalents;

/// <summary>One of the game's textures offered to stand in for an imported one, and why.</summary>
/// <param name="Entry">The game's texture.</param>
/// <param name="Distance">How unlike they are; smaller is closer.</param>
/// <param name="Confidence">How sure the match is, 0 to 1: under <see cref="EquivalentMatcher.ReviewBelow"/> it asks a person to look.</param>
/// <param name="Why">What it matched on, in a few words, for the picker.</param>
public sealed record EquivalentCandidate(Igi1TextureEntry Entry, double Distance, double Confidence, string Why);

/// <summary>Finds the game's textures most like an imported one: what an imported surface becomes when the map is given the game's own look.</summary>
/// <remarks>
/// <para>
/// A cut-out is only ever offered cut-outs, and a solid surface only solid ones, so a fence never becomes a wall nor a wall a
/// fence. Among the rest, the closer a texture looks (<see cref="PictureSignature.DistanceTo"/>) and the more nearly the shipped
/// models make it of the same stuff, the better; of two equally close, the one the game uses more is the more typical.
/// </para>
/// <para>Deterministic: ties go by name, so the same map always gets the same suggestions.</para>
/// </remarks>
public static class EquivalentMatcher
{
    /// <summary>How many candidates are offered.</summary>
    public const int Offered = 8;

    /// <summary>The confidence under which a match is put to a person.</summary>
    public const double ReviewBelow = 0.55;

    /// <summary>Gets the best candidates for an imported texture.</summary>
    /// <param name="signature">What the imported texture looks like.</param>
    /// <param name="surface">What it is made of.</param>
    /// <param name="catalogue">The game's textures.</param>
    /// <param name="count">How many to offer.</param>
    /// <returns>The candidates, best first; empty when the game has nothing of its kind (a cut-out with no cut-out to match).</returns>
    public static IReadOnlyList<EquivalentCandidate> Candidates(
        PictureSignature signature,
        SurfaceKind surface,
        Igi1TextureCatalogue catalogue,
        int count = Offered)
    {
        ArgumentNullException.ThrowIfNull(signature);
        ArgumentNullException.ThrowIfNull(catalogue);
        bool cutOut = signature.IsCutOut;
        return [.. catalogue.Entries
            .Where(e => e.Signature.IsCutOut == cutOut)
            .Select(e =>
            {
                double look = signature.DistanceTo(e.Signature);
                double stuff = SurfacePenalty(surface, e.Surface);
                double typical = -0.5 * Math.Log10(1 + e.Uses);
                double distance = Math.Max(0, look + stuff + typical);
                return new EquivalentCandidate(e, distance, Confidence(distance), Why(signature, e, surface, stuff));
            })
            .OrderBy(static c => c.Distance)
            .ThenBy(static c => c.Entry.Name, StringComparer.Ordinal)
            .Take(count)];
    }

    /// <summary>Gets how sure a match at a distance is.</summary>
    /// <param name="distance">The distance.</param>
    /// <returns>1 for a near twin, falling to nought by a distance of 40.</returns>
    public static double Confidence(double distance) => Math.Clamp(1 - ((distance - 4) / 36), 0, 1);

    // Same stuff costs nothing, kindred stuff a little, unknown stuff some, other stuff a lot.
    private static double SurfacePenalty(SurfaceKind wanted, SurfaceKind? offered)
    {
        if (offered is not { } kind)
        {
            return 4;
        }

        return Family(Normalised(wanted)) == Family(kind) ? (Normalised(wanted) == kind ? 0 : 5) : 15;
    }

    private static SurfaceKind Normalised(SurfaceKind kind) => kind == SurfaceKind.Default ? SurfaceKind.Concrete : kind;

    private static int Family(SurfaceKind kind) => kind switch
    {
        SurfaceKind.Concrete or SurfaceKind.Tile or SurfaceKind.Default => 0,
        SurfaceKind.Dirt or SurfaceKind.Sand or SurfaceKind.Gravel or SurfaceKind.Snow => 1,
        SurfaceKind.Metal or SurfaceKind.MetalSheet or SurfaceKind.MetalGrate or SurfaceKind.Ladder => 2,
        SurfaceKind.Wood or SurfaceKind.Cardboard => 3,
        SurfaceKind.Carpet or SurfaceKind.Fabric or SurfaceKind.Rubber or SurfaceKind.Plastic => 4,
        SurfaceKind.Glass => 5,
        SurfaceKind.Water => 6,
        _ => 7,
    };

    private static string Why(PictureSignature wanted, Igi1TextureEntry entry, SurfaceKind surface, double stuff)
    {
        double colour = Math.Sqrt(Math.Pow(wanted.L - entry.Signature.L, 2) + Math.Pow(wanted.A - entry.Signature.A, 2) + Math.Pow(wanted.B - entry.Signature.B, 2));
        int likeness = (int)Math.Round(Math.Clamp(100 - (colour * 2), 0, 100));
        string made = entry.Surface is { } kind ? kind.ToString().ToLowerInvariant() : "unknown stuff";
        string kindWord = stuff == 0 ? made : stuff >= 15 ? $"{made}, not {Normalised(surface).ToString().ToLowerInvariant()}" : made;
        return string.Create(CultureInfo.InvariantCulture, $"colour {likeness}% · {kindWord} · {(entry.Signature.IsCutOut ? "cut-out" : "solid")}");
    }
}
