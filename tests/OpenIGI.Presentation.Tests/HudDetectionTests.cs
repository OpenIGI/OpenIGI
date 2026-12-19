using OpenIGI.Game.Ai;
using OpenIGI.Presentation.Hud.Remastered;
using Xunit;

namespace OpenIGI.Presentation.Tests;

public sealed class HudDetectionTests
{
    private const float Frame = 1f / 30f;

    [Fact]
    public void The_level_rises_at_once_holds_as_it_falls_and_sounds_each_step_up()
    {
        HudDetection detection = new();
        float t = 0f;
        Step(detection, ref t, [Threat(1, 0.4f, PlayerAlertStatus.Suspicious)]);
        Step(detection, ref t, [Threat(1, 0.4f, PlayerAlertStatus.Suspicious)]);
        Assert.Equal(HudDetectionLevel.Warning, detection.Level);
        Assert.Equal(new[] { HudDetectionCue.Detected }, Cues(detection, ref t, [Threat(1, 1f, PlayerAlertStatus.Suspicious)]));
        Assert.Equal(HudDetectionLevel.Detected, detection.Level);

        // He looks away: the level holds a moment before it falls.
        Run(detection, ref t, HudDetection.HoldSeconds - 0.2f, [Threat(1, 0.3f, PlayerAlertStatus.Suspicious)]);
        Assert.Equal(HudDetectionLevel.Detected, detection.Level);
        Run(detection, ref t, 0.4f, [Threat(1, 0.3f, PlayerAlertStatus.Suspicious)]);
        Assert.Equal(HudDetectionLevel.Warning, detection.Level);
    }

    [Fact]
    public void Engaged_waits_a_moment_of_fighting_and_clears_with_it()
    {
        HudDetection detection = new();
        float t = 0f;
        Step(detection, ref t, []);
        Step(detection, ref t, [Threat(1, 1f, PlayerAlertStatus.Detected)]);
        Assert.Equal(HudDetectionLevel.Detected, detection.Level);
        Run(detection, ref t, HudDetection.EngagedDelaySeconds - 0.1f, [Threat(1, 1f, PlayerAlertStatus.Detected)]);
        Assert.Equal(HudDetectionLevel.Detected, detection.Level);
        List<HudDetectionCue> heard = [];
        for (int i = 0; i < 10; i++)
        {
            heard.AddRange(Cues(detection, ref t, [Threat(1, 1f, PlayerAlertStatus.Detected)]));
        }

        Assert.Equal(HudDetectionLevel.Engaged, detection.Level);
        Assert.Equal(new[] { HudDetectionCue.Engaged }, heard);
        Assert.True(detection.Flash(detection.Tracks[0]) > 0f, "the fighter's blade did not flash");

        Step(detection, ref t, [Threat(1, 1f, PlayerAlertStatus.Searching)]);
        Assert.Equal(HudDetectionLevel.Detected, detection.Level);
    }

    [Fact]
    public void Having_been_sure_of_the_player_losing_them_is_an_escape_and_only_noticing_a_clear()
    {
        HudDetection detection = new();
        float t = 0f;
        Step(detection, ref t, []);
        Step(detection, ref t, [Threat(1, 0.5f, PlayerAlertStatus.Suspicious)]);
        Assert.Equal(new[] { HudDetectionCue.Clear }, Heard(detection, ref t, HudDetection.HoldSeconds + 0.2f, []));

        Step(detection, ref t, [Threat(1, 1f, PlayerAlertStatus.Detected)]);
        Run(detection, ref t, HudDetection.HoldSeconds + 0.2f, [Threat(1, 0.5f, PlayerAlertStatus.Searching)]);
        Assert.Equal(HudDetectionLevel.Warning, detection.Level);
        Assert.Equal(new[] { HudDetectionCue.Escaped }, Heard(detection, ref t, HudDetection.HoldSeconds + 0.2f, []));
    }

