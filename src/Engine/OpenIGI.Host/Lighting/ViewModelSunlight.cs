using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;

namespace OpenIGI.Host.Lighting;

/// <summary>
/// How much of the sun and of the open sky reach the first-person hands and gun, eased as the eye passes into shade and out of it.
/// </summary>
/// <remarks>
/// <para>
/// <b>Not retail</b>: the remaster keys the rig with the sun, and the rig is drawn forward a hand's length from the eye, where no
/// shadow the world is shaded with reaches it. Without this the gun stood in full sunlight under every roof and in the shade of
/// every wall (issue #73). One line from the eye towards the sun through the level's walls and ground says whether the eye is in
/// the open.
/// </para>
/// <para>
/// The sky is asked as well, along a few lines up and out: what lights a gun in a building's shade is the sky it can still
/// see, which a courtyard has much of and a sealed room none.
/// </para>
/// <para>
/// Eased rather than switched, so walking out from under a roof brightens the hands over a few frames instead of in one, and a
/// line that grazes an edge does not flicker.
/// </para>
/// </remarks>
internal sealed class ViewModelSunlight
{
    /// <summary>How far towards the sun the line looks, in metres: past anything a level builds.</summary>
    public const double ReachMetres = 600d;

    /// <summary>The ease's time constant, in seconds.</summary>
    public const float SettleSeconds = 0.12f;

    /// <summary>How far the lines to the sky look, in metres.</summary>
    public const double SkyReachMetres = 200d;

    // Straight up, and four ways round at 45 degrees: the hemisphere a hand held out sees.
    private static readonly Vector3f[] SkyLines =
    [
        new(0f, 0f, 1f),
        new(0.7071f, 0f, 0.7071f),
        new(-0.7071f, 0f, 0.7071f),
        new(0f, 0.7071f, 0.7071f),
        new(0f, -0.7071f, 0.7071f),
    ];

    private float _share = 1f;
    private float _sky = 1f;
    private bool _known;

    /// <summary>Gets the share of the sun last arrived at: nought in shade, one in the open.</summary>
    public float Share => _share;

    /// <summary>Gets the share of the sky last arrived at: nought under a roof, one under the open sky.</summary>
    public float Sky => _sky;

    /// <summary>Asks how much of the sky an eye sees.</summary>
    /// <param name="eyeMetres">The eye, in metres.</param>
    /// <param name="walls">The level's walls and ground, or <see langword="null"/> for a level with none to block it.</param>
    /// <returns>The share of the lines to the sky nothing stands across, from nought to one.</returns>
    public static float SkySeen(Vector3d eyeMetres, WorldRayCast? walls)
    {
        if (walls is null)
        {
            return 1f;
        }

        Vector3d from = eyeMetres * WorldScene.UnitsPerMetre;
        double reach = SkyReachMetres * WorldScene.UnitsPerMetre;
        int open = 0;
        foreach (Vector3f line in SkyLines)
        {
            Vector3d to = new(from.X + (line.X * reach), from.Y + (line.Y * reach), from.Z + (line.Z * reach));
            if (!walls(from, to, out _))
            {
                open++;
            }
        }

        return open / (float)SkyLines.Length;
    }

    /// <summary>Asks whether the sun reaches an eye.</summary>
    /// <param name="eyeMetres">The eye, in metres.</param>
    /// <param name="towardSun">The world direction towards the sun.</param>
    /// <param name="walls">The level's walls and ground, or <see langword="null"/> for a level with none to block it.</param>
    /// <returns><see langword="true"/> when nothing stands between the eye and the sun.</returns>
    public static bool SunReaches(Vector3d eyeMetres, Vector3f towardSun, WorldRayCast? walls)
    {
        if (walls is null)
        {
            return true;
        }

        double length = Math.Sqrt((towardSun.X * towardSun.X) + (towardSun.Y * towardSun.Y) + (towardSun.Z * towardSun.Z));
        if (length < 1e-6)
        {
            return true;
        }

        double reach = ReachMetres * WorldScene.UnitsPerMetre / length;
        Vector3d from = eyeMetres * WorldScene.UnitsPerMetre;
        Vector3d to = new(from.X + (towardSun.X * reach), from.Y + (towardSun.Y * reach), from.Z + (towardSun.Z * reach));
        return !walls(from, to, out _);
    }

    /// <summary>Eases the shares towards this frame's answers.</summary>
    /// <param name="sunReaches">Whether the sun reaches the eye this frame.</param>
    /// <param name="skySeen">How much of the sky the eye sees this frame, from nought to one.</param>
    /// <param name="elapsedSeconds">How long the frame took.</param>
    /// <remarks>The first answers are taken whole: a level opened in shade does not fade in from daylight.</remarks>
    public void Update(bool sunReaches, float skySeen, float elapsedSeconds)
    {
        float sun = sunReaches ? 1f : 0f;
        float sky = Math.Clamp(skySeen, 0f, 1f);
        if (!_known)
        {
            _known = true;
            _share = sun;
            _sky = sky;
            return;
        }

        float step = 1f - MathF.Exp(-Math.Max(elapsedSeconds, 0f) / SettleSeconds);
        _share += (sun - _share) * step;
        _sky += (sky - _sky) * step;
    }

    /// <summary>Forgets the last answer, so the next is taken whole.</summary>
    public void Reset() => _known = false;
}
