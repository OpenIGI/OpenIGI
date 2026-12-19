using OpenIGI.Audio;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Audio;
using OpenIGI.Presentation.Hud.Remastered;

namespace OpenIGI.Host.Audio;

/// <summary>
/// The remastered threat display's sounds (<see cref="HudDetectionCue"/>): a soldier starting to notice the player, being sure of
/// it, starting to fight it, and the soldiers giving it up or losing it.
/// </summary>
/// <remarks>
/// <b>Not retail</b>, as the display is not. Each is the remaster's own recording, built into the game: designed and rendered
/// offline in an open-source synthesiser, from nothing of any game's, as 48 kHz stereo sixteen-bit WAV. Each is a short cinematic
/// hit rather than a beep: most of its weight in a deep body, a ring or two left hanging over it, a breath of air, and a wide
/// room round it. The warning a soft low knock under a struck glassy bell; the detection a call rising twice over a falling
/// sweep; the fight a heavy, trembling, driven boom with brass and a ring breaking out of it; the all-clear a reversed cymbal
/// swelling into soft chorused bells; the escape the same breath, deeper and longer, its bells falling away.
/// </remarks>
public static class DetectionSounds
{
    private const string Prefix = "OpenIGI.Host.Detection.";

    /// <summary>Reads every sound, by the name the display plays it by.</summary>
    /// <param name="logger">Where a sound missing from the build or not a PCM WAV is told.</param>
    /// <returns>Each sound's name, format and PCM; a sound that will not read is left out, and its moment is silent.</returns>
    public static IEnumerable<(string Name, AudioFormat Format, byte[] Pcm)> All(IOpenIgiLogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        foreach (string name in HudDetectionSounds.Names)
        {
            using Stream? stream = typeof(DetectionSounds).Assembly.GetManifestResourceStream(Prefix + name + ".wav");
            if (stream is null)
            {
                logger.Warning("Audio", $"The threat display's sound '{name}' is missing from the build.");
                continue;
            }

            byte[] bytes = new byte[stream.Length];
            stream.ReadExactly(bytes);
            if (!WavPcm.TryRead(bytes, out AudioFormat format, out byte[] pcm))
            {
                logger.Warning("Audio", $"The threat display's sound '{name}' is not an uncompressed PCM WAV.");
                continue;
            }

            yield return (name, format, pcm);
        }
    }
}
