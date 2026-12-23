using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Rendering;

/// <summary>The light a frame's snow in the air is drawn in, gathered once and handed to every flake and sheet.</summary>
/// <param name="SunDirection">The direction towards the sun.</param>
/// <param name="SunColour">The sun's light, in the scene's units.</param>
/// <param name="Ambient">The sky's fill light, in the scene's units.</param>
/// <param name="Exposure">The frame's exposure: scene units in, display units out.</param>
/// <param name="HazePerMetre">How quickly the air swallows what is behind it, per metre.</param>
internal readonly record struct BlizzardLight(
    Vector3f SunDirection,
    Vector3f SunColour,
    Vector3f Ambient,
    float Exposure,
    float HazePerMetre);

/// <summary>Builds the blizzard's vertices: the close flakes, the far flakes and the sheets of blown snow.</summary>
/// <remarks>
/// <para>
/// <b>Flakes are soft, translucent and moving.</b> A snowflake is a few millimetres of lace: never a solid
/// speck, it lets the light through and blurs. Each one is drawn over the frame as a soft blot carrying its own
/// light, worked out here from the sky and the sun the way the blown snow is, and its opacity:
/// </para>
/// <list type="bullet">
/// <item>round, and drawn out only a little along the part of its flight the eye sees across, so a flake
/// driven past in a gale is a slightly longer soft blot and one drifting is a round dot;</item>
/// <item>swollen and thinned as it nears the lens, which sees it out of focus;</item>
/// <item>swallowed by the haze with distance, as everything behind it is, so a distant flake dissolves into the
/// white of the air rather than standing out as a grey speck against it.</item>
/// </list>
/// <para>
/// <b>No edge is ever crossed at full strength.</b> A flake fades away as it nears the side of its box and the
/// far flakes fade in where the close ones give out, so nothing pops as the boxes travel with the eye.
/// </para>
/// </remarks>
internal static class BlizzardGeometry
{
    // A flake is gone this close to the lens: nearer, it would fill the view as a blur.
    private const float LensGoneMetres = 0.12f;

    // Closer than this a flake is out of focus: it swells, by up to this much, and thins to keep its light.
    private const float FocusMetres = 0.9f;
    private const float MostDefocus = 3.5f;

    // How long a frame is seen for, as a camera's shutter: what draws a moving flake out into a streak.
    private const float ShutterSeconds = 1f / 70f;

    // The longest a moving flake is drawn, in widths: barely drawn out at all. Any longer and the soft round
    // blot becomes a sliver, which reads as a scrap of paper rather than snow.
    private const float LongestStreak = 2.25f;

    // How opaque a flake is at its heart: lace, not a disc of paper.
    private const float NearOpacity = 1f;
    private const float FarOpacity = 0.95f;

    // The flake's albedo, and how much of the sun it sees on the whole: it tumbles, so half its face on average.
    private const float Albedo = 0.95f;
    private const float SunShare = 0.5f;

    /// <summary>Writes every close flake's quad into its slot.</summary>
    /// <param name="vertices">The buffer, four vertices a slot.</param>
    /// <param name="flakes">The flakes.</param>
    /// <param name="active">How many are in the air.</param>
    /// <param name="s">The tuning.</param>
    /// <param name="eye">The eye, which the vertices are relative to.</param>
    /// <param name="interpolation">How far between the last two ticks the frame sits.</param>
    /// <param name="light">The frame's light.</param>
    internal static void BuildNear(
        Vertex3D[] vertices,
        BlizzardFlake[] flakes,
        int active,
        BlizzardSettings s,
        Vector3d eye,
        float interpolation,
        in BlizzardLight light)
    {
        float radius = MathF.Max(0.5f, s.NearRadiusMetres);
        float halfHeight = MathF.Max(0.5f, s.NearHeightMetres) * 0.5f;
        float centreZ = -BlizzardSimulation.NearCentreBelowEye;
        float size = MathF.Max(0.001f, s.NearFlakeSizeMetres);
        float blend = Math.Clamp(interpolation, 0f, 1f);
        Vector3f fill = Fill(light);

        for (int i = 0; i < active; i++)
        {
            ref BlizzardFlake flake = ref flakes[i];
            Vector3f at = Interpolate(flake, eye, blend);
            float across = MathF.Max(MathF.Abs(at.X), MathF.Abs(at.Y));
            float distance = at.Length;
            float fade = Visible(ref flake)
                * Edge(radius - across, radius * 0.25f)
                * Edge(halfHeight - MathF.Abs(at.Z - centreZ), 0.4f)
                * Edge(distance - LensGoneMetres, 0.1f);

            WriteFlake(vertices, i * 4, flake, at, distance, size * flake.Scale * 0.5f, NearOpacity * fade, fill, light);
        }
    }

