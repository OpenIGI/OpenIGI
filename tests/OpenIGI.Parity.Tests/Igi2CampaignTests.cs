using OpenIGI.Core.Titles;
using OpenIGI.Game.Events;
using OpenIGI.Game.Igi2.Player;
using OpenIGI.Game.Player;
using OpenIGI.Host;
using OpenIGI.Input;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using OpenIGI.TestSupport.Scenarios;
using Xunit;

namespace OpenIGI.Parity.Tests;

/// <summary>The campaign through the same client lifecycle used for interactive play.</summary>
[Collection(ParityGroup.Name)]
public sealed class Igi2CampaignTests
{
    [RequiresTitleDataTheory("igi2")]
    [MemberData(nameof(SequelCampaign.Missions), MemberType = typeof(SequelCampaign))]
    public void Second_game_completes_the_level_in_the_client(int mission)
    {
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        using GameHost host = ParityHost.Create(GameDataSource.Igi2, GameTitle.Igi2, mission, device, 100000, arguments: ["-nosave"]);
        PlayerCheatCVars.CheatsEnabled.Override(true);
        PlayerCheatCVars.InfiniteHealth.Override(true);
        PlayerCheatCVars.Unseen.Override(true);
        try
        {
            host.Start();
            List<MissionEnded> outcomes = [];
            host.EventsForTesting!.Subscribe((in MissionEnded ended) => outcomes.Add(ended));
            host.ScriptedViewInput = new InputState();
            void Step(int ticks)
            {
                for (int i = 0; i < ticks && outcomes.Count == 0; i++)
                {
                    Assert.True(host.Step());
                }
            }

            for (int i = 0; i < 20000 && host.TitlePlayerForTesting is not Igi2TitlePlayer { Level: not null }; i++)
            {
                Step(1);
            }

            Igi2TitlePlayer player = Assert.IsType<Igi2TitlePlayer>(host.TitlePlayerForTesting);
            new SequelCampaign(player, Step, () => outcomes.Count == 0 ? null : outcomes[0].Completed).Play(mission);
            Assert.Equal(new MissionEnded(mission, true), Assert.Single(outcomes));
        }
        finally
        {
            host.Stop();
            Core.Configuration.CVarRegistry.Default.ResetAll();
        }
    }
}
