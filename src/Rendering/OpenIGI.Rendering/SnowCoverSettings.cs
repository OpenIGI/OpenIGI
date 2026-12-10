namespace OpenIGI.Rendering;

/// <summary>
/// How much snow lies on the world: what the blizzard has done to the ground, as opposed to the blizzard.
/// </summary>
/// <remarks>
/// <para>
/// The snow counterpart of <see cref="WetnessSettings"/>, and applied in the same place for the same
/// reason: lying snow is a property of every surface in the frame — it whitens the albedo, roughens the
/// sheen, softens the normal and glints in the sun — and none of that can be drawn on top. It is applied in
/// the deferred lighting pass, after the G-buffer is unpacked and before any light reaches it, so the sun,
/// the lamps and the bounce all light the snow rather than what is under it.
/// </para>
/// <para>
/// The tracks pressed into it are shaded through the same cover, from a height map of the ground around the
/// eye (<see cref="SnowPrintField"/>): there is one snow surface, near and far alike.
/// </para>
/// </remarks>
/// <param name="Amount">
/// How much snow has fallen: 0 bare, 1 a full fall that still leaves bare patches where the ground breaks it up,
/// and up to <see cref="DeepAmount"/> for snow deep enough to bury every level surface whole.
/// </param>
/// <param name="DepthMetres">How deep it lies on level ground, in metres.</param>
/// <param name="LeanX">
/// The world X of how far the snow's up axis leans into the wind: the direction the wind comes FROM, as long as
/// <see cref="Lean(float, float)"/> makes it. Driven snow packs against a windward face, so the stronger the wind the more a
/// wall facing into it holds snow as a level floor does.
/// </param>
/// <param name="LeanY">The world Y of that lean.</param>
/// <param name="Sparkle">How strongly its crystals glimmer in the sun.</param>
/// <param name="Built">
/// Whether the snow is built as a surface of its own over the level (SnowLayer), so the shading no longer looks
/// down into the prints as far as they go: it draws their top, and the surface is pressed in by what lies deeper.
/// </param>
/// <param name="WholeX">The world X of the middle of the square round the eye where the built surface takes the whole print.</param>
/// <param name="WholeY">Its world Y.</param>
/// <param name="WholeHalf">Half its side, in metres; nought for none. Inside it the shading draws only a print's fine detail.</param>
public readonly record struct SnowCoverSettings(
    float Amount,
    float DepthMetres,
    float LeanX,
    float LeanY,
    float Sparkle,
    bool Built = false,
    double WholeX = 0.0,
    double WholeY = 0.0,
    float WholeHalf = 0f)
{
    /// <summary>No snow: what a level with no snow submits, and what every backend starts at.</summary>
    public static SnowCoverSettings Bare { get; }

    /// <summary>The depth at which the snow buries everything level, in metres.</summary>
    /// <remarks>
    /// Three centimetres. A dusting of a few millimetres whitens only the rough and the hollow, which is the
    /// patchy look of the first minutes of a fall; past a few centimetres nothing of the ground shows.
    /// </remarks>
    public const float BuriedDepthMetres = 0.03f;

    /// <summary>The lean a wind gives the snow's up axis: into the wind, by as much as it is strong.</summary>
    /// <param name="windX">The world X of the wind, the way it blows, in metres per second.</param>
    /// <param name="windY">The world Y of the wind.</param>
    /// <returns>The lean, pointing where the wind comes from, at most one long.</returns>
    public static (float X, float Y) Lean(float windX, float windY)
    {
        float speed = MathF.Sqrt((windX * windX) + (windY * windY));
        if (!(speed > 1e-4f))
        {
            return (0f, 0f);
        }

        float lean = Math.Clamp(speed / FullLeanMetresPerSecond, 0f, 1f);
        return (-windX / speed * lean, -windY / speed * lean);
    }

    /// <summary>Gets whether anything would be drawn differently because of this.</summary>
    public bool IsCovered => Amount > 0.001f;

    /// <summary>The amount snow reaches at <see cref="DeepDepthMetres"/>: every level surface buried with no gaps.</summary>
    public const float DeepAmount = 1.6f;

    /// <summary>How deep the snow lies when it buries every level surface whole, in metres.</summary>
    /// <remarks>
    /// Below this a full fall still shows bare patches where the ground breaks it; from here on the level ground
    /// is wholly white.
    /// </remarks>
    public const float DeepDepthMetres = 0.06f;

    /// <summary>Gets whether the snow lies deep enough to bury every level surface whole.</summary>
    public bool IsDeep => DepthMetres >= DeepDepthMetres;

    /// <summary>The wind speed at which the snow's up axis leans all the way, in metres per second.</summary>
    public const float FullLeanMetresPerSecond = 12f;

    /// <summary>The cover a given depth of snow gives.</summary>
    /// <param name="depthMetres">How deep the snow lies.</param>
    /// <param name="windX">The world X of the wind, the way it blows, in metres per second.</param>
    /// <param name="windY">The world Y of the wind.</param>
    /// <param name="sparkle">How strongly its crystals glimmer.</param>
    /// <returns>The settings; <see cref="Bare"/> for no snow.</returns>
    /// <remarks>
    /// Eased rather than linear, so the first millimetres change the picture most: the ground going from
    /// dark to speckled is the moment the eye notices snow is settling at all.
    /// </remarks>
    public static SnowCoverSettings ForDepth(float depthMetres, float windX, float windY, float sparkle)
    {
        float depth = MathF.Max(0f, depthMetres);
        if (!(depth > 0.0005f))
        {
            return Bare;
        }

        float share = Math.Clamp(depth / BuriedDepthMetres, 0f, 1f);
        float deeper = Math.Clamp((depth - BuriedDepthMetres) / (DeepDepthMetres - BuriedDepthMetres), 0f, 1f);
        float amount = MathF.Sqrt(share) + ((DeepAmount - 1f) * deeper);
        (float x, float y) = Lean(windX, windY);
        return new SnowCoverSettings(amount, depth, x, y, MathF.Max(0f, sparkle));
    }
}