    [Fact]
    public void A_blade_appears_follows_then_drains_and_fades_and_takes_up_again_if_noticed_on_the_way()
    {
        HudDetection detection = new();
        float t = 0f;
        Step(detection, ref t, [Threat(7, 0.5f, PlayerAlertStatus.Suspicious)]);
        HudThreatTrack track = Assert.Single(detection.Tracks);
        Run(detection, ref t, HudDetection.FadeInSeconds + 0.05f, [Threat(7, 0.5f, PlayerAlertStatus.Suspicious)]);
        Assert.Equal(1f, track.Opacity);
        Assert.Equal(HudThreatStage.Tracking, track.Stage);

        Run(detection, ref t, 0.1f, []);
        Assert.Equal(HudThreatStage.Draining, track.Stage);
        Assert.InRange(track.Fill, 0.01f, 0.49f);
        Step(detection, ref t, [Threat(7, 0.6f, PlayerAlertStatus.Suspicious)]);
        Assert.Same(track, Assert.Single(detection.Tracks));
        Assert.Equal(HudThreatStage.Tracking, track.Stage);

        Run(detection, ref t, HudDetection.DrainSeconds + 0.05f, []);
        Assert.Equal(HudThreatStage.Fading, track.Stage);
        Run(detection, ref t, HudDetection.FadeOutSeconds + 0.05f, []);
        Assert.Empty(detection.Tracks);
    }

    [Fact]
    public void Only_the_few_most_onto_the_player_have_a_blade_drawn_in_steps_where_they_are_as_the_view_turns()
    {
        HudDetection detection = new();
        float t = 0f;
        HudThreat[] six = [.. Enumerable.Range(1, 6).Select(i => Threat(i, i / 10f, PlayerAlertStatus.Suspicious))];
        Step(detection, ref t, six);
        Assert.Equal(HudDetection.MostShown, detection.Tracks.Count);
        Assert.DoesNotContain(detection.Tracks, track => track.Key <= 2);

        Step(detection, ref t, [Threat(1, 0.53f, PlayerAlertStatus.Suspicious) with { Bearing = 0.5f }], heading: 0f);
        HudThreatTrack one = detection.Tracks.Single(track => track.Key == 1);
        Assert.Equal(MathF.Round(0.53f * HudDetection.Steps) / HudDetection.Steps, one.Shown);
        Step(detection, ref t, [], heading: 0.2f);
        Assert.Equal(0.3f, one.Bearing, 4);
    }

    [Fact]
    public void Fighting_where_they_know_the_player_to_be_goes_quiet_and_comes_back_once_away()
    {
        HudDetection detection = new();
        float t = 0f;
        HudThreat[] fighting = [Threat(1, 1f, PlayerAlertStatus.Detected)];
        Run(detection, ref t, HudDetection.EngagedDelaySeconds + 0.1f, fighting, lastKnown: 2f);
        Assert.Equal(HudDetectionLevel.Engaged, detection.Level);
        Assert.False(detection.Quiet);
        Run(detection, ref t, HudDetection.QuietAfterSeconds + HudDetection.QuietFadeSeconds, fighting, lastKnown: 2f);
        Assert.True(detection.Quiet);
        Assert.Equal(1f, detection.Quietness);

        Step(detection, ref t, fighting, lastKnown: HudDetection.QuietWithinMetres + 1f);
        Assert.False(detection.Quiet);
        Run(detection, ref t, HudDetection.QuietFadeSeconds + 0.05f, fighting, lastKnown: HudDetection.QuietWithinMetres + 1f);
        Assert.Equal(0f, detection.Quietness);
    }

    private static HudThreat Threat(int key, float awareness, PlayerAlertStatus tier) => new(0f, awareness, null, tier, key);

    private static void Step(HudDetection detection, ref float t, HudThreat[] threats, float? lastKnown = null, float heading = 0f)
    {
        t += Frame;
        detection.Update(threats, PlayerAlertStatus.None, heading, lastKnown, t);
    }

    private static void Run(HudDetection detection, ref float t, float seconds, HudThreat[] threats, float? lastKnown = null)
    {
        for (float end = t + seconds; t < end;)
        {
            Step(detection, ref t, threats, lastKnown);
        }
    }

    private static HudDetectionCue[] Cues(HudDetection detection, ref float t, HudThreat[] threats)
    {
        Step(detection, ref t, threats);
        return [.. detection.Cues];
    }

    private static List<HudDetectionCue> Heard(HudDetection detection, ref float t, float seconds, HudThreat[] threats)
    {
        List<HudDetectionCue> heard = [];
        for (float end = t + seconds; t < end;)
        {
            heard.AddRange(Cues(detection, ref t, threats));
        }

        return heard;
    }
}
