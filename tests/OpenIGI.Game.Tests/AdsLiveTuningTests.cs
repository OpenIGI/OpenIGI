using OpenIGI.Game.Player.Aim;
using Xunit;

namespace OpenIGI.Game.Tests;

[Collection(ExperienceSettings.Name)]
public sealed class AdsLiveTuningTests
{
    [Fact]
    public void Saving_sights_uses_only_the_current_tables_entries_and_escapes_mod_weapon_ids()
    {
        AdsProfileTable current = AdsProfileTable.Parse("""{ "weapons": { "A\"Custom": { "zoom": 1.25 } } }""");
        AdsProfile included = Assert.Single(current.Profiles);
        AdsProfile excluded = new() { ScriptId = "Z_OTHER_RIG" };
        string file = Path.GetTempFileName();
        AdsTuningCVars.Tune.Override(true);
        try
        {
            foreach (AdsProfile profile in new[] { included, excluded })
            {
                AdsLiveTuning.Apply(profile);
                AdsLiveTuning.Nudge(new AdsTune(0, 0, 0, 0, 0.25f, 0));
            }

            Assert.Equal(1, AdsLiveTuning.Save(file, current));
            AdsProfile saved = Assert.Single(AdsProfileTable.Parse(File.ReadAllText(file)).Profiles);
            Assert.Equal(included.ScriptId, saved.ScriptId);
            Assert.Equal(1.5f, saved.Magnification);
            Assert.Equal(0, AdsLiveTuning.Save(file, AdsProfileTable.Empty));
            Assert.Empty(AdsProfileTable.Parse(File.ReadAllText(file)).Profiles);
        }
        finally
        {
            AdsLiveTuning.ResetHeld();
            AdsLiveTuning.Apply(included);
            AdsLiveTuning.ResetHeld();
            AdsTuningCVars.Tune.ClearOverride();
            File.Delete(file);
        }
    }
}
