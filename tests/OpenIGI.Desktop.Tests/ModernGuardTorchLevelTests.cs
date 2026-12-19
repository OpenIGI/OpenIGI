using OpenIGI.Core.Numerics;
using OpenIGI.Game;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Ai.Stealth;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using OpenIGI.Host;
using OpenIGI.Rendering;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Desktop.Tests;

/// <summary>
/// The guards' torches under the modern mind, by the hour the level is played at: by day none is lit, however the base
/// searches; a level made by day and played at night has every searcher light his; on a level made as a night those away from
/// its lamps light theirs and those in a lamp's light do not. A lit torch is handed to the renderer where its carrier stands,
/// pointing the way he faces, and a human in its beam is as plain to see as in full light.
/// </summary>
[Collection(AiScenarioSupport.CollectionName)]
public sealed class ModernGuardTorchLevelTests : IDisposable
{
    private const double Metre = 4096.0;

    private readonly AiScenarioSupport _support = new();
    private readonly AiModel _model = GameplayCVars.AiModel.Value;
    private readonly float _hour = ExposureCVars.TimeOfDay.Value;

    /// <summary>Initializes a new instance of the <see cref="ModernGuardTorchLevelTests"/> class, on the modern mind.</summary>
    public ModernGuardTorchLevelTests() => GameplayCVars.AiModel.Value = AiModel.Modern;

    /// <inheritdoc/>
    public void Dispose()
    {
        GameplayCVars.AiModel.Value = _model;
        ExposureCVars.TimeOfDay.Value = _hour;
        _support.Dispose();
    }

    /// <summary>Mission 1 at its own hour, a day: the base hears a shot and searches, and three seconds on nobody has lit a torch.</summary>
    [RequiresGameDataFact]
    public void By_day_no_guard_lights_a_torch_however_the_base_searches()
    {
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = ModernGuardScenario.StartMission(_support, device, 1, saves: false);
        Assert.False(stealth.MadeAsNight);
        (int litAtEase, List<(SoldierView View, Igi1HumanAi Brain, GuardMind Mind)> guards) = SearchAfterAShot(host, soldiers, stealth);

        Assert.False(stealth.Night, "mission 1 at its own hour is played as night");
        Assert.Equal(0, litAtEase);
        int searching = guards.Count(static g => g.Mind.Tier == StealthTier.Searching);
        Assert.True(searching >= 10, $"only {searching} guards searched");
        Assert.DoesNotContain(guards, static g => g.Mind.TorchOn || g.View.TorchLit);
        List<HandTorch> torches = [];
        ((ISoldierBodies)(host.Soldiers() ?? throw new InvalidOperationException("no soldiers"))).Torches(torches);
        Assert.Empty(torches);
    }

    /// <summary>
    /// Mission 1 with the clock set to midnight. Before the shot nobody's torch is lit; three seconds on every searcher has
    /// his lit, each lit torch is drawn at its carrier pointing level ahead of him, and a point eight metres down a beam with
    /// nothing between is in a torch's light while a point behind its carrier is not.
    /// </summary>
    [RequiresGameDataFact]
    public void A_day_level_played_at_night_has_every_searcher_light_his_torch_and_the_beam_is_light_on_whoever_stands_in_it()
    {
        ExposureCVars.TimeOfDay.Value = 0f;
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = ModernGuardScenario.StartMission(_support, device, 1, saves: false);
        StealthDirector director = stealth.Director;
        StealthTuning tuning = director.Tuning;
        (int litAtEase, List<(SoldierView View, Igi1HumanAi Brain, GuardMind Mind)> guards) = SearchAfterAShot(host, soldiers, stealth);

        Assert.True(stealth.Night, "mission 1 at midnight is not played as night");
        Assert.Equal(0, litAtEase);
        int searching = 0;
        (SoldierView View, Igi1HumanAi Brain, GuardMind Mind)? carrier = null;
        foreach ((SoldierView View, Igi1HumanAi Brain, GuardMind Mind) g in guards.Where(static g => Searches(g.Mind)))
        {
            searching++;
            Assert.True(g.Mind.TorchOn && g.View.TorchLit, $"guard {g.Mind.Agent.Id} searches at night with no torch");
            carrier ??= g;
        }

        Assert.True(searching >= 10, $"only {searching} guards searched");
        Assert.NotNull(carrier);

        // What the renderer is handed: one torch a lit carrier, each by its carrier and pointing level ahead of him.
        List<HandTorch> torches = [];
        ((ISoldierBodies)(host.Soldiers() ?? throw new InvalidOperationException("no soldiers"))).Torches(torches);
        Assert.Equal(guards.Count(static g => g.View.TorchLit), torches.Count);
        Vector3d feet = WorldScene.ToMetres(carrier.Value.Brain.Position);
        HandTorch held = torches.MinBy(t => (t.Lens - feet).LengthSquared);
        Assert.InRange((held.Lens - feet).Length, 1.0, 1.6);
        Assert.Equal(1f, held.Aim.Length, 3);
        Assert.InRange(held.Aim.Z, -0.2f, 0f);
        Vector3d facing = carrier.Value.Mind.Agent.Facing;
        Assert.True((held.Aim.X * facing.X) + (held.Aim.Y * facing.Y) > 0.9, "the torch does not point the way its carrier faces");

        // Its light: a point down the beam with a clear line to it is lit, a point behind him is not.
        Vector3d lens = carrier.Value.Brain.Position + new Vector3d(0.0, 0.0, tuning.TorchHeight);
        bool litAhead = false;
        foreach (double metres in (double[])[8.0, 5.0, 3.0, 2.0])
        {
            Vector3d ahead = lens + new Vector3d(facing.X * metres * Metre, facing.Y * metres * Metre, -0.3 * Metre);
            if (carrier.Value.Mind.Agent.CanSee(lens, ahead))
            {
                litAhead = director.InATorchBeam(ahead);
                break;
            }
        }

        Assert.True(litAhead, "a point down the beam of a lit torch is not in its light");
        Vector3d behind = lens - new Vector3d(facing.X * 4 * Metre, facing.Y * 4 * Metre, 0.3 * Metre);
        Assert.False(TorchBeam.Lights(lens, facing, behind, tuning));
    }