    /// <summary>Writes every far flake's quad into its slot.</summary>
    /// <param name="vertices">The buffer, four vertices a slot.</param>
    /// <param name="flakes">The flakes.</param>
    /// <param name="active">How many are in the air.</param>
    /// <param name="s">The tuning.</param>
    /// <param name="eye">The eye, which the vertices are relative to.</param>
    /// <param name="interpolation">How far between the last two ticks the frame sits.</param>
    /// <param name="light">The frame's light.</param>
    internal static void BuildFar(
        Vertex3D[] vertices,
        BlizzardFlake[] flakes,
        int active,
        BlizzardSettings s,
        Vector3d eye,
        float interpolation,
        in BlizzardLight light)
    {
        float nearRadius = MathF.Max(0.5f, s.NearRadiusMetres);
        float halfWidth = MathF.Max(2f, s.FarHalfWidthMetres);
        float fadeStart = Math.Clamp(s.FarFadeStartMetres, nearRadius, halfWidth - 0.5f);
        float bottom = -MathF.Max(0f, s.FarBelowEyeMetres);
        float top = bottom + MathF.Max(1f, s.FarHeightMetres);
        float blend = Math.Clamp(interpolation, 0f, 1f);
        Vector3f fill = Fill(light);

        for (int i = 0; i < active; i++)
        {
            ref BlizzardFlake flake = ref flakes[i];
            Vector3f at = Interpolate(flake, eye, blend);
            float distance = at.Length;

            // In where the close flakes give out, out at the side of the box, and never across its top or floor.
            float across = MathF.Sqrt((at.X * at.X) + (at.Y * at.Y));
            float fade = Visible(ref flake)
                * Edge(distance - (nearRadius * 0.8f), nearRadius * 0.5f)
                * Edge(halfWidth - across, halfWidth - fadeStart)
                * Edge(MathF.Min(at.Z - bottom, top - at.Z), 1f);

            float half = ((s.FarFlakeSizeMetres * flake.Scale) + (distance * s.SizeBoostPerMetre)) * 0.5f;
            WriteFlake(vertices, i * 4, flake, at, distance, half, FarOpacity * fade, fill, light);
        }
    }

    // The light a flake hangs in, in display units: the sky's from every side and a share of the sun's.
    private static Vector3f Fill(in BlizzardLight light) =>
        (light.Ambient + (light.SunColour * SunShare)) * (Albedo * light.Exposure);

    // One if the flake is to be drawn this frame, nought if it is to be drawn collapsed, counting down how many more
    // frames a flake put somewhere it did not fly to stays collapsed.
    private static float Visible(ref BlizzardFlake flake)
    {
        bool shown = !flake.Hidden && flake.Collapsed == 0;
        if (flake.Collapsed > 0)
        {
            flake.Collapsed--;
        }

        return shown ? 1f : 0f;
    }

