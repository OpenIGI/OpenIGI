using OpenIGI.UI;

namespace OpenIGI.Presentation.Hud.Remastered;

/// <summary>
/// What the threat display's moments sound like (<see cref="HudDetectionCue"/>), by the names the host registers its sounds
/// under, and where they are played. <b>Not retail.</b>
/// </summary>
/// <remarks>
/// The sink is the host's, set once its sound system is open, and is the one place the display reaches the sound system from:
/// every title's display, wherever it is made, sounds through it. None set, the display is silent, which is what every test and
/// every headless run wants.
/// </remarks>
public static class HudDetectionSounds
{
    /// <summary>Gets or sets where the display's sounds are played, or <see langword="null"/> for silence.</summary>
    public static IUiSoundSink? Sink { get; set; }

    /// <summary>Gets or sets a value indicating whether the moments sound at all, whatever the settings say.</summary>
    /// <remarks>Off for now: the sounds are held back until they are reworked. Turn it on to hear them again.</remarks>
    public static bool Enabled { get; set; }

    /// <summary>Gets every moment's sound name, in the order of <see cref="HudDetectionCue"/>.</summary>
    public static IReadOnlyList<string> Names { get; } =
    [
        Name(HudDetectionCue.Warning),
        Name(HudDetectionCue.Detected),
        Name(HudDetectionCue.Engaged),
        Name(HudDetectionCue.Clear),
        Name(HudDetectionCue.Escaped),
    ];

    /// <summary>Gets the name a moment's sound is registered under.</summary>
    /// <param name="cue">The moment.</param>
    /// <returns>Its name.</returns>
    public static string Name(HudDetectionCue cue) => cue switch
    {
        HudDetectionCue.Warning => "remaster.detect.warning",
        HudDetectionCue.Detected => "remaster.detect.detected",
        HudDetectionCue.Engaged => "remaster.detect.engaged",
        HudDetectionCue.Clear => "remaster.detect.clear",
        _ => "remaster.detect.escaped",
    };

    /// <summary>Plays a frame's moments, if there is anywhere to play them.</summary>
    /// <param name="cues">The moments.</param>
    public static void Play(IReadOnlyList<HudDetectionCue> cues)
    {
        ArgumentNullException.ThrowIfNull(cues);
        if (!Enabled || Sink is not { } sink)
        {
            return;
        }

        foreach (HudDetectionCue cue in cues)
        {
            sink.Play(Name(cue));
        }
    }
}