    /// <summary>
    /// Mission 3, made as a night, at its own hour: three seconds into the search every searcher on its dark ground has his torch
    /// lit, and none who stands in a lamp's light has.
    /// </summary>
    [RequiresGameDataFact]
    public void On_a_level_made_as_night_searchers_light_torches_away_from_its_lamps_and_not_under_them()
    {
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = ModernGuardScenario.StartMission(_support, device, 3, saves: false);
        StealthTuning tuning = stealth.Director.Tuning;
        Assert.True(stealth.MadeAsNight);
        (int litAtEase, List<(SoldierView View, Igi1HumanAi Brain, GuardMind Mind)> guards) = SearchAfterAShot(host, soldiers, stealth, fromTheStart: true);

        Assert.True(stealth.Night, "mission 3 at its own hour is not played as night");
        Assert.Equal(0, litAtEase);
        int lit = 0, underLamps = 0;
        foreach ((SoldierView View, Igi1HumanAi Brain, GuardMind Mind) g in guards.Where(static g => Searches(g.Mind)))
        {
            float light = stealth.LightAt(g.Brain.Position);
            if (light < tuning.TorchOnLight)
            {
                Assert.True(g.Mind.TorchOn && g.View.TorchLit, $"guard {g.Mind.Agent.Id} searches in light {light} with no torch");
                lit++;
            }
            else if (light >= tuning.TorchOffLight)
            {
                Assert.False(g.Mind.TorchOn || g.View.TorchLit, $"guard {g.Mind.Agent.Id} has his torch lit in light {light}");
                underLamps++;
            }
        }

        Assert.True(lit >= 3, $"only {lit} searchers lit a torch");
        Assert.True(underLamps >= 1, "no searcher stood in a lamp's light");
    }

    // A guard who searches with his hands free for a torch.
    private static bool Searches(GuardMind mind) =>
        mind.Tier == StealthTier.Searching && mind.Step is not (StealthStep.CheckBody or StealthStep.RaiseAlarm);

    // Plays a second, has the whole base hear a shot -- from where none of them sees, or from where the player started -- and
    // plays three seconds more, the player out of the level throughout. Gives how many torches were lit before the shot, and
    // the guards.
    private static (int LitAtEase, List<(SoldierView View, Igi1HumanAi Brain, GuardMind Mind)> Guards) SearchAfterAShot(
        GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth, bool fromTheStart = false)
    {
        PlayerCamera player = host.Player() ?? throw new InvalidOperationException("no player");
        Vector3d start = player.Body.Position;
        Vector3d gone = new(start.X, start.Y, start.Z + (1000 * Metre));
        int begin = soldiers.TickCount, last = begin, shotTick = -1;
        int litAtEase = 0;
        for (int step = 0; step < 200000 && soldiers.TickCount - begin < 400 && (shotTick < 0 || last - shotTick < 90); step++)
        {
            player.Body.Position = gone;
            player.Body.Health.Reset();
            Assert.True(host.Step());
            if (soldiers.TickCount == last)
            {
                continue;
            }

            last = soldiers.TickCount;
            if (shotTick < 0 && last - begin >= 30)
            {
                List<(SoldierView View, Igi1HumanAi Brain, GuardMind Mind)> atEase = ModernGuardScenario.ActiveGuards(soldiers, stealth);
                litAtEase = atEase.Count(static g => g.Mind.TorchOn || g.View.TorchLit);
                Vector3d shot = fromTheStart ? start : ModernGuardScenario.SpotNobodySees(atEase, start);
                foreach ((SoldierView View, Igi1HumanAi Brain, GuardMind Mind) g in atEase)
                {
                    g.Mind.Hear(new StealthStimulus(StealthStimulusKind.Gunshot, shot, AiDetectionCandidate.PlayerId), last);
                }

                shotTick = last;
            }
        }

        return (litAtEase, ModernGuardScenario.ActiveGuards(soldiers, stealth));
    }
}