    // One flake's quad: turned to the eye, drawn out along the part of its flight the eye sees across, swollen when
    // out of focus, and as opaque as is left of it once all of that and the haze have had their share.
    private static void WriteFlake(
        Vertex3D[] vertices,
        int v,
        in BlizzardFlake flake,
        Vector3f at,
        float distance,
        float half,
        float opacity,
        Vector3f fill,
        in BlizzardLight light)
    {
        if (!(half > 0f) || !(opacity > 0f) || !(distance > 1e-3f))
        {
            Collapse(vertices, v, 4, at);
            return;
        }

        // Out of focus near the lens: larger and fainter, its light spread over the blur.
        float defocus = 1f + ((MostDefocus - 1f) * Math.Clamp((FocusMetres - distance) / (FocusMetres - LensGoneMetres), 0f, 1f));
        // Blur widens the image of the flake, but cannot lengthen its flight.
        float maxTravel = half * (LongestStreak - 1f);
        half *= defocus;
        opacity /= defocus * defocus;

        Vector3f toEye = at * (-1f / distance);
        Vector3f velocity = flake.Velocity;
        Vector3f seen = velocity - (toEye * Vector3f.Dot(velocity, toEye));
        float seenSpeed = seen.Length;
        Vector3f along = seenSpeed > 1e-3f
            ? seen * (1f / seenSpeed)
            : SpinInView(toEye, flake.Spin);

        // Both unit and square to each other, so their cross is unit already.
        Vector3f side = Vector3f.Cross(toEye, along);

        // Project a tumbling flake onto the view plane. Its area and the light it
        // catches vary smoothly with orientation, even when travelling with the gale.
        float tumble = MathF.Sin(flake.Spin) * Vector3f.Dot(flake.SpinAxis, toEye);
        float breadth = 0.82f + (0.18f * tumble);
        float halfLength = half + MathF.Min(seenSpeed * ShutterSeconds * 0.5f, maxTravel);
        opacity *= MathF.Max(0.5f, half / halfLength);

        // Half the haze's own reach: a flake is far brighter than the air it hangs in, and outlasts it a while.
        opacity *= MathF.Exp(-0.5f * light.HazePerMetre * distance);
        if (!(opacity > 0.004f))
        {
            Collapse(vertices, v, 4, at);
            return;
        }

        float backlight = MathF.Max(0f, -Vector3f.Dot(toEye, light.SunDirection));
        float shade = 0.87f + (0.18f * flake.Seed) + (0.10f * tumble) + (0.12f * backlight * backlight);
        Bgra32 colour = new(
            DisplayByte(fill.Z * shade),
            DisplayByte(fill.Y * shade),
            DisplayByte(fill.X * shade),
            (byte)(Math.Clamp(opacity, 0f, 1f) * 255f));

        (float u0, float v0, float u1, float v1) = BlizzardSprites.Cell(flake.Cell);
        Vector3f a = along * halfLength;
        Vector3f b = side * (half * breadth);
        vertices[v] = new Vertex3D(at - a - b, toEye, u0, v1, colour: colour);
        vertices[v + 1] = new Vertex3D(at - a + b, toEye, u1, v1, colour: colour);
        vertices[v + 2] = new Vertex3D(at + a + b, toEye, u1, v0, colour: colour);
        vertices[v + 3] = new Vertex3D(at + a - b, toEye, u0, v0, colour: colour);
    }

