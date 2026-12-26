using OpenIGI.Audio;
using OpenIGI.Game.Player.Aim;

namespace OpenIGI.Host.Audio;

/// <summary>Original, procedurally rendered focus-ring movement for the player's scope.</summary>
internal static class ScopeSounds
{
    internal static AudioFormat Format { get; } = new(ResonantSynthesis.SampleRate, 2, 16);

    internal static IReadOnlyList<(string Name, byte[] Pcm)> All { get; } =
    [
        (SteppedScope.ZoomInSound, Render(opening: true)),
        (SteppedScope.ZoomOutSound, Render(opening: false)),
    ];

    private static byte[] Render(bool opening)
    {
        float duration = opening ? 0.218f : 0.178f;
        float seat = opening ? 0.146f : 0.104f;
        uint seed = opening ? 0xD72Bu : 0x379Du;
        float[] centre = new float[(int)(duration * ResonantSynthesis.SampleRate)];
        float[] side = new float[centre.Length];

        // The housing stays centred. The textured friction spreads slightly across the headphones.
        ResonantSynthesis.Noise(centre, 0f, 0.25f, (165f, 760f), (0.014f, seat - 0.02f, 0.012f), seed++, grain: 0.6f);
        ResonantSynthesis.Noise(centre, 0f, 0.20f, (3100f, 6700f), (0.009f, seat - 0.01f, 0.012f), seed++, grain: 0.7f);
        ResonantSynthesis.Noise(side, 0f, 0.145f, (2800f, 7300f), (0.006f, seat, 0.012f), seed++, grain: 0.6f);

        // A spring releases, brushes the grooves on the ring and catches in the next notch.
        Contact(0.002f, 0.85f);
        Contact(0.039f, 0.48f);
        if (opening)
        {
            Contact(0.077f, 0.65f);
            Contact(0.108f, 0.36f);
        }
        else
        {
            Contact(0.066f, 0.62f);
        }

        Contact(seat, 1f);
        ResonantSynthesis.Knock(centre, seat + 0.003f, opening ? 0.42f : 0.85f, 610f, seed++);
        Contact(seat + 0.026f, 0.32f);

        ResonantSynthesis.Release(centre, 0.018f);
        ResonantSynthesis.Release(side, 0.018f);
        float[] stereo = new float[centre.Length * 2];
        for (int i = 0; i < centre.Length; i++)
        {
            stereo[2 * i] = centre[i] + side[i];
            stereo[(2 * i) + 1] = centre[i] - side[i];
        }

        return ResonantSynthesis.ToPcm(stereo, 0.54f);

        void Contact(float time, float strength)
        {
            ResonantSynthesis.Noise(centre, time, strength, (3700f, opening ? 9700f : 8400f), (0.0007f, 0.0006f, 0.0045f), seed++);
            ResonantSynthesis.Noise(side, time, 0.35f * strength, (3900f, 8500f), (0.001f, 0f, 0.004f), seed++);
            ResonantSynthesis.Knock(centre, time + 0.002f, 0.46f * strength, 1650f, seed++);
        }
    }
}
