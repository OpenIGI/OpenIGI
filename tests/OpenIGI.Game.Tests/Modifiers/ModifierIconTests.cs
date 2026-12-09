using OpenIGI.Game.Modifiers;
using OpenIGI.Game.Scoring;
using Xunit;

namespace OpenIGI.Game.Tests.Modifiers;

/// <summary>
/// Every icon the modifiers, the score card and the roguelite run ask the interface kit for is one its atlas bakes: a name
/// missing from <c>assets/ui-icons/manifest.txt</c> would draw nothing, and the page would fall back to bare text unnoticed.
/// </summary>
public sealed class ModifierIconTests
{
    private static readonly string[] Playstyles = ["Phantom", "Pacifist", "Shadow", "Surgeon", "Rambo", "Suppressor", "Operative"];

    [Fact]
    public void Every_icon_asked_for_is_in_the_kits_atlas()
    {
        HashSet<string> baked = Baked();
        string[] asked =
        [
            .. ModifierCatalog.All.Select(static m => m.Icon),
            .. RoguelikeRun.AllPicks.Select(static p => p.Icon),
            .. new[] { MissionFeats.Ghost, MissionFeats.SilentAssassin, MissionFeats.Pacifist, MissionFeats.Headhunter, MissionFeats.Untouched, MissionFeats.NoMedipack, MissionFeats.Marksman, MissionFeats.Speedrunner }.Select(static f => f.Icon),
            .. Playstyles.Select(static n => new Playstyle(n, string.Empty).Icon),
            "modifiers", "daily", "roguelite", "curse", "boon", "rules-classic", "rules-modern", "rules-custom",
            "cat-randomizer", "cat-challenge", "cat-mutator", "points", "trophy", "vs-best", "seed", "share", "clear",
        ];
        Assert.All(asked, name => Assert.Contains(name, baked));
    }

    // The names the kit's manifest bakes, each "Name=file" a line.
    private static HashSet<string> Baked()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            string manifest = Path.Combine(directory.FullName, "assets", "ui-icons", "manifest.txt");
            if (File.Exists(manifest))
            {
                return [.. File.ReadAllLines(manifest)
                    .Select(static l => l.Trim())
                    .Where(static l => l.Length > 0 && l[0] != '#' && l.Contains('=', StringComparison.Ordinal))
                    .Select(static l => l[..l.IndexOf('=', StringComparison.Ordinal)].Trim())];
            }
        }

        throw new InvalidOperationException("No assets/ui-icons/manifest.txt above the tests.");
    }
}
