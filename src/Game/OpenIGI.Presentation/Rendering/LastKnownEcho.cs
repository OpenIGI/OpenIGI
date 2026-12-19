using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.Multiplayer;

namespace OpenIGI.Presentation.Rendering;

/// <summary>What the guards know of the player this tick, as the last known place's echo reads it.</summary>
/// <param name="Hunting">Whether the base is anything but calm: an echo shows only while the guards are looking for the player.</param>
/// <param name="Known">Whether the guards know of anywhere the player last was.</param>
/// <param name="AtUnits">Where, in world units, while <paramref name="Known"/>.</param>
/// <param name="AgeTicks">How many ticks ago the player was there.</param>
public readonly record struct LastKnownState(bool Hunting, bool Known, Vector3d AtUnits, int AgeTicks);

/// <summary>
/// Where the guards last knew the player to be, shown as the player was then: a copy of the player's body follows them while the
/// guards have them, holds still once the guards have lost them, and is drawn there through walls in its own pale colours until
/// they find the player again or give up. <b>Not retail.</b>
/// </summary>
/// <remarks>
/// <para>
/// The copy follows <see cref="LostAfterTicks"/> behind the player, the time it takes to be sure the guards have lost them: once
/// they have, the last pose it was given is the player's on the tick the guards last had them, where they had them.
/// </para>
/// <para>
/// A tick asks it what the copy follows (<see cref="Tick"/>); a frame asks how it looks (<see cref="Look"/>). It burns in as it
/// appears and out as it goes. While it is there, or still going, it is not followed: it never jumps from where it stood to the
/// player.
/// </para>
/// <para>
/// It holds only where the copy stands near the place the guards hold: a place the guards only heard of, far from where the player
/// was, leaves it following.
/// </para>
/// </remarks>
public sealed class LastKnownEcho
{
    /// <summary>How many ticks unseen the player must be before the guards have lost them: a glance away is not losing them.</summary>
    public const int LostAfterTicks = 12;

    /// <summary>How long, in ticks, an echo is shown at the most, should the guards look for that long.</summary>
    public const int LongestTicks = 90 * 30;

    /// <summary>How near, in metres, the copy must stand to the place the guards hold for it to be shown there.</summary>
    public const double HoldWithinMetres = 2.5;

    // How long it takes to burn in, and out, in seconds.
    private const double AppearSeconds = 0.6;
    private const double GoSeconds = 0.45;

    // The player's last frames, the oldest the one the copy is given.
    private readonly ReplicatedHuman[] _behind = new ReplicatedHuman[LostAfterTicks];
    private int _next;
    private int _count;

    private double _presence;
    private double? _lastFrame;
    private double _shownSince;

    /// <summary>Gets a value indicating whether the echo is held where the guards lost the player.</summary>
    public bool Held { get; private set; }

    /// <summary>Gets a value indicating whether any of it is drawn.</summary>
    public bool Visible => _presence > 0.0;

    /// <summary>Takes a tick's knowledge and the player's body, and says what the copy is posed as this tick.</summary>
    /// <param name="state">What the guards know of the player.</param>
    /// <param name="player">The player's body this tick; <see langword="null"/> forgets everything.</param>
    /// <param name="copyFeetUnits">Where the copy's feet stand, in world units; <see langword="null"/> before it is first placed.</param>
    /// <returns>The frame the copy is posed as, <see cref="LostAfterTicks"/> behind the player; <see langword="null"/> to leave it as it is.</returns>
    public ReplicatedHuman? Tick(in LastKnownState state, ReplicatedHuman? player, Vector3d? copyFeetUnits)
    {
        if (player is not { } now)
        {
            Reset();
            return null;
        }

        // The oldest frame kept, before this tick's takes its place.
        ReplicatedHuman behind = _count == _behind.Length ? _behind[_next] : _behind[0];
        _behind[_next] = now;
        _next = (_next + 1) % _behind.Length;
        _count = Math.Min(_count + 1, _behind.Length);
        if (_count == 1)
        {
            behind = now;
        }

        bool lost = state.Hunting && state.Known && state.AgeTicks >= LostAfterTicks && state.AgeTicks < LongestTicks;
        if (Held)
        {
            Held = lost;
        }
        else if (lost && _presence <= 0.0 && copyFeetUnits is { } feet && Near(feet, state.AtUnits))
        {
            Held = true;
        }

        return !Held && _presence <= 0.0 ? behind : null;
    }

    /// <summary>Gets how the echo looks this frame, or <see langword="null"/> while none of it is there.</summary>
    /// <param name="seconds">The frame's time, in seconds; asked in order, never backwards.</param>
    /// <returns>Its look.</returns>
    public GhostLook? Look(double seconds)
    {
        double step = _lastFrame is { } last ? Math.Clamp(seconds - last, 0.0, 0.25) : 0.0;
        _lastFrame = seconds;
        if (Held && _presence <= 0.0)
        {
            // Its first frame: a sliver of it, so the burn starts now.
            _shownSince = seconds;
            _presence = 1e-3;
        }
        else
        {
            _presence = Held
                ? Math.Min(1.0, _presence + (step / AppearSeconds))
                : Math.Max(0.0, _presence - (step / GoSeconds));
        }

        return _presence > 0.0
            ? new GhostLook((float)(seconds - _shownSince), 0f, 0f, (float)_presence, 1f, GhostPalette.LastKnown)
            : null;
    }

    /// <summary>Forgets it, as a level goes.</summary>
    public void Reset()
    {
        Held = false;
        _presence = 0.0;
        _lastFrame = null;
        _next = 0;
        _count = 0;
    }

    private static bool Near(Vector3d feetUnits, Vector3d atUnits)
    {
        double dx = feetUnits.X - atUnits.X, dy = feetUnits.Y - atUnits.Y, dz = feetUnits.Z - atUnits.Z;
        double within = HoldWithinMetres * OpenIGI.Game.World.WorldScene.UnitsPerMetre;
        return (dx * dx) + (dy * dy) + (dz * dz) <= within * within;
    }
}
