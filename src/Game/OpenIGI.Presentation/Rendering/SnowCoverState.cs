using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Rendering;

/// <summary>How deep the lying snow has grown: the blizzard's effect on the ground, kept over a mission.</summary>
/// <remarks>
/// <para>
/// Presentation only. Nothing in the simulation reads it — a soldier does not slow in it and a guard does not
/// hear differently — so it may run on the host's own clock without touching a replay or a peer.
/// </para>
/// <para>
/// A level that snows of its own accord starts with the ground already buried: its art is a winter level,
/// and the snow has been falling long before the player arrived. A level made to snow (the campaign screen,
/// <c>r_weather_force</c>) starts bare and is seen to whiten, which is the build-up the player asked to watch.
/// </para>
/// </remarks>
public sealed class SnowCoverState
{
    /// <summary>Gets how deep the snow lies on level ground, in metres.</summary>
    public float DepthMetres { get; private set; }

    /// <summary>Starts a mission's snow at a depth.</summary>
    /// <param name="depthMetres">What already lies on the ground.</param>
    public void Begin(float depthMetres) => DepthMetres = MathF.Max(0f, depthMetres);

    /// <summary>Lets the snow settle for a while.</summary>
    /// <param name="seconds">How long has passed.</param>
    /// <param name="snowfall">How hard it is snowing, as <see cref="BlizzardSettings.Curve"/>'s snowfall: 0 to 1.</param>
    /// <param name="metresPerMinute">How fast the full snowfall builds the snow.</param>
    /// <param name="maximumMetres">The deepest it gets.</param>
    /// <remarks>
    /// Linear in the snowfall: twice the flakes settle twice the snow. It neither melts nor blows away when
    /// the snow stops: a level that stays cold keeps what fell on it, and the drifting is the trail map's.
    /// A step longer than a few seconds — a stall, a pause — is clamped, so a hitch does not bury the level.
    /// </remarks>
    public void Advance(float seconds, float snowfall, float metresPerMinute, float maximumMetres)
    {
        float step = Math.Clamp(seconds, 0f, 2f);
        float ceiling = MathF.Max(0f, maximumMetres);
        float grown = DepthMetres + (step / 60f * MathF.Max(0f, metresPerMinute) * Math.Clamp(snowfall, 0f, 1f));
        DepthMetres = MathF.Min(grown, MathF.Max(ceiling, DepthMetres));
    }

    /// <summary>Clears the snow, for a level with none.</summary>
    public void Clear() => DepthMetres = 0f;
}
