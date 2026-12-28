using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Game.Igi2.Tests;

/// <summary>Report absent save fixtures separately from a missing game installation.</summary>
[AttributeUsage(AttributeTargets.Method)]
internal sealed class RequiresIgi2SaveFactAttribute(string? pattern = null) : FactAttribute
{
    public override string? Skip
    {
        get
        {
            if (GameDataSource.Igi2.Root is null)
            {
                return $"Set {GameDataSource.Igi2.EnvironmentVariable} to an I.G.I. 2 installation to run this test.";
            }

            string file = pattern ?? RetailSaveFiles.Slots(RetailSaveFiles.SelectedMission);
            return RetailSaveFiles.Find(file).Length == 0
                ? $"This check requires savegames/{file} in the I.G.I. 2 installation."
                : base.Skip;
        }

        set => base.Skip = value;
    }
}

internal static class RetailSaveFiles
{
    internal const string Mission11 = "0-*-11-*.igi2save";

    internal static int SelectedMission
    {
        get
        {
            if (int.TryParse(Environment.GetEnvironmentVariable("IGI2_SAVE_MISSION"), out int named))
            {
                return named;
            }

            // Prefer the original mission 12 fixture. Newer profiles may only have first-mission saves.
            return Find(Slots(12)).Length == 0 && Find(Mission11).Length != 0 ? 11 : 12;
        }
    }

    internal static string Slots(int mission) => $"0-*-{mission}-*.igi2save";

    internal static string[] Find(string pattern)
    {
        string path = Path.Combine(GameDataSource.Igi2.RequireRoot(), "savegames", pattern);
        string directory = Path.GetDirectoryName(path)!;
        return Directory.Exists(directory)
            ? [.. Directory.EnumerateFiles(directory, Path.GetFileName(path)).Order(StringComparer.Ordinal)]
            : [];
    }
}