    /// <summary>Builds the sheets of blown snow, lit on the processor and drawn translucent.</summary>
    /// <param name="vertices">The buffer, four vertices a sheet.</param>
    /// <param name="drifts">The sheets.</param>
    /// <param name="active">How many are streaming.</param>
    /// <param name="s">The tuning.</param>
    /// <param name="eye">The eye, which the vertices are relative to.</param>
    /// <param name="interpolation">How far between the last two ticks the frame sits.</param>
    /// <param name="light">The frame's light.</param>
    /// <returns>How many quads were written.</returns>
    /// <remarks>
    /// A sheet is a soft cloud of blown snow tens of metres off, never a card in front of the eye: it fades in
    /// and out over its life, fades as the eye comes within its own size of it, and is swallowed by the fog
    /// as everything behind it is. Turned to the eye about the vertical only, so it stands on the ground.
    /// </remarks>
    internal static int BuildDrifts(
        Vertex3D[] vertices,
        BlizzardDrift[] drifts,
        int active,
        BlizzardSettings s,
        Vector3d eye,
        float interpolation,
        in BlizzardLight light)
    {
        float opacity = Math.Clamp(s.DriftAlpha, 0f, 1f);
        float blend = Math.Clamp(interpolation, 0f, 1f);
        Vector3f fill = (light.Ambient + (light.SunColour * 0.35f)) * light.Exposure;

        Vector3f wind = s.MeanWind();
        int quads = 0;
        for (int i = 0; i < active; i++)
        {
            ref BlizzardDrift drift = ref drifts[i];
            Vector3f at = new(
                (float)(drift.Previous.X + ((drift.Position.X - drift.Previous.X) * blend) - eye.X),
                (float)(drift.Previous.Y + ((drift.Position.Y - drift.Previous.Y) * blend) - eye.Y),
                (float)(drift.Previous.Z + ((drift.Position.Z - drift.Previous.Z) * blend) - eye.Z));
            float flat = MathF.Sqrt((at.X * at.X) + (at.Y * at.Y));
            if (!(flat > 0.5f))
            {
                continue;
            }

            float fadeIn = Math.Clamp(drift.Age / 2f, 0f, 1f);
            float fadeOut = Math.Clamp((drift.Life - drift.Age) / 2.5f, 0f, 1f);
            float alpha = opacity
                * fadeIn
                * fadeOut
                * Edge(flat - (drift.Size * 0.35f), drift.Size * 0.5f)
                * MathF.Exp(-light.HazePerMetre * flat);
            if (!(alpha > 0.004f))
            {
                continue;
            }

            Vector3f toEye = new(-at.X / flat, -at.Y / flat, 0f);
            float half = drift.Size * 0.5f;
            Vector3f across = new(-toEye.Y * half, toEye.X * half, 0f);

            // The faster air above the ground carries the top downwind.
            float shear = Math.Clamp(Vector3f.Dot(across, wind) / (half * 14f), -1f, 1f);
            Vector3f up = new Vector3f(0f, 0f, half * 0.35f) + (across * (shear * 0.32f));
            float shade = 0.92f + (0.16f * drift.Seed);
            Bgra32 colour = new(
                DisplayByte(fill.Z * shade),
                DisplayByte(fill.Y * shade),
                DisplayByte(fill.X * shade),
                (byte)(alpha * 255f));

            (float left, float v0, float right, float v1) = BlizzardSprites.Cell((int)(drift.Seed * BlizzardSprites.FlakeCells));
            int v = quads * 4;
            vertices[v] = new Vertex3D(at - across - up, toEye, left, v1, colour: colour);
            vertices[v + 1] = new Vertex3D(at + across - up, toEye, right, v1, colour: colour);
            vertices[v + 2] = new Vertex3D(at + across + up, toEye, right, v0, colour: colour);
            vertices[v + 3] = new Vertex3D(at - across + up, toEye, left, v0, colour: colour);
            quads++;
        }

        return quads;
    }

    /// <summary>Encodes a display-referred light as the forward pass expects a vertex colour.</summary>
    /// <remarks>A soft shoulder towards white rather than a clip, so a lit sheet keeps a little shape.</remarks>
    internal static byte DisplayByte(float linear)
    {
        float d = MathF.Max(0f, linear);
        if (d > 0.8f)
        {
            d = 0.8f + (0.2f * (1f - MathF.Exp(-(d - 0.8f) / 0.2f)));
        }

        float encoded = d <= 0.0031308f ? d * 12.92f : (1.055f * MathF.Pow(d, 1f / 2.4f)) - 0.055f;
        return (byte)(Math.Clamp(encoded, 0f, 1f) * 255f);
    }

    /// <summary>The flake's place this frame, relative to the eye.</summary>
    private static Vector3f Interpolate(in BlizzardFlake flake, Vector3d eye, float blend) => new(
        (float)(flake.Previous.X + ((flake.Position.X - flake.Previous.X) * blend) - eye.X),
        (float)(flake.Previous.Y + ((flake.Position.Y - flake.Previous.Y) * blend) - eye.Y),
        (float)(flake.Previous.Z + ((flake.Position.Z - flake.Previous.Z) * blend) - eye.Z));

    // Nought at nought, one from the given width on.
    private static float Edge(float distance, float width) => Math.Clamp(distance / MathF.Max(width, 1e-4f), 0f, 1f);

    private static void Collapse(Vertex3D[] vertices, int first, int count, Vector3f at)
    {
        Vertex3D point = new(at, Vector3f.UnitZ, 0.5f, 0.5f, colour: default);
        for (int i = 0; i < count; i++)
        {
            vertices[first + i] = point;
        }
    }

    // A direction across the view, turned by an angle, for a flake that is not moving across it.
    private static Vector3f SpinInView(Vector3f toEye, float angle)
    {
        Vector3f reference = MathF.Abs(toEye.Z) < 0.95f ? Vector3f.UnitZ : Vector3f.UnitX;
        Vector3f p = Vector3f.Cross(toEye, reference).NormalizedOr(Vector3f.UnitX, 1e-6f);
        Vector3f q = Vector3f.Cross(toEye, p);
        return (p * MathF.Cos(angle)) + (q * MathF.Sin(angle));
    }
}
